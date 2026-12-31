// Gerbang D (D2): peran polisi - pengejar (side-swipe) dan interceptor (block).
// Logika murni tanpa objek scene. C# cukup untuk 3-4 unit di spline (README §6);
// Rust (MRPolisiRustFfi) tetap nonaktif sampai ada bukti bottleneck di HP.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public enum MRPeranPolisi { Pengejar, Interceptor }

    public static class MRPolisiKoordinasi
    {
        public const float DurasiManuver = 1.4f;
        public const float JarakInterceptor = 170f;   // muncul jauh di depan, di luar pandangan dekat
        public const float CelahBahu = 3.2f;          // block tidak pernah menempel kedua sisi

        public static MRPeranPolisi PeranUntuk(int nomorUnit, int heat) =>
            heat >= 2 && nomorUnit >= 2 ? MRPeranPolisi.Interceptor : MRPeranPolisi.Pengejar;

        public static int UnitDiinginkan(int unitMin, int unitMaks, float durasiDiHeat, float jedaTambah) =>
            Mathf.Min(unitMaks, unitMin + Mathf.FloorToInt(durasiDiHeat / Mathf.Max(1f, jedaTambah)));

        public static MRUnitPolisi SpawnInterceptor(int nomor, float sPemain, int arahPemain, float panjang)
        {
            int arah = arahPemain >= 0 ? 1 : -1;
            float jarak = Mathf.Min(JarakInterceptor + (nomor - 2) * 30f, panjang * 0.45f);
            float s = sPemain + arah * jarak;
            return new MRUnitPolisi
            {
                Nomor = nomor, Arah = arah, Peran = MRPeranPolisi.Interceptor,
                S = ((s % panjang) + panjang) % panjang, Lat = 0f, Speed = 10f,
            };
        }

        public static float LatBlok(float latPemain, float batasLat)
        {
            float b = Mathf.Max(0f, batasLat - CelahBahu);
            return Mathf.Clamp(latPemain, -b, b);
        }

        // side-swipe: hanya saat dekat-sejajar, cooldown habis, dan lolos undian agresivitas
        public static void UpdateManuver(MRUnitPolisi u, float dt, float jarakKePemain, MRHeatLanjutData data, Func<float> undi)
        {
            u.ManuverSisa = Mathf.Max(0f, u.ManuverSisa - dt);
            u.JedaManuver = Mathf.Max(0f, u.JedaManuver - dt);
            if (data == null || u.Peran != MRPeranPolisi.Pengejar) { u.ManuverSisa = 0f; return; }
            if (u.JedaManuver > 0f || jarakKePemain > 12f) return;
            if (undi() < data.agresivitas)
            {
                u.ManuverSisa = DurasiManuver;
                u.JedaManuver = data.jedaManuverDetik + DurasiManuver;
            }
            else u.JedaManuver = data.jedaManuverDetik * 0.5f;
        }

        // anti tumpuk antar unit: pisahkan lateral, unit belakang sedikit mengerem
        public static void Pisahkan(IList<MRUnitPolisi> unit, float panjang, float batasLat)
        {
            float batas = Mathf.Max(1f, batasLat - 0.2f);
            for (int i = 0; i < unit.Count; i++)
                for (int j = i + 1; j < unit.Count; j++)
                {
                    var a = unit[i]; var b = unit[j];
                    float ds = MRPolisiGerak.Selisih(a.S, b.S, panjang), dl = b.Lat - a.Lat;
                    if (Mathf.Abs(ds) >= 4.5f || Mathf.Abs(dl) >= 2.2f) continue;
                    float dorong = (2.2f - Mathf.Abs(dl)) * 0.5f;
                    float tanda = dl >= 0f ? 1f : -1f;
                    a.Lat = Mathf.Clamp(a.Lat - tanda * dorong, -batas, batas);
                    b.Lat = Mathf.Clamp(b.Lat + tanda * dorong, -batas, batas);
                    var belakang = ds * a.Arah > 0f ? a : b;
                    belakang.Speed *= 0.97f;
                }
        }
    }
}
