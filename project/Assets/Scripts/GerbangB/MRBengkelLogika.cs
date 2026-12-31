// =============================================================================
//  Midnight Rush - Gerbang B (B3): aturan drive-in bengkel (tanpa objek scene).
//  Koordinat lokal terhadap titik bengkel di garis tengah jalan:
//    ds  = geser sepanjang jalan (+ searah jalan)
//    lat = jarak menyamping KE ARAH bengkel
//  Tepi jalan lat 5.95 -> pelataran 7.6 -> pintu (lat > 7.6, |ds| <= 1.9) ->
//  dinding belakang 12.6.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public class MRBengkelLogika
    {
        public const float BukaDsDalam = 1.9f;    // ruang gerak titik tengah mobil di dalam bay
        public const float LatPelataran = 7.6f;
        public const float LatBelakang = 12.6f;
        public const float DsPelataranPenuh = 8f;
        public const float DsPelataranHabis = 12f;
        public const float LatTrigger = 8.8f;
        public const float DsTrigger = 2.2f;

        public float KecepatanMaksMasuk = 3f;
        public float TahanDetik = 0.5f;

        public bool DiDalam { get; private set; }
        float waktu;
        bool siap = true;   // harus keluar dari bay dulu sebelum bisa terpicu lagi

        public static float BatasPelataran(float ds, float roadLimit)
        {
            float t = Mathf.Clamp01((Mathf.Abs(ds) - DsPelataranPenuh) / (DsPelataranHabis - DsPelataranPenuh));
            return Mathf.Lerp(Mathf.Max(LatPelataran, roadLimit), roadLimit, t);
        }

        // true = posisi ditangani zona bengkel (pengganti tabrakan tepi jalan biasa).
        public bool Batasi(ref float ds, ref float lat, float roadLimit)
        {
            if (Mathf.Abs(ds) >= DsPelataranHabis || lat <= roadLimit) { DiDalam = false; return false; }
            float batas = BatasPelataran(ds, roadLimit);
            if (DiDalam)
            {
                if (lat > batas)   // sudah di dalam: dinding kiri/kanan bay
                    ds = Mathf.Clamp(ds, -BukaDsDalam, BukaDsDalam);
                else DiDalam = false;
            }
            else if (lat > batas)
            {
                if (Mathf.Abs(ds) <= BukaDsDalam) DiDalam = true;   // lewat pintu
                else lat = batas;                                   // kena tembok depan
            }
            if (DiDalam) lat = Mathf.Min(lat, LatBelakang);
            return true;
        }

        public static bool DiTrigger(float ds, float lat) => Mathf.Abs(ds) <= DsTrigger && lat >= LatTrigger;

        // true tepat satu kali saat pemain masuk pelan & diam sebentar di zona cyan.
        public bool Tick(float ds, float lat, float kecepatan, float dt, bool bolehMasuk = true)
        {
            if (!DiTrigger(ds, lat))
            {
                waktu = 0f;
                if (lat < LatPelataran) siap = true;
                return false;
            }
            if (!siap || !bolehMasuk || kecepatan > KecepatanMaksMasuk) { waktu = 0f; return false; }
            waktu += dt;
            if (waktu < TahanDetik) return false;
            siap = false;
            waktu = 0f;
            return true;
        }

        public void Reset() { DiDalam = false; waktu = 0f; siap = true; }

        // Pilih ruas paling lurus (terlihat dari jauh, bukan tikungan buta).
        public static float PilihTitik(float panjang, Func<float, float> kelengkungan, float sukaS = 220f)
        {
            float terbaik = sukaS, skorTerbaik = float.MaxValue;
            for (float s = 120f; s <= panjang - 120f; s += 5f)
            {
                float k = 0f;
                for (float o = -60f; o <= 20f; o += 5f) k = Mathf.Max(k, kelengkungan(s + o));
                float skor = k + 0.000002f * Mathf.Abs(s - sukaS);
                if (skor < skorTerbaik) { skorTerbaik = skor; terbaik = s; }
            }
            return terbaik;
        }
    }
}
