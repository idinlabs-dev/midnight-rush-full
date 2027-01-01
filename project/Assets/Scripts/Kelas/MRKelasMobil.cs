// =============================================================================
//  Kelas & balancing per mobil (16 mobil). Data: Resources/Kelas/kelas-mobil.json.
//  Satu rumus untuk Showroom, Pilih Mobil, Garasi, dan fisika balapan.
//  Upgrade hanya performa: stok -> maksimum, masing-masing mobil beda.
//  Logika murni (diuji di luar Unity) kecuali Muat().
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRKelasDef
    {
        public string id;
        public float[] kecepatan, akselerasi, handling, grip, rem, nitro;   // [stok, maks]
        public float drift;
        public string keahlian, peran;
    }

    [Serializable]
    public class MRKelasKatalog { public MRKelasDef[] mobil; }

    // tingkat 0..3 + slider -1..1 + delta part; default = mobil stok
    public struct MRKelasPasang
    {
        public int mesin, turbo, ban, rem, nitro;
        public float sliderGripDrift, sliderAkselTop, sliderNitro, sliderRem;
        public int dKecepatan, dAkselerasi, dHandling, dGrip, dRem, dNitro;
        public float stance;   // 0 dianggap 1

        public static MRKelasPasang Stok => new MRKelasPasang { stance = 1f };
        public static MRKelasPasang Maks => new MRKelasPasang { mesin = 3, turbo = 3, ban = 3, rem = 3, nitro = 3, stance = 1f };
    }

    public struct MRKelasStat
    {
        public float kecepatan, akselerasi, handling, grip, rem, nitro;
    }

    public static class MRKelasMobil
    {
        public const string IdDragon = "dragon_march";
        static MRKelasKatalog katalog;

        public static MRKelasKatalog Katalog { get { if (katalog == null) Muat(); return katalog; } }

        public static void Muat()
        {
            var ta = Resources.Load<TextAsset>("Kelas/kelas-mobil");
            MRKelasKatalog k = null;
            try { if (ta != null) k = JsonUtility.FromJson<MRKelasKatalog>(ta.text); }
            catch (Exception e) { Debug.LogError("[MR_KELAS] " + e.Message); }
            Pakai(k);
        }

        // Dragon March stok = kecepatan maksimum tertinggi dari semua mobil lain
        public static void Pakai(MRKelasKatalog k)
        {
            katalog = k ?? new MRKelasKatalog();
            if (katalog.mobil == null) katalog.mobil = new MRKelasDef[0];
            var naga = Cari(IdDragon);
            if (naga != null) naga.kecepatan[0] = KecepatanMaksSelainDragon();
        }

        public static float KecepatanMaksSelainDragon()
        {
            float t = 0f;
            foreach (var m in Katalog.mobil)
                if (m.id != IdDragon) t = Mathf.Max(t, m.kecepatan[1]);
            return t;
        }

        public static MRKelasDef Cari(string id)
        {
            foreach (var m in Katalog.mobil) if (m.id == id) return m;
            return null;
        }

        static float Antara(float[] a, float t) => a[0] + (a[1] - a[0]) * Mathf.Clamp01(t);
        static float Kali(int poin, float per) => Mathf.Clamp(1f + poin * per, 0.75f, 1.3f);
        // part & slider boleh menurunkan, tapi tidak pernah melewati maksimum mobil
        static float Jepit(float v, float[] a) => Mathf.Clamp(v, a[0] * 0.8f, a[1]);

        public static MRKelasStat Hitung(MRKelasDef d, MRKelasPasang p)
        {
            float m = p.mesin / 3f, tb = p.turbo / 3f, ban = p.ban / 3f, rm = p.rem / 3f, nt = p.nitro / 3f;
            float mesinTurbo = 0.6f * m + 0.4f * tb;
            float g = Mathf.Clamp(p.sliderGripDrift, -1f, 1f);
            float a = Mathf.Clamp(p.sliderAkselTop, -1f, 1f);
            float stance = p.stance <= 0f ? 1f : p.stance;
            return new MRKelasStat
            {
                kecepatan = Jepit(Antara(d.kecepatan, mesinTurbo) * (1f + 0.06f * a) * Kali(p.dKecepatan, 0.006f), d.kecepatan),
                akselerasi = Jepit(Antara(d.akselerasi, mesinTurbo) * (1f - 0.1f * a) * Kali(p.dAkselerasi, 0.01f), d.akselerasi),
                handling = Jepit(Antara(d.handling, 0.7f * ban + 0.3f * rm) + p.dHandling - 3f * p.sliderRem, d.handling),
                grip = Jepit((Antara(d.grip, ban) + p.dGrip) * (1f - 0.1f * g) * stance, d.grip),
                rem = Jepit((Antara(d.rem, rm) + p.dRem) * (1f + 0.1f * p.sliderRem), d.rem),
                nitro = Jepit(Antara(d.nitro, nt) + p.dNitro, d.nitro),
            };
        }

        // ---------------- fisika ----------------
        // CarPhysics.MaxSpeed bukan top speed nyata (ada drag 0.10): balik rumusnya
        // supaya angka km/j yang tampil = angka yang benar-benar dicapai speedometer.
        public static float MaxSpeedUntuk(float kmh, float accel)
        {
            float v = kmh / 3.6f;
            float sisa = accel / v - 0.10f;
            return sisa > 0.01f ? 0.75f * accel / sisa : 1000f;
        }

        public static float TopNyataMs(float maxSpeed, float accel) => accel / (0.10f + 0.75f * accel / maxSpeed);

        public static float Detik0Ke100(float maxSpeed, float accel)
        {
            float k = 0.75f * accel / maxSpeed + 0.10f;
            float x = 1f - 27.78f * k / accel;
            return x > 0.001f ? -Mathf.Log(x) / k : 99f;
        }

        public static void Terapkan(CarPhysics p, MRKelasDef d, MRKelasPasang pasang, bool medanKasar)
        {
            var s = Hitung(d, pasang);
            float g = Mathf.Clamp(pasang.sliderGripDrift, -1f, 1f);
            float n = Mathf.Clamp(pasang.sliderNitro, -1f, 1f);
            p.Accel = s.akselerasi;
            p.MaxSpeed = MaxSpeedUntuk(s.kecepatan, s.akselerasi);
            p.SteerMul = 0.80f + s.handling * 0.004f;
            p.GripMul = 0.70f + s.grip * 0.0045f;
            p.BrakeDecel = 16f + s.rem * 0.2f;
            p.NitroKapasitas = (0.6f + s.nitro * 0.009f) * (1f - 0.1f * n);
            p.NitroDorong = (0.8f + s.nitro * 0.003f) * (1f + 0.1f * n);
            p.DriftGripMul = (1.4f - d.drift * 0.007f) * (1f - 0.1f * g);
            p.DriftIsiNitro = 1f;
            switch (d.keahlian)
            {
                case "hematNitro": p.NitroKapasitas *= 1.33f; break;   // konsumsi -25%
                case "ledakanNitro": p.NitroDorong *= 1.2f; break;
                case "medanKasar": if (medanKasar) p.GripMul *= 1.12f; break;
                case "driftNitro": p.DriftIsiNitro = 2f; break;
            }
        }

        // ---------------- kelas ----------------
        static float N(float v, float lo, float hi) => Mathf.Clamp01((v - lo) / (hi - lo));

        // skor 0..100: kecepatan 30, akselerasi 20, handling 15, grip 15, rem 10, nitro 10
        public static float Skor(MRKelasStat s) =>
            30f * N(s.kecepatan, 200f, 420f) + 20f * N(s.akselerasi, 14f, 27f)
            + 15f * N(s.handling, 40f, 100f) + 15f * N(s.grip, 40f, 100f)
            + 10f * N(s.rem, 40f, 100f) + 10f * N(s.nitro, 40f, 100f);

        public static string Kelas(float skor) =>
            skor >= 85f ? "X" : skor >= 70f ? "S" : skor >= 60f ? "A" : skor >= 48f ? "B" : "C";

        public static string KelasStok(MRKelasDef d) => Kelas(Skor(Hitung(d, MRKelasPasang.Stok)));
        public static string KelasMaks(MRKelasDef d) => Kelas(Skor(Hitung(d, MRKelasPasang.Maks)));
    }
}
