using System.Collections.Generic;
using UnityEngine;

namespace Riverhold
{
    /// <summary>A castle, barracks, farm or defense tower. Owns construction, training and tower fire.</summary>
    public class Building : MonoBehaviour
    {
        public BuildingType type;
        public int team;
        public BuildingStats stats;
        public float hp;
        public float maxHp;
        public bool alive = true;
        public bool complete;
        public float progress;
        public float half;
        public int debugId;
        public bool selected;
        public bool hasRallyPoint;
        public Vector3 rallyPoint;

        public readonly List<UnitType> queue = new List<UnitType>();
        public float prodRemaining;

        GameManager gm;
        Transform model;
        GameObject scaffold;
        Transform coinPivot;
        float coinBaseY;
        Transform crystalPivot;
        float crystalBaseY;
        float attackCooldown;
        GameObject selBox;
        GameObject rallyMarker;
        Color teamColor;

        public Vector3 Centre { get { return new Vector3(transform.position.x, 0f, transform.position.z); } }
        public float BarHeight { get { return stats.BarHeight; } }

        public float TrainingProgress
        {
            get
            {
                if (queue.Count == 0) return 0f;
                float total = Cfg.Unit(queue[0]).TrainTime;
                return total <= 0f ? 0f : Mathf.Clamp01(1f - prodRemaining / total);
            }
        }

        public void Init(BuildingType buildingType, int teamId, Vector3 pos, bool asSite)
        {
            gm = GameManager.I;
            type = buildingType;
            team = teamId;
            stats = Cfg.Building(type);
            half = stats.Footprint;
            maxHp = stats.MaxHp;
            teamColor = Cfg.TeamColor(team);
            transform.position = pos;
            gameObject.name = stats.Name + "_T" + team;

            complete = !asSite;
            progress = asSite ? 0f : 1f;
            hp = asSite ? maxHp * 0.15f : maxHp;

            // Entity collider for mouse picking lives on the root; visual primitives have no colliders.
            var box = gameObject.AddComponent<BoxCollider>();
            float h = Mathf.Max(2.0f, stats.BarHeight * 0.78f);
            box.center = new Vector3(0f, h * 0.5f, 0f);
            box.size = new Vector3(half * 2f + 0.45f, h, half * 2f + 0.45f);

            var refs = BuildingVisuals.Build(type, transform, teamColor, null, true);
            model = refs.model;
            scaffold = refs.scaffold;
            coinPivot = refs.coinPivot;
            coinBaseY = refs.coinBaseY;
            crystalPivot = refs.crystalPivot;
            crystalBaseY = refs.crystalBaseY;
            if (coinPivot != null) coinPivot.gameObject.SetActive(complete);
            if (complete)
            {
                if (scaffold != null) scaffold.SetActive(false);
                model.localScale = Vector3.one;
            }
            else
            {
                if (scaffold != null) scaffold.SetActive(true);
                model.localScale = Vector3.one * 0.45f;
            }

            selBox = Prims.CreateSelectionBox(transform, half);

            // Register dynamic obstruction for pathfinding and unit steering.
            Pathfinder.AddBlockedRect(transform.position, half + 0.58f, half + 0.58f, 1);
        }

        public void SetSelected(bool value)
        {
            selected = value;
            if (selBox != null) selBox.SetActive(value);
            if (rallyMarker != null) rallyMarker.SetActive(value && hasRallyPoint);
        }

        /// <summary>Sets a rally point for this Barracks. Newly trained units walk here.</summary>
        public void SetRallyPoint(Vector3 worldPosition)
        {
            if (!alive || type != BuildingType.Barracks) return;
            Vector3 p = new Vector3(worldPosition.x, 0f, worldPosition.z);
            if (!Pathfinder.IsWalkableWorld(p.x, p.z))
                p = Pathfinder.NearestWalkablePoint(p, 12);
            p.y = 0f;
            rallyPoint = p;
            hasRallyPoint = true;
            EnsureRallyMarker();
            UpdateRallyMarkerPosition();
            if (rallyMarker != null) rallyMarker.SetActive(selected);
        }

