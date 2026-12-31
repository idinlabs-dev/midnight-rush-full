// Gerbang D (D8): terapkan preset livery ke mobil Raja (warna bodi + livery + stripe).
using UnityEngine;

namespace MidnightRush
{
    public static class MRLiveryRival
    {
        public static Color Warna(string hex, Color cadangan) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : cadangan;

        public static void Terapkan(CarRig rig, int rank)
        {
            var p = MRLiveryData.Untuk(rank);
            if (rig == null || p == null) return;
            rig.SetLivery(p.livery);
            CarStripes.Apply(rig, p.stripe, Warna(p.warnaStripe, Color.white));
        }
    }
}
