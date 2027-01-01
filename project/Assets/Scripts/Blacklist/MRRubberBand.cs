// =============================================================================
//  Blacklist: rubber band halus. Logika murni (tanpa scene).
//  gap = progres pemain - progres lawan (meter). Positif = lawan ketinggalan.
//  Hasilnya PENGALI kecepatan target, berubah pelan (tidak ada lompatan/teleport).
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public static class MRRubberBand
    {
        public const float DekatMeter = 15f;        // lawan tertinggal <= ini: kecepatan normal
        public const float KejarPenuhMeter = 160f;  // bonus maksimum tercapai di jarak ini
        public const float DepanMulaiMeter = 50f;   // lawan unggul > ini: mulai menahan gas
        public const float DepanPenuhMeter = 220f;  // penahanan maksimum
        public const float NaikPerDetik = 0.08f;    // bonus naik bertahap
        public const float TurunPerDetik = 0.30f;   // lebih cepat turun supaya tidak menyalip liar

        static float Halus(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        public static float Target(float gap, float kejarMaks, float tungguMaks)
        {
            if (float.IsNaN(gap)) return 1f;
            if (gap > DekatMeter)
                return 1f + kejarMaks * Halus((gap - DekatMeter) / (KejarPenuhMeter - DekatMeter));
            if (gap < -DepanMulaiMeter)
                return 1f - tungguMaks * Halus((-gap - DepanMulaiMeter) / (DepanPenuhMeter - DepanMulaiMeter));
            return 1f;
        }

        public static float Langkah(float sekarang, float target, float dt) =>
            Mathf.MoveTowards(sekarang, target, (target > sekarang ? NaikPerDetik : TurunPerDetik) * dt);
    }
}
