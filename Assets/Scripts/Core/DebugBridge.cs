using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Riverhold
{
    /// <summary>
    /// Publishes a compact JSON snapshot for automated browser verification and accepts a few
    /// developer commands through UnityInstance.SendMessage. It is inert during normal play.
    /// </summary>
    public class DebugBridge : MonoBehaviour
    {
        GameManager gm;
        float timer = 0.1f;
        const float Interval = 0.2f;
        readonly StringBuilder sb = new StringBuilder(4096);

        // Test probes (world-to-screen projection and pathfinding sanity checks).
        bool probeValid;
        float probeSx, probeSy;
        bool probePathFound, probePathBridge;
        float probePathLen;
        int probePathCount;
        bool probeCanMoveResult;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void RiverholdDebug_Publish(string json);
        [DllImport("__Internal")]
        private static extern void RiverholdDebug_Log(string msg);
#endif

        public void Init(GameManager gameManager)
        {
            gm = gameManager;
        }

        void Update()
        {
            if (gm == null) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = Interval;
            Publish(BuildState());
        }

        void Publish(string json)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RiverholdDebug_Publish(json);
#endif
        }

        public static void Log(string message)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RiverholdDebug_Log(message);
#endif
        }

        static string Inv(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
        static string Inv(double f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
        static string Esc(string s) { return s == null ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\""); }

        public string BuildState()
        {
            if (gm == null) return "{}";
            sb.Length = 0;
            sb.Append('{');
            sb.Append("\"phase\":\"").Append(gm.phase).Append("\",");
            sb.Append("\"paused\":").Append(gm.paused ? "true" : "false").Append(',');
            sb.Append("\"screen\":\"").Append(gm.ui != null ? gm.ui.CurrentScreen : "None").Append("\",");
            sb.Append("\"help\":").Append(gm.ui != null && gm.ui.HelpOpen ? "true" : "false").Append(',');
            sb.Append("\"pauseShown\":").Append(gm.ui != null && gm.ui.PauseShown ? "true" : "false").Append(',');
            sb.Append("\"endShown\":").Append(gm.ui != null && gm.ui.EndShown ? "true" : "false").Append(',');
            sb.Append("\"opponents\":").Append(gm.opponentCount).Append(',');
            sb.Append("\"time\":").Append(Inv(gm.battleTime)).Append(',');
            sb.Append("\"incomePerTick\":").Append(gm.lastPlayerIncome).Append(',');
            sb.Append("\"incomeTimer\":").Append(Inv(gm.incomeTimer)).Append(',');
            sb.Append("\"incomeSerial\":").Append(gm.incomeTickSerial).Append(',');
            sb.Append("\"screenW\":").Append(Screen.width).Append(',');
            sb.Append("\"screenH\":").Append(Screen.height).Append(',');
            sb.Append("\"simSpeed\":").Append(Inv(gm.simSpeed)).Append(',');

            var player = gm.teams != null ? gm.teams[0] : null;
            sb.Append("\"gold\":").Append(player != null ? player.gold : 0).Append(',');
            sb.Append("\"playerAlive\":").Append(player != null && player.alive ? "true" : "false").Append(',');
            sb.Append("\"armyCap\":").Append(Cfg.UnitCap).Append(',');
            sb.Append("\"armyCount\":").Append(gm.CountUnits(0)).Append(',');
            sb.Append("\"farms\":").Append(player != null ? gm.CompletedFarms(0) : 0).Append(',');
            sb.Append("\"stats\":{");
            if (gm.stats != null)
            {
                sb.Append("\"trained\":").Append(gm.stats.unitsTrained).Append(',');
                sb.Append("\"lost\":").Append(gm.stats.unitsLost).Append(',');
                sb.Append("\"earned\":").Append(gm.stats.goldEarned).Append(',');
                sb.Append("\"buildings\":").Append(gm.stats.buildingsDestroyed).Append(',');
                sb.Append("\"eliminated\":").Append(gm.stats.enemiesEliminated);
            }
            sb.Append("},");

            // Teams.
            sb.Append("\"teams\":[");
            if (gm.teams != null)
            {
                bool first = true;
                for (int i = 0; i < gm.teams.Length; i++)
                {
                    var t = gm.teams[i];
                    if (t == null) continue;
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append('{');
                    sb.Append("\"id\":").Append(i).Append(',');
                    sb.Append("\"active\":").Append(t.active ? "true" : "false").Append(',');
                    sb.Append("\"alive\":").Append(t.alive ? "true" : "false").Append(',');
                    sb.Append("\"ai\":").Append(t.isAI ? "true" : "false").Append(',');
                    sb.Append("\"gold\":").Append(t.gold).Append(',');
                    sb.Append("\"earned\":").Append(t.totalEarned).Append(',');
                    sb.Append("\"farms\":").Append(gm.CompletedFarms(i)).Append(',');
                    sb.Append("\"army\":").Append(gm.CountArmy(i)).Append(',');
                    sb.Append("\"castleHp\":").Append(t.castle != null && t.castle.alive ? Inv(t.castle.hp) : "0").Append(',');
                    sb.Append("\"waves\":").Append(t.ai != null ? t.ai.DebugWaves : 0).Append(',');
                    sb.Append("\"waveTarget\":").Append(t.ai != null ? t.ai.DebugLastTarget : -1).Append(',');
                    sb.Append("\"waveTimer\":").Append(t.ai != null ? Inv(t.ai.DebugAttackTimer) : "0");
                    sb.Append('}');
                }
            }
            sb.Append("],");

            var cam = gm.worldCamera;
            // Units.
            sb.Append("\"units\":[");
            for (int i = 0; i < gm.units.Count; i++)
            {
                var u = gm.units[i];
                if (u == null) continue;
                if (i > 0) sb.Append(',');
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(u.transform.position + Vector3.up * 0.85f) : Vector3.zero;
                sb.Append("{\"id\":").Append(u.debugId);
                sb.Append(",\"type\":\"").Append(u.type).Append("\",\"team\":").Append(u.team);
                sb.Append(",\"hp\":").Append(Inv(u.hp));
                sb.Append(",\"x\":").Append(Inv(u.transform.position.x)).Append(",\"z\":").Append(Inv(u.transform.position.z));
                sb.Append(",\"sx\":").Append(Inv(sp.x)).Append(",\"sy\":").Append(Inv(sp.y));
                sb.Append(",\"selected\":").Append(u.selected ? "true" : "false");
                sb.Append(",\"buildTarget\":").Append(u.buildTarget != null ? u.buildTarget.debugId : -1);
                sb.Append(",\"explicit\":").Append(u.HasExplicitTarget ? "true" : "false");
                sb.Append(",\"stage\":\"").Append(u.DebugStage).Append("\",\"guardX\":").Append(Inv(u.DebugGuard.x)).Append(",\"guardZ\":").Append(Inv(u.DebugGuard.z));
                sb.Append(",\"pathCount\":").Append(u.DebugPathCount).Append(",\"pathIndex\":").Append(u.DebugPathIndex);
                sb.Append(",\"blockedMoves\":").Append(u.DebugBlockedMoves);
                sb.Append('}');
            }
            sb.Append("],");

            // Buildings.
            sb.Append("\"buildings\":[");
            for (int i = 0; i < gm.buildings.Count; i++)
            {
                var b = gm.buildings[i];
                if (b == null) continue;
                if (i > 0) sb.Append(',');
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(b.transform.position + Vector3.up * Mathf.Max(1.1f, b.stats.BarHeight * 0.32f)) : Vector3.zero;
                sb.Append("{\"id\":").Append(b.debugId);
                sb.Append(",\"type\":\"").Append(b.type).Append("\",\"team\":").Append(b.team);
                sb.Append(",\"hp\":").Append(Inv(b.hp)).Append(",\"maxHp\":").Append(Inv(b.maxHp));
                sb.Append(",\"complete\":").Append(b.complete ? "true" : "false");
                sb.Append(",\"progress\":").Append(Inv(b.complete ? 1f : b.progress));
                sb.Append(",\"queue\":").Append(b.queue.Count);
                sb.Append(",\"queueFirst\":\"").Append(b.queue.Count > 0 ? b.queue[0].ToString() : "").Append("\",");
                sb.Append("\"x\":").Append(Inv(b.transform.position.x)).Append(",\"z\":").Append(Inv(b.transform.position.z));
                sb.Append(",\"sx\":").Append(Inv(sp.x)).Append(",\"sy\":").Append(Inv(sp.y));
                sb.Append(",\"selected\":").Append(b.selected ? "true" : "false");
                sb.Append(",\"hasRally\":").Append(b.hasRallyPoint ? "true" : "false");
                sb.Append(",\"rallyX\":").Append(Inv(b.rallyPoint.x)).Append(",\"rallyZ\":").Append(Inv(b.rallyPoint.z));
                sb.Append('}');
            }
            sb.Append("],");

            // Selection.
            sb.Append("\"selection\":{\"building\":").Append(gm.selection != null && gm.selection.Building != null ? gm.selection.Building.debugId : -1).Append(",\"units\":[");
            if (gm.selection != null)
            {
                for (int i = 0; i < gm.selection.Units.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(gm.selection.Units[i] != null ? gm.selection.Units[i].debugId : -1);
                }
            }
            sb.Append("]},");

            // Placement.
            var inp = gm.input;
            sb.Append("\"placing\":").Append(inp != null && inp.IsPlacing ? "true" : "false").Append(',');
            sb.Append("\"placingType\":\"").Append(inp != null && inp.IsPlacing ? inp.PlacingType.ToString() : "").Append("\",");
            sb.Append("\"ghostValid\":").Append(inp != null && inp.GhostValid ? "true" : "false").Append(',');
            sb.Append("\"ghostX\":").Append(inp != null ? Inv(inp.GhostPosition.x) : "0").Append(',');
            sb.Append("\"ghostZ\":").Append(inp != null ? Inv(inp.GhostPosition.z) : "0").Append(',');
            sb.Append("\"activeAIs\":").Append(gm.activeAIs.Count).Append(',');
            sb.Append("\"probe\":{\"valid\":").Append(probeValid ? "true" : "false");
            sb.Append(",\"sx\":").Append(Inv(probeSx)).Append(",\"sy\":").Append(Inv(probeSy));
            sb.Append(",\"pathFound\":").Append(probePathFound ? "true" : "false");
            sb.Append(",\"pathBridge\":").Append(probePathBridge ? "true" : "false");
            sb.Append(",\"pathLen\":").Append(Inv(probePathLen)).Append(",\"pathCount\":").Append(probePathCount);
            sb.Append(",\"canMove\":").Append(probeCanMoveResult ? "true" : "false").Append("},");

            // Latest feeds (newest first) - UIManager keeps them; mirror up to three.
            sb.Append("\"feed\":[");
            if (gm.ui != null)
            {
                var feeds = gm.ui.DebugFeed();
                for (int i = 0; i < feeds.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('"').Append(Esc(feeds[i])).Append('"');
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        /// <summary>Developer/test command interface. Accepts colon-separated commands.</summary>
        public void Execute(string command)
        {
            if (gm == null || string.IsNullOrEmpty(command)) return;
            string[] p = command.Split(':');
            string cmd = p[0].Trim().ToLowerInvariant();
            try
            {
                switch (cmd)
                {
                    case "start":
                        gm.StartBattle(ParseInt(p, 1, 1));
                        break;
                    case "lobby":
                        gm.OpenLobby();
                        break;
                    case "menu":
                        gm.EnterMainMenu();
                        break;
                    case "speed":
                        if (gm.phase == Phase.Battle)
                        {
                            gm.simSpeed = Mathf.Clamp(ParseFloat(p, 1, 1f), 0.25f, 16f);
                            if (!gm.paused) Time.timeScale = gm.simSpeed;
                        }
                        break;
                    case "pause":
                        if (gm.phase == Phase.Battle && !gm.paused) gm.SetPaused(true);
                        break;
                    case "resume":
                        if (gm.phase == Phase.Battle && gm.paused) gm.SetPaused(false);
                        break;
                    case "gold":
                        if (gm.PlayerTeam != null) gm.PlayerTeam.gold += ParseInt(p, 1, 0);
                        break;
                    case "spawn":
                    {
                        int team = ParseInt(p, 1, 0);
                        UnitType ut;
                        if (team < 0 || team > 3 || p.Length < 3 || !System.Enum.TryParse(p[2], true, out ut)) break;
                        var t = gm.teams[team];
                        if (t == null || !t.alive) break;
                        Vector3 pos;
                        if (t.castle != null) pos = gm.FindSpawnPoint(t.castle, ut);
                        else pos = Cfg.TeamStart(team) + new Vector3(4, 0, 4);
                        gm.CreateUnit(ut, team, pos);
                        break;
                    }
                    case "hurtcastle":
                    {
                        int team = ParseInt(p, 1, 0);
                        float dmg = ParseFloat(p, 2, 100f);
                        var t = gm.teams[team];
                        if (t != null && t.castle != null && t.castle.alive) t.castle.TakeDamage(dmg, -1);
                        break;
                    }
                    case "killcastle":
                    {
                        int team = ParseInt(p, 1, 0);
                        var t = gm.teams[team];
                        if (t != null && t.castle != null && t.castle.alive) t.castle.TakeDamage(999999f, team == 0 ? 1 : 0);
                        break;
                    }
                    case "hurtunit":
                    {
                        int id = ParseInt(p, 1, -1);
                        float dmg = ParseFloat(p, 2, 10f);
                        for (int i = 0; i < gm.units.Count; i++)
                        {
                            var u = gm.units[i];
                            if (u != null && u.alive && u.debugId == id) { u.TakeDamage(dmg, -1); break; }
                        }
                        break;
                    }
                    case "spawnat":
                    {
                        int team = ParseInt(p, 1, 0);
                        UnitType ut;
                        if (team < 0 || team > 3 || p.Length < 5 || !System.Enum.TryParse(p[2], true, out ut)) break;
                        if (gm.teams[team] == null || !gm.teams[team].alive) break;
                        Vector3 pos = new Vector3(ParseFloat(p, 3, 0f), 0f, ParseFloat(p, 4, 0f));
                        gm.CreateUnit(ut, team, pos);
                        break;
                    }
                    case "move":
                    {
                        int id = ParseInt(p, 1, -1);
                        if (p.Length < 4) break;
                        Vector3 dest = new Vector3(ParseFloat(p, 2, 0f), 0f, ParseFloat(p, 3, 0f));
                        for (int i = 0; i < gm.units.Count; i++)
                        {
                            var u = gm.units[i];
                            if (u != null && u.alive && u.debugId == id) { u.OrderMove(dest); break; }
                        }
                        break;
                    }
                    case "selectbuilders":
                    {
                        if (gm.selection == null) break;
                        var list = new System.Collections.Generic.List<Unit>();
                        for (int i = 0; i < gm.units.Count; i++)
                            if (gm.units[i] != null && gm.units[i].alive && gm.units[i].team == 0 && gm.units[i].IsBuilder) list.Add(gm.units[i]);
                        gm.selection.SelectUnits(list, false);
                        break;
                    }
                    case "selectall":
                    {
                        if (gm.selection == null) break;
                        var list = new System.Collections.Generic.List<Unit>();
                        for (int i = 0; i < gm.units.Count; i++)
                            if (gm.units[i] != null && gm.units[i].alive && gm.units[i].team == 0) list.Add(gm.units[i]);
                        gm.selection.SelectUnits(list, false);
                        break;
                    }
                    case "clearselect":
                        if (gm.selection != null) gm.selection.Clear();
                        break;
                    case "center":
                        if (gm.cam != null) gm.cam.FocusOn(new Vector3(ParseFloat(p, 1, 0f), 0f, ParseFloat(p, 2, 0f)));
                        break;
                    case "help":
                        if (gm.ui != null) gm.ui.ShowHelp(ParseInt(p, 1, 1) != 0);
                        break;
                    case "combat":
                        gm.debugDisableCombat = ParseInt(p, 1, 1) == 0;
                        break;
                    case "canmove":
                    {
                        int id = ParseInt(p, 1, -1);
                        if (p.Length < 6) break;
                        Vector3 from = new Vector3(ParseFloat(p, 2, 0f), 0f, ParseFloat(p, 3, 0f));
                        Vector3 to = new Vector3(ParseFloat(p, 4, 0f), 0f, ParseFloat(p, 5, 0f));
                        probeCanMoveResult = false;
                        for (int i = 0; i < gm.units.Count; i++)
                        {
                            var u = gm.units[i];
                            if (u != null && u.alive && u.debugId == id)
                            {
                                probeCanMoveResult = u.DebugCanMoveTo(from, to);
                                break;
                            }
                        }
                        break;
                    }
                    case "project":
                    {
                        float wx = ParseFloat(p, 1, 0f), wz = ParseFloat(p, 2, 0f);
                        if (gm.worldCamera != null)
                        {
                            Vector3 sp = gm.worldCamera.WorldToScreenPoint(new Vector3(wx, 0.12f, wz));
                            probeSx = sp.x;
                            probeSy = sp.y;
                            probeValid = sp.z > 0f;
                        }
                        break;
                    }
                    case "path":
                    {
                        float x1 = ParseFloat(p, 1, -25f), z1 = ParseFloat(p, 2, -25f);
                        float x2 = ParseFloat(p, 3, 25f), z2 = ParseFloat(p, 4, 25f);
                        var pts = new System.Collections.Generic.List<Vector3>();
                        Vector3 a = new Vector3(x1, 0f, z1);
                        Vector3 b = new Vector3(x2, 0f, z2);
                        probePathFound = Pathfinder.FindPath(a, b, pts);
                        probePathCount = pts.Count;
                        probePathLen = 0f;
                        probePathBridge = false;
                        Vector3 prev = a;
                        for (int i = 0; i < pts.Count; i++)
                        {
                            Vector3 seg = pts[i] - prev;
                            float segLen = seg.magnitude;
                            probePathLen += segLen;
                            // Sample the segment: smoothed paths often span a bridge without a waypoint on it.
                            int steps = Mathf.Max(1, Mathf.CeilToInt(segLen / 0.25f));
                            for (int k = 0; k <= steps; k++)
                            {
                                Vector3 sample = prev + seg * (k / (float)steps);
                                if (MapData.IsOnBridgeDeck(sample.x, sample.z)) { probePathBridge = true; break; }
                            }
                            prev = pts[i];
                        }
                        break;
                    }
                    case "state":
                        timer = 0f;
                        Publish(BuildState());
                        break;
                }
            }
            catch (System.Exception e)
            {
                Log("Debug command failed: " + command + " -> " + e.Message);
            }
        }

        static int ParseInt(string[] parts, int index, int fallback)
        {
            int v;
            if (index < parts.Length && int.TryParse(parts[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }

        static float ParseFloat(string[] parts, int index, float fallback)
        {
            float v;
            if (index < parts.Length && float.TryParse(parts[index], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return fallback;
        }
    }
}
