// =============================================================================
//  Pengembangan 11 (H7): SATU pintu penerapan performa ke CarPhysics.
//  Urutan: stat dasar -> MRUpgrade -> MRTuning -> delta part terpasang (ECU,
//  transmisi, ban, dst) -> jenis ban/suspensi/fokus nitro -> slider rem ->
//  penalti stance. Cuaca P9 (CuacaGrip) tetap faktor terpisah.
//  Mobil stok (tanpa part, slider 0) = angka persis seperti sebelum P11.
//  Semua koefisien ANGKA SEMENTARA, perlu dikalibrasi di HP.
// =============================================================================
using System;

namespace MidnightRush
{
    public static class MRUpgradePerforma
    {
        public const int TingkatEcuMaks = 3;    // Stok/Jalanan/Pro/Balap
        public static readonly string[] NamaJenisBan = { "Grip", "Drift", "Rally" };
        public static readonly string[] NamaJenisSuspensi = { "Grip", "Drift" };
        public static readonly string[] NamaFokusNitro = { "Kuat Sebentar", "Lama" };
        public static readonly string[] NamaModeTransmisi = { "Seimbang", "Akselerasi", "Kecepatan" };

        // diisi Bootstrap: true di arena berpasir/batu (ban rally unggul di sana)
        public static bool PermukaanKasar;

        public static int Ecu(int car) =>
            Math.Max(0, Math.Min(TingkatEcuMaks, GameSave.Data.ecuPerCar[Car(car)]));

        // Beli tingkat ECU berikutnya yang belum dimiliki (alur H2), lalu pasang.
        public static bool BeliEcu(int car, out string pesan)
        {
            for (int t = 1; t <= TingkatEcuMaks; t++)
            {
                var p = MRKatalogPart.Cari("ecu_" + t);
                if (p == null || MRGarasiPribadi.Dimiliki(p.id)) continue;
                if (!MRGarasiPribadi.BeliDiBengkel(car, p, out pesan)) return false;
                return MRGarasiPribadi.Pasang(car, p, out pesan);
            }
            pesan = "Semua tingkat ECU sudah dimiliki.";
            return false;
        }

        // jumlah delta semua part terpasang yang dimiliki & didukung mobil
        public static MRDeltaStat TotalDelta(int car, MRKonfigModif k)
        {
            var t = new MRDeltaStat();
            string key = Bootstrap.CarModelKeys[Car(car)];
            foreach (var kat in MRKatalogPart.Kategori)
            {
                var p = MRKatalogPart.Cari(k.Slot(kat));
                if (p == null || !MRKatalogPart.Didukung(p, key)) continue;
                t.kecepatan += p.delta.kecepatan; t.akselerasi += p.delta.akselerasi; t.handling += p.delta.handling;
                t.grip += p.delta.grip; t.rem += p.delta.rem; t.nitro += p.delta.nitro;
            }
            return t;
        }

        static float Kali(int poin, float per) => Math.Max(0.75f, Math.Min(1.3f, 1f + poin * per));

        public static void Terapkan(CarPhysics p, int car) => Terapkan(p, car, MRGarasiPribadi.Konfig(car));

        // p.MaxSpeed & p.Accel harus sudah diisi stat dasar mobil.
        public static void Terapkan(CarPhysics p, int car, MRKonfigModif k)
        {
            car = Car(car);
            MRUpgrade.Terapkan(p, car);
            MRTuning.Terapkan(p, car);

            var d = TotalDelta(car, k);
            p.MaxSpeed *= Kali(d.kecepatan, 0.006f);
            p.Accel *= Kali(d.akselerasi, 0.01f);
            p.SteerMul = Kali(d.handling, 0.008f);
            p.GripMul *= Kali(d.grip, 0.01f);
            p.BrakeDecel *= Kali(d.rem, 0.015f);
            p.NitroKapasitas *= Kali(d.nitro, 0.02f);

            // jenis hanya berlaku bila part-nya benar-benar terpasang
            if (k.ban.Length > 0)
            {
                if (k.jenisBan == 1) p.DriftGripMul *= 0.85f;                        // mudah geser
                if (k.jenisBan == 2) p.GripMul *= PermukaanKasar ? 1.08f : 0.98f;    // rally: unggul di kasar
            }
            if (k.suspensi.Length > 0) p.DriftGripMul *= k.jenisSuspensi == 1 ? 0.9f : 1.05f;
            if (k.nitro.Length > 0) p.NitroDorong *= k.fokusNitro == 0 ? 1.15f : 0.9f;

            float r = GameSave.Data.tuningRem[car];   // + = rem agresif, sedikit kurang stabil
            p.BrakeDecel *= 1f + 0.1f * r;
            p.SteerMul *= 1f - 0.03f * r;

            p.GripMul *= MRRustP11Ffi.PengaliGripStance(k.tinggiSuspensi, k.camber);
        }

        static int Car(int car) => Math.Max(0, Math.Min(car, MRSaveStore.JumlahMobil - 1));
    }
}
