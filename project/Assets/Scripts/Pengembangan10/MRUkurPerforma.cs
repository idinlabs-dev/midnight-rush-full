// =============================================================================
//  Pengembangan 10 (G3): ukur FPS/RAM/suhu §15 di HP target.
//  Bagian murni (statistik, skenario, saran preset) di sini; pengambilan
//  angka dari perangkat di MRPemantauPerforma. Angka hanya sah dari HP.
// =============================================================================
using System;
using System.Globalization;
using UnityEngine;

namespace MidnightRush
{
    // jendela statistik frame; kapasitas tetap, tanpa alokasi saat Tambah
    public class MRStatFrame
    {
        readonly float[] buf, urut;
        int n, tulis;
        public MRStatFrame(int kapasitas = 600) { buf = new float[kapasitas]; urut = new float[kapasitas]; }
        public int Jumlah => n;

        public void Tambah(float dt)
        {
            if (!(dt > 0f) || float.IsInfinity(dt)) return;
            buf[tulis] = dt;
            tulis = (tulis + 1) % buf.Length;
            if (n < buf.Length) n++;
        }

        public void Reset() { n = 0; tulis = 0; }

        public float FpsRata
        {
            get
            {
                float t = 0f;
                for (int i = 0; i < n; i++) t += buf[i];
                return t > 0f ? n / t : 0f;
            }
        }

        public float MsTerburuk
        {
            get
            {
                float m = 0f;
                for (int i = 0; i < n; i++) m = Mathf.Max(m, buf[i]);
                return m * 1000f;
            }
        }

        // rata-rata FPS dari 1% frame terlambat (minimal 1 frame)
        public float Fps1PersenRendah
        {
            get
            {
                if (n == 0) return 0f;
                Array.Copy(buf, urut, n);
                Array.Sort(urut, 0, n);
                int k = Math.Max(1, n / 100);
                float t = 0f;
                for (int i = n - k; i < n; i++) t += urut[i];
                return k / t;
            }
        }
    }

    [Serializable]
    public class MRSampelPerforma
    {
        public string waktu, skenario;
        public int preset;
        public float fps, fps1, msMaks;
        public float memMB, cadanganMB, gfxMB, pssMB;   // -1 = tidak tersedia
        public float suhuBateraiC = -1f;                // suhu baterai, bukan suhu chip
        public int statusTermal = -1;                   // Android 10+: 0 normal .. 6
    }

    public static class MRUkurPerforma
    {
        public const float TargetFps = 30f, ToleransiFps = 1.5f;
        public static readonly string[] NamaPreset = { "Hemat", "Seimbang", "HD" };
        public const string NamaFile = "mr-perf.csv";
        public const string HeaderCsv = "waktu,skenario,preset,fps,fps_1persen_rendah,ms_terburuk,mem_mb,cadangan_mb,gfx_mb,pss_mb,suhu_baterai_c,status_termal";

        public static int LevelKualitas => QualityApplier.Level;
        public static string NamaArena(int i) =>
            Bootstrap.ArenaNames[Mathf.Clamp(i, 0, Bootstrap.ArenaNames.Length - 1)];

        public static string Skenario(int arena, bool jelajah, string distrik, int heat, int traffic, bool hujan, bool ghost)
        {
            string s = jelajah ? "jelajah:" + distrik : NamaArena(arena);
            if (heat > 0) s += "+heat" + heat;
            if (traffic > 0) s += "+traffic";
            if (hujan) s += "+hujan";
            if (ghost) s += "+ghost";
            return s;
        }

        // skenario wajib terberat §15
        public static bool SkenarioTerberat(int heat, int traffic, bool hujan, bool ghost) =>
            heat >= 3 && traffic > 0 && hujan && ghost;

        public static bool Lulus(float fpsRata) => fpsRata >= TargetFps - ToleransiFps;

        // hanya saran; preset tidak diubah diam-diam. Level: 0 Hemat, 1 Seimbang, 2 HD
        public static int SaranPreset(float fpsRata, float fps1, int level)
        {
            level = Mathf.Clamp(level, 0, 2);
            if (fpsRata <= 0f) return level;
            if (!Lulus(fpsRata) || fps1 < 20f) return Math.Max(0, level - 1);
            if (level < 2 && fpsRata >= 55f && fps1 >= 40f) return level + 1;
            return level;
        }

        static string A(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);
        static string Bersih(string s) => (s ?? "").Replace(',', ';').Replace('\n', ' ');

        public static string BarisCsv(MRSampelPerforma p) => string.Join(",",
            Bersih(p.waktu), Bersih(p.skenario), NamaPreset[Mathf.Clamp(p.preset, 0, 2)],
            A(p.fps), A(p.fps1), A(p.msMaks), A(p.memMB), A(p.cadanganMB), A(p.gfxMB), A(p.pssMB),
            A(p.suhuBateraiC), p.statusTermal.ToString(CultureInfo.InvariantCulture));
    }
}
