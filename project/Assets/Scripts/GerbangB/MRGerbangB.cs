// Midnight Rush - Gerbang B: mode permainan aktif.
// Penyambungan ke Bootstrap ada di BootstrapGerbangB.cs.
namespace MidnightRush
{
    public enum MRGameMode
    {
        Balap,    // countdown, lap, posisi, finish, hadiah
        Jelajah,  // bebas di Cikampek-Purwakarta, tanpa lap/posisi/finish
    }

    public static class MRGerbangB
    {
        public static MRGameMode Mode = MRGameMode.Balap;
        public static bool SedangJelajah => Mode == MRGameMode.Jelajah;
        public const int ArenaJelajah = 4;   // Cikampek-Purwakarta
    }
}
