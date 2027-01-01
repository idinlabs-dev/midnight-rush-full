// =============================================================================
//  Blacklist: "otak" kecepatan lawan. Logika murni, dipakai game DAN simulasi.
//  - kecepatan lurus dari perhitungan mobil (MRPerformaRaja), bukan angka arena
//  - mengerem sebelum tikungan (melihat ke depan sejauh jarak rem)
//  - keahlian per gaya: grip, hairpin, drift, topspeed, agresif, tanah, start, dewa
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public class MRProfilBalap
    {
        public float puncak = 80f;     // top speed nominal mobil (m/s)
        public float jelajah = 60f;    // kecepatan gas penuh yang benar-benar tercapai (m/s)
        public float akselerasi = 16f;
        public float rem = 30f;
        public float grip = 1f;
        public float tempo = 1f;       // seberapa penuh pembalap memakai mobilnya
        public float kejarMaks = 0.2f, tungguMaks = 0.1f;   // rubber band
        public string gaya = "";
    }

    public class MRKeadaanAI
    {
        public float S, Speed, Karet = 1f;
        public bool Rem;
    }

    public static class MRPembalapAI
    {
        public const float LatDasar = 18.5f;  // sama dengan AI lama
        public const float LatMaks = 30f;     // batas mutlak setelah tempo (pemain: 25 x grip ban)
        public const float TambahanPuncak = 11f;   // setara nitro pemain; batas mutlak

        public static float Lat(MRProfilBalap p, float curv, bool tanah = false)
        {
            float k = (tanah ? 8f : LatDasar) * p.grip;   // tanah becek Bukit Halimun
            switch (p.gaya)
            {
                case "grip": k *= 1.10f; break;
                case "hairpin": if (curv > 0.014f) k *= 1.35f; break;
                case "drift": if (curv > 0.006f) k *= 1.14f; break;
                case "topspeed": k *= 0.94f; break;
                case "tanah": k *= 1.05f; break;
                case "dewa": k *= 1.12f; break;
            }
            return k;
        }

        public static void Langkah(MRKeadaanAI a, MRProfilBalap p, float dt, float gap,
            Func<float, float> kelengkungan, float waktuBalap, float lajuCuaca, bool karetAktif,
            bool tanah = false, Func<float, float> miring = null)
        {
            float mauKaret = karetAktif ? MRRubberBand.Target(gap, p.kejarMaks, p.tungguMaks) : 1f;
            a.Karet = MRRubberBand.Langkah(a.Karet, mauKaret, dt);

            bool start = p.gaya == "start" && waktuBalap < 6f;
            float lurus = p.jelajah * p.tempo * a.Karet;
            if (p.gaya == "topspeed") lurus *= 1.04f;
            if (start) lurus *= 1.05f;
            float target = Mathf.Min(lurus, p.puncak + TambahanPuncak);

            // tikungan: v diizinkan = sqrt(vTikung^2 + 2 * rem * jarak)
            float bonusTikung = a.Karet > 1f ? Mathf.Min(Mathf.Pow(a.Karet, 0.25f), 1.06f) : 1f;
            float remAI = p.rem * 0.8f;
            float jauh = a.Speed * a.Speed / (2f * remAI) + 30f;
            for (float d = 4f; d <= jauh; d += 6f)
            {
                float c = kelengkungan(a.S + d);
                if (c <= 0.0008f) continue;
                float k = Mathf.Min(Lat(p, c, tanah) * p.tempo * p.tempo * bonusTikung * bonusTikung, LatMaks);
                float v = Mathf.Max(15f, Mathf.Sqrt(k / c));
                float boleh = Mathf.Sqrt(v * v + 2f * remAI * Mathf.Max(0f, d - 8f));
                if (boleh < target) target = boleh;
            }
            if (p.gaya != "tanah" && p.gaya != "dewa") target *= lajuCuaca;
            if (tanah)
            {
                target *= 0.74f;   // kecepatan puncak di tanah (sama LajuMaks pemain)
                if (miring != null) target *= Mathf.Clamp(1f - miring(a.S) * 0.7f, 0.75f, 1.08f);
            }

            float akselerasi = p.akselerasi * (0.25f + 0.75f * Mathf.Clamp01(1f - a.Speed / p.puncak)) - 0.1f * a.Speed;
            akselerasi = Mathf.Max(3f, akselerasi);
            if (a.Karet > 1f) akselerasi += (a.Karet - 1f) * 20f;
            if (start) akselerasi *= 1.3f;
            if (p.gaya == "dewa") akselerasi *= 1.15f;

            a.Rem = target < a.Speed - 2f;
            a.Speed = Mathf.MoveTowards(a.Speed, target, (target > a.Speed ? (tanah ? Mathf.Min(akselerasi, 8f) : akselerasi) : (tanah ? Mathf.Min(p.rem, 15f) : p.rem)) * dt);
            a.S += a.Speed * dt;
        }
    }
}
