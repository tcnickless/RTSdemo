using System.Collections.Generic;
using UnityEngine;

namespace Riverhold
{
    /// <summary>
    /// One completely independent AI commander. Each instance owns its own timers, build order,
    /// economy decisions, production cycle, wave composition and target selection.
    /// </summary>
    public class AIController : MonoBehaviour
    {
        const float ThinkInterval = 0.5f;
        const int ArmyCap = 18;
        const int DesiredFarms = 4;

        static readonly UnitType[] ArmyCycle =
        {
            UnitType.Soldier, UnitType.Archer, UnitType.Cavalry, UnitType.Soldier,
            UnitType.Archer, UnitType.Soldier, UnitType.Cavalry, UnitType.Archer
        };

        GameManager gm;
        Team team;
        int teamId;
        float thinkTimer;
        float attackTimer;
        int compIndex;
        System.Random rng;

        // Read by the optional debug bridge (useful for verification and telemetry).
        public int DebugWaves { get; private set; }
        public int DebugLastTarget { get; private set; }
        public float DebugAttackTimer { get { return attackTimer; } }

        public void Init(int id)
        {
            gm = GameManager.I;
            teamId = id;
            team = gm.teams[id];
            rng = new System.Random(7919 + id * 977);
            thinkTimer = 0.25f + 0.17f * id;
            attackTimer = 28f + id * 4f + (float)rng.NextDouble() * 5f;
            compIndex = (id * 2) % ArmyCycle.Length;
            DebugLastTarget = -1;
        }

        void Update()
        {
            if (gm == null || gm.phase != Phase.Battle || gm.paused) return;
            if (team == null || !team.active || !team.alive) return;
            thinkTimer -= Time.deltaTime;
            if (thinkTimer > 0f) return;
            thinkTimer += ThinkInterval;
            if (thinkTimer <= 0f) thinkTimer = ThinkInterval;
            Think();
        }

        void Think()
        {
            if (team.castle == null || !team.castle.alive) return;
            Building castle = team.castle;

            int builderCount = gm.CountUnits(teamId, UnitType.Builder);
            int queuedBuilders = gm.QueuedCount(castle, UnitType.Builder);
            int barracksTotal = gm.CountBuildings(teamId, BuildingType.Barracks, false);
            int farmsTotal = gm.CountBuildings(teamId, BuildingType.Farm, false);
            int towersTotal = gm.CountBuildings(teamId, BuildingType.Tower, false);
            int army = gm.CountArmy(teamId);
            int queuedArmy = gm.CountQueuedArmy(teamId);

            // 1. Keep two builders alive if possible (the castle can train replacements).
            if (builderCount + queuedBuilders < 2 && castle.queue.Count < 2)
            {
                if (team.gold >= Cfg.Unit(UnitType.Builder).Cost)
                    castle.Enqueue(UnitType.Builder);
            }

            // 2. Build order: Barracks first, then alternate farms with a growing army.
            if (builderCount > 0)
            {
                if (barracksTotal == 0)
                {
                    if (team.gold >= Cfg.BuildingCost(BuildingType.Barracks))
                        TryStartBuilding(BuildingType.Barracks);
                }
                else
                {
                    // One tower after the second farm, a second once the economy is complete.
                    int desiredTowers = farmsTotal >= DesiredFarms ? 2 : (farmsTotal >= 2 ? 1 : 0);
                    bool canSpareForTower = (army + queuedArmy) >= 2 + towersTotal * 2;
                    if (towersTotal < desiredTowers && canSpareForTower &&
                        team.gold >= Cfg.BuildingCost(BuildingType.Tower))
                    {
                        TryStartBuilding(BuildingType.Tower);
                    }
                    else if (farmsTotal < DesiredFarms)
                    {
                        bool armyReadyForNextFarm = (army + queuedArmy) >= farmsTotal;
                        if (armyReadyForNextFarm && team.gold >= Cfg.BuildingCost(BuildingType.Farm))
                            TryStartBuilding(BuildingType.Farm);
                    }
                }
            }

            // 3. Put idle builders onto any unfinished site (both may work on one site).
            AssignBuilders();

            // 4. Train a balanced army whenever the barracks is idle.
            if (army + queuedArmy < ArmyCap)
            {
                for (int i = 0; i < gm.buildings.Count; i++)
                {
                    var b = gm.buildings[i];
                    if (b == null || !b.alive || b.team != teamId || b.type != BuildingType.Barracks || !b.complete) continue;
                    if (b.queue.Count > 0) continue;
                    if (army + gm.CountQueuedArmy(teamId) >= ArmyCap) break;
                    TryQueueArmy(b);
                }
            }

            // 5. Launch independent attack waves, leaving a small home guard.
            UpdateWaves(castle, army);
        }

