// =============================================================================
//  Pengembangan 9 (F5): ghost replay lokal — sampel posisi, bukan video.
//  FORMAT DIBEKUKAN (versi 1, little-endian):
//    "MRGH" | int versi | string kunci | int arena | int car | float hz |
//    float waktuTotal | int n | n x (float t,x,y,z,yaw,kecepatan) | ulong FNV-1a
//  Satu berkas per kunci rekor, terpisah dari save. Rusak = diabaikan.
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public struct MRSampelGhost
    {
        public float t, x, y, z, yaw, kecepatan;
    }

    [Serializable]
    public class MRRekamanGhost
    {
        public int versiFormat = MRGhost.VersiFormat;
        public string kunciRekor; public int arena; public int carIndex;
        public float lajuSampelHz = 10f; public float waktuTotal;
        public MRSampelGhost[] sampel;
    }

    [Serializable]
    public class MRGhostData
    {
        public float lajuSampelHz = 10f;
        public float maksDetikRekaman = 600f;
        public int maksBytePerGhost = 262144;
        public int maksBerkas = 24;
        public int[] arenaGhost = { 0 };    // roadmap: satu arena dulu, ukur FPS
    }

    public class MRPerekamGhost
    {
        readonly List<MRSampelGhost> sampel = new List<MRSampelGhost>();
        float hz = 10f, maksDetik = 600f;
        public bool Aktif { get; private set; }
        public int Jumlah => sampel.Count;

        public void Mulai(MRGhostData d)
        {
            sampel.Clear();
            hz = Mathf.Clamp(d.lajuSampelHz, 2f, 30f);
            maksDetik = d.maksDetikRekaman;
            Aktif = true;
        }

        public void Batal() { Aktif = false; sampel.Clear(); }

        // dipanggil tiap frame balapan; hanya menyimpan pada laju sampel tetap
        public void Rekam(float t, float x, float y, float z, float yaw, float kecepatan)
        {
            if (!Aktif) return;
            if (t > maksDetik) { Batal(); return; }
            if (sampel.Count > 0 && t < sampel.Count / hz) return;
            sampel.Add(new MRSampelGhost { t = t, x = x, y = y, z = z, yaw = yaw, kecepatan = kecepatan });
            // frame tersendat: jangan menumpuk sampel susulan
            while (sampel.Count / hz <= t) sampel.Add(sampel[sampel.Count - 1]);
        }

        public MRRekamanGhost Selesai(string kunci, int arena, int car, float waktuTotal)
        {
            if (!Aktif || sampel.Count < 2) { Batal(); return null; }
            var g = new MRRekamanGhost { kunciRekor = kunci, arena = arena, carIndex = car,
                lajuSampelHz = hz, waktuTotal = waktuTotal, sampel = sampel.ToArray() };
            Batal();
            return g;
        }
    }

    public static class MRGhost
    {
        public const int VersiFormat = 1;
        const int ByteSampel = 24, ByteKepala = 96;

        public static bool Valid(MRRekamanGhost g, int arena, int carIndex) =>
            g != null && g.versiFormat == VersiFormat && g.arena == arena &&
            g.carIndex == carIndex && g.sampel != null && g.sampel.Length > 1;

        public static int PerkiraanByte(int jumlahSampel) => ByteKepala + jumlahSampel * ByteSampel;

        // Indeks sampel terakhir dengan t <= waktu (cari biner).
        public static int IndeksPada(MRRekamanGhost g, float waktu)
        {
            if (g == null || g.sampel == null || g.sampel.Length == 0) return -1;
            int lo = 0, hi = g.sampel.Length - 1;
            while (lo < hi)
            {
                int m = (lo + hi + 1) / 2;
                if (g.sampel[m].t <= waktu) lo = m; else hi = m - 1;
            }
            return lo;
        }

        // posisi terinterpolasi; false bila rekaman sudah habis
        public static bool Pose(MRRekamanGhost g, float waktu, out MRSampelGhost s)
        {
            s = default;
            int i = IndeksPada(g, waktu);
            if (i < 0) return false;
            var a = g.sampel[i];
            if (i + 1 >= g.sampel.Length) { s = a; return waktu <= g.waktuTotal; }
            var b = g.sampel[i + 1];
            float u = b.t > a.t ? Mathf.Clamp01((waktu - a.t) / (b.t - a.t)) : 0f;
            float dyaw = ((b.yaw - a.yaw) % 360f + 540f) % 360f - 180f;   // jalur sudut terpendek
            s = new MRSampelGhost { t = waktu, x = Mathf.Lerp(a.x, b.x, u), y = Mathf.Lerp(a.y, b.y, u),
                z = Mathf.Lerp(a.z, b.z, u), yaw = a.yaw + dyaw * u, kecepatan = Mathf.Lerp(a.kecepatan, b.kecepatan, u) };
            return true;
        }

        static ulong Fnv(byte[] b, int n)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < n; i++) { h ^= b[i]; h *= 1099511628211UL; }
            return h;
        }

        public static string NamaBerkas(string kunci) => "ghost-" + kunci.Replace(':', '_') + ".mrg";

        public static byte[] KeByte(MRRekamanGhost g)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms, Encoding.UTF8))
            {
                w.Write(Encoding.ASCII.GetBytes("MRGH"));
                w.Write(g.versiFormat); w.Write(g.kunciRekor); w.Write(g.arena); w.Write(g.carIndex);
                w.Write(g.lajuSampelHz); w.Write(g.waktuTotal); w.Write(g.sampel.Length);
                foreach (var s in g.sampel) { w.Write(s.t); w.Write(s.x); w.Write(s.y); w.Write(s.z); w.Write(s.yaw); w.Write(s.kecepatan); }
                w.Flush();
                var isi = ms.ToArray();
                w.Write(Fnv(isi, isi.Length));
                w.Flush();
                return ms.ToArray();
            }
        }

        public static MRRekamanGhost DariByte(byte[] b)
        {
            try
            {
                if (b == null || b.Length < 40 || BitConverter.ToUInt64(b, b.Length - 8) != Fnv(b, b.Length - 8)) return null;
                using (var r = new BinaryReader(new MemoryStream(b, 0, b.Length - 8), Encoding.UTF8))
                {
                    if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "MRGH") return null;
                    var g = new MRRekamanGhost { versiFormat = r.ReadInt32() };
                    if (g.versiFormat != VersiFormat) return null;
                    g.kunciRekor = r.ReadString(); g.arena = r.ReadInt32(); g.carIndex = r.ReadInt32();
                    g.lajuSampelHz = r.ReadSingle(); g.waktuTotal = r.ReadSingle();
                    int n = r.ReadInt32();
                    if (n < 2 || n > b.Length / ByteSampel) return null;
                    g.sampel = new MRSampelGhost[n];
                    for (int i = 0; i < n; i++)
                    {
                        var s = new MRSampelGhost { t = r.ReadSingle(), x = r.ReadSingle(), y = r.ReadSingle(),
                            z = r.ReadSingle(), yaw = r.ReadSingle(), kecepatan = r.ReadSingle() };
                        if (float.IsNaN(s.t + s.x + s.y + s.z + s.yaw + s.kecepatan)) return null;
                        g.sampel[i] = s;
                    }
                    return g;
                }
            }
            catch (Exception) { return null; }
        }

        public static bool Simpan(string folder, MRRekamanGhost g, MRGhostData d)
        {
            if (g == null || g.sampel == null || PerkiraanByte(g.sampel.Length) > d.maksBytePerGhost) return false;
            try
            {
                Directory.CreateDirectory(folder);
                string tujuan = Path.Combine(folder, NamaBerkas(g.kunciRekor)), tmp = tujuan + ".tmp";
                var b = KeByte(g);
                if (b.Length > d.maksBytePerGhost) return false;
                File.WriteAllBytes(tmp, b);
                if (File.Exists(tujuan)) File.Delete(tujuan);
                File.Move(tmp, tujuan);
                Pangkas(folder, d.maksBerkas, tujuan);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[MR_GHOST] gagal simpan: " + e.Message); return false; }
        }

        public static MRRekamanGhost Muat(string folder, string kunci, MRGhostData d)
        {
            try
            {
                string p = Path.Combine(folder, NamaBerkas(kunci));
                if (!File.Exists(p) || new FileInfo(p).Length > d.maksBytePerGhost) return null;
                var g = DariByte(File.ReadAllBytes(p));
                return g != null && g.kunciRekor == kunci ? g : null;
            }
            catch (Exception e) { Debug.LogWarning("[MR_GHOST] gagal muat: " + e.Message); return null; }
        }

        // hapus ghost paling lama bila jumlah berkas melewati batas
        static void Pangkas(string folder, int maks, string jaga)
        {
            var f = new List<string>(Directory.GetFiles(folder, "ghost-*.mrg"));
            f.Sort((a, b) => File.GetLastWriteTimeUtc(a).CompareTo(File.GetLastWriteTimeUtc(b)));
            int lebih = f.Count - Math.Max(1, maks);
            foreach (var p in f)
            {
                if (lebih <= 0) break;
                if (Path.GetFullPath(p) == Path.GetFullPath(jaga)) continue;
                File.Delete(p); lebih--;
            }
        }
    }
}
