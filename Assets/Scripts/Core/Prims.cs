using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Riverhold
{
    /// <summary>Creates lightweight primitive-based art at runtime, sharing meshes and materials.</summary>
    public static class Prims
    {
        static Mesh cubeMesh, sphereMesh, cylinderMesh, capsuleMesh, planeMesh;
        static Mesh pyramidMesh, ringMesh;
        static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
        static Material baseOpaque;
        static Material baseTransparent;

        public static void Init()
        {
            MatCache.Clear();
            cubeMesh = ExtractMesh(PrimitiveType.Cube);
            sphereMesh = ExtractMesh(PrimitiveType.Sphere);
            cylinderMesh = ExtractMesh(PrimitiveType.Cylinder);
            capsuleMesh = ExtractMesh(PrimitiveType.Capsule);
            planeMesh = ExtractMesh(PrimitiveType.Plane);
            pyramidMesh = BuildPyramidMesh();
            ringMesh = BuildRingMesh();

            baseOpaque = Resources.Load<Material>("MatOpaque");
            baseTransparent = Resources.Load<Material>("MatTransparent");
            if (baseOpaque == null)
            {
                var sh = Shader.Find("Standard");
                baseOpaque = new Material(sh);
                baseOpaque.color = Color.white;
            }
            if (baseTransparent == null)
            {
                baseTransparent = CreateTransparentTemplate();
            }
        }

        static Mesh ExtractMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mf = go.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            Object.Destroy(go);
            return m;
        }

        static Material CreateTransparentTemplate()
        {
            var sh = Shader.Find("Standard");
            var m = new Material(sh);
            m.color = Color.white;
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            return m;
        }

        static Mesh BuildPyramidMesh()
        {
            var m = new Mesh();
            m.name = "Pyramid";
            m.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0f, 1f, 0f)
            };
            m.triangles = new[]
            {
                0, 4, 1,  1, 4, 2,  2, 4, 3,  3, 4, 0,
                0, 2, 1,  0, 3, 2
            };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildRingMesh()
        {
            const int seg = 48;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            float inner = 0.8f, outer = 1f;
            for (int i = 0; i <= seg; i++)
            {
                float a = (i / (float)seg) * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts.Add(new Vector3(c * inner, 0f, s * inner));
                verts.Add(new Vector3(c * outer, 0f, s * outer));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                // Clockwise winding when viewed from above so the top face is front-facing.
                tris.Add(a); tris.Add(c); tris.Add(d);
                tris.Add(a); tris.Add(d); tris.Add(b);
            }
            var m = new Mesh();
            m.name = "SelectionRing";
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            var normals = new Vector3[verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            m.normals = normals;
            m.RecalculateBounds();
            return m;
        }

        static string ColorKey(Color c, float smooth, float metal)
        {
            return ColorUtility.ToHtmlStringRGBA(c) + "|" + Mathf.RoundToInt(smooth * 100f) + "|" + Mathf.RoundToInt(metal * 100f);
        }

        public static Material Mat(Color color, float smoothness = 0.15f, float metallic = 0f)
        {
            if (baseOpaque == null) Init();
            string key = ColorKey(color, smoothness, metallic);
            Material m;
            if (MatCache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(baseOpaque);
            m.name = "M_" + key;
            m.color = color;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            MatCache[key] = m;
            return m;
        }

        public static Material Mat(string hex, float smoothness = 0.15f, float metallic = 0f)
        {
            return Mat(Cfg.Hex(hex), smoothness, metallic);
        }

        public static Material CreateTransparentMat(Color c)
        {
            if (baseTransparent == null) Init();
            var m = new Material(baseTransparent);
            m.color = c;
            return m;
        }

        public static Material CreateTexturedMat(Color tint, Texture2D tex, Vector2 tiling, float smoothness = 0.1f)
        {
            if (baseOpaque == null) Init();
            var m = new Material(baseOpaque);
            m.color = tint;
            m.mainTexture = tex;
            m.mainTextureScale = tiling;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static Transform AddPlane(Transform parent, string name, Vector3 localPos, float sizeX, float sizeZ, Material mat)
        {
            return AddMesh(parent, name, planeMesh, localPos, new Vector3(sizeX / 10f, 1f, sizeZ / 10f), mat, Quaternion.identity);
        }

        public static Mesh CubeMesh { get { return cubeMesh; } }
        public static Mesh SphereMesh { get { return sphereMesh; } }
        public static Mesh CylinderMesh { get { return cylinderMesh; } }
        public static Mesh CapsuleMesh { get { return capsuleMesh; } }

        public static Transform Add(Transform parent, string name, PrimitiveType prim, Vector3 localPos, Vector3 localScale, Material mat, Vector3? euler = null)
        {
            Mesh mesh;
            switch (prim)
            {
                case PrimitiveType.Sphere: mesh = sphereMesh; break;
                case PrimitiveType.Cylinder: mesh = cylinderMesh; break;
                case PrimitiveType.Capsule: mesh = capsuleMesh; break;
                default: mesh = cubeMesh; break;
            }
            return AddMesh(parent, name, mesh, localPos, localScale, mat, euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity);
        }

        public static Transform AddCube(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, Vector3? euler = null)
        {
            return AddMesh(parent, name, cubeMesh, localPos, size, mat, euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity);
        }

        public static Transform AddSphere(Transform parent, string name, Vector3 localPos, float diameter, Material mat)
        {
            return AddMesh(parent, name, sphereMesh, localPos, Vector3.one * diameter, mat, Quaternion.identity);
        }

        public static Transform AddCyl(Transform parent, string name, Vector3 localPos, float radius, float height, Material mat, Vector3? euler = null)
        {
            return AddMesh(parent, name, cylinderMesh, localPos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), mat, euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity);
        }

        public static Transform AddCapsule(Transform parent, string name, Vector3 localPos, float radius, float height, Material mat, Vector3? euler = null)
        {
            return AddMesh(parent, name, capsuleMesh, localPos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), mat, euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity);
        }

        public static Transform AddPyramid(Transform parent, string name, Vector3 basePos, float baseSize, float height, Material mat)
        {
            return AddMesh(parent, name, pyramidMesh, basePos, new Vector3(baseSize, height, baseSize), mat, Quaternion.identity);
        }

        public static Transform AddMesh(Transform parent, string name, Mesh mesh, Vector3 localPos, Vector3 localScale, Material mat, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        public static void SetMaterials(GameObject root, Material mat)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }

        public static GameObject CreateSelectionRing(Transform parent, float radius)
        {
            var go = new GameObject("SelectionRing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            go.transform.localScale = new Vector3(radius, 1f, radius);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ringMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat(Cfg.UiSelection, 0.2f, 0f);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        public static GameObject CreateSelectionBox(Transform parent, float half)
        {
            var root = new GameObject("SelectionBox");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            var mat = Mat(Cfg.UiSelection, 0.2f, 0f);
            float len = (half + 0.32f) * 2f;
            float th = 0.11f;
            float off = half + 0.32f;
            AddCube(root.transform, "N", new Vector3(0f, 0f, off), new Vector3(len, 0.04f, th), mat);
            AddCube(root.transform, "S", new Vector3(0f, 0f, -off), new Vector3(len, 0.04f, th), mat);
            AddCube(root.transform, "E", new Vector3(off, 0f, 0f), new Vector3(th, 0.04f, len), mat);
            AddCube(root.transform, "W", new Vector3(-off, 0f, 0f), new Vector3(th, 0.04f, len), mat);
            root.SetActive(false);
            return root;
        }
    }
}
