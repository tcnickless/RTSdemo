using System.Collections.Generic;
using UnityEngine;

namespace Riverhold
{
    /// <summary>
    /// A builder, archer, soldier or cavalry unit. Units follow pathfinder waypoints, steer apart locally,
    /// auto-acquire nearby enemies, and carry out explicit move / attack / build orders.
    /// </summary>
    public class Unit : MonoBehaviour
    {
        public UnitType type;
        public int team;
        public UnitStats stats;
        public float hp;
        public float maxHp;
        public bool alive = true;
        public int debugId;
        public bool selected;
        public Building buildTarget;

        Stage stage = Stage.None;
        enum Stage { None, Move, AutoAttack, ExplicitAttack }

        Unit attackUnit;
        Building attackBuilding;
        Vector3 guardPos;
        Vector3 destination;
        Vector3 autoAnchor;
        Vector3 faceDir = Vector3.forward;
        Vector3 lastTargetPos;
        bool hasLastTargetPos;

        readonly List<Vector3> path = new List<Vector3>();
        int pathIndex;
        float pathTimer;
        float repathTimer;
        float cooldown;
        float acquireTimer;
        float attackAnim;
        float walkPhase;
        bool moving;
        bool buildingNow;

        GameManager gm;
        Transform visual;
        GameObject selRing;
        Color teamColor;

        public Vector3 Pos2D { get { return new Vector3(transform.position.x, 0f, transform.position.z); } }
        public float BarHeight { get { return type == UnitType.Cavalry ? 2.8f : 2.0f; } }
        public bool IsBuilder { get { return type == UnitType.Builder; } }
        public bool HasExplicitTarget { get { return stage == Stage.ExplicitAttack; } }
        public bool HasAutoTarget { get { return stage == Stage.AutoAttack; } }
        public bool IsMoving { get { return stage == Stage.Move; } }

        public void Init(UnitType unitType, int teamId, Vector3 pos, Vector3 facing)
        {
            gm = GameManager.I;
            type = unitType;
            team = teamId;
            stats = Cfg.Unit(type);
            maxHp = stats.MaxHp;
            hp = maxHp;
            teamColor = Cfg.TeamColor(team);
            guardPos = new Vector3(pos.x, 0f, pos.z);
            transform.position = new Vector3(pos.x, MapData.GroundY(pos.x, pos.z), pos.z);
            gameObject.name = stats.Name + "_T" + team;

            var col = gameObject.AddComponent<CapsuleCollider>();
            float ch = type == UnitType.Cavalry ? 2.0f : 1.7f;
            col.center = new Vector3(0f, ch * 0.5f, 0f);
            col.radius = Mathf.Max(0.38f, stats.Radius + 0.08f);
            col.height = ch;

            visual = UnitVisuals.Build(this, transform);
            selRing = Prims.CreateSelectionRing(transform, stats.Radius * 2f + 0.42f);

            if (facing.sqrMagnitude > 0.001f) faceDir = new Vector3(facing.x, 0f, facing.z).normalized;
            transform.rotation = Quaternion.LookRotation(faceDir, Vector3.up);
            acquireTimer = Random.value * 0.25f;
        }

        public void SetSelected(bool value)
        {
            selected = value;
            if (selRing != null) selRing.SetActive(value);
        }

        public void FaceToward(Vector3 point)
        {
            Vector3 d = point - Pos2D;
            d.y = 0f;
            if (d.sqrMagnitude > 0.0001f)
            {
                faceDir = d.normalized;
                transform.rotation = Quaternion.LookRotation(faceDir, Vector3.up);
            }
        }

        // ------------------------------------------------------------------ Orders

        void ResetOrders()
        {
            stage = Stage.None;
            attackUnit = null;
            attackBuilding = null;
            buildTarget = null;
            hasLastTargetPos = false;
            path.Clear();
            pathIndex = 0;
            pathTimer = 0f;
            repathTimer = 0f;
        }

        public void OrderMove(Vector3 dest)
        {
            if (!alive) return;
            ResetOrders();
            Vector3 p = new Vector3(dest.x, 0f, dest.z);
            if (!Pathfinder.IsWalkableWorld(p.x, p.z)) p = Pathfinder.NearestWalkablePoint(p);
            destination = p;
            guardPos = p;
            stage = Stage.Move;
            SetPathTo(destination);
            repathTimer = 1.5f;
            pathTimer = 0f;
        }

