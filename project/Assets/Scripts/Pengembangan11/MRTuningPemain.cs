// =============================================================================
//  Pengembangan 11 (H10): slider transmisi/suspensi/rem/nitro, Setelan Awal,
//  preset Street / Drift / Police Chase per mobil. Logika murni.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRPresetBawaan
    {
        public string nama = "";
        public float transmisi, suspensi, rem, nitro;
        public int jenisBan, jenisSuspensi, fokusNitro;
    }

    [Serializable]
    public class MRPresetBawaanData { public MRPresetBawaan[] preset = new MRPresetBawaan[0]; }

    public static class MRTuningPemain
    {
        public static readonly string[] NamaPreset = { "Street", "Drift", "Police Chase" };
        public static readonly string[] NamaSlider = { "transmisi", "suspensi", "rem", "nitro" };
        public const float BatasSlider = 1f;    // semua slider -1..1

        static int Car(int car) => Math.Max(0, Math.Min(car, MRSaveStore.JumlahMobil - 1));
        static float Jepit(float v) => float.IsNaN(v) ? 0f : Math.Max(-BatasSlider, Math.Min(BatasSlider, v));

        static float[] Larik(string slider)
        {
            var d = GameSave.Data;
            switch (slider)
            {
                case "transmisi": return d.tuningAkselTop;
                case "suspensi": return d.tuningGripDrift;
                case "rem": return d.tuningRem;
                case "nitro": return d.tuningNitro;
                default: throw new ArgumentException("slider tidak dikenal: " + slider);
            }
        }

        public static float Slider(int car, string slider) => Larik(slider)[Car(car)];

        static float[] Ambil(int car) =>
            new[] { Slider(car, "transmisi"), Slider(car, "suspensi"), Slider(car, "rem"), Slider(car, "nitro") };

        static void Tulis(int car, float[] v)
        {
            for (int i = 0; i < 4; i++) Larik(NamaSlider[i])[Car(car)] = Jepit(v[i]);
        }

        static bool SimpanSlider(int car, float[] baru)
        {
            var lama = Ambil(car);
            Tulis(car, baru);
            if (GameSave.Store()) return true;
            Tulis(car, lama);
            return false;
        }

        public static void AturSlider(int car, string slider, float nilai)
        {
            var v = Ambil(car);
            v[Array.IndexOf(NamaSlider, slider)] = nilai;
            SimpanSlider(car, v);
        }

        // semua slider kembali 0, part tidak dilepas
        public static void SetelanAwal(int car) => SimpanSlider(car, new float[4]);

        public static MRPresetMobil Tersimpan(int car, int slot) =>
            GameSave.Data.presetPerCar[Car(car) * MRSaveV7.SlotPreset + slot];

        public static bool SimpanPreset(int car, int slot, out string pesan)
        {
            if (slot < 0 || slot >= NamaPreset.Length) { pesan = "Slot tidak dikenal."; return false; }
            var d = GameSave.Data; car = Car(car);
            int i = car * MRSaveV7.SlotPreset + slot;
            var lama = d.presetPerCar[i];
            d.presetPerCar[i] = new MRPresetMobil
            {
                nama = NamaPreset[slot], konfig = MRGarasiPribadi.Konfig(car).Salin(),
                tuningAkselTop = Slider(car, "transmisi"), tuningGripDrift = Slider(car, "suspensi"),
                tuningRem = Slider(car, "rem"), tuningNitro = Slider(car, "nitro"),
            };
            if (!GameSave.Store()) { d.presetPerCar[i] = lama; pesan = "Gagal menyimpan preset."; return false; }
            pesan = "Preset " + NamaPreset[slot] + " disimpan.";
            return true;
        }

        public static MRPresetBawaan Bawaan(int slot)
        {
            var ta = Resources.Load<TextAsset>("Pengembangan11/preset-tuning");
            try
            {
                var data = ta != null ? JsonUtility.FromJson<MRPresetBawaanData>(ta.text) : null;
                if (data != null && data.preset != null)
                    foreach (var p in data.preset) if (p != null && p.nama == NamaPreset[slot]) return p;
            }
            catch (Exception e) { Debug.LogWarning("[MR_P11] preset-tuning rusak: " + e.Message); }
            return new MRPresetBawaan { nama = NamaPreset[slot] };
        }

        // hanya memasang part yang dimiliki; yang kurang dilaporkan, tidak dibeli
        public static bool MuatPreset(int car, int slot, out string pesan)
        {
            if (slot < 0 || slot >= NamaPreset.Length) { pesan = "Slot tidak dikenal."; return false; }
            car = Car(car);
            var simpan = Tersimpan(car, slot);
            var sekarang = MRGarasiPribadi.Konfig(car);
            var k = sekarang.Salin();
            var kurang = new List<string>();
            string key = Bootstrap.CarModelKeys[car];
            float[] slider;

            if (!string.IsNullOrEmpty(simpan.nama))
            {
                var s = simpan.konfig;
                k = s.Salin();
                foreach (var kat in MRKatalogPart.Kategori)
                {
                    string id = s.Slot(kat);
                    if (id.Length == 0) continue;
                    var p = MRKatalogPart.Cari(id);
                    if (p != null && MRGarasiPribadi.Dimiliki(id) && MRKatalogPart.Didukung(p, key)) continue;
                    kurang.Add(p != null ? p.nama : id);
                    var lama = MRKatalogPart.Cari(sekarang.Slot(kat));
                    k.Isi(kat, sekarang.Slot(kat), lama != null ? lama.gaya : "");
                }
                slider = new[] { simpan.tuningAkselTop, simpan.tuningGripDrift, simpan.tuningRem, simpan.tuningNitro };
            }
            else
            {
                var b = Bawaan(slot);
                PasangJenis(k, "ban", b.jenisBan == 1 ? "drift" : b.jenisBan == 2 ? "rally" : "grip", key, kurang);
                PasangJenis(k, "suspensi", b.jenisSuspensi == 1 ? "drift" : "grip", key, kurang);
                PasangJenis(k, "nitro", b.fokusNitro == 1 ? "lama" : "kuat", key, kurang);
                slider = new[] { b.transmisi, b.suspensi, b.rem, b.nitro };
            }

            var sliderLama = Ambil(car);
            Tulis(car, slider);
            if (!MRGarasiPribadi.SimpanKonfig(car, k)) { Tulis(car, sliderLama); pesan = "Gagal menyimpan."; return false; }
            pesan = "Preset " + NamaPreset[slot] + " dipakai." +
                (kurang.Count > 0 ? " Belum punya: " + string.Join(", ", kurang) : "");
            return true;
        }

        static void PasangJenis(MRKonfigModif k, string kategori, string gaya, string modelKey, List<string> kurang)
        {
            foreach (var p in MRKatalogPart.Katalog.part)
                if (p.kategori == kategori && p.gaya == gaya && MRGarasiPribadi.Dimiliki(p.id) && MRKatalogPart.Didukung(p, modelKey))
                {
                    k.Isi(kategori, p.id, p.gaya);
                    return;
                }
            k.Isi(kategori, "", "");   // tanpa part = stok
            kurang.Add(kategori + " " + gaya);
        }
    }
}
