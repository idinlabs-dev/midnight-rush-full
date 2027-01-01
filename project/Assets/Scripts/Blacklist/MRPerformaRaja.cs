// =============================================================================
//  Blacklist: perhitungan performa mobil. Rumus kecepatan tercapai diturunkan
//  dari CarPhysics.Step (gas penuh, tanpa nitro):
//      akselerasi * (0.25 + 0.75 * (1 - v / puncak)) = 0.10 * v
//  jadi  v = akselerasi / (0.10 + 0.75 * akselerasi / puncak)
// =============================================================================
namespace MidnightRush
{
    public static class MRPerformaRaja
    {
        public static float Jelajah(float puncak, float akselerasi) =>
            akselerasi / (0.10f + 0.75f * akselerasi / puncak);

        // balap biasa: 3 lawan mengikuti kecepatan mobil pemain (87%, 91%, 95%)
        public const float BiasaDasar = 0.87f, BiasaLangkah = 0.04f;
        public const float BiasaKejar = 0.25f, BiasaTunggu = 0.12f;
    }
}
