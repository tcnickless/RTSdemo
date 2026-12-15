using UnityEngine;

namespace Riverhold
{
    public class WorldContext
    {
        public Transform root;
        public Camera camera;
    }

    /// <summary>Builds Riverhold's single symmetric battlefield entirely from code.</summary>
    public static class MapBuilder
    {
        static readonly Color StoneDark = Cfg.Hex("#7C8088");
        static readonly Color Stone = Cfg.Hex("#B7B3A7");
        static readonly Color WoodDark = Cfg.Hex("#5B3D25");
        static readonly Color Wood = Cfg.Hex("#A97643");
        static readonly Color Foam = Cfg.Hex("#8FD0E6");
        static readonly Color Bank = Cfg.Hex("#A9A18C");

        public static WorldContext Build(Transform parent)
        {
            var ctx = new WorldContext();
            var rootGo = new GameObject("World");
            rootGo.transform.SetParent(parent, false);
            ctx.root = rootGo.transform;

            // Lighting and atmosphere.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Cfg.Hex("#7FA6C6");
            RenderSettings.fogStartDistance = 78f;
            RenderSettings.fogEndDistance = 170f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Cfg.Hex("#A6BED7");
            RenderSettings.ambientEquatorColor = Cfg.Hex("#77858F");
            RenderSettings.ambientGroundColor = Cfg.Hex("#41493F");

            var lightGo = new GameObject("Sun");
            lightGo.transform.SetParent(ctx.root, false);
            lightGo.transform.rotation = Quaternion.Euler(52f, -34f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Cfg.Hex("#FFF6E4");
            light.intensity = 1.12f;
            light.shadows = LightShadows.None;
            RenderSettings.sun = light;

            BuildGround(ctx.root);
            BuildDecor(ctx.root);
            BuildRivers(ctx.root);
            BuildBridges(ctx.root);

            // Camera.
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(parent, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Cfg.Hex("#6E99BF");
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 220f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 78f, -46f);
            camGo.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
            ctx.camera = cam;
            return ctx;
        }

        static void BuildGround(Transform root)
        {
            // Huge outer base so the world never ends in a void.
            Prims.AddMesh(root, "OuterBase", Prims.CubeMesh, new Vector3(0f, -0.38f, 0f), new Vector3(260f, 0.6f, 260f), Prims.Mat("#36543B", 0.05f, 0f), Quaternion.identity);

            var grassTex = MakeGrassTexture(128);
            var grassMat = Prims.CreateTexturedMat(Color.white, grassTex, new Vector2(20f, 20f), 0.05f);
            Prims.AddPlane(root, "Grass", new Vector3(0f, 0f, 0f), 88f, 88f, grassMat);

            // Hedge-like border framing the playable field.
            var hedge = Prims.Mat("#2A4631", 0.05f, 0f);
            var hedgeTop = Prims.Mat("#3B5F3E", 0.05f, 0f);
            float y = 0.38f;
            for (int s = -1; s <= 1; s += 2)
            {
                Prims.AddCube(root, "HedgeX", new Vector3(s * 44.5f, y, 0f), new Vector3(1.1f, 0.76f, 90.4f), hedge);
                Prims.AddCube(root, "HedgeZ", new Vector3(0f, y, s * 44.5f), new Vector3(90.4f, 0.76f, 1.1f), hedge);
                Prims.AddCube(root, "HedgeTopX", new Vector3(s * 44.5f, 0.79f, 0f), new Vector3(0.8f, 0.14f, 90.4f), hedgeTop);
                Prims.AddCube(root, "HedgeTopZ", new Vector3(0f, 0.79f, s * 44.5f), new Vector3(90.4f, 0.14f, 0.8f), hedgeTop);
                for (int t = -1; t <= 1; t += 2)
                {
                    Prims.AddCyl(root, "CornerPost", new Vector3(s * 44.5f, 1.1f, t * 44.5f), 1.05f, 2.2f, Prims.Mat(Stone, 0.08f, 0f));
                    Prims.AddCyl(root, "CornerCap", new Vector3(s * 44.5f, 2.3f, t * 44.5f), 1.25f, 0.24f, Prims.Mat(StoneDark, 0.08f, 0f));
                }
            }
        }

        static void BuildRivers(Transform root)
        {
            var rippleTex = MakeRippleTexture(64);
            var waterV = Prims.CreateTexturedMat(Cfg.Hex("#2B7FAF"), rippleTex, new Vector2(2.0f, 15f), 0.82f);
            var waterH = Prims.CreateTexturedMat(Cfg.Hex("#2B7FAF"), rippleTex, new Vector2(15f, 2.0f), 0.82f);

            // Vertical river, full length.
            Prims.AddPlane(root, "RiverVertical", new Vector3(0f, 0.035f, 0f), Cfg.RiverHalf * 2f, 90f, waterV);
            // Horizontal river split either side of the vertical one (no overlapping water planes).
            float segLen = 44.5f - Cfg.RiverHalf;
            float segX = Cfg.RiverHalf + segLen * 0.5f;
            Prims.AddPlane(root, "RiverHorizontalW", new Vector3(-segX, 0.035f, 0f), segLen, Cfg.RiverHalf * 2f, waterH);
            Prims.AddPlane(root, "RiverHorizontalE", new Vector3(segX, 0.035f, 0f), segLen, Cfg.RiverHalf * 2f, waterH);

            var bankMat = Prims.Mat(Bank, 0.08f, 0f);
            var foamMat = Prims.Mat(Foam, 0.35f, 0f);
            float bankOuter = Cfg.RiverHalf + 0.2f;
            float foamIn = Cfg.RiverHalf - 0.08f;
            for (int s = -1; s <= 1; s += 2)
            {
                Prims.AddCube(root, "BankVertical", new Vector3(s * bankOuter, 0.07f, 0f), new Vector3(0.4f, 0.15f, 90f), bankMat);
                Prims.AddCube(root, "FoamVertical", new Vector3(s * foamIn, 0.055f, 0f), new Vector3(0.16f, 0.05f, 90f), foamMat);
                // Horizontal curbs stop at the vertical river's curbs.
                float hx = bankOuter + Cfg.RiverHalf;
                float hLen = 90f - hx * 2f;
                Prims.AddCube(root, "BankHorizontal", new Vector3(s * hx, 0.07f, 0f), new Vector3(hLen, 0.15f, 0.4f), bankMat);
                Prims.AddCube(root, "FoamHorizontal", new Vector3(s * foamIn, 0.055f, 0f), new Vector3(hLen, 0.05f, 0.16f), foamMat);
            }

            var scroller = root.gameObject.AddComponent<WaterScroller>();
            scroller.Init(waterV, waterH);
        }

        static void BuildBridges(Transform root)
        {
            Vector3[] centers =
            {
                new Vector3(0f, 0f, Cfg.BridgeCenter), new Vector3(0f, 0f, -Cfg.BridgeCenter),
                new Vector3(Cfg.BridgeCenter, 0f, 0f), new Vector3(-Cfg.BridgeCenter, 0f, 0f)
            };
            for (int i = 0; i < centers.Length; i++) AddBridge(root, centers[i], i < 2);
        }

        static void AddBridge(Transform root, Vector3 worldCenter, bool alongX)
        {
            var bridge = new GameObject("Bridge");
            bridge.transform.SetParent(root, false);
            bridge.transform.position = worldCenter;
            if (!alongX) bridge.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Transform t = bridge.transform;

            // Local X runs across the river, local Z runs along the river (deck width).
            Prims.AddCube(t, "Deck", new Vector3(0f, 0.10f, 0f), new Vector3(11.7f, 0.16f, 5.4f), Prims.Mat("#6B482B", 0.08f, 0f));
            Prims.AddCube(t, "UnderBeam", new Vector3(0f, 0.015f, 0f), new Vector3(11.6f, 0.14f, 4.6f), Prims.Mat("#4A321F", 0.08f, 0f));

            var plankA = Prims.Mat("#B07C48", 0.12f, 0f);
            var plankB = Prims.Mat("#9B6A3A", 0.12f, 0f);
            const int planks = 18;
            float step = 11.2f / planks;
            for (int i = 0; i < planks; i++)
            {
                float x = -5.6f + step * (i + 0.5f);
                Prims.AddCube(t, "Plank", new Vector3(x, 0.187f, 0f), new Vector3(step - 0.06f, 0.035f, 5.25f), (i % 2 == 0) ? plankA : plankB);
            }

            var rail = Prims.Mat(WoodDark, 0.1f, 0f);
            var railLight = Prims.Mat("#8B5E36", 0.12f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s * 2.6f;
                Prims.AddCube(t, "RailTop", new Vector3(0f, 0.82f, z), new Vector3(11.4f, 0.14f, 0.16f), railLight);
                Prims.AddCube(t, "RailMid", new Vector3(0f, 0.5f, z), new Vector3(11.2f, 0.1f, 0.1f), rail);
                for (int p = 0; p <= 5; p++)
                {
                    float x = -5.4f + p * (10.8f / 5f);
                    Prims.AddCube(t, "RailPost", new Vector3(x, 0.48f, z), new Vector3(0.2f, 0.92f, 0.2f), rail);
                }
                // Stone abutments where the deck meets each bank.
                Prims.AddCube(t, "Abutment", new Vector3(s * 5.35f, 0.30f, 0f), new Vector3(0.75f, 0.6f, 5.6f), Prims.Mat(Stone, 0.06f, 0f));
            }
        }

        static void BuildDecor(Transform root)
        {
            var trunk = Prims.Mat("#5C422B", 0.05f, 0f);
            var leafA = Prims.Mat("#2F5D3A", 0.05f, 0f);
            var leafB = Prims.Mat("#3C7246", 0.05f, 0f);
            var leafC = Prims.Mat("#4C8553", 0.05f, 0f);
            var rock = Prims.Mat("#8A9097", 0.08f, 0f);
            var rockDark = Prims.Mat("#6E747B", 0.08f, 0f);
            var bush = Prims.Mat("#427549", 0.05f, 0f);

            // Decorations are laid out in the (+x,+z) quadrant and mirrored four ways, preserving perfect symmetry.
            Vector2[] trees =
            {
                new Vector2(7.6f, 7.6f), new Vector2(9.6f, 10.6f), new Vector2(37.0f, 8.4f), new Vector2(38.6f, 12.0f),
                new Vector2(38.2f, 37.8f), new Vector2(34.8f, 39.6f), new Vector2(8.6f, 36.0f), new Vector2(11.0f, 39.0f)
            };
            for (int q = 0; q < 4; q++)
            {
                float sx = (q == 0 || q == 3) ? 1f : -1f; // +x for NE/SE, -x for NW/SW
                float sz = (q == 0 || q == 1) ? 1f : -1f;
                for (int i = 0; i < trees.Length; i++)
                {
                    Vector3 p = new Vector3(trees[i].x * sx, 0f, trees[i].y * sz);
                    bool pine = ((i + q) % 3) == 0;
                    float scale = 0.9f + 0.08f * ((i * 7 + q * 3) % 4);
                    AddTree(root, p, scale, pine, trunk, pine ? leafA : leafB, pine ? leafB : leafC, leafC, i + q);
                }

                Vector2[] bushes =
                {
                    new Vector2(6.2f, 14.5f), new Vector2(14.2f, 6.0f), new Vector2(40.0f, 24.0f), new Vector2(24.0f, 40.0f),
                    new Vector2(16.0f, 8.6f), new Vector2(8.6f, 17.5f)
                };
                for (int i = 0; i < bushes.Length; i++)
                {
                    Vector3 p = new Vector3(bushes[i].x * sx, 0f, bushes[i].y * sz);
                    bool isRock = (i % 2 == 1);
                    if (isRock)
                    {
                        Prims.AddSphere(root, "Rock", p + new Vector3(0f, 0.22f, 0f), 0.72f, i % 4 == 1 ? rock : rockDark);
                        Prims.AddSphere(root, "RockSmall", p + new Vector3(0.42f, 0.14f, -0.18f), 0.42f, rockDark);
                    }
                    else
                    {
                        Prims.AddSphere(root, "Bush", p + new Vector3(0f, 0.28f, 0f), 0.8f, bush);
                        Prims.AddSphere(root, "BushSmall", p + new Vector3(-0.36f, 0.2f, 0.22f), 0.52f, leafC);
                    }
                }
            }

            // A landmark stone ring beside each start keeps empty quadrants looking intentional.
            for (int q = 0; q < 4; q++)
            {
                float sx = (q == 0 || q == 3) ? 1f : -1f;
                float sz = (q == 0 || q == 1) ? 1f : -1f;
                Vector3 c = new Vector3(11.5f * sx, 0f, 30.0f * sz);
                Prims.AddCyl(root, "Waystone", c + new Vector3(0f, 0.85f, 0f), 0.55f, 1.7f, Prims.Mat("#8E969D", 0.1f, 0f));
                Prims.AddSphere(root, "WaystoneGem", c + new Vector3(0f, 1.95f, 0f), 0.48f, Prims.Mat("#6FCBE0", 0.5f, 0f));
            }
        }

        static void AddTree(Transform root, Vector3 p, float scale, bool pine, Material trunk, Material leafA, Material leafB, Material leafC, int seed)
        {
            var go = new GameObject("Tree");
            go.transform.SetParent(root, false);
            go.transform.position = p;
            go.transform.localScale = Vector3.one * scale;
            go.transform.rotation = Quaternion.Euler(0f, (seed * 47) % 360, 0f);
            Transform t = go.transform;
            Prims.AddCyl(t, "Trunk", new Vector3(0f, 0.75f, 0f), 0.24f, 1.5f, trunk);
            if (pine)
            {
                Prims.AddPyramid(t, "PineLow", new Vector3(0f, 1.15f, 0f), 2.5f, 2.0f, leafA);
                Prims.AddPyramid(t, "PineMid", new Vector3(0f, 2.3f, 0f), 1.95f, 1.8f, leafB);
                Prims.AddPyramid(t, "PineTop", new Vector3(0f, 3.35f, 0f), 1.35f, 1.55f, leafC);
            }
            else
            {
                Prims.AddSphere(t, "CrownLow", new Vector3(0f, 2.35f, 0f), 2.4f, leafA);
                Prims.AddSphere(t, "CrownSideA", new Vector3(0.55f, 2.0f, 0.25f), 1.65f, leafB);
                Prims.AddSphere(t, "CrownSideB", new Vector3(-0.45f, 2.15f, -0.3f), 1.55f, leafC);
                Prims.AddSphere(t, "CrownTop", new Vector3(0.1f, 3.1f, 0f), 1.5f, leafB);
            }
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1274126177;
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static float ValueNoise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static Texture2D MakeGrassTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            Color a = Cfg.Hex("#4E7C47");
            Color b = Cfg.Hex("#6C9B58");
            Color c = Cfg.Hex("#7BA766");
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Tileable-ish mix of noises.
                    float n1 = ValueNoise(x * 0.09f, y * 0.09f, 11);
                    float n2 = ValueNoise(x * 0.24f + 5f, y * 0.24f + 9f, 23);
                    float blade = ValueNoise(x * 0.7f, y * 0.7f, 37);
                    float t = Mathf.Clamp01(n1 * 0.62f + n2 * 0.28f + blade * 0.18f);
                    Color col = Color.Lerp(a, b, t);
                    if (blade > 0.72f) col = Color.Lerp(col, c, 0.35f);
                    col.a = 1f;
                    px[y * size + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        static Texture2D MakeRippleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size * Mathf.PI * 2f;
                    float v = y / (float)size * Mathf.PI * 2f;
                    float w = Mathf.Sin(u * 2f + v * 3f) * 0.5f + 0.5f;
                    float w2 = Mathf.Sin(u * 3f - v * 5f + 1.7f) * 0.5f + 0.5f;
                    float streak = Mathf.Pow(Mathf.Clamp01(w * 0.65f + w2 * 0.45f), 3f);
                    float f = 0.82f + streak * 0.3f;
                    px[y * size + x] = new Color(f, f, f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}
