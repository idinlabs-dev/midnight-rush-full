// =============================================================================
//  Pengembangan 11 (H5): tinggi suspensi + camber gaya stance. Setelan ekstrem
//  punya harga: grip turun. Logika murni; wujud visual di MRModifRig.
// =============================================================================
using System;

namespace MidnightRush
{
    public static class MRStance
    {
        public const float CamberAman = 0.35f;   // sampai sini tanpa penalti
        public const float CeperAman = -0.5f;    // lebih ceper dari ini kena penalti
        public const float Lantai = 0.82f;

        // Pengali grip: 1 = normal, datar di zona aman, turun halus, lantai 0,82.
        // ANGKA SEMENTARA, perlu dikalibrasi di HP.
        public static float PengaliGrip(float tinggiSuspensi, float camber)
        {
            float c = Halus((Aman(camber) - CamberAman) / (1f - CamberAman));
            float t = Halus((CeperAman - Aman(tinggiSuspensi)) / (1f + CeperAman));
            return Math.Max(Lantai, 1f - 0.12f * c - 0.08f * t);
        }

        static float Aman(float v) => float.IsNaN(v) ? 0f : v;
        static float Halus(float x)
        {
            x = Math.Max(0f, Math.Min(1f, x));
            return x * x * (3f - 2f * x);
        }
    }
}
