using System.Collections.Generic;
using UnityEngine;

namespace Riverhold
{
    public class BuildingVisualRefs
    {
        public Transform model;
        public GameObject scaffold;
        public Transform coinPivot;
        public float coinBaseY;
        public Transform crystalPivot;
        public float crystalBaseY;
        public float barHeight;
    }

    /// <summary>Hand-built primitive models for the four building types.</summary>
    public static class BuildingVisuals
    {
        static readonly Color StoneDark = Cfg.Hex("#7D818A");
        static readonly Color Stone = Cfg.Hex("#C3BEB0");
        static readonly Color StoneLight = Cfg.Hex("#D6D0C0");
        static readonly Color WoodDark = Cfg.Hex("#5D3F27");
        static readonly Color Wood = Cfg.Hex("#9A6E42");
        static readonly Color Door = Cfg.Hex("#3A2B22");
        static readonly Color Window = Cfg.Hex("#FFE39A");
        static readonly Color Gold = Cfg.Hex("#FFD35A");
        static readonly Color Plaster = Cfg.Hex("#E8D6AE");
        static readonly Color Soil = Cfg.Hex("#6A4B30");
        static readonly Color SoilDark = Cfg.Hex("#513822");
        static readonly Color Crop = Cfg.Hex("#E5B843");
        static readonly Color CropLight = Cfg.Hex("#F4D269");

