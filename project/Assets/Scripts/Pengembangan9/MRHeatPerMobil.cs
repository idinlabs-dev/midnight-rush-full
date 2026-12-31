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
        public static float Heat(int car) => Sah(car) ? GameSave.Data.heatPerCar[car] : 0f;
        public static bool Ditahan(int car) => Sah(car) && GameSave.Data.mobilDitahan[car];

        public static float SetelahLolos(float tersimpan, int heatAktif, MRHeatPerMobilData d) =>
            MRSaveV5.HeatAman(tersimpan + (heatAktif >= 3 ? d.naikPerLolosHeat3 : heatAktif == 2 ? d.naikPerLolosHeat2 : 0f));
        public static float SetelahGantiCat(float tersimpan, MRHeatPerMobilData d) =>
            MRSaveV5.HeatAman(tersimpan - d.turunGantiCat);
        public static bool ImpoundBerlaku(int strike, MRHeatPerMobilData d) => strike >= d.strikeUntukImpound;
        public static int BiayaTebus(MRHeatPerMobilData d, int koinPemain) =>
            Mathf.Clamp(d.biayaTebusMaks, 0, Mathf.Max(0, koinPemain));

        // pengaruh heat tersimpan ke kontrak baru; tidak pernah melewati batas Heat 3 Gerbang D
        public static float PengaliDeteksi(float tersimpan, MRHeatPerMobilData d) =>
            1f + MRSaveV5.HeatAman(tersimpan) * d.radiusDeteksiPerHeat;
        public static int HeatAwalMinimum(float tersimpan) => tersimpan >= 1.5f ? 2 : 1;

        // mobil terbuka yang tidak ditahan, selain "kecuali"; -1 bila tidak ada
        public static int MobilLain(int kecuali)
        {
            var s = GameSave.Data;
            for (int i = 0; i < MRSaveStore.JumlahMobil; i++)
                if (i != kecuali && !MRMuseumMobil.IsArsip(i) && s.unlockedCars[i] && !s.mobilDitahan[i]) return i;   // arsip museum tidak bisa jadi mobil pengganti
            return -1;
        }

        // ---------------- kejadian (mengubah save) ----------------
        public static void CatatLolos(int car, int heatAktif)
        {
            if (!Sah(car)) return;
            var s = GameSave.Data;
            s.heatPerCar[car] = SetelahLolos(s.heatPerCar[car], heatAktif, Data);
            s.heatCatSiap[car] = s.heatPerCar[car] > 0f;
            s.impoundStrike[car] = Mathf.Max(0, s.impoundStrike[car] - 1);
            GameSave.Store();
        }

        // true bila mobil baru saja ditahan
        public static bool CatatTertangkap(int car)
        {
            if (!Sah(car)) return false;
            var s = GameSave.Data;
            s.heatCatSiap[car] = false;
            s.impoundStrike[car] = Mathf.Min(9, s.impoundStrike[car] + 1);
            bool tahan = false;
            if (ImpoundBerlaku(s.impoundStrike[car], Data))
            {
                if (MobilLain(car) >= 0) { s.mobilDitahan[car] = true; s.tahanSisa[car] = Mathf.Max(1, Data.sesiLepasOtomatis); tahan = true; }
                else s.impoundStrike[car] = Mathf.Max(0, Data.strikeUntukImpound - 1);   // satu-satunya mobil tidak ditahan
            }
            GameSave.Store();
            return tahan;
        }

        // sesi selesai memakai "car": mobil lain mendingin, antrean lepas impound berjalan
        public static void SesiSelesai(int car)
        {
            var s = GameSave.Data;
            bool ubah = false;
            for (int i = 0; i < MRSaveStore.JumlahMobil; i++)
            {
                if (i == car) continue;
                if (s.heatPerCar[i] > 0f) { s.heatPerCar[i] = MRSaveV5.HeatAman(s.heatPerCar[i] - Data.turunPerSesiMobilLain); ubah = true; }
                if (s.mobilDitahan[i])
                {
                    ubah = true;
                    if (--s.tahanSisa[i] <= 0) { s.mobilDitahan[i] = false; s.impoundStrike[i] = 0; s.tahanSisa[i] = 0; }
                }
            }
            if (ubah) GameSave.Store();
        }

        // sekali per lolos, jadi ganti cat berulang tidak bisa dipanen
        public static bool GantiCat(int car)
        {
            if (!Sah(car)) return false;
            var s = GameSave.Data;
            if (!s.heatCatSiap[car] || s.heatPerCar[car] <= 0f) return false;
            s.heatPerCar[car] = SetelahGantiCat(s.heatPerCar[car], Data);
            s.heatCatSiap[car] = false;
            GameSave.Store();
            return true;
        }

        public static bool Tebus(int car, out string pesan)
        {
            var s = GameSave.Data;
            if (!Ditahan(car)) { pesan = "Mobil tidak ditahan."; return false; }
            int biaya = BiayaTebus(Data, s.coins);
            int strike = s.impoundStrike[car], sisa = s.tahanSisa[car];
            s.coins -= biaya; s.mobilDitahan[car] = false; s.impoundStrike[car] = 0; s.tahanSisa[car] = 0;
            if (!GameSave.Store())
            {
                s.coins += biaya; s.mobilDitahan[car] = true; s.impoundStrike[car] = strike; s.tahanSisa[car] = sisa;
                pesan = "Gagal menyimpan. Koin tidak dipotong."; return false;
            }
            pesan = $"Mobil ditebus (-{biaya:N0} koin).";
            return true;
        }
    }

    // F7: titik pursuit breaker di satu lintasan loop. Sekali pakai per kejaran.
    public class MRPursuitBreaker
    {
        public float[] S = new float[0];
        public float[] Sisi = new float[0];    // +1 kanan, -1 kiri
        public bool[] Terpakai = new bool[0];

        public void Siapkan(float panjang, int jumlah)
        {
            jumlah = Mathf.Clamp(jumlah, 0, 3);
            S = new float[jumlah]; Sisi = new float[jumlah]; Terpakai = new bool[jumlah];
            for (int i = 0; i < jumlah; i++) { S[i] = panjang * (0.18f + 0.31f * i); Sisi[i] = i % 2 == 0 ? 1f : -1f; }
        }

        public void Reset() { for (int i = 0; i < Terpakai.Length; i++) Terpakai[i] = false; }

        // indeks breaker yang baru dirobohkan, -1 bila tidak ada
        public int Cek(float sPemain, float latPemain, float laju, float panjang, float batasLat)
        {
            for (int i = 0; i < S.Length; i++)
            {
                if (Terpakai[i] || laju < 12f) continue;
                if (Mathf.Abs(MRPolisiGerak.Selisih(sPemain, S[i], panjang)) > 3.5f) continue;
                if (latPemain * Sisi[i] < batasLat - 3f) continue;      // harus menyenggol sisi yang benar
                Terpakai[i] = true;
                return i;
            }
            return -1;
        }

        // unit di belakang (belum melewati titik, <= 80 m) terhambat
        public static bool KenaPolisi(float sUnit, int arahUnit, float sBreaker, float panjang)
        {
            float d = MRPolisiGerak.Selisih(sUnit, sBreaker, panjang) * arahUnit;
            return d >= -5f && d <= 80f;
        }
    }
}
