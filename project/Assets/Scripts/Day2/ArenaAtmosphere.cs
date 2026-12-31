// Midnight Rush Day 2 - suasana arena: kabut biru/ungu Jalan Tol, tint emas Pegunungan/Gurun,
// dan lapisan detail aspal + debu tepi jalan.
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.World
{
    public static class ArenaAtmosphere
    {
        // Menimpa nilai light.json. Return = warna kabut langit (a = kekuatan) untuk MRPano.
        public static Vector4 Tune(int arena, MRWorld.LightDef l)
        {
            switch (arena)
            {
                case 1: // Jalan Tol: langit lebih gelap, kabut jauh biru-ungu menyatukan gedung
                    l.skyExp *= 0.62f;
                    l.fog = new[] { 0.062f, 0.058f, 0.165f };
                    l.fogDensity = Mathf.Max(l.fogDensity, 0.0036f);
                    return new Vector4(0.070f, 0.055f, 0.180f, 0.72f);
                case 2: // Pegunungan: sore keemasan
                    Mul(l.sun, 1.14f, 1.00f, 0.80f);
                    Mul(l.ambSky, 1.08f, 1.00f, 0.90f);
                    Mul(l.ambGround, 1.12f, 1.00f, 0.86f);
                    Blend(l.fog, new Color(0.56f, 0.32f, 0.15f), 0.45f);
                    l.fogDensity = Mathf.Max(l.fogDensity, 0.0022f);
                    return new Vector4(0.72f, 0.40f, 0.17f, 0.34f);
                case 3: // Ngarai Gurun: hangat berdebu
                    Mul(l.sun, 1.16f, 0.99f, 0.76f);
                    Mul(l.ambSky, 1.10f, 0.98f, 0.86f);
                    Mul(l.ambGround, 1.15f, 1.00f, 0.84f);
                    Blend(l.fog, new Color(0.62f, 0.34f, 0.15f), 0.50f);
                    l.fogDensity = Mathf.Max(l.fogDensity, 0.0020f);
                    return new Vector4(0.70f, 0.38f, 0.17f, 0.36f);
                default:
                    return Vector4.zero;
            }
        }

        static void Mul(float[] c, float r, float g, float b)
        {
            if (c == null || c.Length < 3) return;
            c[0] *= r; c[1] *= g; c[2] *= b;
        }

        static void Blend(float[] c, Color to, float t)
        {
            if (c == null || c.Length < 3) return;
            c[0] = Mathf.Lerp(c[0], to.r, t); c[1] = Mathf.Lerp(c[1], to.g, t); c[2] = Mathf.Lerp(c[2], to.b, t);
        }

        // Pita transparan mengikuti spline, dipecah per potongan agar bisa di-cull.
        public static void BuildRoadDetail(Transform parent, Spline spline, float halfWidth, int arena)
        {
            if (arena != 2 && arena != 3) return;
            if (parent.Find("MR_DetailAspal") != null) return;
            var shader = Resources.Load<Shader>("MRShaders/MRRoadDetail");
            if (shader == null) { Debug.LogWarning("[MR_DAY2] shader MRRoadDetail tidak ada"); return; }
            var mat = new Material(shader) { name = "MR_RoadDetail_glow" };
            mat.SetFloat("_Half", halfWidth);
            mat.SetVector("_Dust", arena == 3 ? new Vector4(0.50f, 0.27f, 0.12f, 1f) : new Vector4(0.30f, 0.22f, 0.12f, 1f));
            mat.SetFloat("_DustAmount", arena == 3 ? 0.9f : 0.65f);

            var root = new GameObject("MR_DetailAspal").transform;
            root.SetParent(parent, false);
            const float step = 3f, chunk = 120f;
            float outer = halfWidth + 1.3f;
            for (float s0 = 0f; s0 < spline.Length; s0 += chunk)
            {
                float s1 = Mathf.Min(spline.Length, s0 + chunk);
                int rows = Mathf.Max(2, Mathf.CeilToInt((s1 - s0) / step) + 1);
                var v = new List<Vector3>(rows * 2); var uv = new List<Vector2>(rows * 2); var tri = new List<int>(rows * 6);
                for (int i = 0; i < rows; i++)
                {
                    float s = Mathf.Lerp(s0, s1, i / (float)(rows - 1));
                    spline.SampleAt(s, out var p, out var t, out _);
                    Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
                    p.y += 0.022f;
                    v.Add(p - r * outer); v.Add(p + r * outer);
                    uv.Add(new Vector2(-outer, s)); uv.Add(new Vector2(outer, s));
                    if (i == 0) continue;
                    int a = (i - 1) * 2;
                    tri.Add(a); tri.Add(a + 2); tri.Add(a + 1); tri.Add(a + 1); tri.Add(a + 2); tri.Add(a + 3);
                }
                var mesh = new Mesh { name = "DetailAspal" };
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                var go = new GameObject("DetailAspal");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }
    }
}