        public void OrderAttack(Unit target)
        {
            if (!alive || target == null || !target.alive) return;
            ResetOrders();
            attackUnit = target;
            guardPos = Pos2D;
            stage = Stage.ExplicitAttack;
            lastTargetPos = target.Pos2D;
            hasLastTargetPos = true;
            SetPathTo(lastTargetPos);
            repathTimer = 0.55f;
            pathTimer = 0f;
        }

        public void OrderAttack(Building target)
        {
            if (!alive || target == null || !target.alive) return;
            ResetOrders();
            attackBuilding = target;
            guardPos = Pos2D;
            stage = Stage.ExplicitAttack;
            lastTargetPos = target.Centre;
            hasLastTargetPos = true;
            SetPathTo(lastTargetPos);
            repathTimer = 0.55f;
            pathTimer = 0f;
        }

        public void OrderBuild(Building site)
        {
            if (!alive || site == null || !site.alive || site.complete) return;
            ResetOrders();
            buildTarget = site;
            guardPos = Pos2D;
            repathTimer = 0f;
            pathTimer = 0f;
        }

        // ------------------------------------------------------------------ Update

        void Update()
        {
            if (!alive || gm == null) return;
            if (gm.phase != Phase.Battle || gm.paused) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            cooldown -= dt;
            acquireTimer -= dt;
            repathTimer -= dt;
            attackAnim -= dt;
            moving = false;
            buildingNow = false;

            if (buildTarget != null)
            {
                if (!buildTarget.alive || buildTarget.complete)
                {
                    buildTarget = null;
                    guardPos = Pos2D;
                    path.Clear();
                    pathIndex = 0;
                }
                else
                {
                    HandleBuild(dt);
                    FinishFrame(dt);
                    return;
                }
            }

            if (stage == Stage.ExplicitAttack)
            {
                if (!TargetAlive())
                {
                    attackUnit = null;
                    attackBuilding = null;
                    stage = Stage.None;
                    hasLastTargetPos = false;
                    guardPos = Pos2D; // hold ground after the ordered attack is done
                    path.Clear();
                    pathIndex = 0;
                    pathTimer = 0f;
                }
                else
                {
                    HandleEngage(dt);
                    FinishFrame(dt);
                    return;
                }
            }

            if (stage == Stage.AutoAttack)
            {
                if (!TargetAlive() || AutoOutOfLeash())
                {
                    ClearAutoTarget();
                }
                else
                {
                    HandleEngage(dt);
                    FinishFrame(dt);
                    return;
                }
            }

            if (stage == Stage.Move)
            {
                if (TryAcquireAuto())
                {
                    HandleEngage(dt);
                    FinishFrame(dt);
                    return;
                }
                if (pathTimer > 1.8f)
                {
                    SetPathTo(destination);
                    pathTimer = 0f;
                }
                bool arrived = MoveAlongPath(stats.Speed, dt);
                if (arrived)
                {
                    stage = Stage.None;
                    guardPos = destination;
                    path.Clear();
                    pathIndex = 0;
                }
            }
            else
            {
                if (TryAcquireAuto())
                {
                    HandleEngage(dt);
                    FinishFrame(dt);
                    return;
                }
                Vector3 toGuard = guardPos - Pos2D;
                toGuard.y = 0f;
                if (toGuard.sqrMagnitude > 2.2f * 2.2f)
                {
                    OrderMove(guardPos);
                }
            }

            FinishFrame(dt);
        }

        bool TargetAlive()
        {
            return (attackUnit != null && attackUnit.alive) || (attackBuilding != null && attackBuilding.alive);
        }

        void ClearAutoTarget()
        {
            attackUnit = null;
            attackBuilding = null;
            stage = Stage.None;
            hasLastTargetPos = false;
            path.Clear();
            pathIndex = 0;
            pathTimer = 0f;
            repathTimer = 0f;
            // guardPos is either the move destination or the idle guard point, so the normal idle
            // logic below walks the unit back where it belongs.
        }

        bool AutoOutOfLeash()
        {
            if (!TargetAlive()) return true;
            Vector3 tp = attackUnit != null ? attackUnit.Pos2D : attackBuilding.Centre;
            Vector3 d = tp - autoAnchor;
            d.y = 0f;
            return d.sqrMagnitude > (stats.Aggro + 4.5f) * (stats.Aggro + 4.5f);
        }

