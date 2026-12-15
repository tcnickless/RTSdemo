using UnityEngine;

namespace Riverhold
{
    /// <summary>Hand-built primitive models for the four unit types. Every model faces +Z.</summary>
    public static class UnitVisuals
    {
        static readonly Color Skin = Cfg.Hex("#E8C39E");
        static readonly Color SkinDark = Cfg.Hex("#C99C76");
        static readonly Color Pants = Cfg.Hex("#33405A");
        static readonly Color PantsBrown = Cfg.Hex("#4A3B2F");
        static readonly Color Leather = Cfg.Hex("#6E4A2F");
        static readonly Color Wood = Cfg.Hex("#8A5A2B");
        static readonly Color Steel = Cfg.Hex("#AEB6C2");
        static readonly Color SteelDark = Cfg.Hex("#6C7684");
        static readonly Color Dark = Cfg.Hex("#2B3342");
        static readonly Color Gold = Cfg.Hex("#F2C14E");
        static readonly Color Brim = Cfg.Hex("#D9A63E");
        static readonly Color Horse = Cfg.Hex("#6B4A32");
        static readonly Color HorseLight = Cfg.Hex("#A47A52");
        static readonly Color HorseDark = Cfg.Hex("#4B3323");

        public static Transform Build(Unit unit, Transform parent)
        {
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            Transform t = root.transform;
            Color team = Cfg.TeamColor(unit.team);
            Material mTeam = Prims.Mat(team, 0.25f, 0f);
            Material mTeamDark = Prims.Mat(Cfg.Shade(team, 0.68f), 0.2f, 0f);
            Material mTeamLight = Prims.Mat(Cfg.Shade(team, 1.25f), 0.25f, 0f);
            Material mSkin = Prims.Mat(Skin, 0.1f, 0f);
            Material mSkinDark = Prims.Mat(SkinDark, 0.1f, 0f);
            Material mPants = Prims.Mat(Pants, 0.1f, 0f);
            Material mPantsBrown = Prims.Mat(PantsBrown, 0.1f, 0f);
            Material mLeather = Prims.Mat(Leather, 0.12f, 0f);
            Material mWood = Prims.Mat(Wood, 0.12f, 0f);
            Material mSteel = Prims.Mat(Steel, 0.45f, 0.25f);
            Material mSteelDark = Prims.Mat(SteelDark, 0.4f, 0.2f);
            Material mDark = Prims.Mat(Dark, 0.12f, 0f);
            Material mGold = Prims.Mat(Gold, 0.4f, 0.1f);
            Material mBrim = Prims.Mat(Brim, 0.3f, 0.05f);
            Material mHorse = Prims.Mat(Horse, 0.12f, 0f);
            Material mHorseLight = Prims.Mat(HorseLight, 0.12f, 0f);
            Material mHorseDark = Prims.Mat(HorseDark, 0.12f, 0f);
            Material mWhite = Prims.Mat("#F0ECE2", 0.15f, 0f);

            switch (unit.type)
            {
                case UnitType.Builder:
                    BuildBuilder(t, mTeam, mTeamDark, mSkin, mPants, mDark, mGold, mBrim, mWood, mSteel);
                    break;
                case UnitType.Archer:
                    BuildArcher(t, mTeam, mTeamDark, mTeamLight, mSkin, mSkinDark, mPantsBrown, mLeather, mWood, mWhite);
                    break;
                case UnitType.Soldier:
                    BuildSoldier(t, mTeam, mTeamDark, mSkin, mPants, mSteel, mSteelDark, mDark, mGold, mWhite);
                    break;
                case UnitType.Cavalry:
                    BuildCavalry(t, mTeam, mTeamDark, mSkin, mSteel, mSteelDark, mDark, mGold, mWood, mHorse, mHorseLight, mHorseDark, mLeather);
                    break;
            }
            return root.transform;
        }

