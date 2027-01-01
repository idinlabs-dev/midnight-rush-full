// =============================================================================
//  Mobil Sport: registrasi mobil sport elit (indeks global 14..41).
//  Sudah tersambung ke Pilih Mobil / save lewat tabel di Game.cs (urutan sama
//  dengan JSON). File ini menyediakan pemetaan indeks global <-> definisi.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRMobilSportRegistrasi
    {
        // Indeks global mobil sport mulai 14: 0..8 lama, 9..13 mobil baru
        // buatan Idin (sudah terpasang). Konstanta, bukan CarNames.Length,
        // supaya tidak bergeser saat daftar mobil digabung saat integrasi.
        public const int IndeksAwal = 14;
        public static int TotalMobilRencana => IndeksAwal + MRMobilSportData.Jumlah;

        public static bool IndeksMobilSport(int indeksGlobal)
            => indeksGlobal >= IndeksAwal && indeksGlobal < TotalMobilRencana;

        public static MRMobilSportDef DefDariIndeksGlobal(int indeksGlobal)
            => IndeksMobilSport(indeksGlobal)
                ? MRMobilSportData.Pada(indeksGlobal - IndeksAwal)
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
            if (def != null) return MRMobilSportLoader.ModelKeyEfektif(def);
            return Bootstrap.CarModelKeys[Mathf.Clamp(indeksGlobal, 0, Bootstrap.CarModelKeys.Length - 1)];
        }

        // Pemeriksaan katalog tanpa Unity scene: id unik, placeholder dikenal,
        // semua terbuka tahap pengembangan. Dipakai log + tes nanti.
        public static List<string> ValidasiKatalog()
        {
            var masalah = new List<string>();
            var terlihat = new HashSet<string>();
            foreach (var m in MRMobilSportData.Katalog.mobil)
            {
                if (string.IsNullOrEmpty(m.id)) { masalah.Add("mobil tanpa id"); continue; }
                if (!terlihat.Add(m.id)) masalah.Add("id ganda: " + m.id);
                if (Array.IndexOf(Bootstrap.CarModelKeys, m.placeholderModelKey) < 0)
                    masalah.Add(m.id + ": placeholderModelKey tidak dikenal: " + m.placeholderModelKey);
                if (!m.terbukaAwal && m.id != "dragon_march")
                    masalah.Add(m.id + ": terbukaAwal harus true tahap pengembangan (unlock)");
                if (m.panjangM <= 0f || m.lebarM <= 0f || m.tinggiM <= 0f)
                    masalah.Add(m.id + ": dimensi target belum diisi");
                if (m.status != "belum" && m.status != "placeholder" && m.status != "selesai")
                    masalah.Add(m.id + ": status tidak dikenal: " + m.status);
                if (string.IsNullOrEmpty(m.lisensiAtribusi))
                    masalah.Add(m.id + ": lisensi/atribusi belum diisi");
                if (m.indeksGlobalRencana < IndeksAwal || m.indeksGlobalRencana >= IndeksAwal + MRMobilSportData.Jumlah)
                    masalah.Add(m.id + ": indeksGlobalRencana di luar 14.." + (IndeksAwal + MRMobilSportData.Jumlah - 1));
            }
            return masalah;
        }

        // Integrasi SUDAH dikerjakan: Car.cs, Bootstrap.Awake(), daftar mobil & save
        // indeks 14..41, Pilih Mobil berhalaman, ekonomi, dan Kredit CC-BY.
    }
}
