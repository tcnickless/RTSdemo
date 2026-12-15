using UnityEngine;

namespace Riverhold
{
    public class MatchStats
    {
        public float time;
        public int unitsTrained;
        public int unitsLost;
        public int goldEarned;
        public int buildingsDestroyed;
        public int enemiesEliminated;
    }

    /// <summary>Owns match state, teams, entity registries, economy ticks and win/lose rules.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        public Phase phase = Phase.MainMenu;
        public bool paused;
        public float simSpeed = 1f;
        public int opponentCount = 1;

        public Team[] teams = new Team[4];
        public readonly System.Collections.Generic.List<Unit> units = new System.Collections.Generic.List<Unit>();
        public readonly System.Collections.Generic.List<Building> buildings = new System.Collections.Generic.List<Building>();
        public readonly System.Collections.Generic.List<AIController> activeAIs = new System.Collections.Generic.List<AIController>();

        public SelectionController selection;
        public UIManager ui;
        public CameraController cam;
        public BattleInput input;
        public WorldOverlay overlay;
        public DebugBridge debugBridge;
        public Camera worldCamera;
        public Transform worldRoot;

        public Transform unitsRoot;
        public Transform buildingsRoot;
        public Transform fxRoot;
        public Transform aiRoot;

        public float battleTime;
        public bool debugDisableCombat; // used by automated collision tests only
        public float incomeTimer = Cfg.IncomeInterval;
        public int incomeTickSerial;
        public int lastPlayerIncome;
        public MatchStats stats = new MatchStats();
        int nextEntityId = 1;

        public Team PlayerTeam { get { return teams != null ? teams[Cfg.PlayerTeam] : null; } }
        public bool IsLiveBattle { get { return phase == Phase.Battle && !paused; } }

        public void Bootstrap()
        {
            I = this;
            Prims.Init();
            Pathfinder.Init();

            var world = MapBuilder.Build(transform);
            worldCamera = world.camera;
            worldRoot = world.root;

            cam = worldCamera.gameObject.AddComponent<CameraController>();
            cam.Init(worldCamera);
            Sfx.Init(worldCamera.gameObject);

            selection = new SelectionController(this);

            ui = gameObject.AddComponent<UIManager>();
            ui.Init(this);
            overlay = gameObject.AddComponent<WorldOverlay>();
            overlay.Init(this);
            input = gameObject.AddComponent<BattleInput>();
            input.Init(this);
            debugBridge = gameObject.AddComponent<DebugBridge>();
            debugBridge.Init(this);

            for (int i = 0; i < 4; i++)
                teams[i] = new Team { id = i, active = false, alive = false, isAI = i != 0 };

            EnterMainMenu();
        }

        // ------------------------------------------------------------------ Screen / phase flow

        public void EnterMainMenu()
        {
            Time.timeScale = 1f;
            simSpeed = 1f;
            paused = false;
            if (input != null) input.CancelPlacementSilent();
            CleanupBattle();
            Pathfinder.ResetDynamic();
            phase = Phase.MainMenu;
            if (selection != null) selection.Clear(false);
            if (cam != null) cam.EnterMenu();
            if (ui != null) ui.ShowMainMenu();
        }

        public void OpenLobby()
        {
            if (phase != Phase.MainMenu && phase != Phase.Lobby) return;
            phase = Phase.Lobby;
            if (cam != null) cam.EnterMenu();
            if (ui != null) ui.ShowLobby();
        }