        static void BuildBuilder(Transform t, Material team, Material teamDark, Material skin, Material pants, Material dark, Material gold, Material brim, Material wood, Material steel)
        {
            Prims.AddCube(t, "LegL", new Vector3(-0.14f, 0.27f, 0f), new Vector3(0.17f, 0.5f, 0.2f), pants);
            Prims.AddCube(t, "LegR", new Vector3(0.14f, 0.27f, 0f), new Vector3(0.17f, 0.5f, 0.2f), pants);
            Prims.AddCube(t, "BootL", new Vector3(-0.14f, 0.07f, 0.04f), new Vector3(0.19f, 0.14f, 0.27f), dark);
            Prims.AddCube(t, "BootR", new Vector3(0.14f, 0.07f, 0.04f), new Vector3(0.19f, 0.14f, 0.27f), dark);
            Prims.AddCapsule(t, "Torso", new Vector3(0f, 0.8f, 0f), 0.29f, 0.8f, team);
            Prims.AddCube(t, "Belt", new Vector3(0f, 0.58f, 0f), new Vector3(0.55f, 0.1f, 0.46f), dark);
            Prims.AddCapsule(t, "ArmL", new Vector3(-0.33f, 0.82f, 0f), 0.095f, 0.5f, teamDark, new Vector3(0f, 0f, 18f));
            Prims.AddCapsule(t, "ArmR", new Vector3(0.33f, 0.82f, 0.06f), 0.095f, 0.5f, teamDark, new Vector3(-25f, 0f, -14f));
            Prims.AddSphere(t, "Head", new Vector3(0f, 1.28f, 0f), 0.37f, skin);
            Prims.AddCyl(t, "HatBrim", new Vector3(0f, 1.43f, 0.02f), 0.33f, 0.055f, brim);
            Prims.AddCyl(t, "HardHat", new Vector3(0f, 1.52f, 0f), 0.25f, 0.18f, gold);
            Prims.AddCube(t, "HatStripe", new Vector3(0f, 1.5f, 0.18f), new Vector3(0.42f, 0.05f, 0.1f), team);

            // Hammer held in the right hand.
            Prims.AddCyl(t, "HammerHandle", new Vector3(0.44f, 0.84f, 0.26f), 0.035f, 0.6f, wood, new Vector3(30f, 0f, 0f));
            Prims.AddCube(t, "HammerHead", new Vector3(0.44f, 1.08f, 0.4f), new Vector3(0.26f, 0.14f, 0.15f), steel);
        }

