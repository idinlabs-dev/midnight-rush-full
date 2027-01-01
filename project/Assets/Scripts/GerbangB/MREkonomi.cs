// =============================================================================
//  Midnight Rush - Gerbang B (B1): koin, beli mobil, kunci mobil, hadiah.
//  Harga dibaca dari Resources/GerbangB/ekonomi-mobil.json.
//  Semua transaksi utuh: bila save gagal ditulis, koin & status dikembalikan.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class EntriMobilEkonomi
    {
        public string key;
        public string nama;
        public int hargaKoin;
        public bool terbukaAwal;
    }

    [Serializable]
    public class JalurUpgrade
    {
        public int[] harga;                 // biaya naik KE tingkat itu
        public float[] pengaliTopSpeed, pengaliAkselerasi, pengaliGrip, pengaliRem, pengaliKapasitas;
    }

    [Serializable]
    public class KatalogUpgrade { public JalurUpgrade mesin, ban, rem, nitro; }

    [Serializable]
    public class KatalogEkonomi
    {
        public int koinAwalPemainBaru;
        public int[] hadiahPosisi;
        public float pengaliBonusDrift;
        public int bonusMenangPertama;
        public EntriMobilEkonomi[] mobil;
        public KatalogUpgrade upgrade;
    }

    public struct MRHadiah
    {
        public int posisi, dasar, bonusDrift, bonusPertama;
        public int Total => dasar + bonusDrift + bonusPertama;
    }

    public static class MREkonomi
    {
        public static KatalogEkonomi Katalog { get; private set; }

        public static int KoinAwal => Katalog != null ? Katalog.koinAwalPemainBaru : 3000;
        public static int MobilAwal
        {
            get
            {
                if (Katalog != null)
                    for (int i = 0; i < Katalog.mobil.Length; i++)
                        if (Katalog.mobil[i].terbukaAwal && !MRMuseumMobil.IsArsip(i)) return i;
                return 9;   // KENCANA SAGA; 9 mobil pertama arsip museum
            }
        }

        public static void MuatKatalog()
        {
            var ta = Resources.Load<TextAsset>("GerbangB/ekonomi-mobil");
            if (ta == null) throw new InvalidOperationException("ekonomi-mobil.json tidak ada");
            PakaiKatalog(JsonUtility.FromJson<KatalogEkonomi>(ta.text));
        }

        public static void PakaiKatalog(KatalogEkonomi k)
        {
            if (k == null || k.mobil == null || k.mobil.Length != MRSaveStore.JumlahMobil
                || k.hadiahPosisi == null || k.hadiahPosisi.Length != 4 || k.upgrade == null)
                throw new InvalidOperationException("ekonomi-mobil.json tidak lengkap");
            Katalog = k;
        }

        public static int Harga(int i) => Katalog.mobil[Mathf.Clamp(i, 0, Katalog.mobil.Length - 1)].hargaKoin;

        // Mobil raja: terbuka hanya sesudah rajanya kalah (tidak bisa dibeli).
        public static bool SudahTerbuka(int i) =>
            MRMobilRaja.RankUntukMobil(i) > 0 ? MRMobilRaja.Terbuka(GameSave.Data, i) :
            i >= 0 && GameSave.Data.unlockedCars != null && i < GameSave.Data.unlockedCars.Length
            && GameSave.Data.unlockedCars[i];

        public static bool CobaBeli(int i, out string pesan)
        {
            var d = GameSave.Data;
            if (i < 0 || i >= MRSaveStore.JumlahMobil) { pesan = "Mobil tidak dikenal."; return false; }
            if (SudahTerbuka(i)) { pesan = "Mobil sudah kamu miliki."; return false; }
            if (MRMobilRaja.RankUntukMobil(i) > 0) { pesan = MRMobilRaja.PesanKunci(i); return false; }
            int harga = Harga(i);
            if (d.coins < harga) { pesan = $"Koin kurang {harga - d.coins:N0}. Menangkan balapan dulu."; return false; }
            d.coins -= harga;
            d.unlockedCars[i] = true;
            if (!GameSave.Store())
            {
                d.coins += harga;
                d.unlockedCars[i] = false;
                pesan = "Gagal menyimpan. Koin tidak dipotong.";
                return false;
            }
            pesan = "Mobil terbeli!";
            return true;
        }

        public static MRHadiah HadiahFinish(int posisi, float driftScore)
        {
            return new MRHadiah
            {
                posisi = posisi,
                dasar = Katalog.hadiahPosisi[Mathf.Clamp(posisi - 1, 0, 3)],
                bonusDrift = Mathf.RoundToInt(Mathf.Max(0f, driftScore) * Katalog.pengaliBonusDrift),
            };
        }

        // Token sesi: satu StartRace = paling banyak satu kali klaim hadiah.
        static int sesi;
        static int sesiTerklaim;
        public static int MulaiSesi() => ++sesi;

        public static bool KlaimHadiah(int token, int posisi, float driftScore, int arena, float bestLap, out MRHadiah h)
        {
            h = HadiahFinish(posisi, driftScore);
            if (token != sesi || token == sesiTerklaim) return false;
            sesiTerklaim = token;
            var d = GameSave.Data;
            arena = Mathf.Clamp(arena, 0, MRSaveStore.JumlahArena - 1);
            if (posisi == 1)
            {
                if (!d.menangPertama[arena]) { h.bonusPertama = Katalog.bonusMenangPertama; d.menangPertama[arena] = true; }
                d.wins++;
                d.level++;
            }
            d.coins += h.Total;
            d.races++;
            if (bestLap > 0f && (d.bestLap == 0f || bestLap < d.bestLap)) d.bestLap = bestLap;
            GameSave.Store();   // bila gagal, tetap di memori dan ikut tersimpan pada Store berikutnya
            return true;
        }
    }
}
