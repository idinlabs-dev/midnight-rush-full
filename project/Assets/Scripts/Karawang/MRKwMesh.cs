// =============================================================================
//  Midnight Rush - susun mesh low-poly per sel 250 m dari tata kota.
//  Lapis 0 "bangun" (jarak sedang), lapis 1 "prop" + 2 "kilau" (dekat saja).
//  Detail ada di atlas; bentuk hanya bidang datar. uv2 = (teduh, pancar).
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.Karawang
{
    public class MRKwMesh
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Vector2> uv2 = new List<Vector2>();
        public readonly List<Color32> warna = new List<Color32>();
        public readonly List<int> t = new List<int>();
        public Vector3 asal;   // titik nol mesh (global)
        public int Segitiga => t.Count / 3;
        static readonly Color32 Putih = new Color32(255, 255, 255, 255);

        static readonly Color32[] Cat = {
            new Color32(255, 244, 224, 255), new Color32(255, 214, 170, 255), new Color32(190, 226, 255, 255), new Color32(205, 245, 205, 255),
            new Color32(255, 200, 205, 255), new Color32(255, 238, 150, 255), new Color32(232, 210, 255, 255), new Color32(255, 255, 255, 255),
            new Color32(190, 240, 232, 255), new Color32(255, 170, 130, 255), new Color32(215, 215, 220, 255), new Color32(225, 200, 165, 255) };

        // p0..p3 searah jarum jam dilihat dari depan (Unity): kiri-bawah, kiri-atas, kanan-atas, kanan-bawah
        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, MRUv r, Color32 c, float teduh = 1f, float pancar = 0f)
        {
            int n = v.Count;
            v.Add(p0 - asal); v.Add(p1 - asal); v.Add(p2 - asal); v.Add(p3 - asal);
            uv.Add(new Vector2(r.u0, r.v0)); uv.Add(new Vector2(r.u0, r.v1)); uv.Add(new Vector2(r.u1, r.v1)); uv.Add(new Vector2(r.u1, r.v0));
            var s = new Vector2(teduh, pancar);
            for (int i = 0; i < 4; i++) { uv2.Add(s); warna.Add(c); }
            t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n); t.Add(n + 2); t.Add(n + 3);
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c, MRUv r, Color32 col, float teduh)
        {
            int n = v.Count;
            v.Add(a - asal); v.Add(b - asal); v.Add(c - asal);
            uv.Add(new Vector2(r.u0, r.v0)); uv.Add(new Vector2((r.u0 + r.u1) / 2f, r.v1)); uv.Add(new Vector2(r.u1, r.v0));
            for (int i = 0; i < 3; i++) { uv2.Add(new Vector2(teduh, 0f)); warna.Add(col); }
            t.Add(n); t.Add(n + 1); t.Add(n + 2);
        }

        // kerangka lokal: u = kanan penonton yang menghadap muka, y = tinggi, m = maju ke arah muka
        struct Bingkai
        {
            public float x, z, fx, fz;
            public Vector3 P(float u, float y, float m) => new Vector3(x - fz * u + fx * m, y, z + fx * u + fz * m);
        }

        // bidang tegak menghadap +m (arah muka)
        void Muka(Bingkai b, float u0, float u1, float y0, float y1, float m, MRUv r, Color32 c, float teduh = 1f, float pancar = 0f) =>
            Quad(b.P(u0, y0, m), b.P(u0, y1, m), b.P(u1, y1, m), b.P(u1, y0, m), r, c, teduh, pancar);
        void Datar(Bingkai b, float u0, float u1, float m0, float m1, float y, MRUv r, Color32 c, float teduh = 1f, float pancar = 0f) =>
            Quad(b.P(u0, y, m1), b.P(u0, y, m0), b.P(u1, y, m0), b.P(u1, y, m1), r, c, teduh, pancar);

        // empat dinding; uv muka terpisah dari samping. Samping/belakang dipecah per lantai agar tidak melar.
        void Kotak(Bingkai b, float w, float d, float y0, float y1, MRUv depan, MRUv samping, Color32 c, float teduh = 1f, float pancar = 0f)
        {
            float a = w / 2f, e = d / 2f;
            Muka(b, -a, a, y0, y1, e, depan, c, teduh, pancar);
            int n = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / 3.6f));
            if (y1 - y0 < 5.5f || w < 2f) n = 1;
            for (int i = 0; i < n; i++)
            {
                float b0 = y0 + (y1 - y0) * i / n, b1 = y0 + (y1 - y0) * (i + 1) / n;
                Quad(b.P(a, b0, e), b.P(a, b1, e), b.P(a, b1, -e), b.P(a, b0, -e), samping, c, teduh * 0.82f, pancar);
                Quad(b.P(-a, b0, -e), b.P(-a, b1, -e), b.P(-a, b1, e), b.P(-a, b0, e), samping, c, teduh * 0.82f, pancar);
                Quad(b.P(a, b0, -e), b.P(a, b1, -e), b.P(-a, b1, -e), b.P(-a, b0, -e), samping, c, teduh * 0.65f, pancar);
            }
        }

        // atap pelana: bubungan sejajar muka
        void Pelana(Bingkai b, float w, float d, float y, float tinggi, MRUv atap, MRUv gevel, Color32 c)
        {
            float a = w / 2f + 0.25f, e = d / 2f + 0.35f;
            Quad(b.P(-a, y, e), b.P(-a, y + tinggi, 0), b.P(a, y + tinggi, 0), b.P(a, y, e), atap, Putih, 1f);
            Quad(b.P(a, y, -e), b.P(a, y + tinggi, 0), b.P(-a, y + tinggi, 0), b.P(-a, y, -e), atap, Putih, 0.75f);
            float g = w / 2f, h = d / 2f;
            Tri(b.P(g, y, h), b.P(g, y + tinggi, 0), b.P(g, y, -h), gevel, c, 0.8f);
            Tri(b.P(-g, y, -h), b.P(-g, y + tinggi, 0), b.P(-g, y, h), gevel, c, 0.8f);
        }

        MRUv Atap(int i) => i == 0 ? MRAtlasB.GENTENG[0] : i == 1 ? MRAtlasB.GENTENG[1] : i == 2 ? MRAtlasB.GENTENG[2] : i == 3 ? MRAtlasB.SENG : MRAtlasB.GENTENG[0];

        void Papan(Bingkai b, float w, float y, float m, MRUv r, float rasio)
        {
            float tinggi = Mathf.Min(w / rasio, 2.6f), lebar = Mathf.Min(w, tinggi * rasio);
            Muka(b, -lebar / 2f, lebar / 2f, y, y + tinggi, m, r, Putih, 1f, 0.9f);
        }

        void Kubah(Bingkai b, float y, float r)
        {
            const int N = 8;
            for (int i = 0; i < N; i++)
            {
                float a0 = i * Mathf.PI * 2f / N, a1 = (i + 1) * Mathf.PI * 2f / N;
                Vector3 p0 = b.P(Mathf.Cos(a0) * r, y, Mathf.Sin(a0) * r), p1 = b.P(Mathf.Cos(a1) * r, y, Mathf.Sin(a1) * r);
                Vector3 q0 = b.P(Mathf.Cos(a0) * r * 0.75f, y + r * 0.75f, Mathf.Sin(a0) * r * 0.75f), q1 = b.P(Mathf.Cos(a1) * r * 0.75f, y + r * 0.75f, Mathf.Sin(a1) * r * 0.75f);
                Vector3 top = b.P(0, y + r * 1.35f, 0);
                float s = 0.75f + 0.25f * Mathf.Abs(Mathf.Cos(a0));
                Quad(p1, q1, q0, p0, MRAtlasB.KUBAH, Putih, s);
                Tri(q1, top, q0, MRAtlasB.KUBAH, Putih, s);
            }
        }

        // ================= bangunan =================
        public void Bangunan(in MRKwBangunan o)
        {
            var b = new Bingkai { x = o.x, z = o.z, fx = o.fx, fz = o.fz };
            float w = o.w, d = o.d, h = o.h, e = d / 2f, a = w / 2f;
            var cat = Cat[o.warna % Cat.Length];
            var samping = MRAtlasB.SAMPING[o.varian & 1];
            const float y0 = -0.2f;
            switch (o.jenis)
            {
                case MRJenisB.Ruko:
                case MRJenisB.Toko:
                {
                    Kotak(b, w, d, y0, h, samping, samping, cat);
                    Muka(b, -a, a, 0f, 3.2f, e + 0.03f, MRAtlasB.TOKO[o.varian], Putih, 1f, 0.35f);
                    for (float y = 3.4f; y + 2.8f <= h + 0.1f; y += 3.4f)
                        Muka(b, -a, a, y + 0.35f, y + 3.4f, e + 0.03f, MRAtlasB.ATAS[(o.varian + o.warna) % 8], cat);
                    float yp = Mathf.Min(3.05f, h - 0.9f);
                    Quad(b.P(-a, yp - 0.35f, e + 1.1f), b.P(-a, yp, e), b.P(a, yp, e), b.P(a, yp - 0.35f, e + 1.1f), MRAtlasB.KANOPI[o.warna % 4], Putih, 1f);
                    if (o.papan != 255) Papan(b, w - 0.3f, yp + 0.05f, e + 0.09f, MRAtlasB.PAPAN[o.papan], 4f);
                    Datar(b, -a, a, -e, e, h, o.varian < 5 ? MRAtlasB.DAK : Atap(o.atap), Putih);
                    if (o.varian % 3 == 0) Kotak(b, 1.2f, 1.2f, h, h + 1.4f, MRAtlasB.TOREN, MRAtlasB.TOREN, Putih);
                    break;
                }
                case MRJenisB.Warung:
                    Kotak(b, w, d, y0, h, MRAtlasB.TOKO[o.varian % 2 == 0 ? 4 : 1], samping, cat);
                    Quad(b.P(-a - 0.2f, h - 0.3f, e + 1.2f), b.P(-a - 0.2f, h + 0.6f, -e), b.P(a + 0.2f, h + 0.6f, -e), b.P(a + 0.2f, h - 0.3f, e + 1.2f), o.atap < 3 ? MRAtlasB.SENG : Atap(o.atap), Putih);
                    if (o.papan != 255) Papan(b, w * 0.9f, h - 0.35f, e + 1.22f, MRAtlasB.PAPAN[o.papan], 4f);
                    break;
                case MRJenisB.Rumah:
                case MRJenisB.Rumah2:
                case MRJenisB.Perumahan:
                {
                    var c = o.jenis == MRJenisB.Perumahan ? Cat[(Mathf.Abs((int)(o.x / 60f)) + Mathf.Abs((int)(o.z / 60f))) % Cat.Length] : cat;
                    var muka = MRAtlasB.RUMAH[o.jenis == MRJenisB.Perumahan ? 0 : o.varian];
                    Kotak(b, w, d, y0, h, samping, samping, c);
                    Muka(b, -a, a, 0f, Mathf.Min(h, 3.4f), e + 0.03f, muka, c, 1f, 0.1f);
                    if (o.jenis == MRJenisB.Rumah2) Muka(b, -a, a, 3.4f, h, e + 0.03f, MRAtlasB.ATAS[o.varian], c);
                    Pelana(b, w, d, h, o.jenis == MRJenisB.Perumahan ? 1.7f : 1.1f + (o.varian % 3) * 0.45f, o.jenis == MRJenisB.Perumahan ? MRAtlasB.GENTENG[0] : Atap(o.atap), MRAtlasB.POLOS, c);
                    break;
                }
                case MRJenisB.Gedung:
                case MRJenisB.Kantor:
                case MRJenisB.Hotel:
                case MRJenisB.RumahSakit:
                {
                    var g = MRAtlasB.GEDUNG[o.jenis == MRJenisB.Hotel ? 0 : o.jenis == MRJenisB.RumahSakit ? 1 : o.varian % 4];
                    var c = o.jenis == MRJenisB.RumahSakit ? Putih : cat;
                    int n = Mathf.Max(1, Mathf.RoundToInt((h - 3.4f) / 7f));
                    Kotak(b, w, d, y0, 3.4f, MRAtlasB.TOKO[5], samping, c);
                    float t = (h - 3.4f) / n;
                    for (int i = 0; i < n; i++) Kotak(b, w, d, 3.4f + i * t, 3.4f + (i + 1) * t, g, g, c);
                    Datar(b, -a, a, -e, e, h, MRAtlasB.DAK, Putih);
                    Kotak(b, w * 0.3f, d * 0.3f, h, h + 2f, samping, samping, c);
                    if (o.besar != 255) Papan(b, w * 0.85f, 3.5f, e + 0.06f, MRAtlasB.BESAR[o.besar], 8f);
                    else if (o.papan != 255) Papan(b, w * 0.6f, 3.5f, e + 0.06f, MRAtlasB.PAPAN[o.papan], 4f);
                    break;
                }
                case MRJenisB.Gudang:
                case MRJenisB.Pabrik:
                {
                    var g = MRAtlasB.GUDANG[o.varian & 1];
                    Kotak(b, w, d, y0, h, g, g, cat);
                    Pelana(b, w, d, h, 2f, MRAtlasB.SENG, MRAtlasB.SENG, cat);
                    if (o.jenis == MRJenisB.Pabrik)
                    {
                        Papan(b, w * 0.6f, h - 2f, e + 0.06f, MRAtlasB.BESAR[o.varian % 2 == 0 ? 21 : 22], 8f);
                        var cer = new Bingkai { x = b.P(a - 3f, 0, -e + 3f).x, z = b.P(a - 3f, 0, -e + 3f).z, fx = b.fx, fz = b.fz };
                        Kotak(cer, 1.6f, 1.6f, h, h + 7f, MRAtlasB.KANOPI[0], MRAtlasB.KANOPI[0], Putih);
                    }
                    break;
                }
                case MRJenisB.Masjid:
                {
                    Kotak(b, w, d, y0, h, MRAtlasB.MASJID, MRAtlasB.MASJID, Putih, 1f);
                    Datar(b, -a, a, -e, e, h, MRAtlasB.DAK, Putih);
                    Kubah(b, h, Mathf.Min(w, d) * 0.28f);
                    var m = b.P(a - 0.8f, 0, e - 0.8f);
                    var men = new Bingkai { x = m.x, z = m.z, fx = b.fx, fz = b.fz };
                    float tm = h + w * 0.7f;
                    Kotak(men, 1.5f, 1.5f, h, tm, MRAtlasB.POLOS, MRAtlasB.POLOS, Putih, 1f, 0.15f);
                    Kubah(men, tm, 1.1f);
                    Papan(b, w * 0.7f, h - 1.1f, e + 0.06f, MRAtlasB.BESAR[o.besar == 255 ? 4 : o.besar], 8f);
                    break;
                }
                case MRJenisB.Sekolah:
                    Kotak(b, w, d, y0, h, MRAtlasB.SEKOLAH, samping, Putih);
                    Muka(b, -a, a, 3.4f, h, e + 0.03f, MRAtlasB.SEKOLAH, Putih);
                    Muka(b, -a, a, 0f, 3.4f, e + 0.03f, MRAtlasB.SEKOLAH, Putih);
                    Pelana(b, w, d, h, 1.8f, MRAtlasB.GENTENG[0], MRAtlasB.POLOS, Putih);
                    if (o.besar != 255) Papan(b, w * 0.45f, 3f, e + 0.09f, MRAtlasB.BESAR[o.besar], 8f);
                    break;
                case MRJenisB.Minimarket:
                case MRJenisB.Bank:
                    Kotak(b, w, d, y0, h, samping, samping, o.jenis == MRJenisB.Bank ? Putih : cat);
                    Muka(b, -a, a, 0f, 3f, e + 0.03f, o.jenis == MRJenisB.Bank ? MRAtlasB.GEDUNG[0] : MRAtlasB.TOKO[2], Putih, 1f, 0.45f);
                    Datar(b, -a, a, -e, e, h, MRAtlasB.DAK, Putih);
                    Papan(b, w - 0.2f, 3.05f, e + 0.1f, MRAtlasB.BESAR[o.jenis == MRJenisB.Bank ? 8 : 0], 8f);
                    break;
                case MRJenisB.Bengkel:
                    Kotak(b, w, d, y0, h, MRAtlasB.TOKO[3], samping, cat);
                    Quad(b.P(-a, h, e), b.P(-a, h + 0.7f, -e), b.P(a, h + 0.7f, -e), b.P(a, h, e), MRAtlasB.SENG, Putih);
                    if (o.papan != 255) Papan(b, w * 0.9f, h - 0.9f, e + 0.06f, MRAtlasB.PAPAN[o.papan], 4f);
                    break;
                case MRJenisB.Spbu:
                {
                    Datar(b, -a - 2f, a + 2f, -e - 2f, e + 3f, 0.015f, MRAtlasB.HALAMAN, Putih);
                    Kotak(b, w, d * 0.8f, 4.6f, 5.4f, MRAtlasB.KANOPI[0], MRAtlasB.KANOPI[0], Putih, 1f, 0.5f);
                    Quad(b.P(-a, 4.6f, -e * 0.8f), b.P(-a, 4.6f, e * 0.8f), b.P(a, 4.6f, e * 0.8f), b.P(a, 4.6f, -e * 0.8f), MRAtlasB.POLOS, Putih, 1.15f, 0.7f);
                    Datar(b, -a, a, -e * 0.8f, e * 0.8f, 5.4f, MRAtlasB.DAK, Putih);
                    foreach (float u in new[] { -4.5f, 4.5f })
                    {
                        var m = b.P(u, 0, -1.8f);
                        Kotak(new Bingkai { x = m.x, z = m.z, fx = b.fx, fz = b.fz }, 0.35f, 0.35f, y0, 4.6f, MRAtlasB.POLOS, MRAtlasB.POLOS, Putih);
                    }
                    Papan(b, w * 0.6f, 5.45f, e * 0.8f, MRAtlasB.BESAR[1], 8f);
                    break;
                }
                case MRJenisB.Mall:
                {
                    Kotak(b, w, d, y0, h, MRAtlasB.MALL, MRAtlasB.GEDUNG[1], Cat[(o.warna % 2 == 0) ? 7 : 0]);
                    Datar(b, -a, a, -e, e, h, MRAtlasB.DAK, Putih);
                    Kotak(b, w * 0.45f, 3f, y0, h + 2.4f, MRAtlasB.MALL, MRAtlasB.GEDUNG[0], cat);
                    var m = b.P(0, 0, e);
                    var lobi = new Bingkai { x = m.x, z = m.z, fx = b.fx, fz = b.fz };
                    Datar(lobi, -w * 0.18f, w * 0.18f, 0f, 3.5f, 3.6f, MRAtlasB.KANOPI[3], Putih);
                    Papan(b, w * 0.9f, h - 1.2f, e + 1.56f, MRAtlasB.BESAR[o.besar == 255 ? 9 : o.besar], 8f);
                    break;
                }
                case MRJenisB.Pasar:
                    Kotak(b, w, d, y0, h, MRAtlasB.PASAR, MRAtlasB.PASAR, Putih);
                    Pelana(b, w, d, h, 2.6f, MRAtlasB.SENG, MRAtlasB.POLOS, Putih);
                    if (o.besar != 255) Papan(b, w * 0.6f, h - 0.6f, e + 0.45f, MRAtlasB.BESAR[o.besar], 8f);
                    break;
                case MRJenisB.Stasiun:
                    Kotak(b, w, d, y0, h, MRAtlasB.STASIUN, MRAtlasB.STASIUN, Putih);
                    Pelana(b, w, d, h, 3f, MRAtlasB.GENTENG[1], MRAtlasB.POLOS, Putih);
                    Datar(b, -a - 6f, a + 6f, -e - 3f, -e - 0.2f, 3.8f, MRAtlasB.SENG, Putih);   // kanopi peron
                    Kotak(b, 7f, d + 1.2f, y0, h + 2.2f, MRAtlasB.STASIUN, MRAtlasB.STASIUN, Putih);
                    Datar(b, -3.5f, 3.5f, -e - 0.6f, e + 0.6f, h + 2.2f, MRAtlasB.GENTENG[1], Putih);
                    Papan(b, w * 0.55f, h - 0.9f, e + 0.75f, MRAtlasB.BESAR[o.besar == 255 ? 15 : o.besar], 8f);
                    break;
                case MRJenisB.Tugu:
                    Kotak(b, 4.5f, 4.5f, y0, 0.8f, MRAtlasB.POLOS, MRAtlasB.POLOS, Putih);
                    Datar(b, -2.25f, 2.25f, -2.25f, 2.25f, 0.8f, MRAtlasB.PAVING, Putih);
                    Kotak(b, 1.8f, 1.8f, 0.8f, h, MRAtlasB.POLOS, MRAtlasB.POLOS, Cat[11], 1f, 0.3f);
                    Kubah(b, h, 1.3f);
                    Papan(b, 8f, 1.2f, 2.3f, MRAtlasB.BESAR[18], 8f);
                    break;
            }
        }

        // pita jalan kecil, dipecah <= 12 m supaya tekstur tidak melar
        public void JalanKecil(in MRKwRuas s, int urut)
        {
            float dx = s.bx - s.ax, dz = s.bz - s.az, L = Mathf.Sqrt(dx * dx + dz * dz);
            if (L < 0.3f) return;
            dx /= L; dz /= L;
            var r = s.tipe >= 3 ? MRAtlasB.JALAN_TANAH : s.tipe == 1 ? MRAtlasB.PAVING : MRAtlasB.JALAN_KECIL;
            float h = s.setengah, sambung = h * 0.6f, y = 0.004f + (urut % 7) * 0.0022f;
            float awal = -sambung, akhir = L + sambung;
            int n = Mathf.Max(1, Mathf.CeilToInt((akhir - awal) / 12f));
            var b = new Bingkai { x = s.ax, z = s.az, fx = dx, fz = dz };
            for (int i = 0; i < n; i++)
            {
                float m0 = awal + (akhir - awal) * i / n, m1 = awal + (akhir - awal) * (i + 1) / n;
                Datar(b, -h, h, m0, m1, y, r, Putih);
            }
        }

        // ================= properti (atlas prop) =================
        void Silang(float x, float z, float y0, float y1, float lebar, MRUv r, float pancar = 0f)
        {
            float a = lebar / 2f;
            for (int i = 0; i < 2; i++)
            {
                float dx = i == 0 ? a : 0f, dz = i == 0 ? 0f : a;
                Vector3 p0 = new Vector3(x - dx, y0, z - dz), p1 = new Vector3(x - dx, y1, z - dz), p2 = new Vector3(x + dx, y1, z + dz), p3 = new Vector3(x + dx, y0, z + dz);
                Quad(p0, p1, p2, p3, r, Putih, 1f, pancar);   // shader prop: dua sisi
            }
        }

        public void Prop(in MRKwProp p, MRKwMesh kilau)
        {
            var b = new Bingkai { x = p.x, z = p.z, fx = p.fx, fz = p.fz };
            switch (p.jenis)
            {
                case MRJenisP.Lampu:
                {
                    float h = p.a;
                    Silang(p.x, p.z, -0.2f, h, 0.18f, MRAtlasP.ABU);
                    var ujung = b.P(0, h, p.v == 0 ? 1.6f : 0.3f);
                    Quad(b.P(-0.05f, h - 0.12f, 0), b.P(-0.05f, h, 0), ujung + Vector3.up * 0.05f, ujung - Vector3.up * 0.07f, MRAtlasP.ABU, Putih);
                    Silang(ujung.x, ujung.z, h - 0.25f, h, 0.5f, MRAtlasP.LAMPU, 1f);
                    kilau.Halo(ujung + Vector3.up * -0.1f, 1.5f, new Color32(255, 190, 110, 150));
                    kilau.Genang(ujung.x, ujung.z, p.fx, p.fz, 7f, 7f, MRKwKilauUv.Bulat, new Color32(255, 170, 80, 70));
                    var t = b.P(0, 0, p.v == 0 ? 3.5f : 1.5f);
                    kilau.Genang(t.x, t.z, p.fx, p.fz, 1.3f, 6f, MRKwKilauUv.Pantul, new Color32(255, 180, 90, 95));
                    break;
                }
                case MRJenisP.Tiang:
                    Silang(p.x, p.z, -0.2f, p.a, 0.26f, MRAtlasP.BETON);
                    Muka(b, -0.06f, 0.06f, p.a - 0.5f, p.a - 0.4f, 0f, MRAtlasP.GELAP, Putih);
                    Datar(b, -0.8f, 0.8f, -0.06f, 0.06f, p.a - 0.35f, MRAtlasP.GELAP, Putih);
                    break;
                case MRJenisP.Kabel:
                {
                    // dua kabel dengan lendutan mengikuti arah jalan; bidang tipis tegak
                    float y = p.v == 1 ? 6.6f : 8.6f;
                    var dy = Vector3.up * 0.03f;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float u = k * 0.6f;
                        Vector3 p0 = b.P(u, y, 0), pm = b.P(u, y - 0.45f, p.a * 0.5f), p1 = b.P(u, y, p.a);
                        Quad(p0 - dy, p0 + dy, pm + dy, pm - dy, MRAtlasP.GELAP, Putih);
                        Quad(pm - dy, pm + dy, p1 + dy, p1 - dy, MRAtlasP.GELAP, Putih);
                    }
                    break;
                }
                case MRJenisP.Pohon:
                {
                    var r = p.v == 3 ? MRAtlasP.PISANG : MRAtlasP.POHON[p.v % 3];
                    float h = p.v == 3 ? p.a * 0.55f : p.a;
                    Silang(p.x, p.z, -0.25f, h, h * 0.8f, r);
                    break;
                }
                case MRJenisP.Semak: Silang(p.x, p.z, -0.25f, p.a, p.a * 1.4f, MRAtlasP.SEMAK); break;
                case MRJenisP.Rumput: Silang(p.x, p.z, -0.2f, p.a * 0.45f, p.a * 1.5f, MRAtlasP.RUMPUT_TUFT); break;
                case MRJenisP.Rambu:
                    Silang(p.x, p.z, -0.2f, p.a, 0.09f, MRAtlasP.ABU);
                    Muka(b, -0.4f, 0.4f, p.a - 0.1f, p.a + 0.7f, 0.06f, MRAtlasP.RAMBU[p.v % 4], Putih, 1f, 0.35f);
                    break;
                case MRJenisP.LampuMerah:
                    Silang(p.x, p.z, -0.2f, p.a, 0.16f, MRAtlasP.GELAP);
                    Muka(b, -0.25f, 0.25f, p.a, p.a + 1.25f, 0.1f, MRAtlasP.LAMPU_MERAH, Putih, 1f, 1f);
                    kilau.Halo(b.P(0, p.a + 1f, 0.15f), 0.6f, new Color32(255, 50, 30, 170));
                    break;
                case MRJenisP.Zebra:
                    Datar(b, -p.a / 2f, p.a / 2f, -1.4f, 1.4f, 0.068f, MRAtlasP.ZEBRA, Putih);
                    Datar(b, -p.a / 2f, p.a / 2f, -2.3f, -2f, 0.068f, MRAtlasP.PUTIH, Putih);
                    break;
                case MRJenisP.Spanduk:
                {
                    float a = p.a / 2f;
                    Muka(b, -a, a, 2.6f, 3.4f, 0f, MRAtlasP.SPANDUK[p.v % 6], Putih, 1f, 0.25f);
                    foreach (float u in new[] { -a, a }) { var m = b.P(u, 0, 0); Silang(m.x, m.z, -0.2f, 3.5f, 0.07f, MRAtlasP.KAYU); }
                    break;
                }
                case MRJenisP.Baliho:
                {
                    float a = p.a / 2f;
                    Muka(b, -a, a, 5f, 5f + p.a * 0.62f, 0.12f, MRAtlasP.BALIHO[p.v % 4], Putih, 1f, 0.7f);
                    Muka(b, -a, a, 5f, 5f + p.a * 0.62f, 0.08f, MRAtlasP.GELAP, Putih);
                    Silang(p.x, p.z, -0.2f, 5f, 0.45f, MRAtlasP.ABU);
                    break;
                }
                case MRJenisP.Halte:
                    Muka(b, -2f, 2f, -0.1f, 2.6f, -0.7f, MRAtlasP.HALTE, Putih, 1f, 0.3f);
                    Datar(b, -2.2f, 2.2f, -0.9f, 0.8f, 2.65f, MRAtlasP.BIRU, Putih);
                    Datar(b, -1.6f, 1.6f, -0.6f, -0.2f, 0.45f, MRAtlasP.KAYU, Putih);
                    kilau.Genang(p.x, p.z, p.fx, p.fz, 5f, 4f, MRKwKilauUv.Bulat, new Color32(190, 220, 255, 60));
                    break;
                case MRJenisP.Gerobak:
                {
                    float a = p.a / 2f;
                    Muka(b, -a, a, -0.1f, 1.8f, 0.4f, MRAtlasP.GEROBAK[p.v & 1], Putih, 1f, 0.45f);
                    Muka(b, -a, a, -0.1f, 1.8f, -0.4f, MRAtlasP.GEROBAK[p.v & 1], Putih, 0.7f);
                    Datar(b, -a - 0.1f, a + 0.1f, -0.5f, 0.55f, 1.85f, MRAtlasP.TENDA, Putih, 1f, 0.15f);
                    kilau.Genang(p.x, p.z, p.fx, p.fz, 3.5f, 3f, MRKwKilauUv.Bulat, new Color32(255, 200, 110, 90));
                    break;
                }
                case MRJenisP.Tenda:
                {
                    float a = p.a / 2f;
                    Datar(b, -a, a, -1.2f, 1.2f, 2.3f, MRAtlasP.TENDA, Putih, 1f, 0.2f);
                    Muka(b, -a, a, 0.5f, 1.6f, 1.1f, MRAtlasP.TENDA_MUKA, Putih, 1f, 0.55f);
                    foreach (float u in new[] { -a, a }) { var m = b.P(u, 0, 1.1f); Silang(m.x, m.z, -0.2f, 2.3f, 0.06f, MRAtlasP.ABU); }
                    kilau.Genang(p.x, p.z, p.fx, p.fz, p.a + 1.5f, 4f, MRKwKilauUv.Bulat, new Color32(255, 230, 170, 85));
                    break;
                }
                case MRJenisP.Pos:
                {
                    Kotak(b, p.a, p.a, -0.2f, 2.5f, MRAtlasP.POS, MRAtlasP.POS, Putih, 1f, 0.25f);
                    float a = p.a / 2f + 0.25f;
                    Datar(b, -a, a, -a, a, 2.55f, MRAtlasP.MERAH, Putih);
                    break;
                }
                case MRJenisP.Pagar:
                {
                    float a = p.a / 2f;
                    var r = p.v == 0 ? MRAtlasP.PAGAR_BESI : MRAtlasP.PAGAR_TEMBOK;
                    Muka(b, -a, -0.7f, -0.2f, 1.2f, 0f, r, Putih);   // celah pintu di tengah
                    Muka(b, 0.7f, a, -0.2f, 1.2f, 0f, r, Putih);
                    break;
                }
                case MRJenisP.Gapura:
                {
                    float a = p.a / 2f;
                    foreach (float u in new[] { -a, a })
                    {
                        var m = b.P(u, 0, 0);
                        Kotak(new Bingkai { x = m.x, z = m.z, fx = b.fx, fz = b.fz }, 0.45f, 0.45f, -0.2f, 4.4f, MRAtlasP.PUTIH, MRAtlasP.PUTIH, Putih);
                    }
                    Muka(b, -a, a, 3.6f, 4.4f, 0.24f, MRAtlasP.GAPURA[p.v & 3], Putih, 1f, 0.5f);
                    Muka(b, -a, a, 3.6f, 4.4f, -0.24f, MRAtlasP.GAPURA[p.v & 3], Putih, 1f, 0.3f);
                    break;
                }
                case MRJenisP.Motor:
                    Muka(b, -0.95f, 0.95f, -0.2f, 1.15f, 0f, MRAtlasP.MOTOR[p.v % 3], Putih);
                    break;
                case MRJenisP.Mobil:
                {
                    // b.fx = arah hadap mobil: sisi samping di u = +-0.9
                    var samping = MRAtlasP.MOBIL[p.v % 3];
                    Quad(b.P(0.9f, -0.15f, 2f), b.P(0.9f, 1.45f, 2f), b.P(0.9f, 1.45f, -2f), b.P(0.9f, -0.15f, -2f), samping, Putih);
                    Quad(b.P(-0.9f, -0.15f, -2f), b.P(-0.9f, 1.45f, -2f), b.P(-0.9f, 1.45f, 2f), b.P(-0.9f, -0.15f, 2f), samping, Putih, 0.8f);
                    Muka(b, -0.9f, 0.9f, -0.15f, 1.4f, 1.7f, MRAtlasP.MUKA[p.v % 3], Putih);
                    Quad(b.P(0.9f, -0.15f, -1.7f), b.P(0.9f, 1.4f, -1.7f), b.P(-0.9f, 1.4f, -1.7f), b.P(-0.9f, -0.15f, -1.7f), MRAtlasP.MUKA[p.v % 3], Putih, 0.7f);
                    break;
                }
                case MRJenisP.Trotoar:
                {
                    float a = p.a / 2f;
                    int n = Mathf.Max(1, Mathf.CeilToInt(p.a / 8f));
                    for (int i = 0; i < n; i++) Datar(b, -0.9f, 0.9f, -a + p.a * i / n, -a + p.a * (i + 1) / n, 0.018f, MRAtlasP.TROTOAR, Putih);
                    break;
                }
                case MRJenisP.Pompa:
                    Kotak(b, 0.7f, 0.5f, -0.1f, p.a, MRAtlasP.POMPA, MRAtlasP.POMPA, Putih, 1f, 0.35f);
                    break;
                case MRJenisP.KilauToko:
                {
                    kilau.Genang(p.x, p.z, p.fx, p.fz, p.a + 1f, 3.6f, MRKwKilauUv.Bulat, new Color32(255, 214, 140, 75));
                    var m = b.P(0, 0, 3.2f);
                    kilau.Genang(m.x, m.z, p.fx, p.fz, Mathf.Min(2.2f, p.a * 0.4f), 5f, MRKwKilauUv.Pantul, new Color32(255, 200, 130, 70));
                    break;
                }
            }
        }

        // ---- additive ----
        public void Genang(float x, float z, float fx, float fz, float lebar, float panjang, MRUv r, Color32 c)
        {
            var b = new Bingkai { x = x, z = z, fx = fx, fz = fz };
            Datar(b, -lebar / 2f, lebar / 2f, -panjang / 2f, panjang / 2f, 0.075f, r, c);
        }
        public void Halo(Vector3 p, float r, Color32 c)
        {
            for (int i = 0; i < 2; i++)
            {
                var s = i == 0 ? new Vector3(r, 0, 0) : new Vector3(0, 0, r);
                var t = new Vector3(0, r, 0);
                Quad(p - s - t, p - s + t, p + s + t, p + s - t, MRKwKilauUv.Bulat, c);   // shader kilau: dua sisi
            }
        }

        // ================= susun per sel =================
        public static MRKwMesh SelBangun(MRKwTata t, int sel)
        {
            var m = new MRKwMesh { asal = AsalSel(t, sel) };
            foreach (var o in t.bangunan[sel]) m.Bangunan(o);
            int n = 0;
            foreach (var s in t.jalanKecil[sel]) m.JalanKecil(s, n++);
            foreach (var k in t.halaman)
                if (k.hd > 0f && t.IndeksSel(k.x, k.z) == sel && k.x >= t.data.i * 1000f && k.x < t.data.i * 1000f + 1000f)
                    m.Datar(new Bingkai { x = k.x, z = k.z, fx = k.fx, fz = k.fz }, -k.hw, k.hw, -k.hd, k.hd, 0.012f, MRAtlasB.HALAMAN, Putih);
            return m;
        }

        public static void SelDekat(MRKwTata t, int sel, out MRKwMesh prop, out MRKwMesh kilau)
        {
            prop = new MRKwMesh { asal = AsalSel(t, sel) };
            kilau = new MRKwMesh { asal = prop.asal };
            foreach (var p in t.prop[sel]) prop.Prop(p, kilau);
        }

        public static Vector3 AsalSel(MRKwTata t, int sel) =>
            new Vector3(t.data.i * 1000f + (sel % 4) * MRKwTata.Sel, 0f, t.data.j * 1000f + (sel / 4) * MRKwTata.Sel);

        // siluet jauh: kotak sederhana (dinding 4 sisi tanpa atap detail) = 10 segitiga
        public void Blok(float x, float z, float fx, float fz, float w, float d, float h, byte warnaIdx)
        {
            var b = new Bingkai { x = x, z = z, fx = fx, fz = fz };
            var c = Cat[warnaIdx % Cat.Length];
            Kotak(b, w, d, -0.2f, h, MRAtlasB.GEDUNG[warnaIdx % 4], MRAtlasB.GEDUNG[(warnaIdx + 1) % 4], c, 0.7f);
            Datar(b, -w / 2f, w / 2f, -d / 2f, d / 2f, h, warnaIdx % 2 == 0 ? MRAtlasB.DAK : MRAtlasB.GENTENG[1], Putih, 0.8f);
        }
    }
}
