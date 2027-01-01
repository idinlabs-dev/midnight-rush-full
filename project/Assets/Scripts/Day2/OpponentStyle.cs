// Midnight Rush Day 2 - lawan tidak pernah kembar dengan pemain: model, cat, dan livery berbeda.
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public struct OpponentLook
    {
        public int car, paint, stripe;   // stripe: 1 = garis ganda, 2 = sabuk samping, 3 = atap two-tone
        public Color stripeColor;
    }

    public static class OpponentStyle
    {
        // urutan prioritas mobil & cat lawan; yang sama dengan pemain dilewati
        static readonly int[] CarPool = { 9, 11, 13, 10, 12, 16, 26, 21, 20, 19 };   // 5 mobil baru + final sport; arsip museum + sport lama tidak jadi lawan
        static readonly int[] SportPool = { 16, 26, 21, 20, 19, 22, 34, 39, 40, 41 };   // final 10 sport
        static readonly int[] PaintPool = { 1, 5, 4, 6, 2 };   // merah, emas, magenta, putih, biru
        static readonly Color[] StripeColors =
        {
            new Color(0.95f, 0.96f, 1f), new Color(0.03f, 0.03f, 0.04f), new Color(0.05f, 0.05f, 0.08f)
        };

        public static OpponentLook[] Pick(int playerCar, int playerPaint, int count = 3)
        {
            var cars = new List<int>(); var paints = new List<int>();
            foreach (int c in playerCar >= 14 ? SportPool : CarPool) if (!MRMuseumMobil.IsArsip(c)) if (c != playerCar && cars.Count < count) cars.Add(c);
            foreach (int p in PaintPool) if (p != playerPaint && paints.Count < count) paints.Add(p);
            var result = new OpponentLook[count];
            for (int i = 0; i < count; i++)
                result[i] = new OpponentLook { car = cars[i], paint = paints[i], stripe = i % 3 + 1, stripeColor = StripeColors[i % 3] };
            return result;
        }

        // warna titik minimap: sama dengan cat lawan, dicerahkan supaya terbaca
        public static Color MapColor(int paint)
        {
            Color.RGBToHSV(Palette.Paints[paint].col, out float h, out float s, out float v);
            return Color.HSVToRGB(h, s * 0.85f, Mathf.Max(0.95f, v));
        }
    }

    // Livery yang menyatu dengan bodi (digambar shader MRCar), bukan quad tempelan.
    public class CarStripes : MonoBehaviour
    {
        Material paint;

        public static void Apply(CarRig rig, int mode, Color color)
        {
            if (rig == null || rig.Look == null || rig.Look.Paint == null) return;
            var s = rig.gameObject.AddComponent<CarStripes>();
            s.paint = rig.Look.Paint;
            s.paint.SetFloat("_StripeMode", mode);
            s.paint.SetColor("_StripeColor", color);
            s.paint.SetVector("_CarSize", new Vector4(rig.Bounds.size.x, rig.Bounds.size.y, rig.Bounds.size.z, 0f));
            s.LateUpdate();
        }

        void LateUpdate()
        {
            if (paint != null) paint.SetMatrix("_CarW2L", transform.worldToLocalMatrix);
        }
    }
}
