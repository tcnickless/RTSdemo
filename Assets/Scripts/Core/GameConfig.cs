using UnityEngine;

namespace Riverhold
{
    public enum Phase { MainMenu, Lobby, Battle, Ended }
    public enum UnitType { Builder = 0, Archer = 1, Soldier = 2, Cavalry = 3 }
    public enum BuildingType { Castle = 0, Barracks = 1, Farm = 2, Tower = 3 }

    public class UnitStats
    {
        public UnitType Type;
        public string Name;
        public string Role;
        public string Description;
        public int Cost;
        public float TrainTime;
        public float MaxHp;
        public float Damage;
        public float Range;
        public float Cooldown;
        public float Speed;
        public float Aggro;
        public float Radius;
        public float BuildPower;
        public bool Ranged;
    }

    public class BuildingStats
    {
        public BuildingType Type;
        public string Name;
        public string Description;
        public int Cost;
        public float MaxHp;
        public float Footprint;
        public float BuildTime;
        public float BarHeight;
        public float Range;
        public float Damage;
        public float AttackCooldown;
    }

    /// <summary>Central balance, palette and map constants for Riverhold.</summary>
    public static class Cfg
    {
        public const int PlayerTeam = 0;
        public const int MaxOpponents = 3;

        // Map: 88 x 88 world units. Two rivers cross at the centre, leaving four equal quadrants.
        public const float MapHalf = 44f;
        public const float RiverHalf = 3.7f;
        public const float BridgeCenter = 20f;
        public const float BridgeHalf = 2.25f;
        public const float BridgeDeckHalf = 2.7f;
        public const float BridgeEnds = 5.6f;

        // Economy and limits
        public const float IncomeInterval = 3f;
        public const int IncomePerFarm = 25;
        public const int StartingGold = 300;
        public const int UnitCap = 45;
        public const int QueueCap = 5;
        public const float BuildRange = 2.6f;

        // UI palette
        public static readonly Color UiBg = Hex("#0B1322");
        public static readonly Color UiPanel = new Color(0.063f, 0.106f, 0.184f, 0.94f);
        public static readonly Color UiPanelLight = Hex("#1A2C48");
        public static readonly Color UiCard = Hex("#16253D");
        public static readonly Color UiGold = Hex("#F2C766");
        public static readonly Color UiGoldDark = Hex("#D9A741");
        public static readonly Color UiText = Hex("#EFF4FC");
        public static readonly Color UiMuted = Hex("#9CB0CD");
        public static readonly Color UiGreen = Hex("#69E3A4");
        public static readonly Color UiDanger = Hex("#FF7A7A");
        public static readonly Color UiSelection = Hex("#8FE6FF");
        public static readonly Color UiLine = new Color(0.22f, 0.32f, 0.48f, 0.8f);

        static readonly string[] TeamNames = { "Azure Vanguard", "Crimson Legion", "Amber Dominion", "Violet Covenant" };
        static readonly string[] TeamCorners = { "South-West", "North-West", "North-East", "South-East" };
        static readonly string[] TeamHex = { "#3D8BFF", "#F0565A", "#F5A623", "#A56DFF" };
        static readonly Color[] TeamColors = new Color[4];

        static readonly UnitStats[] Units = new UnitStats[4];
        static readonly BuildingStats[] Buildings = new BuildingStats[4];

        public static readonly UnitType[] BarracksUnits = { UnitType.Archer, UnitType.Soldier, UnitType.Cavalry };

