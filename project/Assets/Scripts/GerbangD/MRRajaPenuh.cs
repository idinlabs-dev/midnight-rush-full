// Blacklist: urutan duel persis 15,14,13,...,2,1. Mr. Idin #1 terkuat
// level dewa TERAKHIR diduel; tabel rasio menang #15 91% .. #1 1% tidak digeser.
// Data: Resources/GerbangD/rivals-penuh.json. Logika murni (diuji di tests/).
using System;
using UnityEngine;

namespace MidnightRush
{
    public static class MRRajaPenuh
    {
        public const int Jumlah = 15;
        public static MRRajaData[] Semua { get; private set; }   // indeks rank-1; urutan duel 15 -> 1

        // Tabel patch Blacklist persis, indeks rank-1: #1 Mr. Idin 1% .. #15 Raka 91%.
        static readonly int[] RasioMenangTabel = { 1, 5, 9, 15, 21, 30, 36, 43, 51, 55, 63, 71, 78, 84, 91 };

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
                if (r == null || r.rank < 1 || r.rank > Jumlah || urut[r.rank - 1] != null)
                    throw new InvalidOperationException("rivals-penuh: rank harus unik 1..15");
                if (Array.IndexOf(Bootstrap.CarModelKeys, r.carModel) < 0)
                    throw new InvalidOperationException("rivals-penuh: carModel tidak dikenal: " + r.carModel);
                int arenaRaja = Arenas.MRArenaRajaDaftar.ArenaUntukRank(r.rank);
                if (r.arena != Bootstrap.ArenaCikampek && r.arena != arenaRaja)
                    throw new InvalidOperationException("rivals-penuh: arena Raja tidak dikenal, rank " + r.rank);
                r.arena = arenaRaja;   // Raja yang sudah punya arena sendiri duel di sana
                if (r.reqWins < 0 || r.rewardCoins < 0 || string.IsNullOrEmpty(r.name))
                    throw new InvalidOperationException("rivals-penuh: nilai tidak valid, rank " + r.rank);
                // mobil raja unik + terkunci sampai rajanya kalah (MRMobilRaja)
                if (Array.IndexOf(Bootstrap.CarModelKeys, r.carModel) != MRMobilRaja.MobilPerRank[r.rank - 1])
                    throw new InvalidOperationException("rivals-penuh: mobil Raja tidak sesuai peta kunci, rank " + r.rank);
                if (r.lvMesin < 0 || r.lvMesin > 3 || r.lvBan < 0 || r.lvBan > 3 || r.lvRem < 0 || r.lvRem > 3
                    || r.lvNitro < 0 || r.lvNitro > 3 || r.lvTurbo < 0 || r.lvTurbo > 3
                    || r.tempo < 0.5f || r.tempo > 1.4f || r.karetKejar < 0f || r.karetKejar > 0.35f
                    || r.karetTunggu < 0f || r.karetTunggu > 0.35f)
                    throw new InvalidOperationException("rivals-penuh: performa Raja tidak valid, rank " + r.rank);
                if (r.rasioMenang != RasioMenangTabel[r.rank - 1])
                    throw new InvalidOperationException("rivals-penuh: rasio menang tabel berubah, rank " + r.rank);
                r.reqBounty = 0;   // bounty dibuang: syarat raja hanya urutan + kemenangan
                urut[r.rank - 1] = r;
            }
            // syarat menang tidak boleh turun sepanjang urutan duel 15 -> 1
            for (int rank = Jumlah - 1; rank >= 1; rank--)
                if (urut[rank - 1].reqWins < urut[rank].reqWins)
                    throw new InvalidOperationException("rivals-penuh: syarat harus naik bertahap, rank " + rank);
            Semua = urut;
        }

        public static MRRajaData Untuk(int rank)
        {
            if (Semua == null) MuatData();
            return rank >= 1 && rank <= Jumlah ? Semua[rank - 1] : null;
        }

        static string Angka(int v) => v.ToString("N0").Replace(",", ".");

        // alasan terbaca: urutan rank, menang balap, dan bounty disebut terpisah (§8)
        public static bool SyaratTerpenuhi(MRRajaData r, out string alasan)
        {
            var d = GameSave.Data;
            alasan = "";
            // urutan duel 15 -> 1: rank r terbuka sesudah rank r+1 tumbang
            if (r.rank < Jumlah && !MRProgresKarier.Terkalahkan(r.rank + 1))
                alasan = $"Kalahkan Raja #{r.rank + 1} dulu";
            if (d.wins < r.reqWins)
                alasan += (alasan.Length > 0 ? "\n" : "") + $"Kurang {r.reqWins - d.wins} kemenangan balap";
            return alasan.Length == 0;
        }

        public static MRStatusRaja Status(int rank)
        {
            if (MRProgresKarier.Terkalahkan(rank)) return MRStatusRaja.Terkalahkan;
            var r = Untuk(rank);
            return r != null && SyaratTerpenuhi(r, out _) ? MRStatusRaja.Terbuka : MRStatusRaja.Terkunci;
        }

        // §8 pengungkapan bertahap: yang sudah kalah, target sekarang (15 -> 1),
        // dan satu berikutnya dalam urutan duel (rank target - 1)
        public static bool Terungkap(int rank)
        {
            if (MRProgresKarier.Terkalahkan(rank)) return true;
            int berikut = MRKarierLanjut.RankBerikutnya();
            return berikut == 0 || rank >= berikut - 1;
        }

        // skill persis tabel: 1.110 (#1 Mr. Idin terkuat) turun sampai 1.040 (#15 Raka)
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