        public static BuildingVisualRefs Build(BuildingType type, Transform parent, Color teamColor, Material overrideMat = null, bool includeScaffold = true)
        {
            var refs = new BuildingVisualRefs();
            var modelGo = new GameObject("Model");
            modelGo.transform.SetParent(parent, false);
            refs.model = modelGo.transform;
            Material mTeam = Prims.Mat(teamColor, 0.22f, 0f);
            Material mTeamDark = Prims.Mat(Cfg.Shade(teamColor, 0.72f), 0.18f, 0f);
            Material mStoneDark = Prims.Mat(StoneDark, 0.08f, 0f);
            Material mStone = Prims.Mat(Stone, 0.08f, 0f);
            Material mStoneLight = Prims.Mat(StoneLight, 0.08f, 0f);
            Material mWoodDark = Prims.Mat(WoodDark, 0.1f, 0f);
            Material mWood = Prims.Mat(Wood, 0.1f, 0f);
            Material mDoor = Prims.Mat(Door, 0.12f, 0f);
            Material mWindow = Prims.Mat(Window, 0.35f, 0f);
            Material mGold = Prims.Mat(Gold, 0.62f, 0.15f);
            Material mPlaster = Prims.Mat(Plaster, 0.08f, 0f);
            Material mSoil = Prims.Mat(Soil, 0.05f, 0f);
            Material mSoilDark = Prims.Mat(SoilDark, 0.05f, 0f);
            Material mCrop = Prims.Mat(Crop, 0.1f, 0f);
            Material mCropLight = Prims.Mat(CropLight, 0.1f, 0f);

            Transform t = refs.model;
            if (type == BuildingType.Castle)
            {
                refs.barHeight = Cfg.Building(BuildingType.Castle).BarHeight;
                Prims.AddCube(t, "Plinth", new Vector3(0f, 0.25f, 0f), new Vector3(4.8f, 0.5f, 4.8f), mStoneDark);
                Prims.AddCube(t, "PlinthTrim", new Vector3(0f, 0.56f, 0f), new Vector3(4.25f, 0.14f, 4.25f), mStoneLight);
                Prims.AddCube(t, "Keep", new Vector3(0f, 1.75f, 0f), new Vector3(2.7f, 2.3f, 2.7f), mStone);
                Prims.AddCube(t, "KeepTrim", new Vector3(0f, 2.94f, 0f), new Vector3(3.02f, 0.22f, 3.02f), mStoneDark);
                Prims.AddPyramid(t, "KeepRoof", new Vector3(0f, 3.04f, 0f), 3.45f, 1.55f, mTeam);

                Vector3[] towerPos =
                {
                    new Vector3(1.95f, 1.72f, 1.95f), new Vector3(-1.95f, 1.72f, 1.95f),
                    new Vector3(1.95f, 1.72f, -1.95f), new Vector3(-1.95f, 1.72f, -1.95f)
                };
                foreach (var tp in towerPos)
                {
                    Prims.AddCyl(t, "Tower", tp, 0.6f, 2.35f, mStone);
                    Prims.AddCyl(t, "TowerBand", tp + new Vector3(0f, 1.2f, 0f), 0.71f, 0.17f, mStoneDark);
                    Prims.AddPyramid(t, "TowerRoof", tp + new Vector3(0f, 1.28f, 0f), 1.55f, 1.15f, mTeamDark);
                    Prims.AddSphere(t, "TowerFinial", tp + new Vector3(0f, 2.46f, 0f), 0.16f, mGold);
                }

                // Front gate faces -Z (south) so the player sees it from the default camera.
                Prims.AddCube(t, "Gate", new Vector3(0f, 1.12f, -1.37f), new Vector3(1.05f, 1.32f, 0.14f), mDoor);
                Prims.AddCube(t, "GateArch", new Vector3(0f, 1.84f, -1.37f), new Vector3(1.35f, 0.2f, 0.2f), mStoneDark);
                Prims.AddCube(t, "WindowL", new Vector3(-0.72f, 2.25f, 1.365f), new Vector3(0.3f, 0.46f, 0.07f), mWindow);
                Prims.AddCube(t, "WindowR", new Vector3(0.72f, 2.25f, 1.365f), new Vector3(0.3f, 0.46f, 0.07f), mWindow);
                Prims.AddCube(t, "WindowFront", new Vector3(0f, 2.3f, -1.385f), new Vector3(0.34f, 0.44f, 0.07f), mWindow);

                // Banners flanking the gate.
                for (int s = -1; s <= 1; s += 2)
                {
                    Prims.AddCyl(t, "BannerPole", new Vector3(s * 1.18f, 1.3f, -1.25f), 0.045f, 1.7f, mWoodDark);
                    Prims.AddCube(t, "Banner", new Vector3(s * 1.18f, 1.78f, -1.22f), new Vector3(0.48f, 0.62f, 0.05f), mTeam);
                    Prims.AddCube(t, "BannerTip", new Vector3(s * 1.18f, 2.16f, -1.21f), new Vector3(0.3f, 0.12f, 0.06f), mGold);
                }

                // Tall central standard.
                Prims.AddCyl(t, "FlagPole", new Vector3(0f, 4.9f, 0f), 0.05f, 1.9f, mWoodDark);
                Prims.AddCube(t, "Flag", new Vector3(0.5f, 5.6f, 0f), new Vector3(0.95f, 0.5f, 0.07f), mTeam);
                Prims.AddCube(t, "FlagStripe", new Vector3(0.5f, 5.6f, 0.045f), new Vector3(0.95f, 0.1f, 0.07f), mGold);
                Prims.AddSphere(t, "PoleFinial", new Vector3(0f, 5.9f, 0f), 0.2f, mGold);
            }
            else if (type == BuildingType.Barracks)
            {
                refs.barHeight = Cfg.Building(BuildingType.Barracks).BarHeight;
                Prims.AddCube(t, "Base", new Vector3(0f, 0.18f, 0f), new Vector3(3.7f, 0.36f, 3.5f), mStoneDark);
                Prims.AddCube(t, "Hall", new Vector3(0f, 1.05f, 0f), new Vector3(2.65f, 1.42f, 2.1f), mPlaster);
                Prims.AddCube(t, "BeamL", new Vector3(-1.31f, 1.05f, -1.06f), new Vector3(0.15f, 1.44f, 0.15f), mWoodDark);
                Prims.AddCube(t, "BeamR", new Vector3(1.31f, 1.05f, -1.06f), new Vector3(0.15f, 1.44f, 0.15f), mWoodDark);
                Prims.AddCube(t, "BeamBackL", new Vector3(-1.31f, 1.05f, 1.06f), new Vector3(0.15f, 1.44f, 0.15f), mWoodDark);
                Prims.AddCube(t, "BeamBackR", new Vector3(1.31f, 1.05f, 1.06f), new Vector3(0.15f, 1.44f, 0.15f), mWoodDark);
                Prims.AddCube(t, "BeamTop", new Vector3(0f, 1.74f, -1.06f), new Vector3(2.76f, 0.15f, 0.15f), mWoodDark);
                Prims.AddPyramid(t, "Roof", new Vector3(0f, 1.78f, 0f), 3.1f, 1.38f, mTeam);
                Prims.AddCube(t, "Door", new Vector3(0f, 0.86f, -1.075f), new Vector3(0.78f, 1.15f, 0.12f), mDoor);
                Prims.AddCube(t, "DoorLintel", new Vector3(0f, 1.48f, -1.1f), new Vector3(0.95f, 0.14f, 0.16f), mWoodDark);
                Prims.AddCube(t, "Window", new Vector3(0.82f, 1.02f, -1.065f), new Vector3(0.36f, 0.34f, 0.07f), mWindow);

                // Turret on the back-left corner.
                Prims.AddCyl(t, "Turret", new Vector3(-1.38f, 1.42f, 0.82f), 0.5f, 2.5f, mStone);
                Prims.AddCyl(t, "TurretBand", new Vector3(-1.38f, 2.71f, 0.82f), 0.6f, 0.16f, mStoneDark);
                Prims.AddPyramid(t, "TurretRoof", new Vector3(-1.38f, 2.76f, 0.82f), 1.3f, 1.05f, mTeamDark);
                Prims.AddSphere(t, "TurretFinial", new Vector3(-1.38f, 3.84f, 0.82f), 0.14f, mGold);

                // Front banners and supply crates.
                for (int s = -1; s <= 1; s += 2)
                {
                    Prims.AddCyl(t, "BannerPole", new Vector3(s * 0.95f, 1.28f, -1.26f), 0.04f, 1.6f, mWoodDark);
                    Prims.AddCube(t, "Banner", new Vector3(s * 0.95f, 1.72f, -1.23f), new Vector3(0.38f, 0.55f, 0.05f), mTeam);
                }
                Prims.AddCube(t, "CrateA", new Vector3(1.25f, 0.54f, -1.4f), new Vector3(0.48f, 0.42f, 0.48f), mWood);
                Prims.AddCube(t, "CrateB", new Vector3(1.5f, 0.46f, -0.95f), new Vector3(0.34f, 0.34f, 0.34f), mWoodDark);
            }
            else if (type == BuildingType.Tower)
            {
                refs.barHeight = Cfg.Building(BuildingType.Tower).BarHeight;
                Material mCrystal = Prims.Mat(Cfg.Shade(teamColor, 1.3f), 0.6f, 0.1f);
                Material mCrystalCore = Prims.Mat("#FFEFA8", 0.55f, 0.1f);

                Prims.AddCube(t, "Plinth", new Vector3(0f, 0.17f, 0f), new Vector3(2.8f, 0.34f, 2.8f), mStoneDark);
                Prims.AddCube(t, "PlinthTrim", new Vector3(0f, 0.38f, 0f), new Vector3(2.5f, 0.12f, 2.5f), mStoneLight);
                Prims.AddCyl(t, "Shaft", new Vector3(0f, 1.95f, 0f), 0.88f, 3.0f, mStone);
                Prims.AddCyl(t, "ShaftBase", new Vector3(0f, 0.61f, 0f), 1.06f, 0.36f, mStoneDark);
                Prims.AddCyl(t, "BandLow", new Vector3(0f, 1.25f, 0f), 1.0f, 0.15f, mStoneDark);
                Prims.AddCyl(t, "BandMid", new Vector3(0f, 2.25f, 0f), 1.0f, 0.14f, mStoneDark);
                Prims.AddCyl(t, "BandHigh", new Vector3(0f, 3.3f, 0f), 1.0f, 0.14f, mStoneDark);
                Prims.AddCyl(t, "Top", new Vector3(0f, 3.62f, 0f), 1.25f, 0.28f, mStoneLight);

                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 1.06f, 3.86f, Mathf.Sin(a) * 1.06f);
                    Prims.AddCube(t, "Battlements", p, new Vector3(0.32f, 0.38f, 0.24f), mStoneDark, new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
                }

                // Door and arrow slits.
                Prims.AddCube(t, "Door", new Vector3(0f, 0.82f, -0.93f), new Vector3(0.58f, 0.95f, 0.12f), mDoor);
                Prims.AddCube(t, "DoorLintel", new Vector3(0f, 1.36f, -0.95f), new Vector3(0.78f, 0.16f, 0.14f), mStoneDark);
                Prims.AddCube(t, "SlitFront", new Vector3(0f, 2.2f, -0.87f), new Vector3(0.16f, 0.55f, 0.08f), mDoor);
                Prims.AddCube(t, "SlitSide", new Vector3(0.86f, 2.75f, 0f), new Vector3(0.08f, 0.5f, 0.18f), mDoor);

                // Team banners.
                for (int s = -1; s <= 1; s += 2)
                {
                    Prims.AddCyl(t, "BannerPole", new Vector3(s * 0.98f, 1.35f, -0.55f), 0.04f, 1.6f, mWoodDark);
                    Prims.AddCube(t, "Banner", new Vector3(s * 1.03f, 1.82f, -0.55f), new Vector3(0.42f, 0.58f, 0.05f), mTeam);
                }

                // Open crown of pillars around the crystal.
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i == 0 || i == 3) ? 1f : -1f;
                    float sz = (i < 2) ? 1f : -1f;
                    Prims.AddCyl(t, "CrownPost", new Vector3(sx * 0.9f, 4.12f, sz * 0.9f), 0.07f, 0.9f, mStoneDark);
                    Prims.AddCube(t, "CrownFlag", new Vector3(sx * 0.9f, 4.55f, sz * 0.9f), new Vector3(0.28f, 0.3f, 0.05f), mTeam);
                }

