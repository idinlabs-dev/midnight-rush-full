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
            var a = GameSave.Data.rajaTerkalahkan;
            return a != null && rank >= 1 && rank <= a.Length && a[rank - 1];
        }

        public static bool Raja15Terkalahkan => Terkalahkan(15);

        // false = save gagal; tanda dibatalkan
        public static bool TandaiRaja15Terkalahkan()
        {
            var d = GameSave.Data;
            if (d.rajaTerkalahkan == null || d.rajaTerkalahkan.Length != MRSaveStore.JumlahRaja)
                d.rajaTerkalahkan = new bool[MRSaveStore.JumlahRaja];
            bool lama = d.rajaTerkalahkan[14];
            d.rajaTerkalahkan[14] = true;
            if (GameSave.Store()) return true;
            d.rajaTerkalahkan[14] = lama;
            return false;
        }
    }
}
