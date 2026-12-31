// =============================================================================
//  Gerbang E (E6+E7): turbo/transmisi + tuning opsional.
//  Terapkan dipanggil SETELAH MRUpgrade.Terapkan. Tingkat 0 + slider 0 = stok
//  persis. Semua pengali opsional dibatasi +-10% (karakter mobil terjaga).
//  Data: Resources/GerbangE/tuning-parts.json.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRTuningData
    {
        public float gripVsDrift;            // -1 grip .. +1 drift
        public float akselerasiVsTopSpeed;   // -1 akselerasi .. +1 top speed
        public float nitroKuatVsTahanLama;   // -1 awet .. +1 kuat
    }

    [Serializable]
    public class MRTurboData
    {
        public int[] harga = { 0, 2500, 6000, 12000 };
        public float[] pengaliDorongan = { 1f, 1.05f, 1.11f, 1.18f };
        public float[] pengaliRentangKecepatan = { 1f, 1.02f, 1.05f, 1.08f };
    }

    [Serializable]
    public class MRTuningOpsional { public float batasPengali = 0.10f; public string[] preset; }

    [Serializable]
    public class MRTuningKatalog
    {
        public MRTurboData turboTransmisi;
        public MRTuningOpsional tuningOpsional;
        public MRPartVisualData[] partVisual;
    }

    public static class MRTuning
    {
        public static readonly string[] NamaPreset = { "Seimbang", "Drift", "Top Speed", "Nitro Awet" };
        public static MRTuningKatalog Katalog { get; private set; } = Bawaan();

        static MRTuningKatalog Bawaan() => new MRTuningKatalog
        { turboTransmisi = new MRTurboData(), tuningOpsional = new MRTuningOpsional(), partVisual = new MRPartVisualData[0] };

        public static void MuatKatalog()
        {
            var ta = Resources.Load<TextAsset>("GerbangE/tuning-parts");
            MRTuningKatalog k = null;
            try { if (ta != null) k = JsonUtility.FromJson<MRTuningKatalog>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[MR_TUNING] " + e.Message); }
            if (k == null) { Katalog = Bawaan(); return; }
            var t = k.turboTransmisi;
            if (t == null || t.harga == null || t.harga.Length != 4 || t.pengaliDorongan == null || t.pengaliDorongan.Length != 4
                || t.pengaliRentangKecepatan == null || t.pengaliRentangKecepatan.Length != 4) k.turboTransmisi = new MRTurboData();
            if (k.tuningOpsional == null) k.tuningOpsional = new MRTuningOpsional();
            if (k.partVisual == null) k.partVisual = new MRPartVisualData[0];
            Katalog = k;
        }

        public static MRTuningData Preset(int i)
        {
            switch (Mathf.Clamp(i, 0, NamaPreset.Length - 1))
            {
                case 1: return new MRTuningData { gripVsDrift = 1f };
                case 2: return new MRTuningData { akselerasiVsTopSpeed = 1f };
                case 3: return new MRTuningData { nitroKuatVsTahanLama = -1f };
                default: return new MRTuningData();
            }
        }

        public static MRTuningData Reset() => new MRTuningData();

        static int Car(int car) => Mathf.Clamp(car, 0, MRSaveStore.JumlahMobil - 1);

        public static MRTuningData Untuk(int car)
        {
            var d = GameSave.Data; car = Car(car);
            return new MRTuningData
            {
                gripVsDrift = d.tuningGripDrift[car],
                akselerasiVsTopSpeed = d.tuningAkselTop[car],
                nitroKuatVsTahanLama = d.tuningNitro[car],
            };
        }

        public static bool Simpan(int car, MRTuningData t)
        {
            var d = GameSave.Data; car = Car(car);
            var lama = Untuk(car);
            d.tuningGripDrift[car] = Mathf.Clamp(t.gripVsDrift, -1f, 1f);
            d.tuningAkselTop[car] = Mathf.Clamp(t.akselerasiVsTopSpeed, -1f, 1f);
            d.tuningNitro[car] = Mathf.Clamp(t.nitroKuatVsTahanLama, -1f, 1f);
            if (GameSave.Store()) return true;
            d.tuningGripDrift[car] = lama.gripVsDrift;
            d.tuningAkselTop[car] = lama.akselerasiVsTopSpeed;
            d.tuningNitro[car] = lama.nitroKuatVsTahanLama;
            return false;
        }

        public static int Turbo(int car) => Mathf.Clamp(GameSave.Data.turboPerCar[Car(car)], 0, 3);
        public static int HargaTurbo(int car) => Turbo(car) >= 3 ? -1 : Katalog.turboTransmisi.harga[Turbo(car) + 1];

        public static bool CobaBeliTurbo(int car, out string pesan)
        {
            var d = GameSave.Data; car = Car(car);
            if (!MREkonomi.SudahTerbuka(car)) { pesan = "Beli mobilnya dulu."; return false; }
            int harga = HargaTurbo(car);
            if (harga < 0) { pesan = "Turbo sudah maksimum."; return false; }
            if (d.coins < harga) { pesan = $"Koin kurang {harga - d.coins:N0}."; return false; }
            d.coins -= harga; d.turboPerCar[car]++;
            if (!GameSave.Store()) { d.coins += harga; d.turboPerCar[car]--; pesan = "Gagal menyimpan. Koin tidak dipotong."; return false; }
            pesan = $"Turbo/transmisi naik ke {MRUpgrade.NamaTingkat[d.turboPerCar[car]]}!";
            return true;
        }

        public static void TerapkanData(CarPhysics p, int turbo, MRTuningData t)
        {
            var tb = Katalog.turboTransmisi;
            turbo = Mathf.Clamp(turbo, 0, 3);
            float b = Mathf.Clamp(Katalog.tuningOpsional.batasPengali, 0f, 0.10f);
            float g = Mathf.Clamp(t.gripVsDrift, -1f, 1f);
            float a = Mathf.Clamp(t.akselerasiVsTopSpeed, -1f, 1f);
            float n = Mathf.Clamp(t.nitroKuatVsTahanLama, -1f, 1f);
            p.MaxSpeed *= tb.pengaliRentangKecepatan[turbo] * (1f + b * 0.6f * a);
            p.Accel *= tb.pengaliDorongan[turbo] * (1f - b * a);
            p.GripMul *= 1f - b * g;
            p.DriftGripMul = 1f - b * g;
            p.NitroDorong = 1f + b * n;
            p.NitroKapasitas *= 1f - b * n;
        }

        public static void Terapkan(CarPhysics p, int car) => TerapkanData(p, Turbo(car), Untuk(car));

        public static string Pratinjau(float topSpeed, float accel, int turbo)
        {
            var tb = Katalog.turboTransmisi;
            turbo = Mathf.Clamp(turbo, 0, 3);
            return $"{topSpeed * tb.pengaliRentangKecepatan[turbo] * 3.6f:0} km/j • akselerasi {accel * tb.pengaliDorongan[turbo]:0.0}";
        }
    }
}