                // Floating spell crystal that marks the tower's firing point.
                Prims.AddCyl(t, "CrystalPole", new Vector3(0f, 3.95f, 0f), 0.06f, 0.55f, mWoodDark);
                var crystal = new GameObject("CrystalPivot");
                crystal.transform.SetParent(t, false);
                crystal.transform.localPosition = new Vector3(0f, 4.45f, 0f);
                refs.crystalPivot = crystal.transform;
                refs.crystalBaseY = 4.45f;
                Prims.AddSphere(crystal.transform, "Crystal", Vector3.zero, 0.58f, mCrystal);
                Prims.AddSphere(crystal.transform, "CrystalCore", Vector3.zero, 0.26f, mCrystalCore);
                Prims.AddCube(crystal.transform, "ShardA", new Vector3(0.4f, 0.16f, 0.1f), new Vector3(0.14f, 0.14f, 0.14f), mCrystal, new Vector3(0f, 25f, 35f));
                Prims.AddCube(crystal.transform, "ShardB", new Vector3(-0.36f, -0.18f, -0.12f), new Vector3(0.11f, 0.11f, 0.11f), mCrystal, new Vector3(0f, 20f, -25f));
            }
            else
            {
                refs.barHeight = Cfg.Building(BuildingType.Farm).BarHeight;
                Prims.AddCube(t, "Plot", new Vector3(0f, 0.08f, 0f), new Vector3(3.1f, 0.16f, 3.1f), mSoil);

                // Farmhouse.
                Prims.AddCube(t, "House", new Vector3(-0.74f, 0.72f, 0f), new Vector3(1.5f, 1.2f, 1.5f), mPlaster);
                Prims.AddCube(t, "HouseBeamL", new Vector3(-1.48f, 0.72f, -0.75f), new Vector3(0.11f, 1.2f, 0.11f), mWoodDark);
                Prims.AddCube(t, "HouseBeamR", new Vector3(0f, 0.72f, -0.75f), new Vector3(0.11f, 1.2f, 0.11f), mWoodDark);
                Prims.AddCube(t, "HouseBeamTop", new Vector3(-0.74f, 1.3f, -0.76f), new Vector3(1.5f, 0.12f, 0.11f), mWoodDark);
                Prims.AddPyramid(t, "HouseRoof", new Vector3(-0.74f, 1.32f, 0f), 1.9f, 1.05f, mTeam);
                Prims.AddCube(t, "HouseDoor", new Vector3(-0.82f, 0.56f, -0.765f), new Vector3(0.44f, 0.78f, 0.08f), mDoor);
                Prims.AddCube(t, "HouseWindow", new Vector3(-0.32f, 0.86f, -0.76f), new Vector3(0.26f, 0.28f, 0.06f), mWindow);

                // Crop field with golden rows.
                Prims.AddCube(t, "Field", new Vector3(0.78f, 0.155f, 0f), new Vector3(1.36f, 0.08f, 2.7f), mSoilDark);
                for (int i = 0; i < 5; i++)
                {
                    float z = -1.0f + i * 0.5f;
                    Prims.AddCube(t, "Crop", new Vector3(0.78f, 0.32f, z), new Vector3(1.08f, 0.26f, 0.2f), mCrop);
                    Prims.AddCube(t, "CropTop", new Vector3(0.78f, 0.46f, z), new Vector3(0.96f, 0.08f, 0.13f), mCropLight);
                }

                // Scarecrow / hay bale.
                Prims.AddCyl(t, "HayBale", new Vector3(-1.2f, 0.34f, 1.0f), 0.24f, 0.46f, mCrop, new Vector3(0f, 0f, 90f));

                // Spinning gold coin marks a productive farm.
                Prims.AddCyl(t, "CoinPole", new Vector3(0.78f, 0.6f, 0.95f), 0.045f, 1.1f, mWoodDark);
                var pivot = new GameObject("CoinPivot");
                pivot.transform.SetParent(t, false);
                pivot.transform.localPosition = new Vector3(0.78f, 2.15f, 0.95f);
                refs.coinPivot = pivot.transform;
                refs.coinBaseY = 2.15f;
                Prims.AddCyl(pivot.transform, "Coin", Vector3.zero, 0.29f, 0.085f, mGold, new Vector3(0f, 0f, 90f));
                Prims.AddCyl(pivot.transform, "CoinInset", Vector3.zero, 0.17f, 0.11f, Prims.Mat("#FFEA9C", 0.55f, 0.1f), new Vector3(0f, 0f, 90f));
            }

            if (includeScaffold)
            {
                var scaffold = new GameObject("Scaffold");
                scaffold.transform.SetParent(parent, false);
                refs.scaffold = scaffold;
                float hs = Cfg.Building(type).Footprint + 0.18f;
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i == 0 || i == 3) ? 1f : -1f;
                    float sz = (i < 2) ? 1f : -1f;
                    Prims.AddCube(scaffold.transform, "ScaffoldPost", new Vector3(sx * hs, 0.85f, sz * hs), new Vector3(0.16f, 1.9f, 0.16f), mWood);
                }
                float len = hs * 2f + 0.2f;
                Prims.AddCube(scaffold.transform, "ScaffoldBeamA", new Vector3(0f, 1.72f, hs), new Vector3(len, 0.12f, 0.12f), mWoodDark);
                Prims.AddCube(scaffold.transform, "ScaffoldBeamB", new Vector3(0f, 1.72f, -hs), new Vector3(len, 0.12f, 0.12f), mWoodDark);
                Prims.AddCube(scaffold.transform, "ScaffoldBeamC", new Vector3(hs, 1.5f, 0f), new Vector3(0.12f, 0.12f, len), mWoodDark);
                Prims.AddCube(scaffold.transform, "ScaffoldBeamD", new Vector3(-hs, 1.5f, 0f), new Vector3(0.12f, 0.12f, len), mWoodDark);
                scaffold.SetActive(false);
            }

            if (overrideMat != null)
            {
                Prims.SetMaterials(modelGo, overrideMat);
                if (refs.scaffold != null) Prims.SetMaterials(refs.scaffold, overrideMat);
            }
            return refs;
        }
    }
}