        void EnsureRallyMarker()
        {
            if (rallyMarker != null) return;
            rallyMarker = new GameObject("RallyMarker");
            rallyMarker.transform.SetParent(transform, false);
            var mTeam = Prims.Mat(teamColor, 0.22f, 0f);
            var mGold = Prims.Mat(Cfg.UiGold, 0.4f, 0f);
            Prims.AddCyl(rallyMarker.transform, "Base", new Vector3(0f, 0.04f, 0f), 0.62f, 0.06f, mGold);
            Prims.AddCyl(rallyMarker.transform, "Pole", new Vector3(0f, 0.78f, 0f), 0.035f, 1.4f, mTeam);
            Prims.AddCube(rallyMarker.transform, "Flag", new Vector3(0.29f, 1.38f, 0f), new Vector3(0.52f, 0.34f, 0.05f), mTeam);
            Prims.AddSphere(rallyMarker.transform, "Finial", new Vector3(0f, 1.49f, 0f), 0.13f, mGold);
            rallyMarker.SetActive(false);
        }

        void UpdateRallyMarkerPosition()
        {
            if (rallyMarker == null) return;
            Vector3 local = transform.InverseTransformPoint(new Vector3(rallyPoint.x, 0f, rallyPoint.z));
            local.y = 0.07f;
            rallyMarker.transform.localPosition = local;
        }

        public bool Enqueue(UnitType unitType)
        {
            if (!alive || !complete) return false;
            var s = Cfg.Unit(unitType);
            var teamRef = gm.teams[team];
            if (teamRef == null) return false;
            if (queue.Count >= Cfg.QueueCap) return false;
            if (gm.CountUnits(team) + queue.Count >= Cfg.UnitCap) return false;
            if (teamRef.gold < s.Cost) return false;
            teamRef.gold -= s.Cost;
            if (queue.Count == 0) prodRemaining = s.TrainTime;
            queue.Add(unitType);
            return true;
        }

        void Update()
        {
            if (!alive || gm == null) return;
            if (gm.phase != Phase.Battle || gm.paused) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!complete) UpdateConstruction(dt);
            else
            {
                UpdateProduction(dt);
                if (type == BuildingType.Tower) UpdateTowerCombat(dt);
            }
            UpdateVisuals(dt);
        }

