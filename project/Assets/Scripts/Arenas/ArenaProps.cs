// =============================================================================
//  Midnight Rush - ArenaProps.cs  (v0.3.0)
//  Mesh prosedural props (pinus, pohon, kaktus, semak, batu, tiang lampu, gantry
//  rambu hijau, gerbang tol, gedung, mesa, gunung jauh) + tekstur prosedural +
//  material bersama. Semua tanpa emisi (look siang/sore normal).
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.Arenas
{
    // ---------------------------------------------------------------- MESH BUILDER
    public class MeshBuilder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> tri = new List<int>();

        public int Vert(Vector3 p, Vector2 t) { v.Add(p); uv.Add(t); return v.Count - 1; }
        public void Quad(int a, int b, int c, int d) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }

        public void Box(Vector3 center, Vector3 size, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            Vector3[] n = { Vector3.forward, Vector3.back, Vector3.up, Vector3.down, Vector3.right, Vector3.left };
            foreach (var f in n)
            {
                Vector3 up = Mathf.Abs(f.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 rt = Vector3.Cross(f, up); // kanan menurut penonton di luar -> winding searah jarum jam (front face Unity)
                Vector3 c = Vector3.Scale(f, h);
                Vector3 r = Vector3.Scale(rt, h), u = Vector3.Scale(up, h);
                int a = Vert(center + rot * (c - r - u), new Vector2(0, 0));
                int b = Vert(center + rot * (c - r + u), new Vector2(0, 1));
                int cc = Vert(center + rot * (c + r + u), new Vector2(1, 1));
                int d = Vert(center + rot * (c + r - u), new Vector2(1, 0));
                Quad(a, b, cc, d);
            }
        }

        public void Cylinder(Vector3 bottom, float r0, float r1, float height, int seg, bool cap = true)
        {
            int start = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vert(bottom + d * r0, new Vector2(i / (float)seg, 0));
                Vert(bottom + d * r1 + Vector3.up * height, new Vector2(i / (float)seg, 1));
            }
            for (int i = 0; i < seg; i++) { int a = start + i * 2; Quad(a, a + 1, a + 3, a + 2); }
            if (cap && r1 > 0.001f)
            {
                int c = Vert(bottom + Vector3.up * height, new Vector2(0.5f, 0.5f));
                for (int i = 0; i < seg; i++) { tri.Add(c); tri.Add(start + (i + 1) * 2 + 1); tri.Add(start + i * 2 + 1); }
            }
        }

        public void Blob(Vector3 center, Vector3 radius, int seg, int rings, float noise, int seed)
        {
            int start = v.Count; var rnd = new System.Random(seed);
            for (int r = 0; r <= rings; r++)
            {
                float phi = r / (float)rings * Mathf.PI;
                for (int s = 0; s <= seg; s++)
                {
                    float th = s / (float)seg * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    float k = 1f + (s == seg ? 0f : ((float)rnd.NextDouble() - 0.5f) * noise);
                    Vert(center + Vector3.Scale(d, radius) * k, new Vector2(s / (float)seg, r / (float)rings));
                }
            }
            int w = seg + 1;
            for (int r = 0; r < rings; r++) for (int s = 0; s < seg; s++)
                { int a = start + r * w + s; Quad(a, a + 1, a + w + 1, a + w); }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
