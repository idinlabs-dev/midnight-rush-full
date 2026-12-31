// =============================================================================
//  Pengembangan 10 (G5): pembuka karier + pengungkapan progres §8.
//  Pemain baru: cerita singkat -> 1 Balap Cepat + 1 Jelajah -> Blacklist
//  terbuka. Bisa dilewati kapan saja (anti soft-lock). Pemain lama tidak
//  diganggu. Cerita & tokoh orisinal.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public static class MRPembukaKarier
    {
        public const int BitCerita = 1, BitBalap = 2, BitJelajah = 4;
        public const int SemuaBit = BitCerita | BitBalap | BitJelajah;

        public const string Cerita =
            "Bengkel kecil peninggalan keluargamu tinggal dihitung hari.\n" +
            "Yang tersisa hanya sebuah Street Tuner dan satu malam yang panjang.\n" +
            "Di kota ini nama dibangun di jalan: 15 pembalap memegang Blacklist.\n" +
            "Mulai dari bawah. Kumpulkan koin, kenali kotanya, rebut namamu.";
        public const string JudulCutscene = "MALAM PERTAMA";
        public const string SubCutscene = "Buktikan bengkel ini belum selesai.";

        public static bool PemainBaru => GameSave.Data.races == 0 && GameSave.Data.wins == 0;

        public static bool SudahPernahMain(SaveData d) =>
            d.races > 0 || d.wins > 0 || d.bounty > 0 ||
            (d.aktivitasSelesai != null && d.aktivitasSelesai.Length > 0) ||
            (d.rajaTerkalahkan != null && Array.IndexOf(d.rajaTerkalahkan, true) >= 0);

        public static bool SedangBerjalan => !GameSave.Data.pembukaSelesai;
        public static bool CeritaPerlu => SedangBerjalan && (GameSave.Data.langkahPembuka & BitCerita) == 0;
        public static bool BlacklistTerkunci => SedangBerjalan;

        // catat satu langkah; dua kegiatan dasar selesai = pembuka selesai
        public static bool Tandai(int bit)
        {
            var d = GameSave.Data;
            if (d.pembukaSelesai) return false;
            int lama = d.langkahPembuka;
            int baru = lama | (bit & SemuaBit);
            if (baru == lama) return false;
            d.langkahPembuka = baru;
            d.pembukaSelesai = (baru & (BitBalap | BitJelajah)) == (BitBalap | BitJelajah);
            if (GameSave.Store()) return true;
            d.langkahPembuka = lama; d.pembukaSelesai = false;
            return false;
        }

        public static bool Lewati()
        {
            var d = GameSave.Data;
            if (d.pembukaSelesai) return true;
            d.pembukaSelesai = true;
            if (GameSave.Store()) return true;
            d.pembukaSelesai = false;
            return false;
        }

        public static string Petunjuk()
        {
            if (!SedangBerjalan) return "";
            int b = GameSave.Data.langkahPembuka;
            string Cek(int bit) => (b & bit) != 0 ? "✔" : "○";
            return "LANGKAH PERTAMA\n" + Cek(BitBalap) + " Selesaikan 1 Balap Cepat\n" + Cek(BitJelajah) + " Coba mode Jelajah\nLalu BLACKLIST terbuka.";
        }
    }
}