        static void BuildArcher(Transform t, Material team, Material teamDark, Material teamLight, Material skin, Material skinDark, Material pants, Material leather, Material wood, Material white)
        {
            Prims.AddCube(t, "LegL", new Vector3(-0.13f, 0.26f, 0f), new Vector3(0.16f, 0.48f, 0.19f), pants);
            Prims.AddCube(t, "LegR", new Vector3(0.13f, 0.26f, 0f), new Vector3(0.16f, 0.48f, 0.19f), pants);
            Prims.AddCube(t, "BootL", new Vector3(-0.13f, 0.07f, 0.04f), new Vector3(0.18f, 0.13f, 0.25f), leather);
            Prims.AddCube(t, "BootR", new Vector3(0.13f, 0.07f, 0.04f), new Vector3(0.18f, 0.13f, 0.25f), leather);
            Prims.AddCapsule(t, "Torso", new Vector3(0f, 0.78f, 0f), 0.25f, 0.78f, team);
            Prims.AddCube(t, "TunicSkirt", new Vector3(0f, 0.52f, 0f), new Vector3(0.46f, 0.26f, 0.37f), teamDark);
            Prims.AddCube(t, "Belt", new Vector3(0f, 0.66f, 0f), new Vector3(0.5f, 0.085f, 0.42f), leather);
            Prims.AddCapsule(t, "ArmL", new Vector3(-0.3f, 0.8f, 0.14f), 0.085f, 0.48f, teamLight, new Vector3(-55f, 0f, 12f));
            Prims.AddCapsule(t, "ArmR", new Vector3(0.3f, 0.84f, 0.12f), 0.085f, 0.46f, teamDark, new Vector3(-40f, 0f, -12f));
            Prims.AddSphere(t, "Head", new Vector3(0f, 1.26f, 0f), 0.34f, skin);
            Prims.AddSphere(t, "Hood", new Vector3(0f, 1.3f, -0.055f), 0.43f, teamDark);
            Prims.AddSphere(t, "Face", new Vector3(0f, 1.25f, 0.135f), 0.29f, skin);
            Prims.AddCube(t, "HoodShadow", new Vector3(0f, 1.4f, 0.17f), new Vector3(0.3f, 0.07f, 0.1f), teamDark);

            // Quiver over the back.
            Prims.AddCyl(t, "Quiver", new Vector3(-0.18f, 0.98f, -0.28f), 0.09f, 0.55f, leather, new Vector3(-22f, 0f, 12f));
            Prims.AddCyl(t, "ArrowA", new Vector3(-0.25f, 1.28f, -0.38f), 0.025f, 0.22f, white, new Vector3(-22f, 0f, 12f));
            Prims.AddCyl(t, "ArrowB", new Vector3(-0.15f, 1.3f, -0.4f), 0.025f, 0.22f, white, new Vector3(-22f, 0f, 12f));

            // Bow: three angled segments forming a forward curve at the left hand.
            Prims.AddCube(t, "BowGrip", new Vector3(-0.38f, 0.9f, 0.32f), new Vector3(0.055f, 0.42f, 0.055f), wood);
            Prims.AddCube(t, "BowTop", new Vector3(-0.38f, 1.25f, 0.5f), new Vector3(0.05f, 0.5f, 0.05f), wood, new Vector3(42f, 0f, 0f));
            Prims.AddCube(t, "BowBottom", new Vector3(-0.38f, 0.55f, 0.5f), new Vector3(0.05f, 0.5f, 0.05f), wood, new Vector3(-42f, 0f, 0f));
            Prims.AddCube(t, "BowString", new Vector3(-0.38f, 0.9f, 0.14f), new Vector3(0.018f, 1.24f, 0.018f), white);
            Prims.AddCyl(t, "ArrowShaft", new Vector3(-0.36f, 0.9f, 0.34f), 0.02f, 0.62f, white, new Vector3(90f, 0f, 0f));
        }