        static Cfg()
        {
            for (int i = 0; i < 4; i++) TeamColors[i] = Hex(TeamHex[i]);

            Units[(int)UnitType.Builder] = new UnitStats
            {
                Type = UnitType.Builder, Name = "Builder", Role = "Economy",
                Description = "Constructs Barracks and Farms. More Builders finish a site faster.",
                Cost = 60, TrainTime = 5f, MaxHp = 90f, Damage = 6f, Range = 1.5f, Cooldown = 1.2f,
                Speed = 5.2f, Aggro = 5.5f, Radius = 0.42f, BuildPower = 1f, Ranged = false
            };
            Units[(int)UnitType.Archer] = new UnitStats
            {
                Type = UnitType.Archer, Name = "Archer", Role = "Ranged",
                Description = "Ranged attacker. Deals bonus damage to Soldiers. Fragile in melee.",
                Cost = 85, TrainTime = 6f, MaxHp = 95f, Damage = 16f, Range = 8.5f, Cooldown = 1.25f,
                Speed = 4.1f, Aggro = 9.5f, Radius = 0.40f, BuildPower = 0f, Ranged = true
            };
            Units[(int)UnitType.Soldier] = new UnitStats
            {
                Type = UnitType.Soldier, Name = "Soldier", Role = "Frontline",
                Description = "Tough melee infantry. Deals bonus damage to Cavalry.",
                Cost = 95, TrainTime = 7f, MaxHp = 185f, Damage = 18f, Range = 1.6f, Cooldown = 1.0f,
                Speed = 3.9f, Aggro = 9f, Radius = 0.45f, BuildPower = 0f, Ranged = false
            };
            Units[(int)UnitType.Cavalry] = new UnitStats
            {
                Type = UnitType.Cavalry, Name = "Cavalry", Role = "Shock",
                Description = "Fast, heavy rider. Deals bonus damage to Archers.",
                Cost = 135, TrainTime = 9f, MaxHp = 235f, Damage = 25f, Range = 1.75f, Cooldown = 1.2f,
                Speed = 5.9f, Aggro = 10f, Radius = 0.58f, BuildPower = 0f, Ranged = false
            };

            Buildings[(int)BuildingType.Castle] = new BuildingStats
            {
                Type = BuildingType.Castle, Name = "Castle",
                Description = "The heart of your realm. If your Castle falls, your team is eliminated.",
                Cost = 0, MaxHp = 2600f, Footprint = 2.4f, BuildTime = 0f, BarHeight = 5.9f
            };
            Buildings[(int)BuildingType.Barracks] = new BuildingStats
            {
                Type = BuildingType.Barracks, Name = "Barracks",
                Description = "Trains Archers, Soldiers and Cavalry. Right-click ground with the Barracks selected to set a rally point.",
                Cost = 150, MaxHp = 950f, Footprint = 1.9f, BuildTime = 8f, BarHeight = 3.9f
            };
            Buildings[(int)BuildingType.Farm] = new BuildingStats
            {
                Type = BuildingType.Farm, Name = "Farm",
                Description = "Passive income: +25 gold every 3 seconds. Build more Farms to grow your economy.",
                Cost = 100, MaxHp = 500f, Footprint = 1.6f, BuildTime = 5.5f, BarHeight = 2.9f
            };
            Buildings[(int)BuildingType.Tower] = new BuildingStats
            {
                Type = BuildingType.Tower, Name = "Tower",
                Description = "Defensive tower. Fires bolts at the nearest enemy within 10.5 range. Protect it with your army.",
                Cost = 125, MaxHp = 900f, Footprint = 1.55f, BuildTime = 7f, BarHeight = 5.3f,
                Range = 10.5f, Damage = 22f, AttackCooldown = 1.4f
            };
        }

        public static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        public static Color WithA(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Shade(Color c, float f)
        {
            if (f >= 1f) return Color.Lerp(c, Color.white, f - 1f);
            return Color.Lerp(c, Color.black, 1f - f);
        }

        public static UnitStats Unit(UnitType t) { return Units[(int)t]; }
        public static BuildingStats Building(BuildingType t) { return Buildings[(int)t]; }

        public static string TeamName(int id) { return TeamNames[Mathf.Clamp(id, 0, 3)]; }
        public static string TeamCorner(int id) { return TeamCorners[Mathf.Clamp(id, 0, 3)]; }
        public static Color TeamColor(int id) { return TeamColors[Mathf.Clamp(id, 0, 3)]; }

        public static Vector3 TeamStart(int id)
        {
            switch (id)
            {
                case 1: return new Vector3(-25f, 0f, 25f);
                case 2: return new Vector3(25f, 0f, 25f);
                case 3: return new Vector3(25f, 0f, -25f);
                default: return new Vector3(-25f, 0f, -25f);
            }
        }

        /// <summary>Direction from a team's start toward the middle of the map.</summary>
        public static Vector3 TowardCentre(int id)
        {
            Vector3 s = TeamStart(id);
            return new Vector3(-Mathf.Sign(s.x), 0f, -Mathf.Sign(s.z)).normalized;
        }

        public static int BuildingCost(BuildingType t) { return Building(t).Cost; }

        public static float DamageMultiplier(UnitType attacker, UnitType defender)
        {
            // Rock-paper-scissors counters keep every unit useful.
            if (attacker == UnitType.Soldier && defender == UnitType.Cavalry) return 1.5f;
            if (attacker == UnitType.Cavalry && defender == UnitType.Archer) return 1.5f;
            if (attacker == UnitType.Archer && defender == UnitType.Soldier) return 1.25f;
            return 1f;
        }

        public static string CounterText(UnitType t)
        {
            switch (t)
            {
                case UnitType.Archer: return "Strong vs Soldiers";
                case UnitType.Soldier: return "Strong vs Cavalry";
                case UnitType.Cavalry: return "Strong vs Archers";
                default: return "Builds & repairs";
            }
        }
    }
}
