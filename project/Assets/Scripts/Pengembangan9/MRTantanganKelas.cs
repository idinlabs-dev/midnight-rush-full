// =============================================================================
//  Pengembangan 9 (F2): tantangan kelas mobil. Pemetaan kelas -> mobil ada di
//  Resources/Pengembangan9/tantangan-kelas.json. Balap solo lawan waktu;
//  target dihitung dari panjang lintasan nyata + kecepatan rata-rata (targetKmh).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRTantanganKelasData
    {
        public string id, nama, kelas;
        public int[] mobilIndeks;
        public int arena;
        public float targetKmh;
        public float targetDetik;   // cadangan bila targetKmh kosong
        public int hadiahKoin;
    }

    [Serializable]
    public class MRKatalogKelas
    {
        public float rasioUlang = 0.25f;
        public MRTantanganKelasData[] tantangan;
    }

    public static class MRTantanganKelas
    {
        static MRKatalogKelas katalog;
        public static MRKatalogKelas Katalog => katalog ?? Muat();
        public static MRKatalogKelas Muat()
        {
            katalog = MRP9Data.Muat<MRKatalogKelas>("tantangan-kelas");
            katalog.tantangan = katalog.tantangan ?? new MRTantanganKelasData[0];
            // Museum Mobil: tantangan yang menunjuk 9 mobil pertama (arsip)
            // memakai mobil aktif padanannya.
            foreach (var t in katalog.tantangan)
                if (t.mobilIndeks != null)
                    for (int i = 0; i < t.mobilIndeks.Length; i++)
                        t.mobilIndeks[i] = MRMuseumMobil.MigrasiIndeks(t.mobilIndeks[i]);
            return katalog;
        }

        public static bool BolehStart(MRTantanganKelasData t, int car, out string alasan)
        {
            alasan = "";
            var s = GameSave.Data;
            if (t == null || t.mobilIndeks == null) alasan = "Tantangan tidak tersedia";
            else if (!MREndgame.EndgameTerbuka()) alasan = "Terbuka setelah Raja #1 tumbang";
            else if (Array.IndexOf(t.mobilIndeks, car) < 0) alasan = "Butuh mobil kelas " + t.kelas + ": " + NamaMobil(t);
            else if (!s.unlockedCars[car]) alasan = "Mobil belum dimiliki";
            else if (s.mobilDitahan[car]) alasan = "Mobil sedang ditahan polisi";
            return alasan.Length == 0;
        }

        public static string NamaMobil(MRTantanganKelasData t)
        {
            var n = new string[t.mobilIndeks.Length];
            for (int i = 0; i < n.Length; i++) n[i] = Bootstrap.CarNames[Mathf.Clamp(t.mobilIndeks[i], 0, Bootstrap.CarNames.Length - 1)];
            return string.Join(" / ", n);
        }

        // mobil kelas yang bisa dipakai sekarang; -1 bila tidak ada
        public static int MobilSiap(MRTantanganKelasData t)
        {
            var s = GameSave.Data;
            if (Array.IndexOf(t.mobilIndeks, s.carIndex) >= 0 && s.unlockedCars[s.carIndex] && !s.mobilDitahan[s.carIndex]) return s.carIndex;
            foreach (var c in t.mobilIndeks)
                if (c >= 0 && c < 9 && s.unlockedCars[c] && !s.mobilDitahan[c]) return c;
            return -1;
        }

        public static float TargetDetik(MRTantanganKelasData t, float jarakMeter) =>
            t.targetKmh > 0f && jarakMeter > 0f ? jarakMeter * 3.6f / t.targetKmh : t.targetDetik;

        static int sesi, sesiSelesai;
        public static int MulaiSesi() => ++sesi;

        public static bool Selesaikan(int token, MRTantanganKelasData t, float waktu, float target, out bool berhasil, out int koin)
        {
            berhasil = false; koin = 0;
            if (t == null || token == 0 || token != sesi || token == sesiSelesai) return false;
            if (!(waktu > 0f && waktu <= target)) { sesiSelesai = token; return true; }
            var s = GameSave.Data;
            bool pertama = Array.IndexOf(s.kelasSelesai, t.id) < 0;
            int hadiah = Mathf.RoundToInt(t.hadiahKoin * (pertama ? 1f : Mathf.Clamp01(Katalog.rasioUlang)));
            var lama = s.kelasSelesai;
            s.coins += hadiah; s.wins++;
            if (pertama) s.kelasSelesai = MRSaveV4.Tambah(lama, t.id);
            if (!GameSave.Store()) { s.coins -= hadiah; s.wins--; s.kelasSelesai = lama; return false; }
            sesiSelesai = token;
            berhasil = true; koin = hadiah;
            return true;
        }
    }
}