        static void BuildSoldier(Transform t, Material team, Material teamDark, Material skin, Material pants, Material steel, Material steelDark, Material dark, Material gold, Material white)
        {
            Prims.AddCube(t, "LegL", new Vector3(-0.15f, 0.28f, 0f), new Vector3(0.19f, 0.52f, 0.22f), pants);
            Prims.AddCube(t, "LegR", new Vector3(0.15f, 0.28f, 0f), new Vector3(0.19f, 0.52f, 0.22f), pants);
            Prims.AddCube(t, "KneeL", new Vector3(-0.15f, 0.36f, 0.1f), new Vector3(0.17f, 0.16f, 0.1f), steelDark);
            Prims.AddCube(t, "KneeR", new Vector3(0.15f, 0.36f, 0.1f), new Vector3(0.17f, 0.16f, 0.1f), steelDark);
            Prims.AddCube(t, "BootL", new Vector3(-0.15f, 0.07f, 0.04f), new Vector3(0.21f, 0.14f, 0.28f), steelDark);
            Prims.AddCube(t, "BootR", new Vector3(0.15f, 0.07f, 0.04f), new Vector3(0.21f, 0.14f, 0.28f), steelDark);
            Prims.AddCapsule(t, "Torso", new Vector3(0f, 0.84f, 0f), 0.32f, 0.86f, team);
            Prims.AddCube(t, "Breastplate", new Vector3(0f, 0.95f, 0.075f), new Vector3(0.48f, 0.38f, 0.36f), steel);
            Prims.AddCube(t, "Belt", new Vector3(0f, 0.62f, 0f), new Vector3(0.56f, 0.1f, 0.47f), dark);
            Prims.AddCube(t, "Buckle", new Vector3(0f, 0.62f, 0.245f), new Vector3(0.12f, 0.1f, 0.04f), gold);
            Prims.AddSphere(t, "ShoulderL", new Vector3(-0.37f, 1.0f, 0f), 0.27f, steelDark);
            Prims.AddSphere(t, "ShoulderR", new Vector3(0.37f, 1.0f, 0f), 0.27f, steelDark);
            Prims.AddCapsule(t, "ArmR", new Vector3(0.4f, 0.82f, 0.12f), 0.09f, 0.48f, teamDark, new Vector3(-38f, 0f, -10f));
            Prims.AddSphere(t, "Head", new Vector3(0f, 1.3f, 0f), 0.36f, skin);
            Prims.AddSphere(t, "Helmet", new Vector3(0f, 1.39f, -0.02f), 0.43f, steel);
            Prims.AddCube(t, "Visor", new Vector3(0f, 1.32f, 0.185f), new Vector3(0.34f, 0.075f, 0.1f), dark);
            Prims.AddCube(t, "Crest", new Vector3(0f, 1.66f, -0.02f), new Vector3(0.11f, 0.25f, 0.42f), team);
            Prims.AddCube(t, "CrestTip", new Vector3(0f, 1.79f, -0.02f), new Vector3(0.14f, 0.08f, 0.3f), teamDark);

            // Round shield in front of the left side.
            Prims.AddCyl(t, "Shield", new Vector3(-0.34f, 0.82f, 0.33f), 0.36f, 0.1f, team, new Vector3(90f, 0f, 0f));
            Prims.AddCyl(t, "ShieldRim", new Vector3(-0.34f, 0.82f, 0.375f), 0.39f, 0.035f, steel, new Vector3(90f, 0f, 0f));
            Prims.AddSphere(t, "ShieldBoss", new Vector3(-0.34f, 0.82f, 0.42f), 0.17f, gold);

            // Sword raised on the right.
            Prims.AddCube(t, "SwordHandle", new Vector3(0.48f, 0.9f, 0.28f), new Vector3(0.07f, 0.24f, 0.07f), dark, new Vector3(-28f, 0f, -12f));
            Prims.AddCube(t, "SwordGuard", new Vector3(0.5f, 1.05f, 0.36f), new Vector3(0.3f, 0.07f, 0.08f), gold, new Vector3(-28f, 0f, -12f));
            Prims.AddCube(t, "SwordBlade", new Vector3(0.55f, 1.38f, 0.53f), new Vector3(0.095f, 0.68f, 0.045f), steel, new Vector3(-28f, 0f, -12f));
        }

