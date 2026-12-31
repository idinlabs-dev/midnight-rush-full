// =============================================================================
//  Midnight Rush v0.6.0 - CikampekGeo: geometri dunia arena Cikampek-Purwakarta.
//  Murni data (titik, warna, segitiga) tanpa GameObject, supaya bisa diuji di luar
//  Unity. Dipasang ke scene oleh ArenaCikampekPurwakarta.Build.
//  Warna: per-vertex (shader MRLife). Alpha 255 = menyala (lampu).
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MidnightRush.Arenas
{
    public class CkMesh
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Color32> c = new List<Color32>();
        public readonly List<int> t = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 d, Color32 col)
        {
            int n = v.Count;
            v.Add(a); v.Add(b); v.Add(d); c.Add(col); c.Add(col); c.Add(col);
            t.Add(n); t.Add(n + 1); t.Add(n + 2);
        }
        // urutan a-b-c-d searah jarum jam dilihat dari muka depan
        public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color32 col) { Tri(a, b, cc, col); Tri(a, cc, d, col); }
    }

    public class CikampekGeo
    {
        public const float HalfWidth = 6f, Shoulder = 1.5f, Edge = HalfWidth + Shoulder;
        const float Cell = 150f, GroundY = -0.12f;

        public readonly Dictionary<long, CkMesh> Aspal = new Dictionary<long, CkMesh>();
        public readonly Dictionary<long, CkMesh> Warna = new Dictionary<long, CkMesh>();
        public int ObjekTerpasang, Rumah, Pohon;

        readonly Vector3[] pts;
        readonly float[] cum;
        readonly float length;
        readonly System.Random rng = new System.Random(1945);
        readonly List<Vector3> solid = new List<Vector3>(); // x, z, radius

        static Color32 K(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 0);
        static Color32 Nyala(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
        static readonly Color32 Putih = K(225, 225, 215), Kuning = K(235, 180, 30), Beton = K(150, 148, 140),
            Gelap = K(55, 58, 64), Kayu = K(110, 78, 50), HijauPapan = K(14, 112, 70), Merah = K(190, 40, 35);
        static readonly Color32[] Dinding = { K(232, 220, 196), K(214, 232, 220), K(240, 205, 160), K(196, 215, 236), K(236, 236, 228), K(228, 188, 170) };
        static readonly Color32[] Atap = { K(168, 66, 42), K(140, 52, 36), K(110, 70, 55), K(60, 96, 120), K(150, 90, 50) };
        static readonly Color32[] Terpal = { K(30, 100, 190), K(200, 45, 40), K(240, 150, 30), K(30, 140, 90) };
        static readonly Color32[] Daun = { K(46, 112, 46), K(60, 132, 50), K(36, 96, 52), K(84, 140, 44) };
        static readonly Color32[] Sawah = { K(104, 150, 52), K(128, 168, 58), K(86, 132, 48), K(158, 166, 70), K(96, 126, 62), K(150, 128, 82) };

        float Acak(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        T Pilih<T>(T[] a) => a[rng.Next(a.Length)];

        CkMesh At(Dictionary<long, CkMesh> d, Vector3 p)
        {
            long key = (long)Mathf.FloorToInt(p.x / Cell) * 100000L + Mathf.FloorToInt(p.z / Cell);
            CkMesh m;
            if (!d.TryGetValue(key, out m)) d[key] = m = new CkMesh();
            return m;
        }

        CikampekGeo(Vector3[] points)
        {
            pts = points;
            cum = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
            length = cum[pts.Length - 1] + Vector3.Distance(pts[pts.Length - 1], pts[0]);
        }

        // posisi, arah maju (datar), kanan pada jarak d
        public void Frame(float d, out Vector3 p, out Vector3 f, out Vector3 r)
        {
            d %= length; if (d < 0) d += length;
            int lo = 0, hi = pts.Length - 1;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (cum[m] <= d) lo = m; else hi = m - 1; }
            int j = (lo + 1) % pts.Length;
            float seg = (j == 0 ? length : cum[j]) - cum[lo];
            p = Vector3.Lerp(pts[lo], pts[j], seg > 0.001f ? (d - cum[lo]) / seg : 0f);
            Vector3 t = pts[(lo + 3) % pts.Length] - pts[(lo - 2 + pts.Length) % pts.Length];
            f = new Vector3(t.x, 0f, t.z).normalized;
            r = new Vector3(f.z, 0f, -f.x);
        }

        float JarakJalan(Vector3 q)
        {
            float best = float.MaxValue;
            for (int i = 0; i < pts.Length; i += 2)
            {
                float dx = pts[i].x - q.x, dz = pts[i].z - q.z, d = dx * dx + dz * dz;
                if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }

        bool Kosong(Vector3 q, float rad)
        {
            if (JarakJalan(q) < Edge + 1.4f + rad) return false;
            foreach (var s in solid)
            {
                float dx = s.x - q.x, dz = s.y - q.z, m = s.z + rad;
                if (dx * dx + dz * dz < m * m) return false;
            }
            return true;
        }

        // ------------------------------------------------------------ bentuk dasar
        void Kotak(CkMesh m, Vector3 alas, Vector3 r, Vector3 f, float w, float h, float l, Color32 col)
        {
            Vector3 x = r * (w * 0.5f), z = f * (l * 0.5f), y = Vector3.up * h;
            Vector3 a = alas - x - z, b = alas + x - z, c = alas + x + z, d = alas - x + z;
            m.Quad(a + y, d + y, c + y, b + y, col);
            m.Quad(a, a + y, b + y, b, col); m.Quad(b, b + y, c + y, c, col);
            m.Quad(c, c + y, d + y, d, col); m.Quad(d, d + y, a + y, a, col);
        }

        void Kerucut(CkMesh m, Vector3 alas, float rad, float h, int sisi, Color32 col)
        {
            Vector3 top = alas + Vector3.up * h;
            for (int i = 0; i < sisi; i++)
            {
                float a = i * Mathf.PI * 2f / sisi, b = (i + 1) * Mathf.PI * 2f / sisi;
                m.Tri(alas + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * rad, alas + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad, top, col);
            }
        }

        void PohonRindang(Vector3 q)
        {
            var m = At(Warna, q);
            float h = Acak(2f, 3.2f), s = Acak(1.6f, 2.8f);
            Kotak(m, q, Vector3.right, Vector3.forward, 0.35f, h, 0.35f, Kayu);
            var col = Pilih(Daun);
            Vector3 c = q + Vector3.up * (h + s * 0.5f);
            Vector3[] e = { c + Vector3.right * s, c + Vector3.forward * s, c - Vector3.right * s, c - Vector3.forward * s };
            for (int i = 0; i < 4; i++)
            {
                m.Tri(e[i], c + Vector3.up * s, e[(i + 1) % 4], col);
                m.Tri(e[(i + 1) % 4], c - Vector3.up * s * 0.8f, e[i], col);
            }
            Pohon++;
        }

        void Kelapa(Vector3 q)
        {
            var m = At(Warna, q);
            float h = Acak(6f, 9f);
            var miring = new Vector3(Acak(-0.8f, 0.8f), 0, Acak(-0.8f, 0.8f));
            Vector3 top = q + Vector3.up * h + miring;
            m.Quad(q - Vector3.right * 0.22f, top - Vector3.right * 0.12f, top + Vector3.right * 0.12f, q + Vector3.right * 0.22f, Kayu);
            m.Quad(q - Vector3.forward * 0.22f, top - Vector3.forward * 0.12f, top + Vector3.forward * 0.12f, q + Vector3.forward * 0.22f, Kayu);
            var col = Pilih(Daun);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var side = new Vector3(-dir.z, 0, dir.x) * 0.6f;
                Vector3 mid = top + dir * 1.7f + Vector3.up * 0.4f;
                m.Tri(top, mid + side, mid - side, col);
                m.Tri(mid + side, top + dir * 3.4f - Vector3.up * 0.8f, mid - side, col);
            }
            Pohon++;
        }

        void RumahWarung(Vector3 q, Vector3 r, Vector3 f, float side, bool warung)
        {
            var m = At(Warna, q);
            float w = Acak(4.5f, 6f), l = Acak(4.5f, 7f), h = Acak(2.8f, 3.6f);
            var wall = Pilih(Dinding); var roof = Pilih(Atap);
            Kotak(m, q, r, f, w, h, l, wall);
            // atap pelana, bubungan sejajar jalan
            Vector3 x = r * (w * 0.5f + 0.4f), z = f * (l * 0.5f + 0.4f), y = Vector3.up * h, top = q + Vector3.up * (h + 1.7f);
            m.Quad(q - x - z + y, top - z, top + z, q - x + z + y, roof);
            m.Quad(q + x + z + y, top + z, top - z, q + x - z + y, roof);
            m.Tri(q - x - z + y, q + x - z + y, top - z, wall);
            m.Tri(q + x + z + y, q - x + z + y, top + z, wall);
            // muka menghadap jalan: pintu, jendela, terpal warung
            Vector3 muka = q - r * (side * (w * 0.5f + 0.03f));
            Kotak(m, muka, r, f, 0.05f, 2.1f, 1f, Gelap);
            Kotak(m, muka + f * (l * 0.28f) + Vector3.up * 1f, r, f, 0.05f, 1f, 1.2f, Nyala(150, 190, 215));
            if (warung)
            {
                var t = Pilih(Terpal);
                Vector3 a = muka - f * (l * 0.45f) + Vector3.up * 2.6f, b = muka + f * (l * 0.45f) + Vector3.up * 2.6f;
                Vector3 o = -r * (side * 1.2f) - Vector3.up * 0.45f;
                m.Quad(a, b, b + o, a + o, t);
            }
            Rumah++;
        }

        void Lampu(float d, float side)
        {
            Vector3 p, f, r; Frame(d, out p, out f, out r);
            Vector3 q = p + r * (side * (Edge + 0.9f));
            if (JarakJalan(q) < Edge + 0.5f) return;
            var m = At(Warna, q);
            Kotak(m, q, r, f, 0.16f, 6.5f, 0.16f, Gelap);
            Kotak(m, q - r * (side * 0.8f) + Vector3.up * 6.4f, r, f, 1.7f, 0.1f, 0.1f, Gelap);
            Kotak(m, q - r * (side * 1.6f) + Vector3.up * 6.22f, r, f, 0.55f, 0.18f, 0.35f, Nyala(255, 214, 150));
        }

        // ------------------------------------------------------------ jalan
        void Pita(CkMesh m, float d0, float d1, float x0, float x1, float lift, Color32 col)
        {
            Vector3 p0, f0, r0, p1, f1, r1;
            Frame(d0, out p0, out f0, out r0); Frame(d1, out p1, out f1, out r1);
            Vector3 y = Vector3.up * lift;
            m.Quad(p0 + r0 * x0 + y, p1 + r1 * x0 + y, p1 + r1 * x1 + y, p0 + r0 * x1 + y, col);
        }

        void Jalan(float tolMulai, float tolSelesai)
        {
            const float step = 3f;
            int n = Mathf.CeilToInt(length / step);
            float s = length / n;
            for (int i = 0; i < n; i++)
            {
                float a = i * s, b = (i + 1) * s;
                bool tol = a >= tolMulai && a < tolSelesai;
                Vector3 p, f, r; Frame(a, out p, out f, out r);
                var m = At(Warna, p);
                Pita(At(Aspal, p), a, b, -HalfWidth, 0f, 0.02f, Gelap);
                Pita(At(Aspal, p), a, b, 0f, HalfWidth, 0.02f, Gelap);
                var bahu = tol ? K(105, 104, 100) : K(165, 140, 112);
                Pita(m, a, b, -Edge, -HalfWidth, 0.015f, bahu);
                Pita(m, a, b, HalfWidth, Edge, 0.015f, bahu);
                Pita(m, a, b, -HalfWidth + 0.15f, -HalfWidth + 0.35f, 0.035f, Putih);
                Pita(m, a, b, HalfWidth - 0.35f, HalfWidth - 0.15f, 0.035f, Putih);
                if (tol)
                {
                    if (i % 4 < 2) { Pita(m, a, b, -2.1f, -1.93f, 0.035f, Putih); Pita(m, a, b, 1.93f, 2.1f, 0.035f, Putih); }
                }
                else
                {
                    Pita(m, a, b, -0.24f, -0.08f, 0.035f, Kuning);
                    Pita(m, a, b, 0.08f, 0.24f, 0.035f, Kuning);
                }
                Vector3 q, g, t; Frame(b, out q, out g, out t);
                bool layang = p.y > 0.25f || q.y > 0.25f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 e0 = p + r * (side * Edge), e1 = q + t * (side * Edge);
                    if (layang)
                    {
                        m.Quad(e0, e1, new Vector3(e1.x, GroundY, e1.z), new Vector3(e0.x, GroundY, e0.z), Beton);
                        m.Quad(e0 + Vector3.up * 0.9f, e1 + Vector3.up * 0.9f, e1, e0, i % 2 == 0 ? Merah : Putih);
                    }
                    else if (tol)
                    {
                        // pembatas beton
                        m.Quad(e0 + Vector3.up * 0.75f, e1 + Vector3.up * 0.75f, e1, e0, Beton);
                        Vector3 o0 = r * (side * 0.3f), o1 = t * (side * 0.3f);
                        m.Quad(e0 + Vector3.up * 0.75f, e0 + o0 + Vector3.up * 0.75f, e1 + o1 + Vector3.up * 0.75f, e1 + Vector3.up * 0.75f, Putih);
                    }
                    else Pita(m, a, b, side < 0 ? -Edge - 0.35f : Edge, side < 0 ? -Edge : Edge + 0.35f, 0.14f, i % 2 == 0 ? Putih : Gelap);
                }
            }
        }

        // ------------------------------------------------------------ papan nama (huruf balok 5x7)
        static readonly Dictionary<char, string> Huruf = new Dictionary<char, string>
        {
            {'A',"0E11111F111111"},{'B',"1E11111E11111E"},{'C',"0E11101010110E"},{'D',"1E11111111111E"},{'E',"1F10101E10101F"},
            {'F',"1F10101E101010"},{'G',"0E11101713110F"},{'H',"1111111F111111"},{'I',"0E04040404040E"},{'J',"0702020202120C"},
            {'K',"11121418141211"},{'L',"1010101010101F"},{'M',"111B1515111111"},{'N',"11191513111111"},{'O',"0E11111111110E"},
            {'P',"1E11111E101010"},{'R',"1E11111E141211"},{'S',"0F10100E01011E"},{'T',"1F040404040404"},{'U',"1111111111110E"},{'V',"11111111110A04"},
            {'W',"1111111515150A"},{'Y',"11110A04040404"}
        };

        public static float LebarTeks(string s, float px) => (s.Length * 6 - 1) * px;

        void Teks(CkMesh m, string s, Vector3 tengah, Vector3 r, Vector3 f, float px, Color32 col)
        {
            float x = -LebarTeks(s, px) * 0.5f;
            foreach (char ch in s)
            {
                string g;
                if (Huruf.TryGetValue(ch, out g))
                    for (int row = 0; row < 7; row++)
                    {
                        int bits = Convert.ToInt32(g.Substring(row * 2, 2), 16);
                        for (int k = 0; k < 5; k++)
                        {
                            if ((bits & (16 >> k)) == 0) continue;
                            Vector3 a = tengah + r * (x + k * px) + Vector3.up * ((3.5f - row) * px) - f * 0.08f;
                            m.Quad(a - Vector3.up * px, a, a + r * px, a + r * px - Vector3.up * px, col);
                        }
                    }
                x += 6 * px;
            }
        }

        void Gapura(float d, string nama, bool gerbangTol)
        {
            Vector3 p, f, r; Frame(d, out p, out f, out r);
            var m = At(Warna, p);
            float tiang = Edge + 0.8f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 q = p + r * (side * tiang);
                Kotak(m, new Vector3(q.x, GroundY, q.z), r, f, 0.5f, p.y + 6.4f - GroundY, 0.5f, Beton);
                if (gerbangTol)
                {
                    Vector3 pos = p + r * (side * (Edge + 2.6f));
                    Kotak(m, pos, r, f, 2.2f, 2.8f, 3f, K(235, 235, 230));
                    Kotak(m, pos + Vector3.up * 1.2f - f * 1.52f, r, f, 1.6f, 1f, 0.06f, Nyala(140, 200, 230));
                }
            }
            float px = Mathf.Min(0.2f, (tiang * 2f - 1f) / ((nama.Length * 6) + 1));
            float w = LebarTeks(nama, px) + 1.2f, h = 7 * px + 0.9f;
            Vector3 c = p + Vector3.up * (5.4f + h * 0.5f);
            if (gerbangTol)
            {
                Kotak(m, p + Vector3.up * 6.4f + f * 3.4f, r, f, tiang * 2f + 5f, 0.6f, 5f, K(30, 70, 150));
                Kotak(m, p + Vector3.up * 6.3f + f * 3.4f, r, f, tiang * 2f, 0.08f, 0.6f, Nyala(255, 245, 210));
            }
            else Kotak(m, p + Vector3.up * 6.1f + f * 0.3f, r, f, tiang * 2f + 0.5f, 0.25f, 0.25f, Beton);
            m.Quad(c - r * (w * 0.5f) - Vector3.up * (h * 0.5f), c - r * (w * 0.5f) + Vector3.up * (h * 0.5f),
                   c + r * (w * 0.5f) + Vector3.up * (h * 0.5f), c + r * (w * 0.5f) - Vector3.up * (h * 0.5f), gerbangTol ? K(20, 56, 130) : HijauPapan);
            Teks(m, nama, c, r, f, px, Nyala(245, 248, 245));
        }

        void GarisStart(float d)
        {
            const int kolom = 12;
            float w = HalfWidth * 2f / kolom;
            Vector3 p, f, r; Frame(d, out p, out f, out r);
            for (int row = 0; row < 2; row++)
                for (int k = 0; k < kolom; k++)
                    Pita(At(Warna, p), d + row * w, d + (row + 1) * w, -HalfWidth + k * w, -HalfWidth + (k + 1) * w, 0.045f,
                         (row + k) % 2 == 0 ? K(240, 240, 240) : K(20, 20, 20));
        }

        // ------------------------------------------------------------ objek OSM (hasil bake dari 6 chunk GLB)
        void Objek(byte[] data)
        {
            using (var br = new BinaryReader(new MemoryStream(data)))
            {
                int n = br.ReadInt32();
                for (int k = 0; k < n; k++)
                {
                    float x = br.ReadSingle(), z = br.ReadSingle(), rad = br.ReadSingle();
                    int tri = br.ReadInt32();
                    solid.Add(new Vector3(x, z, rad));
                    var m = At(Warna, new Vector3(x, 0, z));
                    for (int t = 0; t < tri; t++)
                    {
                        Vector3 a = V(br); Color32 ca = C(br);
                        Vector3 b = V(br); C(br);
                        Vector3 c = V(br); C(br);
                        m.Tri(a, b, c, ca);
                    }
                    ObjekTerpasang++;
                }
            }
        }
        static Vector3 V(BinaryReader r) { float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(); return new Vector3(x, y, z); }
        static Color32 C(BinaryReader r) { byte a = r.ReadByte(), b = r.ReadByte(), c = r.ReadByte(); return new Color32(a, b, c, 0); }

        // ------------------------------------------------------------ lingkungan
        void Pinggiran(float tolMulai, float tolSelesai)
        {
            for (float d = 0; d < length; d += 8.5f)
            {
                Vector3 p, f, r; Frame(d, out p, out f, out r);
                bool tol = d >= tolMulai && d < tolSelesai;
                bool kota = !tol && (d < 420f || (d > tolMulai - 420f && d < tolMulai) || d > tolSelesai);
                for (int side = -1; side <= 1; side += 2)
                {
                    // baris depan
                    Vector3 q = p + r * (side * (Edge + Acak(4.5f, 8f))) + f * Acak(-2f, 2f); q.y = 0f;
                    float roll = Acak(0f, 1f);
                    if (!tol && roll < (kota ? 0.72f : 0.34f)) { if (Kosong(q, 3.8f)) { RumahWarung(q, r, f, side, Acak(0f, 1f) < 0.5f); solid.Add(new Vector3(q.x, q.z, 3.8f)); } }
                    else if (roll < (tol ? 0.55f : 0.9f)) { if (Kosong(q, 1.5f)) PohonRindang(q); }
                    // baris belakang
                    Vector3 b = p + r * (side * (Edge + Acak(14f, 34f))) + f * Acak(-4f, 4f); b.y = 0f;
                    if (Kosong(b, 2f)) { if (Acak(0f, 1f) < 0.45f) Kelapa(b); else PohonRindang(b); }
                    // lapis jauh, lebih jarang
                    Vector3 j = p + r * (side * (Edge + Acak(40f, 90f))) + f * Acak(-4f, 4f); j.y = 0f;
                    if (Acak(0f, 1f) < 0.4f && Kosong(j, 2f)) { if (Acak(0f, 1f) < 0.5f) Kelapa(j); else PohonRindang(j); }
                }
            }
            for (float d = 0; d < length; d += 34f) Lampu(d, ((int)(d / 34f) % 2 == 0) ? 1f : -1f);
        }

        void TanahDanBukit()
        {
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var p in pts) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
            x0 -= 420f; x1 += 420f; z0 -= 420f; z1 += 420f;
            const float tile = 37.5f;
            for (float x = x0; x < x1; x += tile)
                for (float z = z0; z < z1; z += tile)
                {
                    var m = At(Warna, new Vector3(x + 1f, 0, z + 1f));
                    var col = Pilih(Sawah);
                    m.Quad(new Vector3(x, GroundY, z), new Vector3(x, GroundY, z + tile), new Vector3(x + tile, GroundY, z + tile), new Vector3(x + tile, GroundY, z), col);
                    // pematang sawah
                    var pem = K(128, 102, 66);
                    m.Quad(new Vector3(x, GroundY + 0.03f, z), new Vector3(x, GroundY + 0.03f, z + 0.8f), new Vector3(x + tile, GroundY + 0.03f, z + 0.8f), new Vector3(x + tile, GroundY + 0.03f, z), pem);
                }
            // perbukitan Purwakarta (selatan) lebih tinggi dan runcing
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, rx = (x1 - x0) * 0.56f, rz = (z1 - z0) * 0.54f;
            for (int i = 0; i < 44; i++)
            {
                float a = i * Mathf.PI * 2f / 44f;
                var q = new Vector3(cx + Mathf.Cos(a) * rx, -1f, cz + Mathf.Sin(a) * rz);
                bool selatan = Mathf.Sin(a) < -0.45f;
                float h = selatan ? Acak(70f, 150f) : Acak(24f, 55f);
                Kerucut(At(Warna, q), q, selatan ? Acak(90f, 140f) : Acak(100f, 170f), h, 7, selatan ? K(52, 92, 72) : K(70, 112, 70));
            }
        }

        public static CikampekGeo Build(Vector3[] splinePoints, byte[] objek, float startDist)
        {
            var g = new CikampekGeo(splinePoints);
            float skala = g.length / ArenaCikampekRute.PanjangAcuan;
            float tolMulai = ArenaCikampekRute.TolMulai * skala, tolSelesai = ArenaCikampekRute.TolSelesai * skala;
            g.Jalan(tolMulai, tolSelesai);
            g.Objek(objek);
            foreach (var t in ArenaCikampekRute.GerbangTol) g.Gapura(t.Jarak * skala, t.Nama, true);
            foreach (var t in ArenaCikampekRute.Papan)
            {
                float d = t.Jarak * skala;
                // jangan menumpuk dengan grid start / banner WEB DEVELOPER
                float dariStart = Mathf.Repeat(d - startDist + g.length * 0.5f, g.length) - g.length * 0.5f;
                if (dariStart > -45f && dariStart < 75f) d = startDist + 90f;
                g.Gapura(d, t.Nama, false);
            }
            g.GarisStart(startDist);
            // sisakan ruang banner start di sisi kanan
            Vector3 p, f, r;
            g.Frame(startDist + 14f, out p, out f, out r);
            Vector3 banner = p + r * (Edge + 5f);
            g.solid.Add(new Vector3(banner.x, banner.z, 9f));
            Vector3 depan = p - f * 12f + r * (Edge + 5f);
            g.solid.Add(new Vector3(depan.x, depan.z, 8f));
            g.Pinggiran(tolMulai, tolSelesai);
            g.TanahDanBukit();
            return g;
        }
    }
}