        void UpdateConstruction(float dt)
        {
            float power = 0f;
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u == null || !u.alive) continue;
                if (u.team == team && u.buildTarget == this && u.InBuildRange(this))
                    power += u.stats.BuildPower;
            }
            if (power <= 0f) return;

            float before = progress;
            progress = Mathf.Min(1f, progress + dt * power / stats.BuildTime);
            float baseline = Mathf.Lerp(maxHp * 0.15f, maxHp, progress);
            hp = Mathf.Min(maxHp, Mathf.Max(hp + (baseline - Mathf.Lerp(maxHp * 0.15f, maxHp, before)), baseline));
            if (progress >= 1f) CompleteNow();
        }

        void CompleteNow()
        {
            complete = true;
            progress = 1f;
            hp = maxHp;
            if (scaffold != null) scaffold.SetActive(false);
            if (coinPivot != null) coinPivot.gameObject.SetActive(true);
            if (model != null) model.localScale = Vector3.one;
            Fx.Poof(transform.position + Vector3.up * 1.2f, Cfg.UiGold, 10);
            if (team == Cfg.PlayerTeam)
            {
                Sfx.Play(Sfx.Complete, 0.8f);
                gm.AddFeed(stats.Name + " completed.", Cfg.UiGold);
                if (type == BuildingType.Farm)
                    gm.AddFeed("Farm online: +25 gold every 3 seconds.", Cfg.UiText);
                else if (type == BuildingType.Tower)
                    gm.AddFeed("Tower online: firing at enemies within 10.5 range.", Cfg.UiText);
            }
            if (type == BuildingType.Tower) attackCooldown = 0.2f;
            // Neighbouring builders are released automatically on their next update.
        }

        void UpdateProduction(float dt)
        {
            if (queue.Count == 0)
            {
                prodRemaining = 0f;
                return;
            }
            prodRemaining -= dt;
            if (prodRemaining > 0f) return;

            UnitType produced = queue[0];
            queue.RemoveAt(0);
            if (gm.CountUnits(team) < Cfg.UnitCap)
            {
                Vector3 sp = gm.FindSpawnPoint(this, produced);
                var u = gm.CreateUnit(produced, team, sp);
                if (u != null)
                {
                    if (type == BuildingType.Barracks && hasRallyPoint)
                        u.OrderMove(rallyPoint);
                    if (team == Cfg.PlayerTeam)
                    {
                        Sfx.Play(Sfx.Trained, 0.75f);
                        gm.AddFeed(Cfg.Unit(produced).Name + " trained.", Cfg.UiText);
                    }
                }
            }
            prodRemaining = queue.Count > 0 ? Cfg.Unit(queue[0]).TrainTime : 0f;
        }

        void UpdateTowerCombat(float dt)
        {
            if (stats.AttackCooldown <= 0f) return;
            attackCooldown -= dt;
            if (attackCooldown > 0f) return;

            Unit target = null;
            float bestSq = stats.Range * stats.Range;
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u == null || !u.alive || u.team == team) continue;
                Vector3 d = u.Pos2D - Centre;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq <= bestSq)
                {
                    bestSq = sq;
                    target = u;
                }
            }

            if (target == null)
            {
                attackCooldown = 0.2f;
                return;
            }

            attackCooldown = stats.AttackCooldown;
            Vector3 from = transform.position + Vector3.up * (stats.BarHeight - 0.9f);
            var go = new GameObject("TowerBolt");
            go.transform.SetParent(gm.fxRoot, false);
            var p = go.AddComponent<Projectile>();
            p.Init(from, target, null, stats.Damage, team, true);
            Fx.Hit(from, Cfg.Shade(teamColor, 1.35f), 2);
        }

        void UpdateVisuals(float dt)
        {
            if (!complete)
            {
                float s = Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0f, 1f, progress));
                if (model != null) model.localScale = new Vector3(s, s, s);
            }
            else if (type == BuildingType.Farm && coinPivot != null)
            {
                coinPivot.Rotate(0f, 110f * dt, 0f, Space.Self);
                Vector3 lp = coinPivot.localPosition;
                lp.y = coinBaseY + Mathf.Sin(Time.time * 2.2f + transform.position.x * 0.3f + transform.position.z * 0.2f) * 0.12f;
                coinPivot.localPosition = lp;
            }
            else if (type == BuildingType.Tower && crystalPivot != null)
            {
                crystalPivot.Rotate(0f, 55f * dt, 0f, Space.Self);
                Vector3 lp = crystalPivot.localPosition;
                lp.y = crystalBaseY + Mathf.Sin(Time.time * 2.8f + transform.position.x * 0.4f + transform.position.z * 0.2f) * 0.08f;
                crystalPivot.localPosition = lp;
                float pulse = 1f + Mathf.Sin(Time.time * 4f + transform.position.x) * 0.04f;
                crystalPivot.localScale = Vector3.one * pulse;
            }
        }

        public void TakeDamage(float damage, int attackerTeam)
        {
            if (!alive) return;
            hp -= damage;
            if (gm != null && attackerTeam != team) gm.AlertBuildingAttacked(this, attackerTeam);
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
            gm.OnBuildingDied(this, attackerTeam);
            Destroy(gameObject);
        }

        /// <summary>Removes the building without victory/defeat checks (used during cleanup and elimination).</summary>
        public void ForceRemove()
        {
            if (!alive) return;
            alive = false;
            Pathfinder.AddBlockedRect(transform.position, half + 0.58f, half + 0.58f, -1);
            if (gm != null && gm.phase == Phase.Battle && gm.fxRoot != null)
                Fx.Poof(transform.position + Vector3.up * 0.9f, teamColor, 6);
            Destroy(gameObject);
        }
    }
}
