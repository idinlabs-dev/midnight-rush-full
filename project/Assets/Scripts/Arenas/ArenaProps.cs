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

    // ---------------------------------------------------------------- PROP = beberapa mesh + kunci material
    public class Prop
    {
        public readonly List<(Mesh mesh, string mat)> parts = new List<(Mesh, string)>();
        public Prop Add(Mesh m, string mat) { parts.Add((m, mat)); return this; }
    }

    public static class ArenaProps
    {
        static readonly Dictionary<string, Prop> _props = new Dictionary<string, Prop>();
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();

        // ------------------------------------------------ MATERIAL BERSAMA (albedo PBR 0.04-0.85, emisi 0)
        public static Material Mat(string key)
        {
            if (_mats.TryGetValue(key, out var m) && m != null) return m;
            switch (key)
            {
                case "bark": m = MRUtil.NewLit(key, new Color(0.30f, 0.22f, 0.15f), 0.15f, 0f, Tex.Noise(64, new Color(0.9f, 0.9f, 0.9f), 0.25f, 11), new Vector2(1, 3)); break;
                case "pine": m = MRUtil.NewLit(key, new Color(0.13f, 0.24f, 0.13f), 0.12f, 0f, Tex.Noise(64, Color.white, 0.35f, 12)); break;
                case "leaf": m = MRUtil.NewLit(key, new Color(0.22f, 0.34f, 0.15f), 0.15f, 0f, Tex.Noise(64, Color.white, 0.35f, 13)); break;
                case "cactus": m = MRUtil.NewLit(key, new Color(0.25f, 0.38f, 0.20f), 0.25f); break;
                case "shrub": m = MRUtil.NewLit(key, new Color(0.45f, 0.40f, 0.25f), 0.1f, 0f, Tex.Noise(64, Color.white, 0.4f, 14)); break;
                case "rock": m = MRUtil.NewLit(key, new Color(0.45f, 0.43f, 0.40f), 0.18f, 0f, Tex.Noise(128, Color.white, 0.35f, 15), new Vector2(2, 2)); break;
                case "redrock": m = MRUtil.NewLit(key, Color.white, 0.15f, 0f, Tex.Bands(128, 16), new Vector2(1, 1)); break;
                case "steel": m = MRUtil.NewLit(key, new Color(0.65f, 0.66f, 0.68f), 0.6f, 0.9f); break;
                case "darksteel": m = MRUtil.NewLit(key, new Color(0.35f, 0.36f, 0.38f), 0.45f, 0.8f); break;
                case "concrete": m = MRUtil.NewLit(key, new Color(0.56f, 0.55f, 0.52f), 0.15f, 0f, Tex.Noise(128, Color.white, 0.18f, 16), new Vector2(1, 1)); break;
                case "signgreen": m = MRUtil.NewLit(key, Color.white, 0.35f, 0f, Tex.GreenSign(256, 128)); break;
                case "roofwhite": m = MRUtil.NewLit(key, new Color(0.80f, 0.80f, 0.78f), 0.35f); break;
                case "lamphead": m = MRUtil.NewLit(key, new Color(0.75f, 0.75f, 0.72f), 0.7f); break;
                case "mountain": m = MRUtil.NewLit(key, new Color(0.42f, 0.44f, 0.40f), 0.1f, 0f, Tex.Noise(128, Color.white, 0.3f, 17), new Vector2(4, 4)); break;
                default:
                    if (key.StartsWith("facade"))
                    {
                        int i = key.Length > 6 ? key[6] - '0' : 0;
                        Color[] pal = { new Color(0.62f, 0.60f, 0.56f), new Color(0.70f, 0.64f, 0.52f), new Color(0.56f, 0.38f, 0.30f), new Color(0.50f, 0.52f, 0.55f) };
                        m = MRUtil.NewLit(key, Color.white, 1f, 0.05f, Tex.Facade(128, pal[Mathf.Clamp(i, 0, 3)], 20 + i));
                        if (m.HasProperty("_SmoothnessTextureChannel")) { m.SetFloat("_SmoothnessTextureChannel", 1f); m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); }
                    }
                    else m = MRUtil.NewLit(key, new Color(0.5f, 0.5f, 0.5f), 0.3f);
                    break;
            }
            _mats[key] = m; return m;
        }

        // ------------------------------------------------ PROPS
        public static Prop Get(string key)
        {
            if (_props.TryGetValue(key, out var p)) return p;
            p = new Prop();
            switch (key)
            {
                case "pine":
                {
                    var t = new MeshBuilder(); t.Cylinder(Vector3.zero, 0.25f, 0.15f, 3f, 6);
                    var f = new MeshBuilder();
                    f.Cylinder(new Vector3(0, 1.8f, 0), 2.4f, 0f, 4.0f, 8, false);
                    f.Cylinder(new Vector3(0, 4.0f, 0), 1.9f, 0f, 3.6f, 8, false);
                    f.Cylinder(new Vector3(0, 6.2f, 0), 1.3f, 0f, 3.0f, 8, false);
                    p.Add(t.ToMesh("pine_trunk"), "bark").Add(f.ToMesh("pine_leaf"), "pine"); break;
                }
                case "tree":
                {
                    var t = new MeshBuilder(); t.Cylinder(Vector3.zero, 0.22f, 0.16f, 2.6f, 6);
                    var f = new MeshBuilder();
                    f.Blob(new Vector3(0, 3.6f, 0), new Vector3(2.2f, 1.8f, 2.2f), 8, 6, 0.25f, 3);
                    f.Blob(new Vector3(0.9f, 4.4f, 0.4f), new Vector3(1.4f, 1.2f, 1.4f), 7, 5, 0.25f, 4);
                    p.Add(t.ToMesh("tree_trunk"), "bark").Add(f.ToMesh("tree_leaf"), "leaf"); break;
                }
                case "cactus":
                {
                    var b = new MeshBuilder();
                    b.Cylinder(Vector3.zero, 0.32f, 0.28f, 4.2f, 8);
                    b.Cylinder(new Vector3(0.6f, 1.6f, 0), 0.2f, 0.18f, 1.6f, 6);
                    b.Box(new Vector3(0.3f, 1.6f, 0), new Vector3(0.65f, 0.3f, 0.3f), Quaternion.identity);
                    b.Cylinder(new Vector3(-0.55f, 2.2f, 0), 0.18f, 0.16f, 1.3f, 6);
                    b.Box(new Vector3(-0.28f, 2.2f, 0), new Vector3(0.6f, 0.28f, 0.28f), Quaternion.identity);
                    p.Add(b.ToMesh("cactus"), "cactus"); break;
                }
                case "shrub": { var b = new MeshBuilder(); b.Blob(new Vector3(0, 0.35f, 0), new Vector3(0.9f, 0.5f, 0.9f), 7, 4, 0.5f, 7); p.Add(b.ToMesh("shrub"), "shrub"); break; }
                case "rock": { var b = new MeshBuilder(); b.Blob(new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.1f, 1.3f), 8, 5, 0.45f, 9); p.Add(b.ToMesh("rock"), "rock"); break; }
                case "redrock": { var b = new MeshBuilder(); b.Blob(new Vector3(0, 0.8f, 0), new Vector3(2.0f, 1.4f, 1.6f), 8, 5, 0.5f, 10); p.Add(b.ToMesh("redrock"), "redrock"); break; }
                case "lamp":
                {
                    var b = new MeshBuilder();
                    b.Cylinder(Vector3.zero, 0.14f, 0.09f, 9f, 8);
                    b.Box(new Vector3(-1.1f, 8.9f, 0), new Vector3(2.2f, 0.12f, 0.12f), Quaternion.identity);
                    var h = new MeshBuilder(); h.Box(new Vector3(-2.1f, 8.8f, 0), new Vector3(0.7f, 0.18f, 0.32f), Quaternion.identity);
                    p.Add(b.ToMesh("lamp_pole"), "darksteel").Add(h.ToMesh("lamp_head"), "lamphead"); break;
                }
                default: break; // gantry/gerbang/gedung dibuat per ukuran lewat fungsi di bawah
            }
            _props[key] = p; return p;
        }

        // Gantry rambu hijau melintang jalan. Lokal: X = melintang (kanan), Z = arah trek. width = lebar total.
        public static Prop Gantry(float width, float clearance)
        {
            var steel = new MeshBuilder(); float hw = width * 0.5f;
            steel.Box(new Vector3(-hw, clearance * 0.5f + 0.5f, 0), new Vector3(0.4f, clearance + 1f, 0.4f), Quaternion.identity);
            steel.Box(new Vector3(hw, clearance * 0.5f + 0.5f, 0), new Vector3(0.4f, clearance + 1f, 0.4f), Quaternion.identity);
            steel.Box(new Vector3(0, clearance + 0.8f, 0), new Vector3(width, 0.35f, 0.35f), Quaternion.identity);
            var sign = new MeshBuilder();
            sign.Box(new Vector3(-hw * 0.35f, clearance + 1.9f, -0.25f), new Vector3(width * 0.32f, 1.9f, 0.12f), Quaternion.identity);
            sign.Box(new Vector3(hw * 0.35f, clearance + 1.9f, -0.25f), new Vector3(width * 0.32f, 1.9f, 0.12f), Quaternion.identity);
            return new Prop().Add(steel.ToMesh("gantry_steel"), "darksteel").Add(sign.ToMesh("gantry_sign"), "signgreen");
        }

        // Kanopi gerbang tol: atap putih + tiang beton di luar badan jalan (tidak ada bilik di lajur balap).
        public static Prop TollCanopy(float width, float clearance)
        {
            var roof = new MeshBuilder(); float hw = width * 0.5f;
            roof.Box(new Vector3(0, clearance + 0.6f, 0), new Vector3(width + 4f, 1.2f, 14f), Quaternion.identity);
            var conc = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
                for (int k = -1; k <= 1; k += 2)
                    conc.Box(new Vector3(s * (hw + 1.2f), clearance * 0.5f, k * 5f), new Vector3(0.9f, clearance, 0.9f), Quaternion.identity);
            conc.Box(new Vector3(-(hw + 3.2f), 1.4f, 0), new Vector3(2.4f, 2.8f, 3.5f), Quaternion.identity); // bilik di luar bahu
            conc.Box(new Vector3(hw + 3.2f, 1.4f, 0), new Vector3(2.4f, 2.8f, 3.5f), Quaternion.identity);
            return new Prop().Add(roof.ToMesh("toll_roof"), "roofwhite").Add(conc.ToMesh("toll_pillars"), "concrete");
        }

        public static Prop Building(Vector3 size, int facade)
        {
            var b = new MeshBuilder();
            // box dengan UV skala dunia supaya jendela tidak melar
            Vector3 h = size * 0.5f; float sc = 1f / 12f;
            AddFace(b, new Vector3(0, h.y, h.z), Vector3.left * size.x, Vector3.up * size.y, sc);
            AddFace(b, new Vector3(0, h.y, -h.z), Vector3.right * size.x, Vector3.up * size.y, sc);
            AddFace(b, new Vector3(h.x, h.y, 0), Vector3.forward * size.z, Vector3.up * size.y, sc);
            AddFace(b, new Vector3(-h.x, h.y, 0), Vector3.back * size.z, Vector3.up * size.y, sc);
            var roof = new MeshBuilder(); roof.Box(new Vector3(0, size.y + 0.3f, 0), new Vector3(size.x, 0.6f, size.z), Quaternion.identity);
            return new Prop().Add(b.ToMesh("bld"), "facade" + facade).Add(roof.ToMesh("bld_roof"), "concrete");
        }
        static void AddFace(MeshBuilder b, Vector3 center, Vector3 across, Vector3 up, float sc)
        {
            Vector3 o = center - across * 0.5f - up * 0.5f;
            float u = across.magnitude * sc, vv = up.magnitude * sc;
            int a = b.Vert(o, new Vector2(0, 0)), c = b.Vert(o + up, new Vector2(0, vv)), d = b.Vert(o + up + across, new Vector2(u, vv)), e = b.Vert(o + across, new Vector2(u, 0));
            b.Quad(a, c, d, e);
        }

        public static Prop Mesa(float radius, float height, int seed, string mat)
        {
            var b = new MeshBuilder(); var rnd = new System.Random(seed); int seg = 12;
            var rs = new float[seg]; for (int i = 0; i < seg; i++) rs[i] = radius * (0.75f + (float)rnd.NextDouble() * 0.5f);
            int s0 = b.v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f; float r = rs[i % seg]; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                b.Vert(d * r * 1.15f, new Vector2(i / (float)seg * 4f, 0));
                b.Vert(d * r + Vector3.up * height, new Vector2(i / (float)seg * 4f, height / 40f));
            }
            for (int i = 0; i < seg; i++) { int a = s0 + i * 2; b.Quad(a, a + 1, a + 3, a + 2); }
            int c = b.Vert(Vector3.up * height, new Vector2(0.5f, height / 40f));
            for (int i = 0; i < seg; i++) { b.tri.Add(c); b.tri.Add(s0 + (i + 1) * 2 + 1); b.tri.Add(s0 + i * 2 + 1); }
            return new Prop().Add(b.ToMesh("mesa"), mat);
        }

        public static Prop FarMountain(float radius, float height, int seed)
        {
            var b = new MeshBuilder(); var rnd = new System.Random(seed); int seg = 10;
            int s0 = b.v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f; float r = radius * (0.8f + (float)rnd.NextDouble() * 0.4f * (i == seg ? 0 : 1));
                b.Vert(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector2(i / (float)seg * 3f, 0));
            }
            int top = b.Vert(new Vector3(radius * 0.1f, height, -radius * 0.05f), new Vector2(1.5f, 3f));
            for (int i = 0; i < seg; i++) { b.tri.Add(top); b.tri.Add(s0 + i + 1); b.tri.Add(s0 + i); }
            return new Prop().Add(b.ToMesh("far_mtn"), "mountain");
        }
    }

    // ---------------------------------------------------------------- TEKSTUR PROSEDURAL
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        static Texture2D New(string key, int w, int h, bool repeat = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "MR_" + key, wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            _cache[key] = t; return t;
        }

        // Grain netral (rata-rata ~0.8) dikalikan _BaseColor
        public static Texture2D Noise(int s, Color tint, float amount, int seed)
        {
            string key = $"noise{s}_{seed}_{amount}"; if (_cache.TryGetValue(key, out var c) && c) return c;
            var t = New(key, s, s); var px = new Color32[s * s]; var rnd = new System.Random(seed);
            float ox = seed * 13.1f, oy = seed * 7.7f;
            for (int i = 0; i < px.Length; i++)
            {
                int x = i % s, y = i / s;
                float n = Mathf.PerlinNoise(ox + x * 0.06f, oy + y * 0.06f) * 0.55f + Mathf.PerlinNoise(ox + x * 0.25f, oy + y * 0.25f) * 0.3f + (float)rnd.NextDouble() * 0.15f;
                float v = Mathf.Clamp01(0.82f + (n - 0.5f) * amount * 2f);
                px[i] = new Color(v * tint.r, v * tint.g, v * tint.b, 1f);
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        // Aspal: grain + retakan halus + tambalan; dikali _BaseColor
        public static Texture2D Asphalt(int s, int seed)
        {
            string key = $"asphalt{s}_{seed}"; if (_cache.TryGetValue(key, out var c) && c) return c;
            var t = New(key, s, s); var px = new Color32[s * s]; var rnd = new System.Random(seed);
            for (int i = 0; i < px.Length; i++)
            {
                int x = i % s, y = i / s;
                float n = 0.85f + (Mathf.PerlinNoise(x * 0.03f + seed, y * 0.03f) - 0.5f) * 0.18f + ((float)rnd.NextDouble() - 0.5f) * 0.22f;
                if (rnd.NextDouble() < 0.015) n += 0.25f;              // kerikil terang
                float patch = Mathf.PerlinNoise(x * 0.012f + 50, y * 0.012f + 50);
                if (patch > 0.68f) n *= 0.88f;                         // tambalan lebih gelap
                byte b = (byte)Mathf.Clamp(n * 255f, 0, 255);
                px[i] = new Color32(b, b, b, 255);
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        // Lapisan batu ngarai merah-oranye; v = ketinggian
        public static Texture2D Bands(int s, int seed)
        {
            string key = $"bands{s}_{seed}"; if (_cache.TryGetValue(key, out var c) && c) return c;
            var t = New(key, s, s); var px = new Color[s * s];
            Color[] pal = { new Color(0.62f, 0.30f, 0.16f), new Color(0.72f, 0.42f, 0.22f), new Color(0.55f, 0.26f, 0.15f), new Color(0.78f, 0.55f, 0.34f), new Color(0.66f, 0.36f, 0.20f) };
            for (int y = 0; y < s; y++)
            {
                float bandF = y / (float)s * 9f + Mathf.PerlinNoise(seed, y * 0.08f) * 1.5f;
                Color bc = pal[Mathf.FloorToInt(bandF) % pal.Length];
                for (int x = 0; x < s; x++)
                {
                    float n = 0.88f + (Mathf.PerlinNoise(x * 0.09f + seed, y * 0.3f) - 0.5f) * 0.25f;
                    px[y * s + x] = new Color(bc.r * n, bc.g * n, bc.b * n, 1f);
                }
            }
            t.SetPixels(px); t.Apply(true, true); return t;
        }

        // Fasad: dinding + grid jendela kaca (alpha = smoothness: kaca 0.92, dinding 0.2)
        public static Texture2D Facade(int s, Color wall, int seed)
        {
            string key = $"facade{s}_{seed}"; if (_cache.TryGetValue(key, out var c) && c) return c;
            var t = New(key, s, s); var px = new Color[s * s]; var rnd = new System.Random(seed);
            Color glass = new Color(0.10f, 0.13f, 0.17f);
            int cells = 4, cell = s / cells;
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                int cx = x % cell, cy = y % cell;
                bool win = cx > cell * 0.15f && cx < cell * 0.85f && cy > cell * 0.22f && cy < cell * 0.88f;
                float n = 0.92f + (Mathf.PerlinNoise(x * 0.1f + seed, y * 0.1f) - 0.5f) * 0.12f;
                Color col = win ? glass * (0.9f + 0.2f * (float)((x / cell + y / cell * 3 + seed) % 3) / 2f) : wall * n;
                col.a = win ? 0.92f : 0.2f;
                px[y * s + x] = col;
            }
            t.SetPixels(px); t.Apply(true, true); return t;
        }

        public static Texture2D GreenSign(int w, int h)
        {
            string key = $"sign{w}"; if (_cache.TryGetValue(key, out var c) && c) return c;
            var t = New(key, w, h, false); var px = new Color[w * h];
            Color g = new Color(0.05f, 0.38f, 0.18f), wht = new Color(0.85f, 0.85f, 0.85f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                bool border = x < 6 || x > w - 7 || y < 6 || y > h - 7;
                bool line = (y > h * 0.55f && y < h * 0.62f && x > w * 0.12f && x < w * 0.7f) || (y > h * 0.32f && y < h * 0.39f && x > w * 0.12f && x < w * 0.55f);
                bool arrow = x > w * 0.78f && x < w * 0.86f && y > h * 0.25f && y < h * 0.75f;
                px[y * w + x] = (border || line || arrow) ? wht : g;
            }
            t.SetPixels(px); t.Apply(true, true); return t;
        }

        public static Texture2D Checker(int s)
        {
            string key = $"checker{s}"; if (_cache.TryGetValue(key, out var c) && c) return c;
            var t = New(key, s, s); t.filterMode = FilterMode.Point; var px = new Color[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) px[y * s + x] = ((x / (s / 8) + y / (s / 8)) % 2 == 0) ? new Color(0.82f, 0.82f, 0.82f) : new Color(0.05f, 0.05f, 0.05f);
            t.SetPixels(px); t.Apply(true, true); return t;
        }

        public static Texture2D Gradient(Color top, Color bottom, int w = 64, int h = 64)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float k = y / (float)(h - 1);
                Color c = k > 0.42f ? Color.Lerp(Color.Lerp(top, Color.white, 0.25f), top, (k - 0.42f) / 0.58f) : Color.Lerp(bottom * 0.7f, bottom, k / 0.42f);
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            t.SetPixels(px); t.Apply(); return t;
        }
    }
}