        static void BuildCavalry(Transform t, Material team, Material teamDark, Material skin, Material steel, Material steelDark, Material dark, Material gold, Material wood, Material horse, Material horseLight, Material horseDark, Material leather)
        {
            // Horse: body aligned along Z, head facing +Z.
            Prims.AddCapsule(t, "HorseBody", new Vector3(0f, 0.95f, 0f), 0.33f, 1.3f, horse, new Vector3(90f, 0f, 0f));
            Prims.AddCapsule(t, "HorseNeck", new Vector3(0f, 1.32f, 0.52f), 0.2f, 0.8f, horse, new Vector3(48f, 0f, 0f));
            Prims.AddCube(t, "HorseHead", new Vector3(0f, 1.62f, 0.84f), new Vector3(0.3f, 0.3f, 0.52f), horse, new Vector3(15f, 0f, 0f));
            Prims.AddSphere(t, "HorseNose", new Vector3(0f, 1.55f, 1.09f), 0.2f, horseDark);
            Prims.AddCube(t, "EarL", new Vector3(-0.1f, 1.86f, 0.7f), new Vector3(0.07f, 0.2f, 0.08f), horseDark, new Vector3(-10f, 0f, -12f));
            Prims.AddCube(t, "EarR", new Vector3(0.1f, 1.86f, 0.7f), new Vector3(0.07f, 0.2f, 0.08f), horseDark, new Vector3(-10f, 0f, 12f));
            Prims.AddCube(t, "Mane", new Vector3(0f, 1.58f, 0.36f), new Vector3(0.09f, 0.62f, 0.22f), horseDark, new Vector3(48f, 0f, 0f));
            Prims.AddCapsule(t, "Tail", new Vector3(0f, 0.95f, -0.68f), 0.085f, 0.68f, horseDark, new Vector3(-30f, 0f, 0f));

            Prims.AddCube(t, "HoofFL", new Vector3(-0.22f, 0.34f, 0.4f), new Vector3(0.17f, 0.68f, 0.19f), horse);
            Prims.AddCube(t, "HoofFR", new Vector3(0.22f, 0.34f, 0.4f), new Vector3(0.17f, 0.68f, 0.19f), horse);
            Prims.AddCube(t, "HoofBL", new Vector3(-0.22f, 0.34f, -0.4f), new Vector3(0.17f, 0.68f, 0.19f), horse);
            Prims.AddCube(t, "HoofBR", new Vector3(0.22f, 0.34f, -0.4f), new Vector3(0.17f, 0.68f, 0.19f), horse);
            Prims.AddCube(t, "SockFL", new Vector3(-0.22f, 0.1f, 0.4f), new Vector3(0.19f, 0.18f, 0.21f), horseDark);
            Prims.AddCube(t, "SockFR", new Vector3(0.22f, 0.1f, 0.4f), new Vector3(0.19f, 0.18f, 0.21f), horseDark);
            Prims.AddCube(t, "SockBL", new Vector3(-0.22f, 0.1f, -0.4f), new Vector3(0.19f, 0.18f, 0.21f), horseDark);
            Prims.AddCube(t, "SockBR", new Vector3(0.22f, 0.1f, -0.4f), new Vector3(0.19f, 0.18f, 0.21f), horseDark);

            // Saddle and rider.
            Prims.AddCube(t, "SaddleBlanket", new Vector3(0f, 1.25f, -0.05f), new Vector3(0.58f, 0.13f, 0.68f), teamDark);
            Prims.AddCube(t, "Saddle", new Vector3(0f, 1.35f, -0.05f), new Vector3(0.42f, 0.14f, 0.48f), leather);
            Prims.AddCapsule(t, "RiderTorso", new Vector3(0f, 1.65f, -0.06f), 0.22f, 0.68f, team);
            Prims.AddCube(t, "RiderPlate", new Vector3(0f, 1.72f, 0.115f), new Vector3(0.34f, 0.3f, 0.1f), steel);
            Prims.AddCapsule(t, "RiderArmL", new Vector3(-0.28f, 1.68f, 0.08f), 0.075f, 0.46f, teamDark, new Vector3(-45f, 0f, 10f));
            Prims.AddCapsule(t, "RiderArmR", new Vector3(0.28f, 1.72f, 0.14f), 0.075f, 0.46f, teamDark, new Vector3(-45f, 0f, -10f));
            Prims.AddSphere(t, "RiderHead", new Vector3(0f, 2.1f, -0.04f), 0.32f, skin);
            Prims.AddSphere(t, "RiderHelmet", new Vector3(0f, 2.18f, -0.05f), 0.38f, steel);
            Prims.AddCube(t, "RiderCrest", new Vector3(0f, 2.43f, -0.08f), new Vector3(0.09f, 0.22f, 0.36f), team);

            // Lance held upright, leaning forward.
            Prims.AddCyl(t, "LanceShaft", new Vector3(0.42f, 1.72f, 0.42f), 0.04f, 2.15f, wood, new Vector3(52f, 0f, 0f));
            Prims.AddCube(t, "LancePennant", new Vector3(0.42f, 2.38f, 0.82f), new Vector3(0.24f, 0.2f, 0.03f), team);
            Prims.AddSphere(t, "LanceTip", new Vector3(0.42f, 2.38f, 1.25f), 0.11f, steel);
            Prims.AddCyl(t, "HorseBarding", new Vector3(0f, 1.05f, 0.18f), 0.36f, 0.55f, team, new Vector3(90f, 0f, 0f));
            Prims.AddSphere(t, "BardingTrim", new Vector3(0f, 1.1f, 0.5f), 0.18f, gold);
        }
    }
}