        bool TryAcquireAuto()
        {
            if (gm != null && gm.debugDisableCombat) return false;
            if (acquireTimer > 0f) return false;
            acquireTimer = 0.2f + Random.value * 0.1f;

            Vector3 me = Pos2D;
            float aggro = stats.Aggro;
            Unit bestUnit = null;
            Building bestBuilding = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < gm.units.Count; i++)
            {
                var other = gm.units[i];
                if (other == null || !other.alive || other.team == team) continue;
                Vector3 tp = other.Pos2D;
                float dx = tp.x - me.x, dz = tp.z - me.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz) - other.stats.Radius;
                if (dist > aggro) continue;
                float score = dist * 0.9f;
                if (score >= bestScore) continue;
                if (!Pathfinder.LineClear(me, tp)) continue;
                bestScore = score;
                bestUnit = other;
                bestBuilding = null;
            }

            for (int i = 0; i < gm.buildings.Count; i++)
            {
                var other = gm.buildings[i];
                if (other == null || !other.alive || other.team == team) continue;
                float edge = EdgeDistance(me, other);
                if (edge > aggro) continue;
                float score = edge + 0.6f;
                if (score >= bestScore) continue;
                Vector3 probe = AutoProbePoint(me, other);
                if (!Pathfinder.IsWalkableWorld(probe.x, probe.z)) continue;
                if (!Pathfinder.LineClear(me, probe)) continue;
                bestScore = score;
                bestBuilding = other;
                bestUnit = null;
            }

            if (bestUnit == null && bestBuilding == null) return false;

