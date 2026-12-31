// =============================================================================
//  Pengembangan 10 (G4): kenyamanan mobile §13. Semua bawaan = perilaku lama
//  (skala 1, setir instan, gas manual, guncangan penuh).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRPengaturanKenyamanan
    {
        public float skalaTombol = 1f, sensitivitas = 1f;
        public int posisiTombol;          // 0 bawah (bawaan), 1 tengah, 2 tinggi
        public bool autoGas, haptic = true, kurangiShake;
        public bool ukurPerforma;         // G3
    }

    [Serializable]
    public class MRKonfigKenyamanan
    {
        public float skalaTombolMin = 0.8f, skalaTombolMaks = 1.3f;
        public bool autoGasBawaan, hapticBawaan = true;
    }

    public static class MRKenyamanan
    {
        public const float SensMin = 0.5f, SensMaks = 1f, JedaGetar = 0.35f;
        public static readonly string[] NamaPosisi = { "Bawah", "Tengah", "Tinggi" };
        public static MRKonfigKenyamanan Konfig = new MRKonfigKenyamanan();

        public static int KualitasTersimpan => GameSave.Data.quality;
        public static MRPengaturanKenyamanan Data => GameSave.Data.kenyamanan;

        public static void Muat()
        {
            var ta = Resources.Load<TextAsset>("Pengembangan10/kenyamanan");
            try { if (ta != null) Konfig = JsonUtility.FromJson<MRKonfigKenyamanan>(ta.text) ?? new MRKonfigKenyamanan(); }
            catch (Exception e) { Debug.LogWarning("[MR_P10] kenyamanan.json rusak: " + e.Message); }
        }

        static float Aman(float v, float a, float b) => float.IsNaN(v) || v <= 0f ? 1f : Mathf.Clamp(v, a, b);

        public static void Rapikan(MRPengaturanKenyamanan k)
        {
            k.skalaTombol = Aman(k.skalaTombol, Konfig.skalaTombolMin, Konfig.skalaTombolMaks);
            k.sensitivitas = Aman(k.sensitivitas, SensMin, SensMaks);
            k.posisiTombol = Mathf.Clamp(k.posisiTombol, 0, NamaPosisi.Length - 1);
        }

        public static bool Ubah(Action<MRPengaturanKenyamanan> ubah)
        {
            var k = Data;
            var lama = JsonUtility.ToJson(k);
            ubah(k);
            Rapikan(k);
            if (GameSave.Store()) return true;
            GameSave.Data.kenyamanan = JsonUtility.FromJson<MRPengaturanKenyamanan>(lama);
            return false;
        }

        // jarak tombol dari sudut ikut membesar (lebih pelan dari ukuran) supaya tidak tumpang tindih
        public static float FaktorJarak(float skala) => 1f + (skala - 1f) * 0.6f;
        public static float TambahTinggi(int posisi) => Mathf.Clamp(posisi, 0, 2) * 50f;

        // Tombol NITRO (y bawaan 478, jari-jari 94) tidak boleh menabrak tombol jeda di atas
        // (160 px dari tepi atas). Di layar lebar kanvas lebih pendek: tinggi dikurangi dulu,
        // baru ukuran (tidak pernah di bawah 100% hanya karena aturan ini).
        public static float SkalaMuat(float skala, int posisi, float tinggiKanvas, out float tambah)
        {
            float Sisa(float s) => tinggiKanvas - 160f - 94f * s - 478f * FaktorJarak(s);
            while (skala > 1f && Sisa(skala) < 0f) skala = Mathf.Max(1f, skala - 0.01f);
            tambah = Mathf.Clamp(Sisa(skala), 0f, TambahTinggi(posisi));
            return skala;
        }

        // auto-gas: rem selalu menang, supaya tetap bisa berhenti dan mundur
        public static float Gas(bool tahanGas, bool tahanRem, bool autoGas) =>
            tahanGas || (autoGas && !tahanRem) ? 1f : 0f;

        // sensitivitas 1 = setir langsung (perilaku lama); di bawah 1 = bertahap
        public static float Setir(float sekarang, float tujuan, float sensitivitas, float dt)
        {
            if (sensitivitas >= SensMaks - 0.001f) return tujuan;
            float laju = Mathf.Lerp(3f, 12f, (sensitivitas - SensMin) / (SensMaks - SensMin));
            // lepas / balik arah lebih cepat supaya mobil tidak terasa lengket
            if (tujuan == 0f || tujuan * sekarang < 0f) laju *= 2f;
            return Mathf.MoveTowards(sekarang, tujuan, laju * dt);
        }

        public static float PengaliGerak(bool kurangiShake) => kurangiShake ? 0.25f : 1f;

        public static bool BolehGetar(bool haptic, float sekarang, float terakhir) =>
            haptic && sekarang - terakhir >= JedaGetar;
    }
}
