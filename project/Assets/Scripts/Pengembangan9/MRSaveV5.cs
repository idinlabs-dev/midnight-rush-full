// =============================================================================
//  Pengembangan 9 (F0): save v5 — endgame, heat per mobil, impound, opsi P9.
//  Migrasi v4 -> v5 ada di MRSaveStore (cadangan asli: .v4.bak). Export/import
//  memakai format MRSaveV4 + checksum yang sama (versi ikut save).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public static class MRSaveV5
    {
        public const int VersiBaru = 5;
        public const int ModeCuacaMaks = 4;
        public static bool PerluMigrasi(int versiSave) => versiSave < VersiBaru;
        public static bool PanjangAman(int panjang, int diharapkan) => panjang == diharapkan;
        public static float HeatAman(float heat) => float.IsNaN(heat) ? 0f : Mathf.Clamp(heat, 0f, 3f);

        static T[] Pas<T>(T[] a, int n)
        {
            if (a != null && a.Length == n) return a;
            var b = new T[n];
            if (a != null) Array.Copy(a, b, Math.Min(a.Length, n));
            return b;
        }

        // dipanggil MRSaveStore.Normalisasi sesudah field v1-v4 rapi
        public static void Normalisasi(SaveData d)
        {
            int mobil = MRSaveStore.JumlahMobil;
            d.rematchMenang = Pas(d.rematchMenang, MRSaveStore.JumlahRaja);
            for (int i = 0; i < d.rematchMenang.Length; i++) d.rematchMenang[i] = Mathf.Clamp(d.rematchMenang[i], 0, 999);
            d.kelasSelesai = d.kelasSelesai ?? new string[0];
            d.kontrakSulitSelesai = d.kontrakSulitSelesai ?? new string[0];
            d.heatPerCar = Pas(d.heatPerCar, mobil);
            d.heatCatSiap = Pas(d.heatCatSiap, mobil);
            d.impoundStrike = Pas(d.impoundStrike, mobil);
            d.mobilDitahan = Pas(d.mobilDitahan, mobil);
            d.tahanSisa = Pas(d.tahanSisa, mobil);
            for (int i = 0; i < mobil; i++)
            {
                d.heatPerCar[i] = HeatAman(d.heatPerCar[i]);
                d.impoundStrike[i] = Mathf.Clamp(d.impoundStrike[i], 0, 9);
                d.tahanSisa[i] = Mathf.Clamp(d.tahanSisa[i], 0, 99);
            }
            d.modeCuaca = Mathf.Clamp(d.modeCuaca, 0, ModeCuacaMaks);

            // anti soft-lock: harus selalu ada mobil terbuka yang tidak ditahan
            bool adaBebas = false;
            for (int i = 0; i < mobil; i++) adaBebas |= d.unlockedCars[i] && !d.mobilDitahan[i];
            if (!adaBebas)
                for (int i = 0; i < mobil; i++) { d.mobilDitahan[i] = false; d.impoundStrike[i] = 0; d.tahanSisa[i] = 0; }
        }
    }

    // Pemuat data JSON Pengembangan 9: berkas hilang/rusak = nilai bawaan, tidak crash.
    public static class MRP9Data
    {
        public static T Muat<T>(string nama) where T : class, new()
        {
            var ta = Resources.Load<TextAsset>("Pengembangan9/" + nama);
            try { if (ta != null) return JsonUtility.FromJson<T>(ta.text) ?? new T(); }
            catch (Exception e) { Debug.LogWarning("[MR_P9] " + nama + ".json rusak: " + e.Message); }
            return new T();
        }
    }
}