            // An auto-target interrupts a move order; guardPos is already the destination, so once the
            // distraction ends the idle logic resumes the march. For idle units the leash anchors at guardPos.
            autoAnchor = stage == Stage.Move ? Pos2D : guardPos;
            stage = Stage.AutoAttack;
            attackUnit = bestUnit;
            attackBuilding = bestBuilding;
            hasLastTargetPos = false;
            path.Clear();
            pathIndex = 0;
            pathTimer = 0f;
            repathTimer = 0f;
            return true;
        }

        void HandleEngage(float dt)
        {
            Unit tu = attackUnit;
            Building tb = attackBuilding;
            if (tu == null && tb == null) return;
            Vector3 tpos = tu != null ? tu.Pos2D : tb.Centre;

            bool inRange = tu != null ? InAttackRange(tu) : InAttackRange(tb);
            if (inRange)
            {
                path.Clear();
                pathIndex = 0;
                pathTimer = 0f;
                moving = false;
                FaceToward(tpos);
                if (cooldown <= 0f)
                {
                    cooldown = stats.Cooldown;
                    DoAttack(tu, tb);
                }
                return;
            }

            bool needPath = path.Count == 0 || pathIndex >= path.Count || repathTimer <= 0f || pathTimer > 1.8f;
            if (!hasLastTargetPos || (tpos - lastTargetPos).sqrMagnitude > 1.1f * 1.1f) needPath = true;
            if (needPath)
            {
                lastTargetPos = tpos;
                hasLastTargetPos = true;
                repathTimer = 0.55f;
                pathTimer = 0f;
                SetPathTo(tpos);
            }
            MoveAlongPath(stats.Speed, dt);
        }

        void DoAttack(Unit tu, Building tb)
        {
            if (gm != null && gm.debugDisableCombat) return;
            attackAnim = 0.22f;
            bool ranged = stats.Ranged;
            float dmg = stats.Damage * (tu != null ? Cfg.DamageMultiplier(type, tu.type) : 1f);
            if (ranged)
            {
                Vector3 from = transform.position + Vector3.up * 1.15f + faceDir * 0.5f;
                var go = new GameObject("Arrow");
                go.transform.SetParent(gm.fxRoot, false);
                var p = go.AddComponent<Projectile>();
                p.Init(from, tu, tb, dmg, team);
            }
            else if (tu != null)
            {
                tu.TakeDamage(dmg, team);
                Vector3 mid = (Pos2D + tu.Pos2D) * 0.5f + Vector3.up * 0.95f;
                Fx.Hit(mid, teamColor, 2);
            }
            else if (tb != null)
            {
                tb.TakeDamage(dmg, team);
                Vector3 near = NearestPointOnBuilding(tb, Pos2D) + Vector3.up * 0.85f;
                Fx.Hit(near, teamColor, 2);
            }
        }

        void HandleBuild(float dt)
        {
            if (buildTarget == null) return;
            if (InBuildRange(buildTarget))
            {
                path.Clear();
                pathIndex = 0;
                pathTimer = 0f;
                moving = false;
                buildingNow = true;
                FaceToward(buildTarget.Centre);
                return;
            }
            if (path.Count == 0 || pathIndex >= path.Count || pathTimer > 1.8f || repathTimer <= 0f)
            {
                SetPathTo(BuildAccessPoint(buildTarget));
                repathTimer = 0.9f;
                pathTimer = 0f;
            }
            MoveAlongPath(stats.Speed, dt);
            if (InBuildRange(buildTarget))
            {
                path.Clear();
                pathIndex = 0;
                moving = false;
                buildingNow = true;
            }
        }

        void FinishFrame(float dt)
        {
            ApplySeparation(dt, moving ? 0.9f : 0.35f);

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -42.8f, 42.8f);
            p.z = Mathf.Clamp(p.z, -42.8f, 42.8f);
            float gy = MapData.GroundY(p.x, p.z);
            p.y = Mathf.Lerp(p.y, gy, 1f - Mathf.Exp(-12f * dt));
            transform.position = p;

            if (faceDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(faceDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-14f * dt));
            }

            if (visual != null)
            {
                if (moving) walkPhase += dt * (2.6f + stats.Speed * 1.5f);
                float bob;
                float lunge = 0f;
                float lean = 0f;
                if (moving)
                {
                    bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.07f;
                    lean = Mathf.Sin(walkPhase) * 4.5f;
                }
                else if (buildingNow)
                {
                    float swing = Mathf.Abs(Mathf.Sin(Time.time * 9f + debugId * 1.3f));
                    bob = swing * 0.035f;
                    lunge = swing * 0.09f;
                    lean = 0f;
                }
                else
                {
                    bob = Mathf.Sin(Time.time * 2f + debugId) * 0.012f;
                }
                if (attackAnim > 0f && !buildingNow)
                {
                    float k = Mathf.Clamp01(attackAnim / 0.22f);
                    lunge = Mathf.Sin(k * Mathf.PI) * 0.24f;
                    lean = -6f * lunge / 0.24f;
                }
                visual.localPosition = new Vector3(0f, bob, lunge);
                visual.localRotation = Quaternion.Euler(lean, 0f, moving ? Mathf.Sin(walkPhase) * 3.5f : 0f);
            }
        }

        // ------------------------------------------------------------------ Movement helpers

        void SetPathTo(Vector3 goal)
        {
            Pathfinder.FindPath(Pos2D, goal, path);
            pathIndex = 0;
        }

        /// <summary>
        /// True when a movement from 'from' to 'to' stays on walkable terrain and does not move through
        /// an enemy unit. Friendly units are ignored: same-team units may pass through each other.
        /// The segment test prevents tunnelling through an enemy when a frame has a large time step.
        /// </summary>
        bool CanMoveTo(Vector3 from, Vector3 to)
        {
            if (!Pathfinder.IsWalkableWorld(to.x, to.z)) return false;
            if (gm == null) return true;

            float dx = to.x - from.x;
            float dz = to.z - from.z;
            float len2 = dx * dx + dz * dz;

            for (int i = 0; i < gm.units.Count; i++)
            {
                var other = gm.units[i];
                if (other == null || other == this || !other.alive || other.team == team) continue;

                float minD = stats.Radius + other.stats.Radius + 0.02f;
                float minSq = minD * minD;
                float px = other.transform.position.x;
                float pz = other.transform.position.z;
                float fx = px - from.x;
                float fz = pz - from.z;
                float d0sq = fx * fx + fz * fz;

                // If the units are already touching, allow moving away from each other but not deeper in.
                if (d0sq < minSq)
                {
                    float tx = px - to.x;
                    float tz = pz - to.z;
                    if (tx * tx + tz * tz < d0sq - 0.00001f) return false;
                    continue;
                }

                // Destination is inside the enemy's collision radius.
                float endX = px - to.x;
                float endZ = pz - to.z;
                if (endX * endX + endZ * endZ < minSq) return false;

                // Swept test against the movement segment.
                if (len2 > 0.000001f)
                {
                    float t = Mathf.Clamp01((fx * dx + fz * dz) / len2);
                    float cx = fx - dx * t;
                    float cz = fz - dz * t;
                    if (cx * cx + cz * cz < minSq) return false;
                }
            }
            return true;
        }

        bool MoveAlongPath(float speed, float dt)
        {
            if (path.Count == 0 || pathIndex >= path.Count)
            {
                moving = false;
                return true;
            }
            moving = true;
            pathTimer += dt;

            float step = speed * dt;
            Vector3 pos = transform.position;
            pos.y = 0f;
            int safety = 0;
            while (safety++ < 3 && pathIndex < path.Count)
            {
                Vector3 wp = path[pathIndex];
                wp.y = 0f;
                Vector3 cur = new Vector3(pos.x, 0f, pos.z);
                Vector3 d = wp - cur;
                float dist = d.magnitude;
                if (dist > 0.0001f)
                {
                    Vector3 dir = d / dist;
                    faceDir = dir;
                    float moveAmt = Mathf.Min(step, dist);
                    Vector3 next = cur + dir * moveAmt;
                    Vector3 nextX = new Vector3(next.x, 0f, cur.z);
                    Vector3 nextZ = new Vector3(cur.x, 0f, next.z);
                    if (CanMoveTo(cur, next))
                    {
                        pos.x = next.x;
                        pos.z = next.z;
                    }
                    else
                    {
                        DebugBlockedMoves++;
                        bool slideX = Mathf.Abs(nextX.x - cur.x) > 0.00001f && CanMoveTo(cur, nextX);
                        bool slideZ = Mathf.Abs(nextZ.z - cur.z) > 0.00001f && CanMoveTo(cur, nextZ);
                        if (slideX)
                        {
                            // Slide along the blocker rather than passing through it.
                            pos.x = next.x;
                        }
                        else if (slideZ)
                        {
                            pos.z = next.z;
                        }
                        else
                        {
                            break;
                        }
                    }
                    if (dist - moveAmt <= 0.08f && pathIndex < path.Count)
                    {
                        pathIndex++;
                        if (pathIndex < path.Count) step = 0f;
                    }
                }
                break;
            }
            transform.position = new Vector3(pos.x, transform.position.y, pos.z);
            if (pathIndex >= path.Count)
            {
                moving = false;
                return true;
            }
            return false;
        }

        void ApplySeparation(float dt, float factor)
        {
            Vector3 p = transform.position;
            Vector3 push = Vector3.zero;
            float myR = stats.Radius;
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u == null || u == this || !u.alive) continue;
                Vector3 up = u.transform.position;
                float dx = p.x - up.x;
                float dz = p.z - up.z;
                float minD = myR + u.stats.Radius + 0.1f;
                float sq = dx * dx + dz * dz;
                if (sq < minD * minD && sq > 0.000001f)
                {
                    float dd = Mathf.Sqrt(sq);
                    push.x += dx / dd * (1f - dd / minD);
                    push.z += dz / dd * (1f - dd / minD);
                }
            }
            if (push.sqrMagnitude > 0.000001f)
            {
                if (push.sqrMagnitude > 1f) push.Normalize();
                Vector3 delta = push * (factor * 1.9f * dt);
                Vector3 from = new Vector3(p.x, 0f, p.z);
                Vector3 cand = new Vector3(p.x + delta.x, 0f, p.z + delta.z);
                Vector3 candX = new Vector3(p.x + delta.x, 0f, p.z);
                Vector3 candZ = new Vector3(p.x, 0f, p.z + delta.z);
                if (CanMoveTo(from, cand))
                {
                    p.x = cand.x;
                    p.z = cand.z;
                }
                else if (CanMoveTo(from, candX))
                {
                    p.x += delta.x;
                }
                else if (CanMoveTo(from, candZ))
                {
                    p.z += delta.z;
                }
                transform.position = new Vector3(p.x, transform.position.y, p.z);
            }
        }

        // ------------------------------------------------------------------ Geometry helpers

        /// <summary>
        /// Picks a walkable grid cell close to the building's perimeter that is guaranteed to be inside
        /// build range. Scanning cells (rather than picking one geometric point) means a Builder can always
        /// approach from another side when neighbouring buildings block the nearest edge.
        /// </summary>
        Vector3 BuildAccessPoint(Building b)
        {
            Vector3 c = b.Centre;
            Vector3 me = Pos2D;
            float search = b.half + 4.2f;
            int x0 = Mathf.FloorToInt((c.x - search - Pathfinder.OriginX) / Pathfinder.Cell);
            int x1 = Mathf.FloorToInt((c.x + search - Pathfinder.OriginX) / Pathfinder.Cell);
            int z0 = Mathf.FloorToInt((c.z - search - Pathfinder.OriginZ) / Pathfinder.Cell);
            int z1 = Mathf.FloorToInt((c.z + search - Pathfinder.OriginZ) / Pathfinder.Cell);

            Vector3 bestPoint = c;
            float bestScore = float.MaxValue;
            bool found = false;
            for (int cz = z0; cz <= z1; cz++)
            {
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (!Pathfinder.IsCellWalkable(cx, cz)) continue;
                    Vector3 p = Pathfinder.CellCenter(Pathfinder.Index(cx, cz));
                    if (!Pathfinder.IsWalkableWorld(p.x, p.z)) continue;
                    float edge = EdgeDistanceAt(p, b);
                    if (edge > Cfg.BuildRange - 0.05f) continue;
                    float dx = p.x - me.x, dz = p.z - me.z;
                    float score = dx * dx + dz * dz + edge * edge * 0.35f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPoint = p;
                        found = true;
                    }
                }
            }
            if (found) return bestPoint;
            return Pathfinder.NearestWalkablePoint(c + (me - c).normalized * (b.half + 2.2f), 12);
        }

        static float EdgeDistanceAt(Vector3 p, Building b)
        {
            Vector3 c = b.Centre;
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - c.x) - b.half);
            float dz = Mathf.Max(0f, Mathf.Abs(p.z - c.z) - b.half);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public Vector3 DebugGuard { get { return guardPos; } }
        public int DebugPathCount { get { return path.Count; } }
        public int DebugPathIndex { get { return pathIndex; } }
        public int DebugBlockedMoves;
        public bool DebugCanMoveTo(Vector3 from, Vector3 to) { return CanMoveTo(from, to); }
        public string DebugStage
        {
            get
            {
                if (buildTarget != null) return "build";
                return stage.ToString();
            }
        }

        public bool InBuildRange(Building b)
        {
            return b != null && EdgeDistance(Pos2D, b) <= Cfg.BuildRange;
        }

        bool InAttackRange(Unit other)
        {
            if (other == null) return false;
            float dist = Vector3.Distance(Pos2D, other.Pos2D);
            float threshold = stats.Range + (stats.Ranged ? 0f : stats.Radius * 0.5f + other.stats.Radius);
            return dist <= threshold;
        }

        bool InAttackRange(Building b)
        {
            if (b == null) return false;
            float threshold = stats.Range + (stats.Ranged ? 0f : stats.Radius * 0.4f);
            return EdgeDistance(Pos2D, b) <= threshold;
        }

        static float EdgeDistance(Vector3 p, Building b)
        {
            return EdgeDistanceAt(p, b);
        }

        static Vector3 NearestPointOnBuilding(Building b, Vector3 from)
        {
            Vector3 c = b.Centre;
            return new Vector3(
                Mathf.Clamp(from.x, c.x - b.half, c.x + b.half),
                0f,
                Mathf.Clamp(from.z, c.z - b.half, c.z + b.half));
        }

        static Vector3 AutoProbePoint(Vector3 from, Building b)
        {
            Vector3 c = b.Centre;
            float dx = from.x - c.x, dz = from.z - c.z;
            float mx = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
            if (mx < 0.001f) return c + new Vector3(b.half + 1.8f, 0f, 0f);
            float k = (b.half + 1.8f) / mx;
            return new Vector3(c.x + dx * k, 0f, c.z + dz * k);
        }

        // ------------------------------------------------------------------ Damage

        public void TakeDamage(float damage, int attackerTeam)
        {
            if (!alive) return;
            hp -= damage;
            if (hp <= 0f)
            {
                hp = 0f;
                Die(attackerTeam);
            }
        }

        void Die(int attackerTeam)
        {
            if (!alive) return;
            alive = false;
            Fx.Burst(transform.position + Vector3.up * 0.8f, teamColor, 8, 2.4f);
            if (gm != null) gm.OnUnitDied(this, attackerTeam);
            Destroy(gameObject);
        }

        public void ForceRemove()
        {
            if (!alive) return;
            alive = false;
            Destroy(gameObject);
        }
    }
}
