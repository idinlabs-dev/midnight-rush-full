// =============================================================================
//  Pengembangan 11 (H8): enam stat + delta +/- + preview sebelum membayar.
//  Satu rumus untuk bengkel, garasi, dan Pilih Mobil. Logika murni.
//  stat = pipeline lama (upgrade + tuning) + jumlah delta katalog terpasang,
//  sehingga "Handling +3" di toko = bar handling naik 3.
// =============================================================================
using System;
using System.Collections.Generic;

namespace MidnightRush
{
    [Serializable]
    public class MRStatMobil
    {
        public int kecepatan, akselerasi, handling, grip, rem, nitro;   // skala 0..100
        public int[] Urut => new[] { kecepatan, akselerasi, handling, grip, rem, nitro };
    }

    public static class MRStatModif
    {
        public static readonly string[] Nama = { "KECEPATAN", "AKSELERASI", "HANDLING", "GRIP", "REM", "NITRO" };
        static readonly int[] HandlingDasar = { 72, 66, 64, 74, 62, 56, 76, 70, 68 };

        // mobil 9 ke atas: dari data kelincahan per mobil (rumus yang sama dengan layar Pilih Mobil)
        static int HandlingMobil(int car) => car < HandlingDasar.Length
            ? HandlingMobil(car) : Jepit((Bootstrap.CarKelincahan[car] - 1f) * 10f);

        static int Jepit(float v) => Math.Max(0, Math.Min(100, (int)Math.Floor(v + 0.5f)));

        public static MRStatMobil Hitung(int car) => Hitung(car, MRGarasiPribadi.Konfig(car));

        public static MRStatMobil Hitung(int car, MRKonfigModif k)
        {
            car = Math.Max(0, Math.Min(car, MRSaveStore.JumlahMobil - 1));
            var def = MRKelasMobil.Cari(Bootstrap.CarModelKeys[car]);
            if (def != null)
            {
                var s = MRKelasMobil.Hitung(def, MRUpgradePerforma.PasangKelas(car, k));
                return new MRStatMobil
                {
                    kecepatan = Jepit(s.kecepatan * 100f / 420f), akselerasi = Jepit(s.akselerasi * 100f / 27f),
                    handling = Jepit(s.handling), grip = Jepit(s.grip), rem = Jepit(s.rem), nitro = Jepit(s.nitro),
                };
            }
            var p = new CarPhysics { MaxSpeed = Bootstrap.CarStats[car, 0], Accel = Bootstrap.CarStats[car, 1] };
            MRUpgrade.Terapkan(p, car);
            MRTuning.Terapkan(p, car);
            var d = MRUpgradePerforma.TotalDelta(car, k);
            float r = GameSave.Data.tuningRem[car];
            return new MRStatMobil
            {
                kecepatan = Jepit(p.MaxSpeed * 0.75f + d.kecepatan),
                akselerasi = Jepit(p.Accel * 3.5f + d.akselerasi),
                handling = Jepit(HandlingDasar[car] * (1f - 0.03f * r) + d.handling),
                grip = Jepit(60f * p.GripMul + d.grip),
                rem = Jepit(p.BrakeDecel * 1.8f * (1f + 0.1f * r) + d.rem),
                nitro = Jepit(50f * p.NitroKapasitas * p.NitroDorong + d.nitro),
            };
        }

        // delta bila part ini menggantikan isi slot yang sekarang
        public static MRDeltaStat DeltaPasang(int car, MRPartModif p)
        {
            var hasil = new MRDeltaStat();
            if (p == null) return hasil;
            var lama = MRKatalogPart.Cari(MRGarasiPribadi.Konfig(car).Slot(p.kategori));
            var a = p.delta; var b = lama != null ? lama.delta : new MRDeltaStat();
            hasil.kecepatan = a.kecepatan - b.kecepatan; hasil.akselerasi = a.akselerasi - b.akselerasi;
            hasil.handling = a.handling - b.handling; hasil.grip = a.grip - b.grip;
            hasil.rem = a.rem - b.rem; hasil.nitro = a.nitro - b.nitro;
            return hasil;
        }

        public static string TeksDelta(MRDeltaStat d)
        {
            var v = new[] { d.kecepatan, d.akselerasi, d.handling, d.grip, d.rem, d.nitro };
            var bagian = new List<string>();
            for (int i = 0; i < v.Length; i++)
                if (v[i] != 0) bagian.Add(Nama[i] + (v[i] > 0 ? " +" : " ") + v[i]);
            return bagian.Count == 0 ? "Tampilan saja" : string.Join(" | ", bagian);
        }
    }

    // Preview: konfig sementara di memori saja. Save & koin tidak disentuh.
    public static class MRPreviewPart
    {
        public static bool Aktif => Part != null;
        public static MRPartModif Part { get; private set; }
        public static int Mobil { get; private set; }
        public static bool LihatSebelum;     // tombol BANDINGKAN

        public static void Mulai(int car, MRPartModif p) { Mobil = car; Part = p; LihatSebelum = false; }
        public static void Batal() { Part = null; LihatSebelum = false; }

        // konfig yang harus digambar di showroom untuk mobil ini
        public static MRKonfigModif Konfig(int car)
        {
            var asli = MRGarasiPribadi.Konfig(car);
            if (!Aktif || car != Mobil || LihatSebelum) return asli;
            var k = asli.Salin();
            k.Isi(Part.kategori, Part.id, Part.gaya);
            return k;
        }

        // belum punya: BELI di bengkel (masuk inventaris saja); sudah punya: PASANG
        public static bool KonfirmasiBeli(out string pesan)
        {
            if (!Aktif) { pesan = "Tidak ada preview."; return false; }
            var p = Part; int car = Mobil;
            bool ok = MRGarasiPribadi.Dimiliki(p.id)
                ? MRGarasiPribadi.Pasang(car, p, out pesan)
                : MRGarasiPribadi.BeliDiBengkel(car, p, out pesan);
            if (ok) Batal();
            return ok;
        }
    }
}