        public void StartBattle(int opponents)
        {
            Time.timeScale = 1f;
            simSpeed = 1f;
            paused = false;
            if (input != null) input.CancelPlacementSilent();
            if (selection != null) selection.Clear(false);
            CleanupBattle();
            Pathfinder.ResetDynamic();

            opponentCount = Mathf.Clamp(opponents, 1, Cfg.MaxOpponents);
            for (int i = 0; i < 4; i++)
            {
                bool active = i <= opponentCount;
                teams[i] = new Team
                {
                    id = i, active = active, alive = active, isAI = i != Cfg.PlayerTeam,
                    gold = Cfg.StartingGold, totalEarned = Cfg.StartingGold,
                    castle = null, ai = null, alertCooldown = 0f
                };
            }

            unitsRoot = MakeRoot("Units");
            buildingsRoot = MakeRoot("Buildings");
            fxRoot = MakeRoot("Fx");
            aiRoot = MakeRoot("AI");
            units.Clear();
            buildings.Clear();
            activeAIs.Clear();
            nextEntityId = 1;

            battleTime = 0f;
            debugDisableCombat = false;
            incomeTimer = Cfg.IncomeInterval;
            incomeTickSerial = 0;
            lastPlayerIncome = 0;
            stats = new MatchStats { goldEarned = Cfg.StartingGold };
            phase = Phase.Battle;

            for (int i = 0; i < 4; i++)
                if (teams[i].active) SpawnTeam(i);

            for (int i = 0; i < 4; i++)
            {
                if (!teams[i].active || !teams[i].isAI) continue;
                var go = new GameObject("Commander_" + Cfg.TeamName(i));
                go.transform.SetParent(aiRoot, false);
                var ai = go.AddComponent<AIController>();
                ai.Init(i);
                teams[i].ai = ai;
                activeAIs.Add(ai);
            }

            if (selection != null) selection.Clear(false);
            if (cam != null) cam.EnterBattle(Cfg.TeamStart(Cfg.PlayerTeam));
            if (ui != null) ui.OnBattleStarted();
            AddFeed("Skirmish begins. Destroy every rival castle!", Cfg.UiGold);
        }

        public void RestartBattle()
        {
            StartBattle(opponentCount);
        }

