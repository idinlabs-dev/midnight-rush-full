// =============================================================================
//  Midnight Rush - jelajah bebas: tinggi tanah, jenis permukaan, dan tabrakan
//  HANYA dengan benda yang terlihat (gedung, pilar, mobil parkir, pagar dek
//  flyover/jembatan) serta tepi peta kota. Logika murni (bisa diuji tanpa Unity).
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.Karawang
{
    public enum MRPermukaan { Aspal, Tanah, Rumput, Air }

    public struct MRKwHasil
    {
        public MRPermukaan permukaan;
        public float benturan;      // kecepatan masuk ke penghalang (m/s), 0 = tidak kena
        public Vector3 normal;      // arah menjauh dari penghalang
        public int segUtama;        // -1 bila tidak di jalan besar
        public string jalanKecil;   // nama jalan lingkungan (boleh null)
        public bool tepiPeta;
    }

    public class MRKwMedan
    {
        public MRKarawangGraf graf;
        public Func<int, int, MRKwTata> tata;      // null = belum dimuat
        public float minX, maxX, minZ, maxZ;
        public readonly List<MRKwKotak> tambahan = new List<MRKwKotak>();   // dinding bengkel drive-in
        const float TinggiMobil = 1.3f;

        public static void Koefisien(MRPermukaan p, out float grip, out float traksi, out float rem, out float laju, out float hambatan)
        {
            switch (p)
            {
                case MRPermukaan.Tanah: grip = 0.55f; traksi = 0.82f; rem = 0.72f; laju = 0.78f; hambatan = 0.05f; break;
                case MRPermukaan.Rumput: grip = 0.42f; traksi = 0.72f; rem = 0.6f; laju = 0.65f; hambatan = 0.09f; break;
                case MRPermukaan.Air: grip = 0.35f; traksi = 0.5f; rem = 0.5f; laju = 0.3f; hambatan = 0.7f; break;
                default: grip = 1f; traksi = 1f; rem = 1f; laju = 1f; hambatan = 0f; break;
            }
        }

        // pos/vel dalam koordinat global; radius = setengah lebar badan mobil
        public MRKwHasil Gerak(ref Vector3 pos, ref Vector3 vel, Vector3 maju, float dt)
        {
            var h = new MRKwHasil { segUtama = -1 };

            // ---- tepi peta kota ----
            if (pos.x < minX) { pos.x = minX; Pantul(ref vel, Vector3.right, ref h); h.tepiPeta = true; }
            if (pos.x > maxX) { pos.x = maxX; Pantul(ref vel, Vector3.left, ref h); h.tepiPeta = true; }
            if (pos.z < minZ) { pos.z = minZ; Pantul(ref vel, Vector3.forward, ref h); h.tepiPeta = true; }
            if (pos.z > maxZ) { pos.z = maxZ; Pantul(ref vel, Vector3.back, ref h); h.tepiPeta = true; }

            // ---- pagar dek (terlihat) & benda padat: tiga lingkaran badan, beberapa putaran ----
            for (int putaran = 0; putaran < 3; putaran++)
            {
                var awalPutaran = pos;
                for (int c = 0; c < 3; c++)
                {
                    float geser = c == 0 ? 1.15f : c == 1 ? -1.15f : 0f;
                    Vector3 p = pos + maju * geser, asal = p;
                    Pagar(ref p, ref vel, ref h);
                    Benda(ref p, ref vel, 0.95f, ref h);
                    pos += p - asal;
                }
                if (MRKarawangGraf.Datar(pos, awalPutaran) < 0.01f) break;
            }
            // celah terlalu sempit: pusat mobil tidak boleh masuk benda, kembali ke posisi aman terakhir
            if (PusatDiDalam(pos))
            {
                if (adaAman && MRKarawangGraf.Datar(pos, aman) < 6f) { pos.x = aman.x; pos.z = aman.z; vel *= -0.15f; }
            }
            else { aman = pos; adaAman = true; }

            // ---- tinggi & permukaan ----
            float terbaik = float.MaxValue, y = 0f;
            bool diAspal = false, dekatJalan = false;
            var sekitar = Sel(pos);
            for (int i = 0; i < sekitar.Count; i++)
            {
                int s = sekitar[i];
                var q = graf.Proyeksi(pos, s);
                float dy = Mathf.Abs(q.titik.y - pos.y);
                if (dy > MRKarawangGraf.ToleransiTinggi) continue;
                float half = graf.Setengah[s];
                if (q.jarak <= half + 0.2f)
                {
                    float nilai = q.jarak / half + dy * 0.5f;
                    if (nilai < terbaik) { terbaik = nilai; y = q.titik.y; h.segUtama = s; diAspal = true; }
                }
                else if (q.jarak <= half + 1.9f && q.titik.y < 0.5f) dekatJalan = true;   // trotoar
            }

            var t = tata(Mathf.FloorToInt(pos.x / 1000f), Mathf.FloorToInt(pos.z / 1000f));
            if (diAspal) h.permukaan = MRPermukaan.Aspal;
            else h.permukaan = Permukaan(t, pos, dekatJalan, out h.jalanKecil);

            if (diAspal) pos.y = Mathf.Abs(y - pos.y) < 0.6f ? y : Mathf.MoveTowards(pos.y, y, 12f * dt);
            else pos.y = Mathf.MoveTowards(pos.y, h.permukaan == MRPermukaan.Aspal ? 0f : -0.12f, (pos.y > 0.3f ? 14f : 1.5f) * dt);
            return h;
        }

        MRPermukaan Permukaan(MRKwTata t, Vector3 p, bool dekatJalan, out string nama)
        {
            nama = null;
            if (t == null) return MRPermukaan.Tanah;
            var d = t.data;
            // jalan kecil (tipe 0-2 aspal/paving, 3-4 tanah)
            var l = d.ruas;
            float best = float.MaxValue; int pilih = -1;
            for (int i = 0; i < l.Length; i++)
            {
                float e = Jarak(l[i], p.x, p.z) - l[i].setengah;
                if (e < best) { best = e; pilih = i; }
            }
            if (pilih >= 0 && best <= 0.3f)
            {
                if (l[pilih].nama > 0 && l[pilih].nama < d.nama.Length) nama = d.nama[l[pilih].nama];
                return l[pilih].tipe >= 3 ? MRPermukaan.Tanah : MRPermukaan.Aspal;
            }
            if (dekatJalan) return MRPermukaan.Aspal;
            foreach (var k in t.halaman) if (Dalam(k, p.x, p.z)) return MRPermukaan.Aspal;
            for (int i = 0; i < d.air.Length; i++)
                if (d.air[i].tipe == 0 && Jarak(d.air[i], p.x, p.z) < d.air[i].setengah * 0.9f) return MRPermukaan.Air;
            byte lahan = d.Lahan(p.x, p.z);
            if (lahan == 5) return MRPermukaan.Air;
            return lahan >= 1 && lahan <= 3 ? MRPermukaan.Tanah : MRPermukaan.Rumput;
        }

        static float Jarak(in MRKwRuas s, float x, float z)
        {
            float dx = s.bx - s.ax, dz = s.bz - s.az, l2 = dx * dx + dz * dz;
            float t = l2 > 1e-4f ? Mathf.Clamp01(((x - s.ax) * dx + (z - s.az) * dz) / l2) : 0f;
            float ex = s.ax + dx * t - x, ez = s.az + dz * t - z;
            return Mathf.Sqrt(ex * ex + ez * ez);
        }

        static bool Dalam(in MRKwKotak k, float x, float z)
        {
            float u = (x - k.x) * k.fz - (z - k.z) * k.fx, v = (x - k.x) * k.fx + (z - k.z) * k.fz;
            return Mathf.Abs(u) <= k.hw && Mathf.Abs(v) <= k.hd;
        }

        readonly List<int> sel = new List<int>(64);
        List<int> Sel(Vector3 p)
        {
            sel.Clear();
            int ci = Mathf.FloorToInt(p.x / 64f), cj = Mathf.FloorToInt(p.z / 64f);
            for (int i = ci - 1; i <= ci + 1; i++)
                for (int j = cj - 1; j <= cj + 1; j++)
                {
                    var l = graf.SegmenDiSel(i, j);
                    if (l != null) for (int k = 0; k < l.Count; k++) if (!sel.Contains(l[k])) sel.Add(l[k]);
                }
            return sel;
        }

        // pagar pembatas dek flyover/jembatan: terlihat di mesh (y dek +- 0,9 m, hanya bila dek > 0,4 m)
        void Pagar(ref Vector3 p, ref Vector3 vel, ref MRKwHasil h)
        {
            const float R = 0.95f;
            var l = Sel(p);
            for (int i = 0; i < l.Count; i++)
            {
                int s = l[i];
                Vector3 a = graf.V[graf.A[s]], b = graf.V[graf.B[s]];
                if (Mathf.Max(a.y, b.y) <= 0.4f) continue;
                float dx = b.x - a.x, dz = b.z - a.z, len = Mathf.Sqrt(dx * dx + dz * dz);
                if (len < 0.1f) continue;
                float nx = -dz / len, nz = dx / len, half = graf.Setengah[s];
                for (int sisi = -1; sisi <= 1; sisi += 2)
                {
                    float ax = a.x + nx * half * sisi, az = a.z + nz * half * sisi;
                    float t = Mathf.Clamp01(((p.x - ax) * dx + (p.z - az) * dz) / (len * len));
                    float ey = Mathf.Lerp(a.y, b.y, t);
                    if (ey <= 0.4f || p.y > ey + 0.85f || p.y + TinggiMobil < ey - 0.9f) continue;
                    float cx = ax + dx * t, cz = az + dz * t, ox = p.x - cx, oz = p.z - cz, jarak = Mathf.Sqrt(ox * ox + oz * oz);
                    if (jarak >= R) continue;
                    if (DiPerkerasanLain(l, s, new Vector3(cx, ey, cz))) continue;   // mulut percabangan tetap terbuka
                    var n = jarak > 1e-3f ? new Vector3(ox / jarak, 0f, oz / jarak) : new Vector3(-nx * sisi, 0f, -nz * sisi);
                    p.x = cx + n.x * R; p.z = cz + n.z * R;
                    Pantul(ref vel, n, ref h);
                }
            }
        }

        bool DiPerkerasanLain(List<int> l, int kecuali, Vector3 titik)
        {
            for (int i = 0; i < l.Count; i++)
            {
                int s = l[i];
                if (s == kecuali) continue;
                var q = graf.Proyeksi(titik, s);
                if (Mathf.Abs(q.titik.y - titik.y) < MRKarawangGraf.ToleransiTinggi && q.jarak < graf.Setengah[s] - 0.35f) return true;
            }
            return false;
        }

        void Benda(ref Vector3 p, ref Vector3 vel, float r, ref MRKwHasil h)
        {
            var t = tata(Mathf.FloorToInt(p.x / 1000f), Mathf.FloorToInt(p.z / 1000f));
            var l = t?.KotakDi(p.x, p.z);
            if (l != null) for (int i = 0; i < l.Count; i++) Dorong(l[i], ref p, ref vel, r, ref h);
            for (int i = 0; i < tambahan.Count; i++) Dorong(tambahan[i], ref p, ref vel, r, ref h);
        }

        Vector3 aman;
        bool adaAman;
        public bool PusatDiDalam(Vector3 p)
        {
            var t = tata(Mathf.FloorToInt(p.x / 1000f), Mathf.FloorToInt(p.z / 1000f));
            var l = t?.KotakDi(p.x, p.z);
            if (l != null) for (int i = 0; i < l.Count; i++) if (p.y < l[i].h && DalamSusut(l[i], p.x, p.z)) return true;
            for (int i = 0; i < tambahan.Count; i++) if (p.y < tambahan[i].h && DalamSusut(tambahan[i], p.x, p.z)) return true;
            return false;
        }
        static bool DalamSusut(in MRKwKotak k, float x, float z)
        {
            float u = (x - k.x) * k.fz - (z - k.z) * k.fx, v = (x - k.x) * k.fx + (z - k.z) * k.fz;
            return Mathf.Abs(u) < k.hw - 0.05f && Mathf.Abs(v) < k.hd - 0.05f;
        }

        static void Dorong(in MRKwKotak k, ref Vector3 p, ref Vector3 vel, float r, ref MRKwHasil h)
        {
            if (p.y >= k.h) return;
            float rx = k.fz, rz = -k.fx;
            float u = (p.x - k.x) * rx + (p.z - k.z) * rz, v = (p.x - k.x) * k.fx + (p.z - k.z) * k.fz;
            float au = Mathf.Abs(u), av = Mathf.Abs(v);
            if (au >= k.hw + r || av >= k.hd + r) return;
            float nu, nv, dorong;
            if (au > k.hw || av > k.hd)
            {
                float eu = au - Mathf.Min(au, k.hw), ev = av - Mathf.Min(av, k.hd), e = Mathf.Sqrt(eu * eu + ev * ev);
                if (e >= r || e < 1e-4f) return;
                nu = eu / e * Mathf.Sign(u); nv = ev / e * Mathf.Sign(v); dorong = r - e;
            }
            else if (k.hw - au < k.hd - av) { nu = Mathf.Sign(u); nv = 0f; dorong = k.hw - au + r; }
            else { nu = 0f; nv = Mathf.Sign(v); dorong = k.hd - av + r; }
            var n = new Vector3(rx * nu + k.fx * nv, 0f, rz * nu + k.fz * nv);
            p += n * dorong;
            Pantul(ref vel, n, ref h);
        }

        static void Pantul(ref Vector3 vel, Vector3 n, ref MRKwHasil h)
        {
            float masuk = -Vector3.Dot(vel, n);
            if (masuk <= 0f) return;
            vel += n * masuk;
            if (masuk > h.benturan) { h.benturan = masuk; h.normal = n; }
        }
    }
}
