using UnityEngine;

namespace Riverhold
{
    /// <summary>Small pooled-by-destruction visual effects built from cubes.</summary>
    public static class Fx
    {
        static readonly Color LightDebris = Cfg.Hex("#F3E9D2");

        public static void Burst(Vector3 pos, Color color, int count, float power)
        {
            var gm = GameManager.I;
            if (gm == null || gm.fxRoot == null) return;
            Color tinted = Color.Lerp(color, Color.white, 0.12f);
            Material mat = Prims.Mat(tinted, 0.2f, 0f);
            Material matLight = Prims.Mat(LightDebris, 0.15f, 0f);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FxBit");
                go.transform.SetParent(gm.fxRoot, false);
                float ang = Random.value * Mathf.PI * 2f;
                float sp = power * Random.Range(0.35f, 1f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * sp, Random.Range(0.6f, 1.3f) * power, Mathf.Sin(ang) * sp);
                bool light = Random.value < 0.28f;
                float s = Random.Range(0.12f, 0.26f);
                go.transform.position = pos + Random.insideUnitSphere * 0.25f;
                go.transform.localScale = Vector3.one * s;
                go.transform.rotation = Random.rotation;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetCubeMesh();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = light ? matLight : mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var p = go.AddComponent<FxParticle>();
                p.Init(vel, 9f, Random.Range(0.38f, 0.7f), s, Random.Range(2f, 6f));
            }
        }

        public static void Hit(Vector3 pos, Color color, int count = 3)
        {
            Burst(pos, color, count, 1.5f);
        }

        public static void Poof(Vector3 pos, Color color, int count = 10)
        {
            Burst(pos, color, count, 2.4f);
        }

        static Mesh cubeMesh;
        static Mesh GetCubeMesh()
        {
            if (cubeMesh == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh = go.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(go);
            }
            return cubeMesh;
        }
    }
}