        Transform MakeRoot(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        void CleanupBattle()
        {
            if (aiRoot != null) { aiRoot.gameObject.SetActive(false); Destroy(aiRoot.gameObject); aiRoot = null; }
            if (unitsRoot != null) { unitsRoot.gameObject.SetActive(false); Destroy(unitsRoot.gameObject); unitsRoot = null; }
            if (buildingsRoot != null) { buildingsRoot.gameObject.SetActive(false); Destroy(buildingsRoot.gameObject); buildingsRoot = null; }
            if (fxRoot != null) { fxRoot.gameObject.SetActive(false); Destroy(fxRoot.gameObject); fxRoot = null; }
            units.Clear();
            buildings.Clear();
            activeAIs.Clear();
            if (teams != null)
            {
                for (int i = 0; i < teams.Length; i++)
                {
                    if (teams[i] != null)
                    {
                        teams[i].ai = null;
                        teams[i].castle = null;
                        teams[i].active = false;
                        teams[i].alive = false;
                    }
                }
            }
        }

        void SpawnTeam(int teamId)
        {
            Vector3 start = Cfg.TeamStart(teamId);
            Vector3 dir = Cfg.TowardCentre(teamId);
            string error;
            var castle = CreateBuilding(BuildingType.Castle, teamId, start, false, out error);
            teams[teamId].castle = castle;

            Vector3 pA = start + new Vector3(dir.x * 4.2f, 0f, dir.z * 4.2f);
            Vector3 pB = start + new Vector3(dir.x * 5.2f, 0f, dir.z * 2.2f);
            var b1 = CreateUnit(UnitType.Builder, teamId, pA, false);
            var b2 = CreateUnit(UnitType.Builder, teamId, pB, false);
            Vector3 focus = new Vector3(-start.x, 0f, -start.z);
            if (b1 != null) b1.FaceToward(focus);
            if (b2 != null) b2.FaceToward(focus);
        }

        // ------------------------------------------------------------------ Entity creation

        public Building CreateBuilding(BuildingType type, int teamId, Vector3 pos, bool asSite, out string error)
        {
            error = null;
            if (buildingsRoot == null) return null;
            var go = new GameObject("Building");
            go.transform.SetParent(buildingsRoot, false);
            var b = go.AddComponent<Building>();
            b.debugId = nextEntityId++;
            b.Init(type, teamId, new Vector3(pos.x, 0f, pos.z), asSite);
            buildings.Add(b);
            return b;
        }

        public Unit CreateUnit(UnitType type, int teamId, Vector3 pos, bool countAsTrained = true)
        {
            if (unitsRoot == null) return null;
            if (CountUnits(teamId) >= Cfg.UnitCap) return null;
            var go = new GameObject("Unit");
            go.transform.SetParent(unitsRoot, false);
            var u = go.AddComponent<Unit>();
            u.debugId = nextEntityId++;
            u.Init(type, teamId, new Vector3(pos.x, 0f, pos.z), Cfg.TowardCentre(teamId));
            units.Add(u);
            if (countAsTrained && teamId == Cfg.PlayerTeam && stats != null) stats.unitsTrained++;
            return u;
        }

        public bool CanPlaceBuilding(BuildingType type, Vector3 p, out string reason)
        {
            reason = null;
            float half = Cfg.Building(type).Footprint;

            if (!MapData.IsBuildableTerrain(p.x, p.z) ||
                !MapData.IsBuildableTerrain(p.x - half, p.z - half) ||
                !MapData.IsBuildableTerrain(p.x + half, p.z - half) ||
                !MapData.IsBuildableTerrain(p.x - half, p.z + half) ||
                !MapData.IsBuildableTerrain(p.x + half, p.z + half))
            {
                reason = "Must be placed on open land.";
                return false;
            }

            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                if (b == null || !b.alive) continue;
                float gap = half + b.half + 1.0f;
                if (Mathf.Abs(p.x - b.transform.position.x) < gap && Mathf.Abs(p.z - b.transform.position.z) < gap)
                {
                    reason = "Too close to another building.";
                    return false;
                }
            }

            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u == null || !u.alive) continue;
                float gap = half + 1.9f;
                if (Mathf.Abs(p.x - u.transform.position.x) < gap && Mathf.Abs(p.z - u.transform.position.z) < gap)
                {
                    reason = "Units are in the way.";
                    return false;
                }
            }
            return true;
        }

        public bool TryTrain(Building b, UnitType type)
        {
            if (b == null || !b.alive || !b.complete || b.team != Cfg.PlayerTeam) return false;
            var st = Cfg.Unit(type);
            string err = null;
            if (teams[0].gold < st.Cost) err = "Not enough gold for " + st.Name + ".";
            else if (b.queue.Count >= Cfg.QueueCap) err = "Training queue is full.";
            else if (CountUnits(0) + b.queue.Count >= Cfg.UnitCap) err = "Army limit reached (" + Cfg.UnitCap + ").";
            if (err != null)
            {
                AddFeed(err, Cfg.UiDanger);
                Sfx.Play(Sfx.Error, 0.65f);
                return false;
            }
            bool ok = b.Enqueue(type);
            if (!ok) AddFeed("Cannot train right now.", Cfg.UiDanger);
            return ok;
        }

        public Vector3 FindSpawnPoint(Building b, UnitType type)
        {
            Vector3 c = b.Centre;
            Vector3 pref = -c;
            pref.y = 0f;
            if (pref.sqrMagnitude < 0.01f) pref = Cfg.TowardCentre(b.team);
            pref.Normalize();
            float baseAngle = Mathf.Atan2(pref.z, pref.x) * Mathf.Rad2Deg;
            float reach = b.half + 1.85f;

            for (int k = 0; k < 16; k++)
            {
                int step = (k + 1) / 2;
                float sign = (k % 2 == 0) ? 1f : -1f;
                float ang = (baseAngle + sign * step * 22.5f) * Mathf.Deg2Rad;
                float dx = Mathf.Cos(ang), dz = Mathf.Sin(ang);
                float mx = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
                Vector3 p = new Vector3(c.x + dx * (reach / mx), 0f, c.z + dz * (reach / mx));
                if (!MapData.IsBuildableTerrain(p.x, p.z)) continue;
                if (!Pathfinder.IsWalkableWorld(p.x, p.z)) continue;
                if (!ClearOfUnits(p, 0.8f)) continue;
                return p;
            }
            Vector3 fallback = c + pref * (b.half + 2.2f);
            fallback = Pathfinder.NearestWalkablePoint(fallback, 10);
            fallback.y = 0f;
            return fallback;
        }

        bool ClearOfUnits(Vector3 p, float radius)
        {
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u == null || !u.alive) continue;
                Vector3 up = u.transform.position;
                float dx = up.x - p.x, dz = up.z - p.z;
                if (dx * dx + dz * dz < radius * radius) return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ Counts and queries

        public int CountUnits(int teamId, UnitType? type = null)
        {
            int n = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u == null || !u.alive || u.team != teamId) continue;
                if (type.HasValue && u.type != type.Value) continue;
                n++;
            }
            return n;
        }

        public int CountArmy(int teamId)
        {
            int n = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u != null && u.alive && u.team == teamId && !u.IsBuilder) n++;
            }
            return n;
        }

        public int CountBuildings(int teamId, BuildingType? type = null, bool completeOnly = false)
        {
            int n = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                if (b == null || !b.alive || b.team != teamId) continue;
                if (type.HasValue && b.type != type.Value) continue;
                if (completeOnly && !b.complete) continue;
                n++;
            }
            return n;
        }

        public int CompletedFarms(int teamId)
        {
            return CountBuildings(teamId, BuildingType.Farm, true);
        }

        public int QueuedCount(Building b, UnitType type)
        {
            if (b == null) return 0;
            int n = 0;
            for (int i = 0; i < b.queue.Count; i++)
                if (b.queue[i] == type) n++;
            return n;
        }

        public int CountQueuedArmy(int teamId)
        {
            int n = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                if (b == null || !b.alive || b.team != teamId || !b.complete) continue;
                for (int q = 0; q < b.queue.Count; q++)
                    if (b.queue[q] != UnitType.Builder) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ Events from entities

        public void AddFeed(string message, Color color)
        {
            if (ui != null) ui.AddFeed(message, color);
        }

        public void AlertBuildingAttacked(Building b, int attackerTeam)
        {
            if (b == null || b.team != Cfg.PlayerTeam || phase != Phase.Battle) return;
            var t = teams[Cfg.PlayerTeam];
            if (t == null || !t.alive || t.alertCooldown > 0f) return;
            t.alertCooldown = 9f;
            string msg = b.type == BuildingType.Castle
                ? "Your Castle is under attack!"
                : "Your " + Cfg.Building(b.type).Name + " is under attack!";
            AddFeed(msg, Cfg.UiDanger);
            Sfx.Play(Sfx.Alert, 0.85f);
        }

        public void OnUnitDied(Unit u, int attackerTeam)
        {
            if (u == null) return;
            units.Remove(u);
            if (selection != null) selection.RemoveUnit(u);
            if (u.team == Cfg.PlayerTeam && stats != null) stats.unitsLost++;
        }

        public void OnBuildingDied(Building b, int attackerTeam)
        {
            if (b == null) return;
            buildings.Remove(b);
            Pathfinder.AddBlockedRect(b.Centre, b.half + 0.58f, b.half + 0.58f, -1);
            if (selection != null) selection.RemoveBuilding(b);

            bool castle = b.type == BuildingType.Castle;
            Fx.Burst(b.Centre + Vector3.up * 1.1f, Cfg.TeamColor(b.team), castle ? 26 : 12, castle ? 4.8f : 3.2f);
            if (castle)
            {
                Fx.Poof(b.Centre + Vector3.up * 2f, Cfg.UiGold, 12);
                AddFeed(Cfg.TeamName(b.team) + "'s Castle has fallen!", Cfg.UiGold);
                if (teams[b.team] != null) teams[b.team].castle = null;
                EliminateTeam(b.team);
                return;
            }

            if (b.team == Cfg.PlayerTeam)
            {
                AddFeed("Your " + Cfg.Building(b.type).Name + " was destroyed.", Cfg.UiDanger);
                Sfx.Play(Sfx.Alert, 0.8f);
            }
            else if (attackerTeam == Cfg.PlayerTeam)
            {
                AddFeed(Cfg.TeamName(b.team) + " " + Cfg.Building(b.type).Name + " destroyed!", Cfg.UiGold);
                if (stats != null) stats.buildingsDestroyed++;
            }
        }

        public void EliminateTeam(int teamId)
        {
            if (teamId < 0 || teamId >= 4) return;
            var t = teams[teamId];
            if (t == null || !t.active || !t.alive) return;
            t.alive = false;

            if (t.ai != null)
            {
                t.ai.enabled = false;
                Destroy(t.ai.gameObject);
                activeAIs.Remove(t.ai);
                t.ai = null;
            }

            for (int i = units.Count - 1; i >= 0; i--)
            {
                var u = units[i];
                if (u == null || u.team != teamId) continue;
                if (selection != null) selection.RemoveUnit(u);
                units.RemoveAt(i);
                u.ForceRemove();
            }
            for (int i = buildings.Count - 1; i >= 0; i--)
            {
                var b = buildings[i];
                if (b == null || b.team != teamId) continue;
                if (selection != null) selection.RemoveBuilding(b);
                buildings.RemoveAt(i);
                b.ForceRemove();
            }
            if (teamId == Cfg.PlayerTeam)
            {
                if (selection != null) selection.Clear(false);
                if (input != null) input.CancelPlacementSilent();
            }

            AddFeed(t.Name + " has been eliminated!", Cfg.Shade(t.Color, 1.25f));
            Sfx.Play(Sfx.Eliminate, 0.85f);
            if (teamId != Cfg.PlayerTeam && stats != null) stats.enemiesEliminated++;

            if (phase != Phase.Battle) return;
            if (!teams[Cfg.PlayerTeam].alive)
            {
                EndBattle(false);
                return;
            }
            bool anyEnemyAlive = false;
            for (int i = 1; i <= Cfg.MaxOpponents; i++)
                if (teams[i].active && teams[i].alive) { anyEnemyAlive = true; break; }
            if (!anyEnemyAlive) EndBattle(true);
        }

        void EndBattle(bool victory)
        {
            if (phase == Phase.Ended) return;
            phase = Phase.Ended;
            paused = false;
            if (stats != null) stats.time = battleTime;
            if (input != null) input.CancelPlacementSilent();
            if (selection != null) selection.Clear(false);
            Sfx.Play(victory ? Sfx.Victory : Sfx.Defeat, 0.95f);
            Time.timeScale = 0f;
            if (ui != null) ui.ShowEnd(victory);
        }

        public void SetPaused(bool value)
        {
            if (phase != Phase.Battle) return;
            paused = value;
            Time.timeScale = paused ? 0f : simSpeed;
            if (ui != null) ui.OnPausedChanged(paused);
        }

        // ------------------------------------------------------------------ Frame update

        void Update()
        {
            if (phase != Phase.Battle || paused) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            battleTime += dt;
            if (stats != null) stats.time = battleTime;

            for (int i = 0; i < 4; i++)
            {
                if (teams[i] != null && teams[i].active && teams[i].alive && teams[i].alertCooldown > 0f)
                    teams[i].alertCooldown -= dt;
            }

            incomeTimer -= dt;
            int safety = 0;
            while (incomeTimer <= 0f && safety++ < 4)
            {
                incomeTimer += Cfg.IncomeInterval;
                incomeTickSerial++;
                for (int i = 0; i < 4; i++)
                {
                    var t = teams[i];
                    if (t == null || !t.active || !t.alive) continue;
                    int farms = CompletedFarms(i);
                    int inc = farms * Cfg.IncomePerFarm;
                    if (inc > 0)
                    {
                        t.gold += inc;
                        t.totalEarned += inc;
                        if (i == Cfg.PlayerTeam)
                        {
                            lastPlayerIncome = inc;
                            if (stats != null) stats.goldEarned += inc;
                        }
                    }
                    else if (i == Cfg.PlayerTeam)
                    {
                        lastPlayerIncome = 0;
                    }
                }
            }
        }
    }
}
