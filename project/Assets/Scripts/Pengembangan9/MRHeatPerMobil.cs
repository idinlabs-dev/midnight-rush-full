// =============================================================================
//  Pengembangan 9 (F6+F7+F8): heat tersimpan per mobil, pursuit breaker,
//  impound strike. Heat TERSIMPAN terpisah dari heat pengejaran aktif.
//  Data: Resources/Pengembangan9/polisi-lanjut.json.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRHeatPerMobilData
    {
        public float naikPerLolosHeat2 = 0.25f;
        public float naikPerLolosHeat3 = 0.5f;
        public float turunGantiCat = 0.5f;
        public float turunPerSesiMobilLain = 0.1f;
        public float radiusDeteksiPerHeat = 0.1f;
        public int strikeUntukImpound = 3;
        public int biayaTebusMaks = 3000;
        public int sesiLepasOtomatis = 3;
        public int pursuitBreakerPerArena = 3;
        public int bountyBreaker = 400;
        public float jedaPolisiDetik = 3.5f;
    }

    public static class MRHeatPerMobil
    {
        static MRHeatPerMobilData data;
        public static MRHeatPerMobilData Data => data ?? Muat();
        public static MRHeatPerMobilData Muat() => data = MRP9Data.Muat<MRHeatPerMobilData>("polisi-lanjut");

        static bool Sah(int car) => car >= 0 && car < MRSaveStore.JumlahMobil;
        // Heat/impound dibuang total: mobil tidak pernah ditahan, heat selalu 0.
        public static float Heat(int car) => 0f;
        public static bool Ditahan(int car) => false;

        public static float SetelahLolos(float tersimpan, int heatAktif, MRHeatPerMobilData d) => 0f;
        public static float SetelahGantiCat(float tersimpan, MRHeatPerMobilData d) => 0f;
        public static bool ImpoundBerlaku(int strike, MRHeatPerMobilData d) => false;
        public static int BiayaTebus(MRHeatPerMobilData d, int koinPemain) => 0;
        public static float PengaliDeteksi(float tersimpan, MRHeatPerMobilData d) => 1f;
        public static int HeatAwalMinimum(float tersimpan) => 0;

        // mobil terbuka yang tidak ditahan, selain "kecuali"; -1 bila tidak ada
        public static int MobilLain(int kecuali)
        {
            var s = GameSave.Data;
            for (int i = 0; i < MRSaveStore.JumlahMobil; i++)
                if (i != kecuali && !MRMuseumMobil.IsArsip(i) && s.unlockedCars[i]) return i;   // arsip museum tidak bisa jadi mobil pengganti
            return -1;
        }

        // ---------------- kejadian: semua mati (heat/impound dibuang) ----------------
        public static void CatatLolos(int car, int heatAktif) { }
        public static bool CatatTertangkap(int car) => false;
        public static void SesiSelesai(int car) { }
        public static bool GantiCat(int car) => false;
        public static bool Tebus(int car, out string pesan) { pesan = "Mobil tidak ditahan."; return false; }
    }

    // F7: titik pursuit breaker di satu lintasan loop. Sekali pakai per kejaran.
    public class MRPursuitBreaker
    {
        public float[] S = new float[0];
        public float[] Sisi = new float[0];    // +1 kanan, -1 kiri
        public bool[] Terpakai = new bool[0];

        public void Siapkan(float panjang, int jumlah)
        {
            jumlah = 0;   // pursuit breaker dibuang bersama polisi
            S = new float[jumlah]; Sisi = new float[jumlah]; Terpakai = new bool[jumlah];
            for (int i = 0; i < jumlah; i++) { S[i] = panjang * (0.18f + 0.31f * i); Sisi[i] = i % 2 == 0 ? 1f : -1f; }
        }

        public void Reset() { for (int i = 0; i < Terpakai.Length; i++) Terpakai[i] = false; }

        // indeks breaker yang baru dirobohkan, -1 bila tidak ada
        public int Cek(float sPemain, float latPemain, float laju, float panjang, float batasLat) => -1;

        // unit di belakang (belum melewati titik, <= 80 m) terhambat
        public static bool KenaPolisi(float sUnit, int arahUnit, float sBreaker, float panjang) => false;
    }
}
