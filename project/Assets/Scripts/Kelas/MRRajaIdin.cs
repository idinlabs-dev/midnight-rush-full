// =============================================================================
//  Raja #1 terkuat level dewa: MR. IDIN THE DRAGON, terakhir diduel (15 -> 1),
//  rasio menang pemain 1% (tabel Blacklist), pembuka DRAGON MARCH.
//  Laju bos memakai Dragon March upgrade maksimum, bukan mengikuti pemain.
//  ANGKA AWAL, belum dituning di HP.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public static class MRRajaIdin
    {
        public const int Rank = 1;
        public const float GripTikung = 30f;       // level dewa: tikungan paling berani dari semua Raja

        public static int IndeksDragon => Array.IndexOf(Bootstrap.CarModelKeys, MRKelasMobil.IdDragon);

        // selisih = progres pemain - progres bos (meter); positif = pemain di depan
        public static float Target(float kelengkungan, float selisih)
        {
            var naga = MRKelasMobil.Cari(MRKelasMobil.IdDragon);
            float top = naga != null ? naga.kecepatan[1] / 3.6f : 420f / 3.6f;   // Dragon March upgrade maksimum
            float tikung = kelengkungan > 0.0005f ? Mathf.Sqrt(GripTikung / kelengkungan) : top;
            float target = Mathf.Max(18f, Mathf.Min(top, tikung));
            // rubber band ditangani MRRubberBand di Game.UpdateAI
            // nitro bos: hanya di lurusan saat tertinggal
            if (selisih > 25f && kelengkungan < 0.002f) target += 8f;
            return target;
        }

        public static float Akselerasi() => 27f;   // akselerasi maksimum Dragon March
    }
}
