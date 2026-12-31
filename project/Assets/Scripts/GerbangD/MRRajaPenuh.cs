// Gerbang D (D4): 15 Raja #15 -> #1, syarat bertahap + hadiah duel anti klaim ganda.
// Data: Resources/GerbangD/rivals-penuh.json. Logika murni (diuji di tests/).
using System;
using UnityEngine;

namespace MidnightRush
{
    public static class MRRajaPenuh
    {
        public const int Jumlah = 15;
        public static MRRajaData[] Semua { get; private set; }   // urut rank 15..1

        static int sesi, sesiSelesai, rankSesi;

        public static void MuatData()
        {
            var ta = Resources.Load<TextAsset>("GerbangD/rivals-penuh");
            if (ta == null) throw new InvalidOperationException("GerbangD/rivals-penuh.json tidak ada");
            var data = JsonUtility.FromJson<MRRivalsData>(ta.text);
            if (data == null || data.rivals == null || data.rivals.Length != Jumlah)
                throw new InvalidOperationException("rivals-penuh: harus 15 Raja");
            var urut = new MRRajaData[Jumlah];
            foreach (var r in data.rivals)
            {
                if (r == null || r.rank < 1 || r.rank > Jumlah || urut[Jumlah - r.rank] != null)
                    throw new InvalidOperationException("rivals-penuh: rank harus unik 1..15");
                if (Array.IndexOf(Bootstrap.CarModelKeys, r.carModel) < 0)
                    throw new InvalidOperationException("rivals-penuh: carModel tidak dikenal: " + r.carModel);
                if (r.arena < 0 || r.arena > 3)
                    throw new InvalidOperationException("rivals-penuh: arena Raja harus 0..3, rank " + r.rank);
                if (r.reqWins < 0 || r.reqBounty < 0 || r.rewardCoins < 0 || string.IsNullOrEmpty(r.name))
                    throw new InvalidOperationException("rivals-penuh: nilai tidak valid, rank " + r.rank);
                urut[Jumlah - r.rank] = r;
            }
            for (int i = 1; i < Jumlah; i++)
                if (urut[i].reqWins < urut[i - 1].reqWins || urut[i].reqBounty < urut[i - 1].reqBounty)
                    throw new InvalidOperationException("rivals-penuh: syarat harus naik bertahap, rank " + urut[i].rank);
            Semua = urut;
        }

        public static MRRajaData Untuk(int rank)
        {
            if (Semua == null) MuatData();
            return rank >= 1 && rank <= Jumlah ? Semua[Jumlah - rank] : null;
        }

        static string Angka(int v) => v.ToString("N0").Replace(",", ".");

        // alasan terbaca: urutan rank, menang balap, dan bounty disebut terpisah (§8)
        public static bool SyaratTerpenuhi(MRRajaData r, out string alasan)
        {
            var d = GameSave.Data;
            alasan = "";
            if (r.rank < Jumlah && !MRProgresKarier.Terkalahkan(r.rank + 1))
                alasan = $"Kalahkan Raja #{r.rank + 1} dulu";
            if (d.wins < r.reqWins)
                alasan += (alasan.Length > 0 ? "\n" : "") + $"Kurang {r.reqWins - d.wins} kemenangan balap";
            if (d.bounty < r.reqBounty)
                alasan += (alasan.Length > 0 ? "\n" : "") + $"Kurang {Angka(r.reqBounty - d.bounty)} bounty dari kontrak kejaran";
            return alasan.Length == 0;
        }

        public static MRStatusRaja Status(int rank)
        {
            if (MRProgresKarier.Terkalahkan(rank)) return MRStatusRaja.Terkalahkan;
            var r = Untuk(rank);
            return r != null && SyaratTerpenuhi(r, out _) ? MRStatusRaja.Terbuka : MRStatusRaja.Terkunci;
        }

        // §8 pengungkapan bertahap: yang sudah kalah, target sekarang, dan satu berikutnya
        public static bool Terungkap(int rank)
        {
            if (MRProgresKarier.Terkalahkan(rank)) return true;
            int berikut = MRKarierLanjut.RankBerikutnya();
            return rank >= berikut - 1;
        }

        // kesulitan bertahap: 1.040 (#15, sama dengan Gerbang C) sampai 1.110 (#1)
        public static float SkillAI(int rank) => 1.04f + (Jumlah - Mathf.Clamp(rank, 1, Jumlah)) * 0.005f;

        public static int MulaiSesi(int rank) { rankSesi = rank; return ++sesi; }

        // false = token basi/terpakai, sudah pernah menang, atau save gagal (tidak ada yang berubah)
        public static bool SelesaikanDuel(int token, bool menang, out int koin)
        {
            koin = 0;
            if (token != sesi || token == sesiSelesai) return false;
            if (!menang) { sesiSelesai = token; return true; }
            var r = Untuk(rankSesi);
            if (r == null || MRProgresKarier.Terkalahkan(r.rank)) return false;
            var d = GameSave.Data;
            int lama = d.coins;
            d.coins += r.rewardCoins;
            // koin + tanda tersimpan dalam SATU penulisan atomik
            if (!MRKarierLanjut.TandaiTerkalahkan(r.rank)) { d.coins = lama; return false; }
            sesiSelesai = token;
            koin = r.rewardCoins;
            return true;
        }
    }
}
