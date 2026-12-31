// =============================================================================
//  Pengembangan 10 (G3): pengambil sampel di perangkat. Hanya aktif bila opsi
//  "UKUR PERFORMA" dihidupkan. Tiap 5 detik: log [MR_PERF] + baris CSV.
// =============================================================================
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

namespace MidnightRush
{
    public class MRPemantauPerforma : MonoBehaviour
    {
        const float Interval = 5f, Pemanasan = 1.5f;
        const long UkuranMaks = 1024 * 1024;

        public Func<string> Skenario;      // null/"" = tidak sedang diukur
        public MRSampelPerforma Terakhir { get; private set; }
        public int SampelTerberat { get; private set; }
        public float FpsTerberat => SampelTerberat == 0 ? 0f : jumlahFpsTerberat / SampelTerberat;
        float jumlahFpsTerberat;

        readonly MRStatFrame stat = new MRStatFrame();
        string skenarioAktif;
        float tunggu, sejak;

        void Update()
        {
            string s = GameSave.Data.kenyamanan != null && GameSave.Data.kenyamanan.ukurPerforma && Time.timeScale > 0f
                ? Skenario?.Invoke() : null;
            if (string.IsNullOrEmpty(s)) { skenarioAktif = null; return; }
            if (s != skenarioAktif)
            {
                skenarioAktif = s;
                stat.Reset(); sejak = 0f; tunggu = Pemanasan;   // abaikan lonjakan saat arena dibangun
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (tunggu > 0f) { tunggu -= dt; return; }
            stat.Tambah(dt);
            sejak += dt;
            if (sejak < Interval) return;
            sejak = 0f;
            Catat();
            stat.Reset();
        }

        void Catat()
        {
            const float MB = 1024f * 1024f;
            var p = new MRSampelPerforma
            {
                waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                skenario = skenarioAktif,
                preset = QualityApplier.Level,
                fps = stat.FpsRata, fps1 = stat.Fps1PersenRendah, msMaks = stat.MsTerburuk,
                memMB = Profiler.GetTotalAllocatedMemoryLong() / MB,
                cadanganMB = Profiler.GetTotalReservedMemoryLong() / MB,
                gfxMB = Debug.isDebugBuild ? Profiler.GetAllocatedMemoryForGraphicsDriver() / MB : -1f,
                pssMB = -1f
            };
            BacaAndroid(p);
            Terakhir = p;
            if (skenarioAktif.Contains("+heat3+traffic+hujan+ghost")) { SampelTerberat++; jumlahFpsTerberat += p.fps; }
            string baris = MRUkurPerforma.BarisCsv(p);
            Debug.Log("[MR_PERF] " + baris);
            try
            {
                string f = Path.Combine(Application.persistentDataPath, MRUkurPerforma.NamaFile);
                if (File.Exists(f) && new FileInfo(f).Length > UkuranMaks)
                {
                    if (File.Exists(f + ".lama")) File.Delete(f + ".lama");
                    File.Move(f, f + ".lama");
                }
                if (!File.Exists(f)) File.WriteAllText(f, MRUkurPerforma.HeaderCsv + "\n");
                File.AppendAllText(f, baris + "\n");
            }
            catch (Exception e) { Debug.LogWarning("[MR_PERF] tidak tersimpan: " + e.Message); }
        }

        static void BacaAndroid(MRSampelPerforma p)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var debug = new AndroidJavaClass("android.os.Debug"))
                    p.pssMB = debug.CallStatic<long>("getPss") / 1024f;
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    using (var filter = new AndroidJavaObject("android.content.IntentFilter", "android.intent.action.BATTERY_CHANGED"))
                    using (var intent = act.Call<AndroidJavaObject>("registerReceiver", null, filter))
                    {
                        int t = intent != null ? intent.Call<int>("getIntExtra", "temperature", -10) : -10;
                        if (t > 0) p.suhuBateraiC = t / 10f;
                    }
                    using (var versi = new AndroidJavaClass("android.os.Build$VERSION"))
                        if (versi.GetStatic<int>("SDK_INT") >= 29)
                            using (var power = act.Call<AndroidJavaObject>("getSystemService", "power"))
                                p.statusTermal = power.Call<int>("getCurrentThermalStatus");
                }
            }
            catch (Exception e) { Debug.LogWarning("[MR_PERF] info Android tidak tersedia: " + e.Message); }
#endif
        }
    }
}
