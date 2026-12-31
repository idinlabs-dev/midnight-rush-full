// =============================================================================
//  Midnight Rush - Gerbang C (C1): status kejaran bersama + pintu masuk
//  bengkel saat dikejar. Acuan: roadmap Fase 2, §8-§10, §15 Gerbang C.
//  Heat 2-3, roadblock, 15 Raja = Gerbang D.
//
//  MRBengkel.BolehMasuk() membaca BolehMasukBengkel(); kontrak kejaran jalan
//  di atas JELAJAH Kota Neon (MRGerbangB.SedangJelajah).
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
        public static MRStatusKejaran Status = MRStatusKejaran.Aman;
        public static int Heat = 0;              // Gerbang C hanya Heat 1
        public static int BountySesi = 0;        // belum sah sampai LOLOS
        public static bool KontrakAktif = false; // polisi sudah dikirim

        public static bool SedangDikejar =>
            Status == MRStatusKejaran.Terdeteksi || Status == MRStatusKejaran.Dikejar;

        // Roadmap §6: bengkel BUKAN tombol lolos instan. Selama kontrak berjalan
        // (termasuk polisi masih mendekat & cooldown) bengkel tertutup.
        public static bool BolehMasukBengkel() =>
            Status == MRStatusKejaran.Lolos || (Status == MRStatusKejaran.Aman && !KontrakAktif);

        public static void ResetSesi()
        {
            Status = MRStatusKejaran.Aman;
            Heat = 0;
            BountySesi = 0;
            KontrakAktif = false;
        }
    }
}
