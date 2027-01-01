// =============================================================================
//  Midnight Rush - Gerbang C (C1): status kejaran bersama + pintu masuk
//  bengkel saat dikejar. Acuan: roadmap Fase 2, §8-§10, §15 Gerbang C.
//  Heat 2-3, roadblock, 15 Raja = Gerbang D.
//
//  MRBengkel.BolehMasuk() membaca BolehMasukBengkel(); kontrak kejaran jalan
//  di atas JELAJAH Cikampek-Purwakarta (MRGerbangB.SedangJelajah).
// =============================================================================
namespace MidnightRush
{
    // Roadmap §9.1
    public enum MRStatusKejaran
    {
        Aman,
        Terdeteksi,
        Dikejar,
        LepasDeteksi,   // cooldown berjalan, belum lolos
        Lolos,
        Tertangkap,
    }

    public static class MRGerbangC
    {
        // Sistem bounty/polisi DIBUANG TOTAL (perintah Idin 1 Jan 2027):
        // tidak ada kontrak kejaran, Heat, BUSTED/cooldown, roadblock, atau
        // spawn polisi di mode apa pun. Semua pintu masuk memeriksa flag ini.
        public const bool Aktif = false;

        public static MRStatusKejaran Status = MRStatusKejaran.Aman;
        public static int Heat = 0;
        public static int BountySesi = 0;
        public static bool KontrakAktif = false;

        public static bool SedangDikejar => false;

        // Bengkel selalu boleh dimasuki (tidak ada kejaran yang mengunci).
        public static bool BolehMasukBengkel() => true;

        public static void ResetSesi()
        {
            Status = MRStatusKejaran.Aman;
            Heat = 0;
            BountySesi = 0;
            KontrakAktif = false;
        }
    }
}
