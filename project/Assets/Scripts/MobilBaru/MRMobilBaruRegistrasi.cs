// =============================================================================
//  Mobil Baru: registrasi daftar mobil gabungan (9 lama + 5 baru).
//  SENGAJA belum menyambung ke Pilih Mobil / save: array save sekarang
//  berukuran MRSaveStore.JumlahMobil = 9 dan P11 sedang mengerjakan save v7.
//  Menyambung daftar ini = langkah integrasi SETELAH P11, urutannya di
//  docs/PETA-INTEGRASI-MOBIL-BARU.md. File ini hanya menyediakan pemetaan
//  indeks global <-> definisi supaya integrasi nanti satu pintu.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRMobilBaruRegistrasi
    {
        // Indeks global mobil baru mulai setelah 9 mobil lama.
        public const int IndeksAwal = Bootstrap.JumlahMobilLama;   // 9..13
        public static int TotalMobilRencana => IndeksAwal + MRMobilBaruData.Jumlah;

        public static bool IndeksMobilBaru(int indeksGlobal)
            => indeksGlobal >= IndeksAwal && indeksGlobal < TotalMobilRencana;

        public static MRMobilBaruDef DefDariIndeksGlobal(int indeksGlobal)
            => IndeksMobilBaru(indeksGlobal)
                ? MRMobilBaruData.Pada(indeksGlobal - IndeksAwal)
                : null;

        public static string NamaDariIndeksGlobal(int indeksGlobal)
        {
            var def = DefDariIndeksGlobal(indeksGlobal);
            if (def != null) return def.nama;
            return Bootstrap.CarNames[Mathf.Clamp(indeksGlobal, 0, Bootstrap.CarNames.Length - 1)];
        }

        // Kunci model efektif (GLB final atau placeholder) untuk indeks global.
        public static string ModelKeyDariIndeksGlobal(int indeksGlobal)
        {
            var def = DefDariIndeksGlobal(indeksGlobal);
            if (def != null) return MRMobilBaruLoader.ModelKeyEfektif(def);
            return Bootstrap.CarModelKeys[Mathf.Clamp(indeksGlobal, 0, Bootstrap.CarModelKeys.Length - 1)];
        }

        // Pemeriksaan katalog tanpa Unity scene: id unik, placeholder dikenal,
        // semua terbuka tahap pengembangan. Dipakai log + tes nanti.
        public static List<string> ValidasiKatalog()
        {
            var masalah = new List<string>();
            var terlihat = new HashSet<string>();
            foreach (var m in MRMobilBaruData.Katalog.mobil)
            {
                if (string.IsNullOrEmpty(m.id)) { masalah.Add("mobil tanpa id"); continue; }
                if (!terlihat.Add(m.id)) masalah.Add("id ganda: " + m.id);
                if (Array.IndexOf(Bootstrap.CarModelKeys, m.placeholderModelKey) < 0)
                    masalah.Add(m.id + ": placeholderModelKey tidak dikenal: " + m.placeholderModelKey);
                if (!m.terbukaAwal)
                    masalah.Add(m.id + ": terbukaAwal harus true tahap pengembangan (unlock)");
                if (m.panjangM <= 0f || m.lebarM <= 0f || m.tinggiM <= 0f)
                    masalah.Add(m.id + ": dimensi target belum diisi");
            }
            return masalah;
        }

        // TODO integrasi setelah P11 (jangan kerjakan di patch mobil baru ini
        // sebelum P11 masuk, supaya tidak bentrok save v7 / katalog part):
        // 1. Car.cs: fallback Resources/MobilBaru/ (lihat MRMobilBaruLoader).
        // 2. MRSaveStore.JumlahMobil 9 -> TotalMobilRencana + migrasi array
        //    per-mobil (unlockedCars, paintPerCar, visualPerCar, heatPerCar,
        //    stikerPerCar, inventaris/modif P11) di save versi berikutnya.
        // 3. Pilih Mobil + garasi: kartu 5 mobil baru dari katalog ini,
        //    stat dari def, harga dari def.hargaKoin, terbuka semua.
        // 4. CarStats/CarScale/CarPaintDef gabungan atau baca def langsung.
        // 5. Part P11 mobilDidukung: tambah id mobil baru bila part cocok.
    }
}
