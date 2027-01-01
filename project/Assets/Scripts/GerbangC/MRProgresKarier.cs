// =============================================================================
//  Gerbang C (C9): progres rival di save (roadmap §12).
//
//  Keputusan: SaveData naik ke v3 dengan bool[15] rajaTerkalahkan (indeks =
//  rank - 1), siap untuk 15 Raja di Gerbang D tanpa migrasi lagi.
//  Migrasi v2 -> v3 hanya menambah array; salinan asli disimpan .v2.bak.
//  Lihat MRSaveV2.cs (Migrasi / Normalisasi).
// =============================================================================
namespace MidnightRush
{
    public static class MRProgresKarier
    {
        public static bool Terkalahkan(int rank)
        {
            if (rank == MRRajaIdin.Rank) return GameSave.Data.idinTerkalahkan;
            var a = GameSave.Data.rajaTerkalahkan;
            return a != null && rank >= 1 && rank <= a.Length && a[rank - 1];
        }

        public static bool RajaIdinTerkalahkan => Terkalahkan(1);

        // false = save gagal; tanda dibatalkan
        public static bool TandaiRajaIdinTerkalahkan()
        {
            var d = GameSave.Data;
            if (d.rajaTerkalahkan == null || d.rajaTerkalahkan.Length != MRSaveStore.JumlahRaja)
                d.rajaTerkalahkan = new bool[MRSaveStore.JumlahRaja];
            bool lama = d.rajaTerkalahkan[0];
            bool lamaIdin = d.idinTerkalahkan;
            d.rajaTerkalahkan[0] = true;
            d.idinTerkalahkan = true;
            MRDragonMarch.Sinkron(d);
            if (GameSave.Store()) return true;
            d.rajaTerkalahkan[0] = lama;
            d.idinTerkalahkan = lamaIdin;
            MRDragonMarch.Sinkron(d);
            return false;
        }
    }
}
