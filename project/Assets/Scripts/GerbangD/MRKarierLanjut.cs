// Gerbang D (D9): progres karier 15 Raja. Save v3 sudah bool[15], tanpa migrasi.
namespace MidnightRush
{
    public static class MRKarierLanjut
    {
        // ubah -> GameSave.Store(); gagal = tanda dibatalkan (anti hadiah ganda / save rusak)
        public static bool TandaiTerkalahkan(int rank)
        {
            var d = GameSave.Data;
            if (rank < 1 || rank > 15) return false;
            if (d.rajaTerkalahkan == null || d.rajaTerkalahkan.Length != 15)
                d.rajaTerkalahkan = new bool[15];
            bool lama = d.rajaTerkalahkan[rank - 1];
            d.rajaTerkalahkan[rank - 1] = true;
            if (GameSave.Store()) return true;
            d.rajaTerkalahkan[rank - 1] = lama;
            return false;
        }

        // rank tertinggi yang belum terkalahkan; 0 = semua tumbang
        public static int RankBerikutnya()
        {
            for (int rank = 15; rank >= 1; rank--)
                if (!MRProgresKarier.Terkalahkan(rank)) return rank;
            return 0;
        }

        // Heat tertinggi kontrak: #15 tumbang -> Heat 2, #13 tumbang -> Heat 3
        // UNLOCK PENGEMBANGAN (perintah Idin 31 Des 2026): Heat 3 langsung terbuka
        public static int HeatTerbuka() => 3;
    }
}
