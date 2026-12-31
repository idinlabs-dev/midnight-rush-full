// =============================================================================
//  Pengembangan 9 (F10): cuaca lokal. Kondisi TERBACA pemain (HUD), grip
//  dibatasi 0.8..1, partikel dibatasi preset. Bawaan: Cerah.
//  Data: Resources/Pengembangan9/damage-cuaca.json.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public enum MRKondisiCuaca { Cerah, Berawan, HujanRingan, Kabut }

    [Serializable]
    public class MRCuacaData
    {
        public string kondisi; public float pengaliGrip = 1f;
        public float jarakPandangMeter = 400f; public int partikelMaks;
    }

    [Serializable]
    public class MRDamageCuacaData
    {
        public MRDamageLanjutData damage;
        public MRCuacaData[] cuaca;
        public int[] arenaCuaca = { 0 };       // roadmap: satu arena dulu
        public float transisiDetik = 8f;
    }

    public static class MRCuacaDinamis
    {
        static MRDamageCuacaData data;
        public static MRDamageCuacaData Data => data ?? Muat();
        public static MRDamageCuacaData Muat()
        {
            data = MRP9Data.Muat<MRDamageCuacaData>("damage-cuaca");
            data.damage = data.damage ?? new MRDamageLanjutData();
            data.cuaca = data.cuaca ?? new MRCuacaData[0];
            data.arenaCuaca = data.arenaCuaca ?? new int[0];
            return data;
        }

        public static readonly string[] NamaMode = { "Cerah", "Otomatis", "Berawan", "Hujan Ringan", "Kabut" };
        public static string Nama(MRKondisiCuaca k) =>
            k == MRKondisiCuaca.HujanRingan ? "Hujan Ringan" : k.ToString();

        public static float GripAman(float pengali) => Mathf.Clamp(pengali, 0.8f, 1f);
        public static float GripTransisi(float pengali, float t) => Mathf.Lerp(1f, GripAman(pengali), t);
        public static bool PartikelBoleh(MRCuacaData d, int kualitas) =>
            d != null && kualitas > 0 && d.partikelMaks > 0;

        // mode 0 Cerah, 1 Otomatis (acak per sesi), 2 Berawan, 3 Hujan, 4 Kabut
        public static MRKondisiCuaca Pilih(int mode, int arena, int acak)
        {
            if (Array.IndexOf(Data.arenaCuaca, arena) < 0) return MRKondisiCuaca.Cerah;
            if (mode == 1) return (MRKondisiCuaca)(Math.Abs(acak % 4));
            return mode >= 2 && mode <= 4 ? (MRKondisiCuaca)(mode - 1) : MRKondisiCuaca.Cerah;
        }

        public static MRCuacaData Untuk(MRKondisiCuaca k)
        {
            foreach (var c in Data.cuaca) if (c != null && c.kondisi == k.ToString()) return c;
            return new MRCuacaData { kondisi = k.ToString() };
        }
    }
}
