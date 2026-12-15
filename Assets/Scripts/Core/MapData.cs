using UnityEngine;

namespace Riverhold
{
    /// <summary>Pure geometric description of the symmetric Riverhold battlefield.</summary>
    public static class MapData
    {
        public static bool InRiverX(float x, float z)
        {
            return Mathf.Abs(x) < Cfg.RiverHalf && Mathf.Abs(z) <= Cfg.MapHalf;
        }

        public static bool InRiverZ(float x, float z)
        {
            return Mathf.Abs(z) < Cfg.RiverHalf && Mathf.Abs(x) <= Cfg.MapHalf;
        }

        /// <summary>True where a unit may stand: land, or on one of the four bridges.</summary>
        public static bool IsWalkableTerrain(float x, float z)
        {
            float ax = Mathf.Abs(x);
            float az = Mathf.Abs(z);
            if (ax > Cfg.MapHalf - 1.3f || az > Cfg.MapHalf - 1.3f) return false;

            bool riverX = ax < Cfg.RiverHalf;
            bool riverZ = az < Cfg.RiverHalf;
            if (riverX && riverZ) return false;

            // Vertical river (runs north-south at x = 0): two east-west bridges at z = +/-20.
            if (riverX) return Mathf.Abs(az - Cfg.BridgeCenter) <= Cfg.BridgeHalf;

            // Horizontal river (runs east-west at z = 0): two north-south bridges at x = +/-20.
            if (riverZ) return Mathf.Abs(ax - Cfg.BridgeCenter) <= Cfg.BridgeHalf;

            return true;
        }

        /// <summary>True on the visual wooden deck (which is slightly raised).</summary>
        public static bool IsOnBridgeDeck(float x, float z)
        {
            float ax = Mathf.Abs(x);
            float az = Mathf.Abs(z);
            if (ax <= Cfg.BridgeEnds && Mathf.Abs(az - Cfg.BridgeCenter) <= Cfg.BridgeDeckHalf) return true;
            if (az <= Cfg.BridgeEnds && Mathf.Abs(ax - Cfg.BridgeCenter) <= Cfg.BridgeDeckHalf) return true;
            return false;
        }

        public static float GroundY(float x, float z)
        {
            return IsOnBridgeDeck(x, z) ? 0.19f : 0f;
        }

        /// <summary>Land well clear of rivers and bridges, where buildings may be placed.</summary>
        public static bool IsBuildableTerrain(float x, float z)
        {
            float limit = Cfg.MapHalf - 2.6f;
            float ax = Mathf.Abs(x);
            float az = Mathf.Abs(z);
            if (ax > limit || az > limit) return false;
            if (ax < Cfg.RiverHalf + 1.2f || az < Cfg.RiverHalf + 1.2f) return false;
            return true;
        }

        public static string Describe(int teamId)
        {
            return Cfg.TeamName(teamId) + " - " + Cfg.TeamCorner(teamId) + " quadrant";
        }
    }
}
