// =============================================================================
//  Pengembangan 10 (G2): telemetri balancing lokal §12 — catat, bukan kirim.
//  File: persistentDataPath/midnight-rush-telemetri.json. Tanpa jaringan.
//  Koin masuk/keluar diamati dari save yang BERHASIL (GameSave.SetelahSimpan),
//  jadi transaksi yang gagal/di-rollback tidak ikut tercatat.
// =============================================================================
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRCatatanEvent
    {
        public string eventId; public float detik; public bool menang;
        public int posisi;             // 0 = tidak relevan
        public int koinMasuk, koinKeluar;
    }

    [Serializable]
    public class MRTelemetriData
    {
        public MRCatatanEvent[] terakhir = new MRCatatanEvent[0];   // maks MRTelemetriBalancing.MaksCatatan
        public int totalEvent, totalMenang;
        public float totalDetik;
        public int totalHadiahEvent;      // koin dari event
        public int totalKoinMasuk, totalKoinKeluar;   // semua perubahan saldo
    }

    [Serializable]
    public class MRBalancingTarget
    {
        public int targetBalapanUpgradePertama = 3;
        public int targetBalapanMobilKedua = 8;
    }

    public static class MRTelemetriBalancing
    {
        public const int MaksCatatan = 200, MinEventUntukSaran = 10;
        public const string NamaFile = "midnight-rush-telemetri.json";
        public const string NamaRingkasan = "midnight-rush-ringkasan.txt";

        public static MRTelemetriData Data { get; private set; } = new MRTelemetriData();
        public static MRBalancingTarget Target = new MRBalancingTarget();
        static string folder;
        static int saldoDasar = -1;
        static string eventAktif;
        static int koinMulai;

        public static int HargaMobil(int i) => MREkonomi.Harga(i);
        public static int SaldoKoin => GameSave.Data.coins;
        public static string Jalur => Path.Combine(folder, NamaFile);
        public static bool EventBerjalan => eventAktif != null;

        public static void Siapkan(string folderData, int saldo)
        {
            folder = folderData;
            saldoDasar = saldo;
            eventAktif = null;
            Data = new MRTelemetriData();
            try
            {
                if (File.Exists(Jalur)) Data = JsonUtility.FromJson<MRTelemetriData>(File.ReadAllText(Jalur)) ?? new MRTelemetriData();
            }
            catch (Exception e) { Debug.LogWarning("[MR_P10] telemetri rusak, mulai baru: " + e.Message); Data = new MRTelemetriData(); }
            Data.terakhir = Data.terakhir ?? new MRCatatanEvent[0];
            var ta = Resources.Load<TextAsset>("Pengembangan10/balancing");
            try { if (ta != null) Target = JsonUtility.FromJson<MRBalancingTarget>(ta.text) ?? Target; }
            catch (Exception e) { Debug.LogWarning("[MR_P10] balancing.json rusak: " + e.Message); }
        }

        // impor save: saldo berubah tapi bukan penghasilan/belanja
        public static void AturDasar(int saldo) => saldoDasar = saldo;

        public static void AmatiSaldo(int saldo)
        {
            if (saldoDasar < 0 || saldo == saldoDasar) { saldoDasar = saldo; return; }
            int delta = saldo - saldoDasar;
            saldoDasar = saldo;
            if (delta > 0) Data.totalKoinMasuk += delta; else Data.totalKoinKeluar -= delta;
            Tulis();
        }

        public static void MulaiEvent(string id, int saldo) { eventAktif = id; koinMulai = saldo; }
        public static void BatalEvent() => eventAktif = null;

        // dipanggil sekali saat layar hasil muncul; panggilan kedua diabaikan
        public static MRCatatanEvent SelesaiEvent(bool menang, float detik, int posisi, int saldo)
        {
            if (eventAktif == null) return null;
            int delta = saldo - koinMulai;
            var c = new MRCatatanEvent
            {
                eventId = eventAktif, menang = menang, posisi = posisi,
                detik = float.IsNaN(detik) || detik < 0f ? 0f : detik,
                koinMasuk = Math.Max(0, delta), koinKeluar = Math.Max(0, -delta)
            };
            eventAktif = null;
            var a = Data.terakhir;
            if (a.Length >= MaksCatatan)
            {
                var b = new MRCatatanEvent[MaksCatatan - 1];
                Array.Copy(a, a.Length - b.Length, b, 0, b.Length);
                a = b;
            }
            Data.terakhir = MRSaveV4.Tambah(a, c);
            Data.totalEvent++;
            if (menang) Data.totalMenang++;
            Data.totalDetik += c.detik;
            Data.totalHadiahEvent += c.koinMasuk;
            Tulis();
            return c;
        }

        static bool Tulis()
        {
            if (folder == null) return false;
            try
            {
                string t = Jalur + ".tmp";
                File.WriteAllText(t, JsonUtility.ToJson(Data));
                if (File.Exists(Jalur)) File.Delete(Jalur);
                File.Move(t, Jalur);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[MR_P10] telemetri tidak tersimpan: " + e.Message); return false; }
        }

        public static void Hapus()
        {
            Data = new MRTelemetriData();
            Tulis();
        }

        // ---------- analisis ----------
        public static float RataHadiah => Data.totalEvent == 0 ? 0f : (float)Data.totalHadiahEvent / Data.totalEvent;

        public static int BalapanUntuk(int harga, int koinAwal, float rataHadiah)
        {
            if (harga <= koinAwal) return 0;
            if (rataHadiah <= 0f) return int.MaxValue;
            return (int)Math.Ceiling((harga - koinAwal) / (double)rataHadiah);
        }

        // harga supaya tercapai tepat pada target, dibulatkan ke 100
        public static int HargaSaran(int target, int koinAwal, float rataHadiah) =>
            (int)(Math.Round((koinAwal + target * (double)rataHadiah) / 100.0) * 100);

        public static int UpgradeTermurah()
        {
            var u = MREkonomi.Katalog.upgrade;
            int min = int.MaxValue;
            if (u != null)
                foreach (var j in new[] { u.mesin, u.ban, u.rem, u.nitro })
                    if (j?.harga != null && j.harga.Length > 1 && j.harga[1] > 0) min = Math.Min(min, j.harga[1]);
            return min == int.MaxValue ? 0 : min;
        }

        public static int MobilKeduaTermurah()
        {
            int min = int.MaxValue;
            foreach (var m in MREkonomi.Katalog.mobil)
                if (!m.terbukaAwal && m.hargaKoin > 0) min = Math.Min(min, m.hargaKoin);
            return min == int.MaxValue ? 0 : min;
        }

        static void Baris(StringBuilder s, string nama, int harga, int target)
        {
            int koinAwal = MREkonomi.KoinAwal;
            int n = BalapanUntuk(harga, koinAwal, RataHadiah);
            s.Append(nama).Append(' ').Append(harga).Append(": ");
            s.Append(n == int.MaxValue ? "tidak tercapai" : n + " balapan");
            s.Append(" (target ").Append(target).Append(')');
            if (Data.totalEvent >= MinEventUntukSaran && n != target)
                s.Append(" -> saran harga ~").Append(HargaSaran(target, koinAwal, RataHadiah));
            s.Append('\n');
        }

        public static string Ringkasan()
        {
            var s = new StringBuilder("RINGKASAN BALANCING (lokal)\n");
            int n = Data.totalEvent;
            s.Append("Event: ").Append(n);
            if (n > 0)
                s.Append("  menang ").Append(Mathf.RoundToInt(100f * Data.totalMenang / n)).Append('%')
                 .Append("  rata ").Append(Mathf.RoundToInt(Data.totalDetik / n)).Append(" dtk")
                 .Append("  hadiah ").Append(Mathf.RoundToInt(RataHadiah)).Append("/event");
            s.Append("\nKoin masuk ").Append(Data.totalKoinMasuk).Append("  keluar ").Append(Data.totalKoinKeluar).Append('\n');
            if (n == 0) return s.Append("Belum ada data event.\n").ToString();
            s.Append("Dihitung dari koin awal ").Append(MREkonomi.KoinAwal).Append(":\n");
            Baris(s, "Upgrade pertama", UpgradeTermurah(), Target.targetBalapanUpgradePertama);
            Baris(s, "Mobil kedua", MobilKeduaTermurah(), Target.targetBalapanMobilKedua);
            if (n < MinEventUntukSaran) s.Append("Data < ").Append(MinEventUntukSaran).Append(" event: belum cukup untuk menuning harga.\n");
            return s.ToString();
        }

        public static string Ekspor()
        {
            try
            {
                string p = Path.Combine(folder, NamaRingkasan);
                File.WriteAllText(p, Ringkasan());
                return p;
            }
            catch (Exception e) { Debug.LogWarning("[MR_P10] ekspor ringkasan gagal: " + e.Message); return null; }
        }
    }
}
