// =============================================================================
//  Midnight Rush - pembangkit tata kota Karawang (logika murni, aman di thread lain).
//  Deterministik per ubin 1 km: bangunan + properti diletakkan sepanjang jalan,
//  TIDAK PERNAH menimpa perkerasan jalan, sungai, atau rel.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.Karawang
{
    public static class MRJenisB
    {
        public const byte Ruko = 0, Toko = 1, Warung = 2, Rumah = 3, Rumah2 = 4, Gedung = 5, Gudang = 6, Pabrik = 7, Masjid = 8,
            Sekolah = 9, Minimarket = 10, Bengkel = 11, Spbu = 12, Mall = 13, Hotel = 14, Perumahan = 15, Pasar = 16,
            Stasiun = 17, RumahSakit = 18, Bank = 19, Kantor = 20, Tugu = 21;
        public static readonly string[] Nama = { "ruko", "toko", "warung", "rumah", "rumah 2 lantai", "gedung", "gudang", "pabrik", "masjid",
            "sekolah", "minimarket", "bengkel", "SPBU", "mall", "hotel", "perumahan", "pasar", "stasiun", "rumah sakit", "bank", "kantor", "tugu" };
    }

    public static class MRJenisP
    {
        public const byte Lampu = 0, Tiang = 1, Kabel = 2, Pohon = 3, Semak = 4, Rumput = 5, Rambu = 6, LampuMerah = 7, Zebra = 8,
            Spanduk = 9, Baliho = 10, Halte = 11, Gerobak = 12, Tenda = 13, Pos = 14, Pagar = 15, Gapura = 16, Motor = 17,
            Mobil = 18, Trotoar = 19, Pompa = 20, Pilar = 21, KilauToko = 22;
    }

    public struct MRKwBangunan
    {
        public float x, z, fx, fz, w, d, h;     // pusat, arah muka, lebar, dalam, tinggi dinding
        public byte jenis, varian, atap, besar;  // besar: indeks papan besar, 255 = tidak ada
        public byte papan;                       // indeks papan toko, 255 = tidak ada
        public byte warna;
    }

    public struct MRKwProp
    {
        public float x, z, fx, fz, a;   // a = panjang / ukuran
        public byte jenis, v;
    }

    public struct MRKwKotak
    {
        public float x, z, fx, fz, hw, hd, h;   // hw melintang muka, hd searah muka
        public MRKwKotak(float x, float z, float fx, float fz, float hw, float hd, float h)
        { this.x = x; this.z = z; this.fx = fx; this.fz = fz; this.hw = hw; this.hd = hd; this.h = h; }
    }

    public class MRKwTata
    {
        public const float Sel = 250f;
        public MRKwUbinData data;
        public readonly List<MRKwBangunan>[] bangunan = new List<MRKwBangunan>[16];
        public readonly List<MRKwProp>[] prop = new List<MRKwProp>[16];
        public readonly List<MRKwRuas>[] jalanKecil = new List<MRKwRuas>[16];
        public readonly List<MRKwKotak> halaman = new List<MRKwKotak>();   // pelataran parkir aspal
        public readonly Dictionary<int, List<MRKwKotak>> kotak = new Dictionary<int, List<MRKwKotak>>();   // tabrakan, kisi 20 m
        public int JumlahBangunan { get { int n = 0; foreach (var l in bangunan) n += l.Count; return n; } }

        public MRKwTata(MRKwUbinData d)
        {
            data = d;
            for (int i = 0; i < 16; i++) { bangunan[i] = new List<MRKwBangunan>(); prop[i] = new List<MRKwProp>(); jalanKecil[i] = new List<MRKwRuas>(); }
        }

        public int IndeksSel(float x, float z)
        {
            int a = Mathf.Clamp((int)((x - data.i * 1000f) / Sel), 0, 3), b = Mathf.Clamp((int)((z - data.j * 1000f) / Sel), 0, 3);
            return b * 4 + a;
        }

        public void TambahKotak(MRKwKotak k)
        {
            float r = Mathf.Sqrt(k.hw * k.hw + k.hd * k.hd);
            int i0 = Mathf.FloorToInt((k.x - r) / 20f), i1 = Mathf.FloorToInt((k.x + r) / 20f);
            int j0 = Mathf.FloorToInt((k.z - r) / 20f), j1 = Mathf.FloorToInt((k.z + r) / 20f);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    int key = i * 100003 + j;
                    if (!kotak.TryGetValue(key, out var l)) kotak[key] = l = new List<MRKwKotak>(4);
                    l.Add(k);
                }
        }
        public List<MRKwKotak> KotakDi(float x, float z) =>
            kotak.TryGetValue(Mathf.FloorToInt(x / 20f) * 100003 + Mathf.FloorToInt(z / 20f), out var l) ? l : null;
    }

    public class MRKwPengecualian { public Vector3[] lingkar; }   // x, z, radius(y dipakai untuk z): (x, radius, z)

    public class MRKwBangkit
    {
        struct Ruas { public float ax, az, bx, bz, h; public bool utama; public byte kelas; public float ay, by; public int a, b; }

        static readonly float[,] Pusat = {
            { -0.3270f, 0.2930f, 900 }, { -0.3085f, 0.3000f, 1900 }, { -0.2850f, 0.2780f, 1100 }, { -0.3380f, 0.2720f, 1200 },
            { -0.3500f, 0.3550f, 1300 }, { -0.3800f, 0.4050f, 1200 }, { -0.4070f, 0.4600f, 2000 } };
        public static readonly string[] NamaDistrik = { "Galuh Mas", "Karawang Kota", "Tanjungpura", "Telukjambe", "Klari", "Kosambi-Dawuan", "Cikampek", "Pinggiran" };

        static readonly float[] Px = new float[7], Pz = new float[7], Pr = new float[7];
        static MRKwBangkit()
        {
            for (int n = 0; n < 7; n++)
            {
                double lat = -6.0 + Pusat[n, 0], lon = 107.0 + Pusat[n, 1];
                Px[n] = (float)((lon - 107.2915) * 111195.0 * Math.Cos(-6.3270 * Math.PI / 180.0));
                Pz[n] = (float)((lat - -6.3270) * 111195.0);
                Pr[n] = Pusat[n, 2];
            }
        }
        public static void PusatXZ(int n, out float x, out float z, out float r) { x = Px[n]; z = Pz[n]; r = Pr[n]; }

        public static int Distrik(float x, float z)
        {
            int best = 7; float d = 3500f;
            for (int n = 0; n < 7; n++) { PusatXZ(n, out float px, out float pz, out _); float e = Mathf.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)); if (e < d) { d = e; best = n; } }
            return best;
        }
        static bool Kota(float x, float z)
        {
            for (int n = 0; n < 7; n++) { PusatXZ(n, out float px, out float pz, out float r); if ((x - px) * (x - px) + (z - pz) * (z - pz) < r * r) return true; }
            return false;
        }

        // ------------------------------------------------------------------
        uint acak;
        float R() { acak ^= acak << 13; acak ^= acak >> 17; acak ^= acak << 5; return (acak & 0xFFFFFF) / 16777216f; }
        float R(float a, float b) => a + (b - a) * R();
        int Ri(int n) => Mathf.Min(n - 1, (int)(R() * n));

        MRKwTata tata;
        float ox, oz;
        readonly List<Ruas> ruas = new List<Ruas>();
        readonly List<int>[] kisiRuas = new List<int>[40 * 40];
        readonly List<MRKwKotak> isi = new List<MRKwKotak>();
        readonly List<int>[] kisiIsi = new List<int>[50 * 50];

        static int Klem(int v, int n) => v < 0 ? 0 : v >= n ? n - 1 : v;

        void DaftarRuas(Ruas s)
        {
            float pad = s.h + 1f;
            if (Mathf.Max(s.ax, s.bx) + pad < ox - 50 || Mathf.Min(s.ax, s.bx) - pad > ox + 1050) return;
            if (Mathf.Max(s.az, s.bz) + pad < oz - 50 || Mathf.Min(s.az, s.bz) - pad > oz + 1050) return;
            int idx = ruas.Count; ruas.Add(s);
            int i0 = Klem((int)((Mathf.Min(s.ax, s.bx) - pad - ox) / 25f), 40), i1 = Klem((int)((Mathf.Max(s.ax, s.bx) + pad - ox) / 25f), 40);
            int j0 = Klem((int)((Mathf.Min(s.az, s.bz) - pad - oz) / 25f), 40), j1 = Klem((int)((Mathf.Max(s.az, s.bz) + pad - oz) / 25f), 40);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                    (kisiRuas[j * 40 + i] ?? (kisiRuas[j * 40 + i] = new List<int>())).Add(idx);
        }

        // segmen memotong persegi yang diperlebar setengah lebar jalan (Liang-Barsky di ruang lokal kotak)
        static bool Kena(in MRKwKotak k, float ax, float az, float bx, float bz, float h)
        {
            float rx = k.fz, rz = -k.fx;
            float u0 = (ax - k.x) * rx + (az - k.z) * rz, v0 = (ax - k.x) * k.fx + (az - k.z) * k.fz;
            float u1 = (bx - k.x) * rx + (bz - k.z) * rz, v1 = (bx - k.x) * k.fx + (bz - k.z) * k.fz;
            float W = k.hw + h, D = k.hd + h, t0 = 0f, t1 = 1f, du = u1 - u0, dv = v1 - v0;
            return Potong(-du, u0 + W, ref t0, ref t1) && Potong(du, W - u0, ref t0, ref t1)
                && Potong(-dv, v0 + D, ref t0, ref t1) && Potong(dv, D - v0, ref t0, ref t1);
        }
        static bool Potong(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < 1e-6f) return q >= 0f;
            float r = q / p;
            if (p < 0f) { if (r > t1) return false; if (r > t0) t0 = r; }
            else { if (r < t0) return false; if (r < t1) t1 = r; }
            return true;
        }

        public bool DiJalan(in MRKwKotak k, float ekstra)
        {
            float r = Mathf.Sqrt(k.hw * k.hw + k.hd * k.hd) + ekstra;
            int i0 = Klem((int)((k.x - r - ox) / 25f), 40), i1 = Klem((int)((k.x + r - ox) / 25f), 40);
            int j0 = Klem((int)((k.z - r - oz) / 25f), 40), j1 = Klem((int)((k.z + r - oz) / 25f), 40);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    var l = kisiRuas[j * 40 + i];
                    if (l == null) continue;
                    for (int n = 0; n < l.Count; n++) { var s = ruas[l[n]]; if (Kena(k, s.ax, s.az, s.bx, s.bz, s.h + ekstra)) return true; }
                }
            return false;
        }

        static bool Tumpang(in MRKwKotak a, in MRKwKotak b)
        {
            float dx = b.x - a.x, dz = b.z - a.z;
            float rr = a.hw + a.hd + b.hw + b.hd;
            if (dx * dx + dz * dz > rr * rr) return false;
            return !(Pisah(a, b, dx, dz, a.fx, a.fz) || Pisah(a, b, dx, dz, a.fz, -a.fx) || Pisah(a, b, dx, dz, b.fx, b.fz) || Pisah(a, b, dx, dz, b.fz, -b.fx));
        }
        static bool Pisah(in MRKwKotak a, in MRKwKotak b, float dx, float dz, float x, float z)
        {
            float ra = a.hw * Mathf.Abs(a.fz * x - a.fx * z) + a.hd * Mathf.Abs(a.fx * x + a.fz * z);
            float rb = b.hw * Mathf.Abs(b.fz * x - b.fx * z) + b.hd * Mathf.Abs(b.fx * x + b.fz * z);
            return Mathf.Abs(dx * x + dz * z) > ra + rb - 0.05f;
        }

        bool Bebas(in MRKwKotak k)
        {
            float r = Mathf.Sqrt(k.hw * k.hw + k.hd * k.hd);
            int i0 = Klem((int)((k.x - r - ox) / 20f), 50), i1 = Klem((int)((k.x + r - ox) / 20f), 50);
            int j0 = Klem((int)((k.z - r - oz) / 20f), 50), j1 = Klem((int)((k.z + r - oz) / 20f), 50);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    var l = kisiIsi[j * 50 + i];
                    if (l == null) continue;
                    for (int n = 0; n < l.Count; n++) if (Tumpang(k, isi[l[n]])) return false;
                }
            return true;
        }

        void Tempati(in MRKwKotak k)
        {
            int idx = isi.Count; isi.Add(k);
            float r = Mathf.Sqrt(k.hw * k.hw + k.hd * k.hd);
            int i0 = Klem((int)((k.x - r - ox) / 20f), 50), i1 = Klem((int)((k.x + r - ox) / 20f), 50);
            int j0 = Klem((int)((k.z - r - oz) / 20f), 50), j1 = Klem((int)((k.z + r - oz) / 20f), 50);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                    (kisiIsi[j * 50 + i] ?? (kisiIsi[j * 50 + i] = new List<int>())).Add(idx);
        }

        bool DalamUbin(float x, float z, float r) => x - r >= ox && x + r <= ox + 1000f && z - r >= oz && z + r <= oz + 1000f;

        bool Muat(in MRKwKotak k, float jarakJalan)
        {
            if (!DalamUbin(k.x, k.z, Mathf.Sqrt(k.hw * k.hw + k.hd * k.hd))) return false;
            if (tata.data.Lahan(k.x, k.z) == 5) return false;
            return Bebas(k) && !DiJalan(k, jarakJalan);
        }

        // ------------------------------------------------------------------
        bool Bangun(byte jenis, float x, float z, float fx, float fz, float w, float d, float h, byte besar = 255, bool paksaPapan = false)
        {
            var k = new MRKwKotak(x, z, fx, fz, w / 2f, d / 2f, h + 1f);
            if (!Muat(k, 0.45f)) return false;
            Tempati(k);
            var b = new MRKwBangunan { x = x, z = z, fx = fx, fz = fz, w = w, d = d, h = h, jenis = jenis, besar = besar, varian = (byte)Ri(8), warna = (byte)Ri(12), atap = (byte)Ri(5), papan = 255 };
            if (jenis == MRJenisB.Ruko || jenis == MRJenisB.Toko || jenis == MRJenisB.Warung || jenis == MRJenisB.Bengkel || paksaPapan || (jenis == MRJenisB.Kantor && R() < 0.5f)) b.papan = (byte)Ri(48);
            if (jenis == MRJenisB.Bengkel) b.papan = (byte)(R() < 0.34f ? 2 : R() < 0.5f ? 17 : R() < 0.5f ? 40 : 41);
            tata.bangunan[tata.IndeksSel(x, z)].Add(b);
            if (jenis != MRJenisB.Spbu) tata.TambahKotak(k);
            return true;
        }

        void Prop(byte jenis, float x, float z, float fx, float fz, float a = 1f, int v = 0)
        {
            if (x < ox || x >= ox + 1000f || z < oz || z >= oz + 1000f) return;
            tata.prop[tata.IndeksSel(x, z)].Add(new MRKwProp { jenis = jenis, x = x, z = z, fx = fx, fz = fz, a = a, v = (byte)v });
        }

        // properti tegak kecil: tidak boleh di perkerasan
        bool PropBebas(byte jenis, float x, float z, float fx, float fz, float r, float a = 1f, int v = 0, bool tempati = true)
        {
            var k = new MRKwKotak(x, z, fx, fz, r, r, 2f);
            if (!Muat(k, 0.1f)) return false;
            if (tempati) Tempati(k);
            Prop(jenis, x, z, fx, fz, a, v);
            return true;
        }

        // bangunan di sisi ruas: pusat = titik di ruas + normal * (setengah + mundur + d/2)
        bool DiSisi(byte jenis, float px, float pz, float tx, float tz, int sisi, float setengah, float mundur, float w, float d, float h)
        {
            float nx = -tz * sisi, nz = tx * sisi, m = setengah + mundur + d / 2f;
            return Bangun(jenis, px + nx * m, pz + nz * m, -nx, -nz, w, d, h);
        }

        void Ukuran(byte j, out float w, out float d, out float h)
        {
            switch (j)
            {
                case MRJenisB.Ruko: w = R(4.5f, 6.5f); d = R(8f, 12f); h = 3.4f * (2 + Ri(R() < 0.15f ? 4 : 2)); break;
                case MRJenisB.Toko: w = R(5.5f, 9f); d = R(6f, 9f); h = R() < 0.7f ? 3.8f : 7f; break;
                case MRJenisB.Warung: w = R(3.5f, 5.5f); d = R(3.5f, 5f); h = R(2.7f, 3.1f); break;
                case MRJenisB.Rumah: w = R(5.5f, 9f); d = R(6f, 9f); h = R(3f, 3.7f); break;
                case MRJenisB.Rumah2: w = R(6.5f, 9f); d = R(7f, 9.5f); h = R(6f, 7f); break;
                case MRJenisB.Gedung: case MRJenisB.Kantor: w = R(13f, 22f); d = R(11f, 16f); h = 3.5f * (j == MRJenisB.Kantor ? 2 + Ri(3) : 4 + Ri(6)); break;
                case MRJenisB.Gudang: w = R(16f, 28f); d = R(13f, 20f); h = R(6f, 8f); break;
                case MRJenisB.Pabrik: w = R(28f, 44f); d = R(20f, 32f); h = R(7.5f, 10f); break;
                case MRJenisB.Minimarket: w = R(8f, 11f); d = R(8f, 10f); h = 4.2f; break;
                case MRJenisB.Bengkel: w = R(6f, 9f); d = R(6f, 8f); h = 4f; break;
                case MRJenisB.Hotel: w = R(16f, 24f); d = R(12f, 15f); h = 3.3f * (4 + Ri(5)); break;
                case MRJenisB.Bank: w = R(9f, 13f); d = R(9f, 11f); h = 7f; break;
                case MRJenisB.Masjid: w = R(9f, 13f); d = w; h = R(4.5f, 5.5f); break;
                default: w = 10f; d = 8f; h = 4f; break;
            }
        }

        byte PilihJenis(bool utama, bool kota, byte lahan)
        {
            float p = R();
            if (lahan == 3) return p < 0.42f ? MRJenisB.Pabrik : p < 0.9f ? MRJenisB.Gudang : MRJenisB.Warung;
            if (!utama) return p < 0.62f ? MRJenisB.Rumah : p < 0.76f ? MRJenisB.Rumah2 : p < 0.9f ? MRJenisB.Warung : p < 0.965f ? MRJenisB.Toko : p < 0.975f ? MRJenisB.Bengkel : p < 0.982f ? MRJenisB.Masjid : p < 0.987f ? MRJenisB.Minimarket : MRJenisB.Rumah;
            if (kota || lahan == 2)
                return p < 0.43f ? MRJenisB.Ruko : p < 0.62f ? MRJenisB.Toko : p < 0.70f ? MRJenisB.Warung : p < 0.76f ? MRJenisB.Rumah2 : p < 0.82f ? MRJenisB.Minimarket
                    : p < 0.89f ? MRJenisB.Bengkel : p < 0.935f ? MRJenisB.Gedung : p < 0.955f ? MRJenisB.Bank : p < 0.965f ? MRJenisB.Hotel : p < 0.975f ? MRJenisB.Masjid : p < 0.99f ? MRJenisB.Kantor : MRJenisB.Gudang;
            return p < 0.28f ? MRJenisB.Rumah : p < 0.48f ? MRJenisB.Warung : p < 0.68f ? MRJenisB.Toko : p < 0.78f ? MRJenisB.Ruko : p < 0.86f ? MRJenisB.Bengkel : p < 0.9f ? MRJenisB.Minimarket : p < 0.93f ? MRJenisB.Gudang : p < 0.955f ? MRJenisB.Masjid : MRJenisB.Rumah2;
        }

        // ================= pembangkitan =================
        public static MRKwTata Buat(MRKwUbinData data, MRKarawangGraf graf, MRKwPengecualian kecuali, IList<MRKwLandmark> landmark)
        {
            var g = new MRKwBangkit { tata = new MRKwTata(data), ox = data.i * 1000f, oz = data.j * 1000f };
            g.acak = (uint)(data.i * 73856093 ^ data.j * 19349663 ^ 20270102) | 1u;
            g.Jalankan(graf, kecuali, landmark);
            return g.tata;
        }

        void Jalankan(MRKarawangGraf graf, MRKwPengecualian kecuali, IList<MRKwLandmark> landmark)
        {
            var d = tata.data;
            // 1. semua perkerasan + air + rel
            var utama = new List<int>();
            var lihat = new HashSet<int>();
            int c0 = Mathf.FloorToInt((ox - 64f) / 64f), c1 = Mathf.FloorToInt((ox + 1064f) / 64f);
            int r0 = Mathf.FloorToInt((oz - 64f) / 64f), r1 = Mathf.FloorToInt((oz + 1064f) / 64f);
            for (int i = c0; i <= c1; i++)
                for (int j = r0; j <= r1; j++)
                {
                    var l = graf.SegmenDiSel(i, j);
                    if (l == null) continue;
                    for (int n = 0; n < l.Count; n++) if (lihat.Add(l[n])) utama.Add(l[n]);
                }
            utama.Sort();
            foreach (int s in utama)
            {
                Vector3 a = graf.V[graf.A[s]], b = graf.V[graf.B[s]];
                DaftarRuas(new Ruas { ax = a.x, az = a.z, bx = b.x, bz = b.z, h = graf.Setengah[s], utama = true, kelas = graf.Kelas[s], ay = a.y, by = b.y, a = graf.A[s], b = graf.B[s] });
            }
            int nUtama = ruas.Count;
            foreach (var s in d.ruas)
            {
                DaftarRuas(new Ruas { ax = s.ax, az = s.az, bx = s.bx, bz = s.bz, h = s.setengah });
                float mx = (s.ax + s.bx) / 2f, mz = (s.az + s.bz) / 2f;
                if (mx >= ox && mx < ox + 1000f && mz >= oz && mz < oz + 1000f) tata.jalanKecil[tata.IndeksSel(mx, mz)].Add(s);
            }
            foreach (var s in d.air) DaftarRuas(new Ruas { ax = s.ax, az = s.az, bx = s.bx, bz = s.bz, h = s.setengah });

            // 2. area yang harus kosong (bengkel drive-in, titik start)
            if (kecuali != null && kecuali.lingkar != null)
                foreach (var c in kecuali.lingkar)
                    if (c.x > ox - 40 && c.x < ox + 1040 && c.z > oz - 40 && c.z < oz + 1040) Tempati(new MRKwKotak(c.x, c.z, 0f, 1f, c.y, c.y, 1f));

            foreach (var p in d.pilar) { var k = new MRKwKotak(p.x, p.y, 0f, 1f, 0.75f, 0.75f, 1.5f); Tempati(k); tata.TambahKotak(k); }   // rendah: mobil di dek tidak ikut tertahan

            // 3. titik khas Karawang, lalu POI OSM (masjid, sekolah, SPBU, pasar, dll.)
            if (landmark != null) foreach (var m in landmark) if (m.x >= ox && m.x < ox + 1000f && m.z >= oz && m.z < oz + 1000f) Landmark(m);
            foreach (var p in d.poi) Poi(p);

            // 4. deretan sepanjang jalan besar
            var derajat = new Dictionary<int, int>();
            for (int n = 0; n < nUtama; n++)
            {
                var s = ruas[n]; if (s.kelas < 1 || s.kelas > 4) continue;
                derajat.TryGetValue(s.a, out int x); derajat[s.a] = x + 1;
                derajat.TryGetValue(s.b, out int y); derajat[s.b] = y + 1;
            }
            for (int n = 0; n < nUtama; n++)
            {
                var s = ruas[n];
                if (s.kelas == 0 || s.kelas == 5 || s.ay > 0.5f || s.by > 0.5f) continue;
                float L = Mathf.Sqrt((s.bx - s.ax) * (s.bx - s.ax) + (s.bz - s.az) * (s.bz - s.az));
                if (L < 1f) continue;
                float tx = (s.bx - s.ax) / L, tz = (s.bz - s.az) / L;
                for (int sisi = -1; sisi <= 1; sisi += 2)
                {
                    float at = R(0f, 2f);
                    while (at < L)
                    {
                        float px = s.ax + tx * at, pz = s.az + tz * at;
                        byte lahan = d.Lahan(px - tz * sisi * (s.h + 12f), pz + tx * sisi * (s.h + 12f));
                        bool kota = Kota(px, pz);
                        float padat = lahan == 4 ? 0.1f : kota || lahan == 2 ? 0.98f : lahan == 1 || lahan == 3 ? 0.88f : 0.42f;
                        if (R() > padat) { at += R(5f, 12f); continue; }
                        byte j = PilihJenis(true, kota, lahan);
                        Ukuran(j, out float w, out float dd, out float h);
                        float mundur = j == MRJenisB.Pabrik || j == MRJenisB.Gudang ? 7f : j == MRJenisB.Gedung || j == MRJenisB.Hotel ? 6f : 3.4f + (R() < 0.25f ? 2.5f : 0f);
                        bool jadi = DiSisi(j, px + tx * w / 2f, pz + tz * w / 2f, tx, tz, sisi, s.h, mundur, w, dd, h);
                        // ada jalur servis/paralel di sisi jalan: mundurkan ke seberangnya
                        for (int coba = 1; !jadi && coba <= 2; coba++)
                            jadi = DiSisi(j, px + tx * w / 2f, pz + tz * w / 2f, tx, tz, sisi, s.h, mundur + coba * 7.5f, w, dd, h);
                        if (jadi)
                        {
                            Depan(j, px + tx * w / 2f, pz + tz * w / 2f, tx, tz, sisi, s.h, mundur, w, kota);
                            at += w + (R() < 0.75f ? 0.15f : R(0.8f, 2.5f));
                        }
                        else if (DiSisi(MRJenisB.Warung, px + tx * 2f, pz + tz * 2f, tx, tz, sisi, s.h, 3.2f, 3.8f, 3.6f, 2.8f)) at += 4.1f;
                        else at += 2.5f;
                    }
                }
                Jalanan(s, tx, tz, L, n, derajat);
            }

            // 5. jalan lingkungan / gang
            foreach (var s in d.ruas)
            {
                if (s.tipe >= 3) continue;
                float L = Mathf.Sqrt((s.bx - s.ax) * (s.bx - s.ax) + (s.bz - s.az) * (s.bz - s.az));
                if (L < 2f) continue;
                float tx = (s.bx - s.ax) / L, tz = (s.bz - s.az) / L;
                float mx = (s.ax + s.bx) / 2f, mz = (s.az + s.bz) / 2f;
                bool punyaku = mx >= ox && mx < ox + 1000f && mz >= oz && mz < oz + 1000f;
                byte lahanM = d.Lahan(mx, mz);
                bool perum = lahanM == 1 && Sidik(mx, mz) < 0.22f;   // klaster perumahan seragam
                for (int sisi = -1; sisi <= 1; sisi += 2)
                {
                    float at = R(0f, 2f);
                    while (at < L)
                    {
                        float px = s.ax + tx * at, pz = s.az + tz * at;
                        byte lahan = d.Lahan(px - tz * sisi * 10f, pz + tx * sisi * 10f);
                        float padat = lahan == 4 ? 0.1f : lahan == 1 || lahan == 2 ? 0.94f : lahan == 3 ? 0.7f : Kota(px, pz) ? 0.85f : 0.55f;
                        if (s.tipe == 2) padat *= 0.4f;
                        if (R() > padat) { at += R(6f, 14f); continue; }
                        byte j = perum ? MRJenisB.Perumahan : PilihJenis(false, false, lahan);
                        float w, dd, h;
                        if (perum) { w = 6.5f; dd = 7f; h = 3.4f; } else Ukuran(j, out w, out dd, out h);
                        float mundur = j == MRJenisB.Warung || j == MRJenisB.Toko ? 0.8f : 1.8f;
                        if (DiSisi(j, px + tx * w / 2f, pz + tz * w / 2f, tx, tz, sisi, s.setengah, mundur, w, dd, h))
                        {
                            if ((j == MRJenisB.Rumah || j == MRJenisB.Rumah2 || j == MRJenisB.Perumahan) && (perum || R() < 0.45f))
                                Prop(MRJenisP.Pagar, px + tx * w / 2f - tz * sisi * (s.setengah + 0.7f), pz + tz * w / 2f + tx * sisi * (s.setengah + 0.7f), tz * sisi, -tx * sisi, w * 0.9f, Ri(2));
                            else if (j == MRJenisB.Warung || j == MRJenisB.Toko) Prop(MRJenisP.KilauToko, px + tx * w / 2f - tz * sisi * (s.setengah + 0.2f), pz + tz * w / 2f + tx * sisi * (s.setengah + 0.2f), tz * sisi, -tx * sisi, w);
                            at += w + (perum ? 1f : R(0.3f, 2f));
                        }
                        else at += 3f;
                    }
                }
                if (!punyaku) continue;
                // tiang listrik + kabel di sisi kiri gang
                if (Sidik(s.ax, s.az) < 0.6f)
                {
                    float m = s.setengah + 0.45f;
                    if (PropBebas(MRJenisP.Tiang, s.ax - tz * m, s.az + tx * m, tx, tz, 0.15f, 7f, 0, false))
                    {
                        if (L > 8f && L < 50f) Prop(MRJenisP.Kabel, s.ax - tz * m, s.az + tx * m, tx, tz, L, 1);
                        if (Sidik(s.bz, s.bx) < 0.3f) { Prop(MRJenisP.Lampu, s.ax - tz * m, s.az + tx * m, tz, -tx, 5f, 1); }
                    }
                }
                Gapura(s, tx, tz, L, graf);
                if (R() < 0.12f) PropBebas(MRJenisP.Motor, s.ax + tz * (s.setengah + 0.7f), s.az - tx * (s.setengah + 0.7f), tx, tz, 0.5f, 1f, Ri(3));
            }

            // 6. isi belakang deretan (permukiman padat) + pepohonan di lahan kosong
            for (float gx = ox + 8f; gx < ox + 1000f; gx += 13f)
                for (float gz = oz + 8f; gz < oz + 1000f; gz += 13f)
                {
                    float x = gx + R(-3f, 3f), z = gz + R(-3f, 3f);
                    byte lahan = d.Lahan(x, z);
                    float jr = JalanTerdekat(x, z, 56f, out float qx, out float qz);
                    if ((lahan == 1 || lahan == 2) && jr < 45f && R() < 0.8f)
                    {
                        float fx = (qx - x) / Mathf.Max(0.1f, jr), fz = (qz - z) / Mathf.Max(0.1f, jr);
                        if (Bangun(R() < 0.85f ? MRJenisB.Rumah : MRJenisB.Rumah2, x, z, fx, fz, R(6f, 9f), R(6f, 8.5f), R(3f, 3.6f))) continue;
                    }
                    // tanah kosong di dalam kota (tanpa tag lahan OSM) diisi kampung/ruko
                    if (lahan == 0 && jr < 55f && jr > 0.5f && Kota(x, z) && R() < 0.62f)
                    {
                        float fx = (qx - x) / Mathf.Max(0.1f, jr), fz = (qz - z) / Mathf.Max(0.1f, jr);
                        if (Bangun(R() < 0.75f ? MRJenisB.Rumah : R() < 0.5f ? MRJenisB.Rumah2 : MRJenisB.Toko, x, z, fx, fz, R(6f, 9.5f), R(6f, 8.5f), R(3f, 3.8f))) continue;
                    }
                    if (lahan == 4) { if (R() < 0.08f) PropBebas(MRJenisP.Rumput, x, z, 1f, 0f, 0.6f, R(1f, 2f), 0, false); else if (R() < 0.012f) PropBebas(MRJenisP.Pohon, x, z, 1f, 0f, 1f, R(5f, 8f), 1 + Ri(3), false); continue; }
                    float p = R();
                    if (jr < 60f && p < 0.17f) PropBebas(MRJenisP.Pohon, x, z, 1f, 0f, 0.9f, R(4f, 7.5f), Ri(4), false);
                    else if (p < 0.23f) PropBebas(MRJenisP.Semak, x, z, 1f, 0f, 0.7f, R(0.8f, 1.8f), 0, false);
                    else if (p < 0.27f) PropBebas(MRJenisP.Rumput, x, z, 1f, 0f, 0.5f, R(0.8f, 1.6f), 0, false);
                }
        }

        static float Sidik(float x, float z) { float v = Mathf.Sin(x * 12.9898f + z * 78.233f) * 43758.547f; return v - Mathf.Floor(v); }

        float JalanTerdekat(float x, float z, float maks, out float qx, out float qz)
        {
            float best = maks; qx = x; qz = z;
            int i0 = Klem((int)((x - maks - ox) / 25f), 40), i1 = Klem((int)((x + maks - ox) / 25f), 40);
            int j0 = Klem((int)((z - maks - oz) / 25f), 40), j1 = Klem((int)((z + maks - oz) / 25f), 40);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    var l = kisiRuas[j * 40 + i];
                    if (l == null) continue;
                    for (int n = 0; n < l.Count; n++)
                    {
                        var s = ruas[l[n]];
                        float dx = s.bx - s.ax, dz = s.bz - s.az, l2 = dx * dx + dz * dz;
                        float t = l2 > 1e-4f ? Mathf.Clamp01(((x - s.ax) * dx + (z - s.az) * dz) / l2) : 0f;
                        float ex = s.ax + dx * t - x, ez = s.az + dz * t - z, e = Mathf.Sqrt(ex * ex + ez * ez);
                        if (e < best) { best = e; qx = s.ax + dx * t; qz = s.az + dz * t; }
                    }
                }
            return best;
        }

        // isi pelataran depan bangunan di jalan besar
        void Depan(byte j, float px, float pz, float tx, float tz, int sisi, float h, float mundur, float w, bool kota)
        {
            float nx = -tz * sisi, nz = tx * sisi;
            bool niaga = j == MRJenisB.Ruko || j == MRJenisB.Toko || j == MRJenisB.Warung || j == MRJenisB.Minimarket || j == MRJenisB.Bengkel;
            if (!niaga) { if (j == MRJenisB.Pabrik && R() < 0.6f) Prop(MRJenisP.Pos, px + tx * (w / 2f - 2f) + nx * (h + 3.5f), pz + tz * (w / 2f - 2f) + nz * (h + 3.5f), -nx, -nz, 2.4f); return; }
            Prop(MRJenisP.KilauToko, px + nx * (h + 1f), pz + nz * (h + 1f), -nx, -nz, w);
            float p = R();
            if (p < 0.35f) { int n = 1 + Ri(3); for (int i = 0; i < n; i++) PropBebas(MRJenisP.Motor, px + tx * (i * 0.9f - 1f) + nx * (h + mundur - 1.1f), pz + tz * (i * 0.9f - 1f) + nz * (h + mundur - 1.1f), nx, nz, 0.35f, 1f, Ri(3)); }
            else if (p < 0.44f && mundur > 5f && w > 4.5f)
            {
                var k = new MRKwKotak(px + nx * (h + 3.4f), pz + nz * (h + 3.4f), tx, tz, 0.9f, 2f, 1.5f);
                if (!DiJalan(k, 0.6f) && Bebas(k)) { Tempati(k); tata.TambahKotak(k); Prop(MRJenisP.Mobil, k.x, k.z, tx, tz, 4f, Ri(3)); }
            }
            else if (p < 0.52f) PropBebas(MRJenisP.Gerobak, px + nx * (h + 2.3f), pz + nz * (h + 2.3f), -nx, -nz, 0.7f, 1.7f, Ri(2));
            else if (p < 0.56f && kota) PropBebas(MRJenisP.Tenda, px + nx * (h + 2.5f), pz + nz * (h + 2.5f), -nx, -nz, 0.9f, Mathf.Min(w, 5f));
            if (R() < 0.07f) Prop(MRJenisP.Spanduk, px + nx * (h + 2f), pz + nz * (h + 2f), -nx, -nz, Mathf.Min(w, 5f), Ri(6));
        }

        void Jalanan(Ruas s, float tx, float tz, float L, int n, Dictionary<int, int> derajat)
        {
            float mx = (s.ax + s.bx) / 2f, mz = (s.az + s.bz) / 2f;
            bool punyaku = mx >= ox && mx < ox + 1000f && mz >= oz && mz < oz + 1000f;
            if (!punyaku) return;
            float nx = -tz, nz = tx, h = s.h;
            // lampu jalan berselang kiri/kanan (titik sudah diperiksa bebas dari perkerasan lain)
            int sisiLampu = (s.a & 1) == 0 ? 1 : -1;
            if (L > 12f || Sidik(s.ax, s.az) < 0.45f)
                PropBebas(MRJenisP.Lampu, s.ax + tx * 2f + nx * sisiLampu * (h + 0.6f), s.az + tz * 2f + nz * sisiLampu * (h + 0.6f), -nx * sisiLampu, -nz * sisiLampu, 0.15f, 7.5f, 0, false);
            // tiang listrik + kabel
            float m = h + 2.2f;
            if (PropBebas(MRJenisP.Tiang, s.ax + nx * m, s.az + nz * m, tx, tz, 0.15f, 9f, 0, false) && L > 6f) Prop(MRJenisP.Kabel, s.ax + nx * m, s.az + nz * m, tx, tz, L);
            for (float at = R(3f, 12f); at < L; at += R(9f, 18f))
            {
                int sisi = R() < 0.5f ? 1 : -1;
                float px = s.ax + tx * at + nx * sisi * (h + 1.4f), pz = s.az + tz * at + nz * sisi * (h + 1.4f);
                float p = R();
                if (p < 0.5f) PropBebas(MRJenisP.Pohon, px, pz, tx, tz, 0.5f, R(4f, 6.5f), Ri(3), false);
                else if (p < 0.75f) PropBebas(MRJenisP.Semak, px, pz, tx, tz, 0.5f, R(0.6f, 1.1f), 0, false);
                else PropBebas(MRJenisP.Rumput, px, pz, tx, tz, 0.4f, R(0.7f, 1.2f), 0, false);
            }
            if (Sidik(s.bx, s.bz) < 0.12f) PropBebas(MRJenisP.Rambu, s.ax + nx * -(h + 0.8f), s.az + nz * -(h + 0.8f), -tx, -tz, 0.2f, 2.4f, Ri(4), false);
            if (Sidik(s.bz, s.ax) < 0.035f) PropBebas(MRJenisP.Halte, mx - nx * (h + 2.2f), mz - nz * (h + 2.2f), nx, nz, 1.6f, 4f);
            if (Sidik(s.ax, s.bz) < 0.04f) PropBebas(MRJenisP.Baliho, mx + nx * (h + 2.6f), mz + nz * (h + 2.6f), -tx, -tz, 0.5f, 6f, Ri(4), false);
            // trotoar di luar pusat kota (di pusat kota sudah ada di ubin dasar)
            byte lahan = tata.data.Lahan(mx + nx * 12f, mz + nz * 12f);
            if (!Kota(s.ax, s.az) && (lahan == 1 || lahan == 2) && L > 8f)
                for (int sisi = -1; sisi <= 1; sisi += 2)
                {
                    var k = new MRKwKotak(mx + nx * sisi * (h + 0.9f), mz + nz * sisi * (h + 0.9f), tx, tz, 0.9f, L / 2f - 2f, 0.2f);
                    if (!DiJalan(k, -0.05f)) Prop(MRJenisP.Trotoar, k.x, k.z, tx, tz, L - 4f);
                }
            // zebra cross + lampu merah di persimpangan jalan besar
            for (int ujung = 0; ujung < 2; ujung++)
            {
                int v = ujung == 0 ? s.a : s.b;
                if (!derajat.TryGetValue(v, out int dr) || dr < 3 || L < 10f) continue;
                float at = ujung == 0 ? Mathf.Min(h + 3f, L - 2f) : Mathf.Max(L - h - 3f, 2f);
                float zx = s.ax + tx * at, zz = s.az + tz * at;
                Prop(MRJenisP.Zebra, zx, zz, tx, tz, h * 2f);
                if (s.kelas <= 3)
                {
                    float arah = ujung == 0 ? 1f : -1f;   // menghadap kendaraan yang mendekati simpang (lajur kiri)
                    float lx = zx + tx * arah * 1.8f - nx * arah * (h + 0.6f), lz = zz + tz * arah * 1.8f - nz * arah * (h + 0.6f);
                    PropBebas(MRJenisP.LampuMerah, lx, lz, tx * arah, tz * arah, 0.15f, 4.6f, 0, false);
                }
            }
        }

        // gapura perumahan/kampung di mulut gang yang menyambung ke jalan besar
        void Gapura(MRKwRuas s, float tx, float tz, float L, MRKarawangGraf graf)
        {
            if (s.tipe > 1 || L < 9f || Sidik(s.ax, s.bz) > 0.5f) return;
            for (int ujung = 0; ujung < 2; ujung++)
            {
                float ex = ujung == 0 ? s.ax : s.bx, ez = ujung == 0 ? s.az : s.bz, arah = ujung == 0 ? 1f : -1f;
                if (!graf.Terdekat(new Vector3(ex, 0f, ez), 1f, out var q) || q.jarak > 3f) continue;
                float mundur = Mathf.Min(L - 1f, graf.Setengah[q.seg] + 3f);
                Prop(MRJenisP.Gapura, ex + tx * arah * mundur, ez + tz * arah * mundur, -tx * arah, -tz * arah, s.setengah * 2f + 1.2f, (int)(Sidik(ez, ex) * 4f) & 3);
                return;
            }
        }

        void Poi(MRKwPoi p)
        {
            byte jenis; float w, d, h; byte besar;
            switch (p.tipe)
            {
                case 0: jenis = MRJenisB.Masjid; w = 14f; d = 14f; h = 5.5f; besar = 4; break;
                case 1: jenis = MRJenisB.Sekolah; w = 30f; d = 9f; h = 7f; besar = (byte)(Sidik(p.x, p.z) < 0.6f ? 2 : 3); break;
                case 2: jenis = MRJenisB.Spbu; w = 20f; d = 14f; h = 5f; besar = 1; break;
                case 3: jenis = MRJenisB.Pasar; w = 30f; d = 18f; h = 5f; besar = 255; break;
                case 4: jenis = MRJenisB.RumahSakit; w = 30f; d = 16f; h = 14f; besar = 7; break;
                case 5: jenis = MRJenisB.Bank; w = 11f; d = 10f; h = 7f; besar = 8; break;
                case 6: jenis = MRJenisB.Mall; w = 40f; d = 24f; h = 13f; besar = 9; break;
                case 7: jenis = MRJenisB.Minimarket; w = 10f; d = 9f; h = 4.2f; besar = 0; break;
                case 8: jenis = MRJenisB.Mall; w = 24f; d = 16f; h = 8f; besar = 26; break;
                case 9: jenis = MRJenisB.Hotel; w = 20f; d = 13f; h = 20f; besar = 6; break;
                default: jenis = MRJenisB.Kantor; w = 14f; d = 12f; h = 7f; besar = 255; break;
            }
            TaruhDekat(jenis, p.x, p.z, w, d, h, besar);
        }

        // gedung menghadap jalan terdekat; digeser menjauh dari jalan sampai muat
        bool TaruhDekat(byte jenis, float x, float z, float w, float d, float h, byte besar)
        {
            float jr = JalanTerdekat(x, z, 90f, out float qx, out float qz);
            float fx = 0f, fz = 1f;
            if (jr < 89f && jr > 0.5f) { fx = (qx - x) / jr; fz = (qz - z) / jr; }
            else if (jr <= 0.5f) { fx = 1f; fz = 0f; }
            for (int skala = 0; skala < 3; skala++)
            {
                // 40 posisi mundur dari jalan, lalu (khusus gedung besar) melingkar sampai 100 m
                int lingkar = w >= 20f ? 96 : 0;
                for (int i = 0; i < 40 + lingkar; i++)
                {
                    float maju = (i / 5) * 6f, geser = ((i % 5 + 1) / 2) * 9f * (i % 2 == 0 ? 1f : -1f);
                    float cx = x - fx * maju + fz * geser, cz = z - fz * maju - fx * geser;
                    if (i >= 40)
                    {
                        int n = i - 40; float a = (n % 16) * Mathf.PI / 8f, rr = 25f + (n / 16) * 15f;
                        cx = x + Mathf.Cos(a) * rr; cz = z + Mathf.Sin(a) * rr;
                    }
                    if (Bangun(jenis, cx, cz, fx, fz, w, d, h, besar))
                    {
                        float ex = cx + fx * (d / 2f + 4f), ez = cz + fz * (d / 2f + 4f);
                        if (jenis == MRJenisB.Spbu)
                        {
                            tata.halaman.Add(new MRKwKotak(cx, cz, fx, fz, w / 2f + 2f, d / 2f + 3f, 0f));
                            for (int a = -1; a <= 1; a += 2)
                            {
                                var k = new MRKwKotak(cx + fz * a * 4.5f, cz - fx * a * 4.5f, fx, fz, 0.35f, 1.1f, 1.6f);
                                tata.TambahKotak(k); Prop(MRJenisP.Pompa, k.x, k.z, fx, fz, 1.7f);
                            }
                        }
                        if (jenis == MRJenisB.Mall || jenis == MRJenisB.Pasar) Parkiran(cx + fx * (d / 2f + 6f), cz + fz * (d / 2f + 6f), fx, fz, w, 10f);
                        Prop(MRJenisP.KilauToko, ex, ez, fx, fz, Mathf.Min(w, 20f));
                        return true;
                    }
                }
                w *= 0.7f; d *= 0.7f;
            }
            return false;
        }

        void Parkiran(float x, float z, float fx, float fz, float w, float d)
        {
            var k = new MRKwKotak(x, z, fx, fz, w / 2f, d / 2f, 0f);
            if (!Muat(k, 0.2f)) return;
            Tempati(k); tata.halaman.Add(k);
            for (float u = -w / 2f + 2f; u < w / 2f - 1f; u += 3f)
            {
                if (R() < 0.45f) continue;
                var m = new MRKwKotak(x + fz * u, z - fx * u, fx, fz, 0.9f, 2f, 1.5f);
                tata.TambahKotak(m); Prop(MRJenisP.Mobil, m.x, m.z, fx, fz, 4f, Ri(3));
            }
        }

        void Landmark(MRKwLandmark m)
        {
            switch (m.label)
            {
                case "ALUN-ALUN KARAWANG":
                    Bangun(MRJenisB.Tugu, m.x + 6f, m.z + 6f, 0f, -1f, 3f, 3f, 11f, 18);
                    for (int i = 0; i < 32; i++)
                    {
                        float a = i * Mathf.PI / 16f, r = i % 2 == 0 ? 34f : 24f;
                        float x = m.x + Mathf.Cos(a) * r, z = m.z + Mathf.Sin(a) * r;
                        if (i % 4 == 1) PropBebas(MRJenisP.Lampu, x, z, -Mathf.Cos(a), -Mathf.Sin(a), 0.3f, 5f, 1);
                        else if (i % 8 == 3) PropBebas(MRJenisP.Gerobak, x, z, -Mathf.Cos(a), -Mathf.Sin(a), 0.8f, 1.8f, i / 8 % 2);
                        else PropBebas(MRJenisP.Pohon, x, z, 1f, 0f, 0.8f, 6f + i % 3, i % 3 == 0 ? 1 : 0);
                    }
                    TaruhDekat(MRJenisB.Masjid, m.x - 55f, m.z, 28f, 26f, 8f, 5);
                    Tempati(new MRKwKotak(m.x, m.z, 0f, 1f, 30f, 30f, 0f));
                    break;
                case "KCP GALUH MAS": TaruhDekat(MRJenisB.Mall, m.x, m.z, 62f, 34f, 17f, 10); break;
                case "TECHNOMART": TaruhDekat(MRJenisB.Mall, m.x, m.z, 48f, 28f, 14f, 11); break;
                case "FESTIVE WALK": TaruhDekat(MRJenisB.Mall, m.x, m.z, 44f, 18f, 9f, 12); break;
                case "RESINDA PARK MALL": TaruhDekat(MRJenisB.Mall, m.x, m.z, 58f, 36f, 18f, 13); break;
                case "PASAR JOHAR": TaruhDekat(MRJenisB.Pasar, m.x, m.z, 46f, 24f, 6f, 14); Lapak(m.x, m.z); break;
                case "STASIUN KARAWANG": TaruhDekat(MRJenisB.Stasiun, m.x, m.z, 44f, 14f, 7f, 15); break;
                case "STASIUN CIKAMPEK": TaruhDekat(MRJenisB.Stasiun, m.x, m.z, 44f, 14f, 7f, 16); break;
                case "PASAR CIKAMPEK": TaruhDekat(MRJenisB.Pasar, m.x, m.z, 40f, 22f, 6f, 17); Lapak(m.x, m.z); break;
                case "LOTTE GROSIR": TaruhDekat(MRJenisB.Mall, m.x, m.z, 46f, 30f, 10f, 19); break;
                case "MALL CIKAMPEK": TaruhDekat(MRJenisB.Mall, m.x, m.z, 40f, 26f, 13f, 20); break;
                default: TaruhDekat(MRJenisB.Mall, m.x, m.z, 36f, 24f, 12f, 9); break;
            }
        }

        void Lapak(float x, float z)
        {
            for (int i = 0; i < 60; i++)
            {
                float a = R(0f, Mathf.PI * 2f), r = R(14f, 55f);
                float px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
                float jr = JalanTerdekat(px, pz, 30f, out float qx, out float qz);
                float fx = jr > 0.5f && jr < 30f ? (qx - px) / jr : 0f, fz = jr > 0.5f && jr < 30f ? (qz - pz) / jr : 1f;
                PropBebas(R() < 0.5f ? MRJenisP.Gerobak : MRJenisP.Tenda, px, pz, fx, fz, 1.2f, R(1.8f, 2.6f), Ri(2));
            }
        }
    }

    public struct MRKwLandmark { public string label; public float x, z; }
}
