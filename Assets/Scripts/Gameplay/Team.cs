using UnityEngine;

namespace Riverhold
{
    /// <summary>Per-team state. Every opponent owns one of these plus its own AIController.</summary>
    public class Team
    {
        public int id;
        public bool active;
        public bool alive;
        public bool isAI;
        public int gold;
        public int totalEarned;
        public Building castle;
        public AIController ai;
        public float alertCooldown;

        public string Name { get { return Cfg.TeamName(id); } }
        public Color Color { get { return Cfg.TeamColor(id); } }
    }
}
