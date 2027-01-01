// =============================================================================
//  Midnight Rush - JELAJAH KARAWANG: graf jalan OSM (logika murni, tanpa MonoBehaviour).
//  Koordinat "global" dalam meter dari titik start Galuh Mas (x = timur, z = utara).
//  Data: (c) OpenStreetMap contributors, ODbL.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MidnightRush.Karawang
{
    public struct MRProyeksi
    {
        public int seg;
        public float t, jarak;     // t 0..1 di segmen, jarak horizontal ke garis tengah
        public Vector3 titik;      // titik di garis tengah (y = tinggi jalan)
    }

    public class MRKarawangGraf
    {
        public Vector3[] V;
        public int[] A, B;
        public byte[] Kelas, Flag;
        public float[] Setengah;   // setengah lebar jalan (m)
        public int[] NamaIdx;
        public string[] Nama;
        public List<int>[] Tetangga;   // per titik: indeks segmen
        const float Sel = 64f;
        public const float ToleransiTinggi = 1.3f;   // beda tinggi > ini = jalan lain (atas/bawah)
        readonly Dictionary<long, List<int>> kisi = new Dictionary<long, List<int>>();

        public int JumlahSegmen => A.Length;
        public bool SatuArah(int s) => (Flag[s] & 1) != 0;
        public float Panjang(int s) => Datar(V[A[s]], V[B[s]]);
        public static float Datar(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static MRKarawangGraf Baca(byte[] data)
        {
            using (var r = new BinaryReader(new MemoryStream(data)))
            {
                if (new string(r.ReadChars(4)) != "KRWG") throw new InvalidDataException("graf.bytes rusak");
                int nv = (int)r.ReadUInt32(), ns = (int)r.ReadUInt32();
                var g = new MRKarawangGraf
                {
                    V = new Vector3[nv], A = new int[ns], B = new int[ns], Kelas = new byte[ns],
                    Flag = new byte[ns], Setengah = new float[ns], NamaIdx = new int[ns], Tetangga = new List<int>[nv],
                };
                for (int i = 0; i < nv; i++)
                {
                    float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle();
                    g.V[i] = new Vector3(x, y, z);
                    g.Tetangga[i] = new List<int>(2);
                }
                for (int i = 0; i < ns; i++)
                {
                    g.A[i] = (int)r.ReadUInt32(); g.B[i] = (int)r.ReadUInt32();
                    g.Kelas[i] = r.ReadByte(); g.Flag[i] = r.ReadByte();
                    g.Setengah[i] = r.ReadUInt16() / 20f; g.NamaIdx[i] = r.ReadUInt16();
                    g.Tetangga[g.A[i]].Add(i); g.Tetangga[g.B[i]].Add(i);
                    g.Daftarkan(i);
                }
                g.Nama = new string[r.ReadUInt16()];
                for (int i = 0; i < g.Nama.Length; i++)
                    g.Nama[i] = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
                return g;
            }
        }

        static long Kunci(int i, int j) => ((long)i << 32) ^ (uint)j;

        void Daftarkan(int s)
        {
            Vector3 a = V[A[s]], b = V[B[s]];
            int i0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / Sel), i1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x) / Sel);
            int j0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z) / Sel), j1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z) / Sel);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    if (!kisi.TryGetValue(Kunci(i, j), out var l)) kisi[Kunci(i, j)] = l = new List<int>();
                    l.Add(s);
                }
        }

        public MRProyeksi Proyeksi(Vector3 p, int s)
        {
            Vector3 a = V[A[s]], b = V[B[s]];
            float dx = b.x - a.x, dz = b.z - a.z, l2 = dx * dx + dz * dz;
            float t = l2 > 1e-6f ? Mathf.Clamp01(((p.x - a.x) * dx + (p.z - a.z) * dz) / l2) : 0f;
            var q = new Vector3(a.x + dx * t, Mathf.Lerp(a.y, b.y, t), a.z + dz * t);
            return new MRProyeksi { seg = s, t = t, titik = q, jarak = Datar(p, q) };
        }

        // daftar segmen pada satu sel kisi 64 m (baca saja; aman dipakai thread latar)
        public List<int> SegmenDiSel(int i, int j) => kisi.TryGetValue(Kunci(i, j), out var l) ? l : null;

        // segmen di sekitar p (radius <= 64 m); boleh terulang, pemanggil hanya mencari minimum
        IEnumerable<int> Sekitar(Vector3 p, int cincin)
        {
            int ci = Mathf.FloorToInt(p.x / Sel), cj = Mathf.FloorToInt(p.z / Sel);
            for (int i = ci - cincin; i <= ci + cincin; i++)
                for (int j = cj - cincin; j <= cj + cincin; j++)
                    if (kisi.TryGetValue(Kunci(i, j), out var l))
                        for (int k = 0; k < l.Count; k++) yield return l[k];
        }

        // jalan terdekat yang tingginya cocok (flyover dan jalan di bawahnya tidak tertukar)
        public bool Terdekat(Vector3 p, float toleransiY, out MRProyeksi hasil, int cincin = 1)
        {
            hasil = default;
            float best = float.MaxValue;
            foreach (int s in Sekitar(p, cincin))
            {
                var q = Proyeksi(p, s);
                if (Mathf.Abs(q.titik.y - p.y) > toleransiY) continue;
                if (q.jarak < best) { best = q.jarak; hasil = q; }
            }
            return best < float.MaxValue;
        }

        // Gabungan semua pita jalan = area yang boleh dilalui, jadi persimpangan otomatis terbuka.
        // true = posisi dikoreksi (menabrak tepi). "keluar" = arah dari jalan ke dinding.
        public bool Tahan(ref Vector3 pos, float radiusMobil, out Vector3 keluar, out MRProyeksi jalan)
        {
            keluar = Vector3.zero; jalan = default;
            float terbaikDalam = float.MaxValue, terbaikLuar = float.MaxValue;
            bool dalam = false, ada = false;
            MRProyeksi luar = default;
            foreach (int s in Sekitar(pos, 1))
            {
                var q = Proyeksi(pos, s);
                float dy = Mathf.Abs(q.titik.y - pos.y);
                if (dy > ToleransiTinggi) continue;
                ada = true;
                float batas = Mathf.Max(0.5f, Setengah[s] - radiusMobil);
                float lebih = q.jarak - batas;
                if (lebih <= 0f)
                {
                    // posisi melintang yang menentukan di percabangan ramp; beda tinggi hanya pemecah seri
                    float nilai = q.jarak / batas + dy * 0.5f;
                    if (nilai < terbaikDalam) { terbaikDalam = nilai; jalan = q; dalam = true; }
                }
                else if (lebih < terbaikLuar) { terbaikLuar = lebih; luar = q; }
            }
            if (dalam) { pos.y = jalan.titik.y; return false; }
            if (!ada && !Terdekat(new Vector3(pos.x, pos.y, pos.z), 50f, out luar, 2)) return false;
            jalan = luar;
            Vector3 d = pos - luar.titik; d.y = 0f;
            float jarak = d.magnitude;
            if (jarak < 1e-4f) return false;
            keluar = d / jarak;
            float maks = Mathf.Max(0.5f, Setengah[luar.seg] - radiusMobil);
            pos = luar.titik + keluar * maks;
            return true;
        }

        // A*: daftar titik dari awal ke tujuan (arah satu arah diabaikan: dipakai jarak misi)
        public List<int> Jalur(int awal, int tujuan, int batasBuka = 8000)
        {
            var asal = new Dictionary<int, int> { { awal, awal } };
            var biaya = new Dictionary<int, float> { { awal, 0f } };
            var antre = new SortedSet<(float f, int v)> { (Datar(V[awal], V[tujuan]), awal) };
            int buka = 0;
            while (antre.Count > 0 && buka++ < batasBuka)
            {
                var atas = antre.Min; antre.Remove(atas);
                int v = atas.v;
                if (v == tujuan) break;
                foreach (int s in Tetangga[v])
                {
                    int u = A[s] == v ? B[s] : A[s];
                    float c = biaya[v] + Panjang(s);
                    if (biaya.TryGetValue(u, out float lama))
                    {
                        if (lama <= c) continue;
                        antre.Remove((lama + Datar(V[u], V[tujuan]), u));
                    }
                    biaya[u] = c; asal[u] = v;
                    antre.Add((c + Datar(V[u], V[tujuan]), u));
                }
            }
            if (!asal.ContainsKey(tujuan)) return null;
            var jalur = new List<int> { tujuan };
            for (int v = tujuan; v != awal; v = asal[v]) jalur.Add(asal[v]);
            jalur.Reverse();
            return jalur;
        }

        public float PanjangJalur(List<int> j)
        {
            float n = 0f;
            if (j != null) for (int i = 1; i < j.Count; i++) n += Datar(V[j[i - 1]], V[j[i]]);
            return n;
        }

        // segmen lanjutan di titik v: paling lurus (acak = 0) atau pilihan acak tanpa putar balik
        public int Lanjut(int dari, int v, bool patuhArah, float acak)
        {
            Vector3 masuk = V[v] - V[A[dari] == v ? B[dari] : A[dari]];
            masuk.y = 0f; masuk.Normalize();
            int n = 0, pilih = -1; float terbaik = -2f;
            var calon = new List<int>(4);
            foreach (int s in Tetangga[v])
            {
                if (s == dari) continue;
                if (patuhArah && SatuArah(s) && A[s] != v) continue;
                Vector3 k = V[A[s] == v ? B[s] : A[s]] - V[v];
                k.y = 0f; k.Normalize();
                float lurus = Vector3.Dot(masuk, k);
                if (lurus < -0.5f) continue;
                calon.Add(s); n++;
                if (lurus > terbaik) { terbaik = lurus; pilih = s; }
            }
            if (n == 0) return -1;
            return acak > 0.5f ? calon[Mathf.Min(n - 1, (int)((acak - 0.5f) * 2f * n))] : pilih;
        }

    }

    // mobil traffic santai: lajur KIRI (Indonesia), patuh satu arah, belok acak di persimpangan
    public class MRKarawangMobil
    {
        public int seg, arah = 1;        // arah +1 = A->B
        public float s, laju, mau = 10f, lajur;
        public Vector3 pos, maju = Vector3.forward;
        public bool aktif;

        public void Taruh(MRKarawangGraf g, int segmen, float acak)
        {
            seg = segmen;
            arah = g.SatuArah(segmen) || acak < 0.5f ? 1 : -1;
            s = g.Panjang(segmen) * 0.5f;
            mau = 8f + acak * 5f; laju = mau;
            lajur = g.SatuArah(segmen) ? (acak < 0.5f ? 0.45f : -0.45f) : 0.5f;
            aktif = true;
            Posisikan(g);
        }

        public void Tick(MRKarawangGraf g, float dt, Vector3 pemain, float acak)
        {
            if (!aktif) return;
            Vector3 d = pemain - pos;
            float depan = Vector3.Dot(d, maju), samping = Mathf.Abs(d.x * maju.z - d.z * maju.x);
            float target = depan > 0f && depan < 14f && samping < 2.8f && Mathf.Abs(d.y) < 2f ? 0f : mau;
            laju = Mathf.MoveTowards(laju, target, (target < laju ? 12f : 4f) * dt);
            s += laju * dt;
            for (int i = 0; i < 4 && s > g.Panjang(seg); i++)
            {
                int v = arah > 0 ? g.B[seg] : g.A[seg];
                int n = g.Lanjut(seg, v, true, acak);
                if (n < 0) { aktif = false; return; }   // jalan buntu: didaur ulang
                s -= g.Panjang(seg);
                seg = n; arah = g.A[n] == v ? 1 : -1;
            }
            Posisikan(g);
        }

        void Posisikan(MRKarawangGraf g)
        {
            Vector3 a = g.V[arah > 0 ? g.A[seg] : g.B[seg]], b = g.V[arah > 0 ? g.B[seg] : g.A[seg]];
            float l = MRKarawangGraf.Datar(a, b);
            var t = b - a;
            var datar = new Vector3(t.x, 0f, t.z);
            if (datar.sqrMagnitude > 1e-6f) maju = datar.normalized;
            var kiri = new Vector3(-maju.z, 0f, maju.x);
            pos = Vector3.Lerp(a, b, l > 0.01f ? Mathf.Clamp01(s / l) : 0f) + kiri * (g.Setengah[seg] * lajur);
        }
    }

}
