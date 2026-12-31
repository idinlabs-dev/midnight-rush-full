// =============================================================================
//  Pengembangan 9 (F9): part swap per area + EKSPERIMEN deformasi satu mobil.
//  Fondasi E10 (MRDamageBodi 4 area, repair) tidak diganti. Penalti performa
//  hanya bila opsi dinyalakan pemain, dibatasi MRDamageBodi.PenaltiMaks.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRDamageLanjutData
    {
        public bool deformasiAktif = true;
        public int eksperimenDeformasiMobilIndeks = 6;
        public float dalamPerTingkat = 0.035f;     // meter
        public int maksVertex = 80000;
    }

    public static class MRDamageLanjut
    {
        public static bool PerluPartSwap(MRTingkatDamage t) => t >= MRTingkatDamage.Sedang;

        public static float Penalti(bool opsiPerformaAktif, int[] damageArea, int carIndex)
        {
            if (!opsiPerformaAktif || damageArea == null) return 1f;
            int n = 0;
            for (int i = 0; i < 4; i++) n += damageArea[carIndex * 4 + i];
            return 1f - Mathf.Min(MRDamageBodi.PenaltiMaks, n * 0.01f);
        }

        public static bool BolehDeformasi(MRDamageLanjutData d, int car, int jumlahVertex) =>
            d != null && d.deformasiAktif && car == d.eksperimenDeformasiMobilIndeks && jumlahVertex <= d.maksVertex;

        static float Bobot(float u)   // 0 di 55% setengah-ukuran, 1 di tepi
        {
            float t = Mathf.Clamp01((u - 0.55f) / 0.45f);
            return t * t;
        }

        // geseran ke dalam (ruang mobil: x kanan, z depan) untuk satu vertex
        public static void Geser(float x, float z, float setengahLebar, float setengahPanjang,
                                 MRTingkatDamage[] area, float dalam, out float dx, out float dz)
        {
            dx = 0f; dz = 0f;
            if (setengahLebar <= 0f || setengahPanjang <= 0f || area == null) return;
            float ux = x / setengahLebar, uz = z / setengahPanjang;
            dz -= Bobot(uz) * (int)area[(int)MRAreaDamage.Depan] * dalam;
            dz += Bobot(-uz) * (int)area[(int)MRAreaDamage.Belakang] * dalam;
            dx -= Bobot(ux) * (int)area[(int)MRAreaDamage.Kanan] * dalam;
            dx += Bobot(-ux) * (int)area[(int)MRAreaDamage.Kiri] * dalam;
        }
    }
}
