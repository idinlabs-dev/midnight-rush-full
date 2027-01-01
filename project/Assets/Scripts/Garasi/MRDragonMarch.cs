// =============================================================================
//  Dragon March (indeks katalog 42) terkunci sampai Raja #1 terkuat
//  Mr. Idin THE DRAGON dikalahkan. Dia terakhir diduel di Blacklist (15 -> 1).
// =============================================================================
namespace MidnightRush
{
    public static class MRDragonMarch
    {
        public const int Indeks = 42;
        public const int RankRajaPertama = 1;

        // Hanya idinTerkalahkan yang membuka Dragon March.
        public static bool Terbuka(SaveData d) => d != null && d.idinTerkalahkan;

        // unlockedCars selalu mengikuti progres raja (mobil raja tidak dijual)
        public static void Sinkron(SaveData d) => MRMobilRaja.Sinkron(d);
    }

    // Modifikasi body sudah dihapus (keputusan Idin). Data save lama tetap
    // disimpan apa adanya, tetapi tidak digambar dan tidak menambah stat.
    public static class MRBodi
    {
        public const bool Aktif = false;
        public static bool KategoriBodi(string k) =>
            k == "bumperDepan" || k == "bumperBelakang" || k == "sideSkirt"
            || k == "kapMesin" || k == "spoiler" || k == "diffuser" || k == "bodykit"
            || k == "velg" || k == "stiker" || k == "livery" || k == "neon"
            || k == "knalpot" || k == "kacaFilm" || k == "stance" || k == "lampu";
    }
}
