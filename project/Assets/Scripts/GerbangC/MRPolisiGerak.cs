// =============================================================================
//  Gerbang C (C3): gerak unit Heat 1 di spline, murni (tanpa objek scene).
//  Posisi unit = jarak sepanjang jalan (S) + offset lateral (Lat). Lat selalu
//  di-clamp ke lebar jalan sehingga unit tidak mungkin nyangkut di dinding.
//  Heat 1: memepet dari belakang/samping saja. Side-swipe/block hanya Heat 2-3
//  (MRPolisiKoordinasi mengisi Peran/ManuverSisa).
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public class MRUnitPolisi
    {
        public float S;            // m sepanjang spline
        public float Lat;          // m dari garis tengah
        public float Speed;        // m/s, selalu >= 0
        public int Arah = 1;       // +1 searah spline, -1 berlawanan (pemain putar balik)
        public int Nomor;          // genap = memepet kiri, ganjil = kanan
        // Gerbang D (Heat 2-3); default = perilaku Heat 1
        public MRPeranPolisi Peran = MRPeranPolisi.Pengejar;
        public bool SudahDilewati;         // interceptor yang sudah dilewati jadi pengejar
        public float ManuverSisa;          // > 0 = sedang side-swipe
        public float JedaManuver;
    }

    public struct MRKonteksKejar
    {
        public float panjang;          // panjang loop spline
        public float sPemain, latPemain;
        public int arahPemain;         // +1 / -1
        public float lajuPemain;       // m/s
        public float lajuMaksArena;    // aiMaxSpeed arena
        public float batasLat;         // roadLimit
        public bool bantuKejar;        // durasi target belum tercapai: unit boleh menyusul lebih cepat
        public Func<float, float> kelengkungan;   // boleh null
    }

    public static class MRPolisiGerak
    {
        public const float Akselerasi = 14f, Pengereman = 28f;

        static float Bungkus(float v, float n) => ((v % n) + n) % n;

        // selisih terpendek b - a pada lintasan loop, hasil -panjang/2 .. panjang/2
        public static float Selisih(float a, float b, float panjang)
        {
            float d = Bungkus(b - a, panjang);
            return d > panjang * 0.5f ? d - panjang : d;
        }

        public static float Jarak(MRUnitPolisi u, float sPemain, float latPemain, float panjang)
        {
            float ds = Selisih(u.S, sPemain, panjang), dl = latPemain - u.Lat;
            return Mathf.Sqrt(ds * ds + dl * dl);
        }

        // spawn di BELAKANG arah laju pemain, minimal jarakSpawnMin (bukan teleport di depan)
        public static MRUnitPolisi Spawn(int nomor, float sPemain, int arahPemain, float panjang, MRHeatData data)
        {
            int arah = arahPemain >= 0 ? 1 : -1;
            float jarak = data.jarakSpawnMin + nomor * 12f;
            return new MRUnitPolisi
            {
                Nomor = nomor, Arah = arah,
                S = Bungkus(sPemain - arah * jarak, panjang),
                Lat = nomor == 0 ? -data.offsetSamping : data.offsetSamping,
                Speed = 20f,
            };
        }

        // hambatan = daftar (s, lat) traffic yang harus dihindari; boleh null
        public static void Tick(MRUnitPolisi u, float dt, MRKonteksKejar k, MRHeatData data, IList<Vector2> hambatan = null)
        {
            if (dt <= 0f) return;
            dt = Mathf.Min(dt, 0.05f);

            if (u.Peran == MRPeranPolisi.Interceptor && !u.SudahDilewati)
            {
                TickInterceptor(u, dt, k, data);
                return;
            }

            // titik ikut: sedikit di belakang pemain, unit ke-2 lebih mundur sedikit
            float ikut = u.ManuverSisa > 0f ? 0f : data.jarakIkut + u.Nomor * 4f;
            float sTarget = Bungkus(k.sPemain - k.arahPemain * ikut, k.panjang);
            float d = Selisih(u.S, sTarget, k.panjang);
            int arahTuju = d >= 0f ? 1 : -1;
            float sisa = Mathf.Abs(d);

            float maks = k.lajuMaksArena * data.pengaliKecepatanPolisi;
            // bila dekat, samakan laju pemain + koreksi posisi; bila jauh, tancap
            float lajuSearah = k.arahPemain == arahTuju ? k.lajuPemain : 0f;
            float target = Mathf.Min(maks, lajuSearah + sisa * 0.9f);
            if (k.bantuKejar && sisa > 30f)
                target = Mathf.Min(100f, Mathf.Max(target, lajuSearah + Mathf.Min(16f, (sisa - 30f) * 0.35f + 4f)));
            if (sisa < 1f && k.lajuPemain < 1f) target = 0f;

            if (k.kelengkungan != null)
            {
                float c = k.kelengkungan(u.S + u.Arah * 26f);
                if (c > 0.0005f)
                {
                    float tikung = Mathf.Max(15f, Mathf.Sqrt(18.5f / c));
                    if (k.bantuKejar) tikung *= 1.3f;
                    target = Mathf.Min(target, tikung);
                }
            }

            if (arahTuju != u.Arah)
            {
                // harus putar balik: rem dulu sampai pelan, baru ganti arah
                u.Speed = Mathf.MoveTowards(u.Speed, 0f, Pengereman * dt);
                if (u.Speed <= 6f && sisa > 4f) u.Arah = arahTuju;
            }
            else u.Speed = Mathf.MoveTowards(u.Speed, target, (target > u.Speed ? Akselerasi : Pengereman) * dt);

            u.S = Bungkus(u.S + u.Arah * u.Speed * dt, k.panjang);

            float samping = u.Nomor % 2 == 0 ? -data.offsetSamping : data.offsetSamping;
            float batas = Mathf.Max(1f, k.batasLat - 0.2f);
            float latTarget = Mathf.Clamp(k.latPemain + samping, -batas, batas);
            // pemain menempel dinding: unit pindah ke sisi dalam, tidak menumpuk di pemain
            if (Mathf.Abs(latTarget - k.latPemain) < 1.8f)
                latTarget = Mathf.Clamp(k.latPemain - samping, -batas, batas);
            if (u.ManuverSisa > 0f) latTarget = Mathf.Clamp(k.latPemain, -batas, batas);   // side-swipe

            if (hambatan != null)
                for (int i = 0; i < hambatan.Count; i++)
                {
                    float depan = Selisih(u.S, hambatan[i].x, k.panjang) * u.Arah;
                    if (depan < -3f || depan > 16f || Mathf.Abs(hambatan[i].y - latTarget) > 2.4f) continue;
                    float kiri = hambatan[i].y - 3f, kanan = hambatan[i].y + 3f;
                    latTarget = kiri >= -batas && (kanan > batas || Mathf.Abs(kiri - u.Lat) <= Mathf.Abs(kanan - u.Lat))
                        ? kiri : Mathf.Min(kanan, batas);
                }

            u.Lat = Mathf.Clamp(Mathf.MoveTowards(u.Lat, latTarget, (u.ManuverSisa > 0f ? 4.5f : 3.5f) * dt), -batas, batas);
        }

        // block: menunggu di depan, melambat saat didekati, menutup jalur dengan sisa celah bahu
        static void TickInterceptor(MRUnitPolisi u, float dt, MRKonteksKejar k, MRHeatData data)
        {
            float diDepan = Selisih(k.sPemain, u.S, k.panjang) * k.arahPemain;
            if (diDepan < -3f || diDepan > 260f) { u.SudahDilewati = true; return; }
            u.Arah = k.arahPemain;
            float maks = k.lajuMaksArena * data.pengaliKecepatanPolisi;
            float target = Mathf.Min(maks, Mathf.Max(8f, k.lajuPemain * (diDepan > 60f ? 0.5f : 0.85f)));
            u.Speed = Mathf.MoveTowards(u.Speed, target, (target > u.Speed ? Akselerasi : Pengereman) * dt);
            u.S = Bungkus(u.S + u.Arah * u.Speed * dt, k.panjang);
            float batas = Mathf.Max(1f, k.batasLat - 0.2f);
            if (diDepan < 45f)   // gerak samping lambat supaya bisa dikelabui
                u.Lat = Mathf.Clamp(Mathf.MoveTowards(u.Lat, MRPolisiKoordinasi.LatBlok(k.latPemain, batas), 2.2f * dt), -batas, batas);
        }
    }
}
