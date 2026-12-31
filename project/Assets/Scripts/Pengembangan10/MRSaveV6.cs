// =============================================================================
//  Pengembangan 10 (G0): save v6 — field baru untuk stiker (G1), kenyamanan
//  (G4), dan pembuka karier (G5). Migrasi v5 -> v6 ada di MRSaveStore
//  (cadangan asli: .v5.bak). Koin/mobil/rekor/heat lama tidak disentuh.
//  Ekspor/impor tetap memakai format + checksum MRSaveV4.
// =============================================================================
using System;

namespace MidnightRush
{
    public static class MRSaveV6
    {
        public const int VersiBaru = 6;
        public static bool PerluMigrasi(int versiSave) => versiSave < VersiBaru;
        public static int JumlahMobil => Bootstrap.CarNames.Length;

        // dipanggil MRSaveStore.Migrasi, hanya untuk save < v6
        public static void Migrasi(SaveData d)
        {
            d.stikerPerCar = null;
            d.kenyamanan = new MRPengaturanKenyamanan();
            d.langkahPembuka = 0;
            // pemain lama tidak diberi tutorial dan tidak ada menu yang dikunci lagi
            d.pembukaSelesai = MRPembukaKarier.SudahPernahMain(d);
            d.version = VersiBaru;
        }

        // dipanggil MRSaveStore.Normalisasi
        public static void Normalisasi(SaveData d)
        {
            var baru = d.stikerPerCar != null && d.stikerPerCar.Length == MRSaveStore.JumlahMobil
                ? d.stikerPerCar : new MRStikerSet[MRSaveStore.JumlahMobil];
            if (baru != d.stikerPerCar && d.stikerPerCar != null)
                Array.Copy(d.stikerPerCar, baru, Math.Min(baru.Length, d.stikerPerCar.Length));
            for (int i = 0; i < baru.Length; i++)
            {
                if (baru[i] == null) baru[i] = new MRStikerSet();
                MREditorStiker.Rapikan(baru[i]);
            }
            d.stikerPerCar = baru;
            d.kenyamanan = d.kenyamanan ?? new MRPengaturanKenyamanan();
            MRKenyamanan.Rapikan(d.kenyamanan);
            d.langkahPembuka &= MRPembukaKarier.SemuaBit;
        }
    }
}