        void TryQueueArmy(Building barracks)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                int idx = (compIndex + attempt) % ArmyCycle.Length;
                UnitType t = ArmyCycle[idx];
                if (team.gold >= Cfg.Unit(t).Cost)
                {
                    if (barracks.Enqueue(t))
                        compIndex = (idx + 1) % ArmyCycle.Length;
                    return;
                }
            }
        }

        void AssignBuilders()
        {
            // First release builders whose target completed, then fill sites in creation order.
            for (int s = 0; s < gm.buildings.Count; s++)
            {
                var site = gm.buildings[s];
                if (site == null || !site.alive || site.team != teamId || site.complete) continue;

                int assigned = 0;
                for (int i = 0; i < gm.units.Count; i++)
                {
                    var u = gm.units[i];
                    if (u != null && u.alive && u.team == teamId && u.IsBuilder && u.buildTarget == site) assigned++;
                }
                while (assigned < 2)
                {
                    Unit best = null;
                    float bestDist = float.MaxValue;
                    for (int i = 0; i < gm.units.Count; i++)
                    {
                        var u = gm.units[i];
                        if (u == null || !u.alive || u.team != teamId || !u.IsBuilder) continue;
                        if (u.buildTarget != null && u.buildTarget.alive && !u.buildTarget.complete) continue; // busy
                        float d = (u.Pos2D - site.Centre).sqrMagnitude;
                        if (d < bestDist) { bestDist = d; best = u; }
                    }
                    if (best == null) break;
                    best.OrderBuild(site);
                    assigned++;
                }
            }
        }

        bool TryStartBuilding(BuildingType type)
        {
            int cost = Cfg.BuildingCost(type);
            if (team.gold < cost) return false;
            Vector3 spot;
            if (!FindBuildSpot(type, out spot)) return false;
            team.gold -= cost;
            string error;
            var site = gm.CreateBuilding(type, teamId, spot, true, out error);
            if (site == null)
            {
                team.gold += cost;
                return false;
            }
            return true;
        }

        bool FindBuildSpot(BuildingType type, out Vector3 result)
        {
            result = Vector3.zero;
            Vector3 origin = team.castle.Centre;
            float baseAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            for (float r = 5.7f; r <= 16.4f; r += 1.25f)
            {
                int steps = Mathf.Max(14, Mathf.RoundToInt(r * 5.5f));
                for (int k = 0; k < steps; k++)
                {
                    float a = baseAngle + (k / (float)steps) * Mathf.PI * 2f;
                    float x = Mathf.Round((origin.x + Mathf.Cos(a) * r) * 2f) * 0.5f;
                    float z = Mathf.Round((origin.z + Mathf.Sin(a) * r) * 2f) * 0.5f;
                    Vector3 p = new Vector3(x, 0f, z);
                    string reason;
                    if (gm.CanPlaceBuilding(type, p, out reason))
                    {
                        result = p;
                        return true;
                    }
                }
            }
            return false;
        }

        void UpdateWaves(Building castle, int army)
        {
            if (attackTimer > 0f)
            {
                attackTimer -= ThinkInterval;
                if (attackTimer < 0f) attackTimer = 0f;
                return; // one wave per cooldown; never re-issue orders to an army that is already marching
            }

            // Gather living enemy teams (every other active team is a valid target).
            var enemies = new List<int>(3);
            for (int i = 0; i < 4; i++)
            {
                if (i == teamId) continue;
                var other = gm.teams[i];
                if (other != null && other.active && other.alive && other.castle != null) enemies.Add(i);
            }
            if (enemies.Count == 0) return;

            int defenders = army >= 8 ? 2 : 1;
            if (army <= defenders + 2) return; // wait with the timer expired until enough troops exist

            int targetTeam = enemies[rng.Next(enemies.Count)];
            Building targetCastle = gm.teams[targetTeam].castle;
            if (targetCastle == null || !targetCastle.alive) return;

            var armyUnits = new List<Unit>(army);
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u != null && u.alive && u.team == teamId && !u.IsBuilder) armyUnits.Add(u);
            }
            if (armyUnits.Count <= defenders + 2) return;

            // Closest units stay home to defend; the rest march on the chosen rival castle.
            Vector3 home = castle.Centre;
            armyUnits.Sort((x, y) =>
                (x.Pos2D - home).sqrMagnitude.CompareTo((y.Pos2D - home).sqrMagnitude));
            int send = armyUnits.Count - defenders;
            if (send < 3) return;
            for (int i = defenders; i < armyUnits.Count; i++)
                armyUnits[i].OrderAttack(targetCastle);

            attackTimer = 24f + (float)rng.NextDouble() * 10f;
            DebugWaves++;
            DebugLastTarget = targetTeam;
        }
    }
}
