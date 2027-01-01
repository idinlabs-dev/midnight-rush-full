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
            bool lamaIdin = d.idinTerkalahkan;
            d.rajaTerkalahkan[rank - 1] = true;
            if (rank == MRRajaIdin.Rank) d.idinTerkalahkan = true;
            MRDragonMarch.Sinkron(d);
            if (GameSave.Store()) return true;
            d.rajaTerkalahkan[rank - 1] = lama;
            d.idinTerkalahkan = lamaIdin;
            MRDragonMarch.Sinkron(d);
            return false;
        }

        // target duel berikutnya #1 -> #15; 0 = semua tumbang
        public static int RankBerikutnya()
        {
            for (int rank = 1; rank <= 15; rank++)
                if (!MRProgresKarier.Terkalahkan(rank)) return rank;
            return 0;
        }

        // Heat dibuang total bersama sistem bounty/polisi.
        public static int HeatTerbuka() => 0;
    }
}
