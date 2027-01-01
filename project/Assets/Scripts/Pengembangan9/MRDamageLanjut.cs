// =============================================================================
//  Pengembangan 9 (F9): part swap + deformasi DIMATIKAN TOTAL atas perintah
//  Idin (1 Jan 2027), sejalan MRDamageBodi.Aktif = false. Semua fungsi
//  mengembalikan nilai netral; API dipertahankan supaya pemanggil aman.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRDamageLanjutData
    {
        public bool deformasiAktif = false;
        public int eksperimenDeformasiMobilIndeks = 6;
        public float dalamPerTingkat = 0.035f;     // meter
        public int maksVertex = 80000;
    }

    public static class MRDamageLanjut
    {
        public static bool PerluPartSwap(MRTingkatDamage t) => false;

        public static float Penalti(bool opsiPerformaAktif, int[] damageArea, int carIndex) => 1f;

        public static bool BolehDeformasi(MRDamageLanjutData d, int car, int jumlahVertex) => false;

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
            return;   // deformasi mati: vertex tidak pernah digeser
#pragma warning disable CS0162
            if (setengahLebar <= 0f || setengahPanjang <= 0f || area == null) return;
            float ux = x / setengahLebar, uz = z / setengahPanjang;
            dz -= Bobot(uz) * (int)area[(int)MRAreaDamage.Depan] * dalam;
            dz += Bobot(-uz) * (int)area[(int)MRAreaDamage.Belakang] * dalam;
            dx -= Bobot(ux) * (int)area[(int)MRAreaDamage.Kanan] * dalam;
            dx += Bobot(-ux) * (int)area[(int)MRAreaDamage.Kiri] * dalam;
#pragma warning restore CS0162
        }
    }
}
