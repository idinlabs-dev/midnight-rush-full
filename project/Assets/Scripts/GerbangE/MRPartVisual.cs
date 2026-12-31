// =============================================================================
//  Gerbang E (E8): part visual per mobil (cat solid/metallic/matte, aksen,
//  nomor, velg/spoiler/tint/neon/body kit). Logika beli/pasang di sini,
//  wujud 3D di MRPartRig. Tidak ada editor stiker bebas (§11).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public enum MRJenisCat { Solid, Metallic, Matte }

    [Serializable]
    public class MRPartVisualData
    {
        public string id;
        public string kategori;        // velg|spoiler|tint|neon|bodykit|nomor
        public string nama;
        public int hargaKoin;
        public string[] mobilDidukung; // CarModelKeys; kosong = semua
    }

    [Serializable]
    public class MRKonfigVisualMobil
    {
        public int jenisCat = 1;       // MRJenisCat; 1 = tampilan bawaan
        public int warnaAksen;
        public int nomorBalap;         // 0 = tanpa nomor
        public string velg = "", spoiler = "", tint = "", neonKolong = "", bodyKit = "";

        public MRKonfigVisualMobil Salin() => (MRKonfigVisualMobil)MemberwiseClone();

        public string Slot(string kategori)
        {
            switch (kategori)
            {
                case "velg": return velg ?? "";
                case "spoiler": return spoiler ?? "";
                case "tint": return tint ?? "";
                case "neon": return neonKolong ?? "";
                case "bodykit": return bodyKit ?? "";
                case "nomor": return nomorBalap > 0 ? "nomor_01" : "";
                default: return "";
            }
        }

        public void Pasang(string kategori, string id)
        {
            switch (kategori)
            {
                case "velg": velg = id; break;
                case "spoiler": spoiler = id; break;
                case "tint": tint = id; break;
                case "neon": neonKolong = id; break;
                case "bodykit": bodyKit = id; break;
                case "nomor": nomorBalap = string.IsNullOrEmpty(id) ? 0 : Mathf.Max(1, nomorBalap); break;
            }
        }
    }

    public static class MRPartVisual
    {
        static int Car(int car) => Mathf.Clamp(car, 0, MRSaveStore.JumlahMobil - 1);
        public static MRKonfigVisualMobil Konfig(int car) => GameSave.Data.visualPerCar[Car(car)];

        public static bool Didukung(MRPartVisualData p, string modelKey)
        {
            if (p == null) return false;
            if (p.mobilDidukung == null || p.mobilDidukung.Length == 0) return true;
            foreach (var k in p.mobilDidukung) if (k == modelKey) return true;
            return false;
        }

        public static MRPartVisualData Cari(string id)
        {
            foreach (var p in MRTuning.Katalog.partVisual) if (p.id == id) return p;
            return null;
        }

        static string Kunci(int car, string id) => car + ":" + id;
        public static bool Dimiliki(int car, string id) => Array.IndexOf(GameSave.Data.partDimiliki, Kunci(Car(car), id)) >= 0;

        // beli (bila belum punya) lalu pasang; gagal simpan = koin kembali
        public static bool BeliDanPasang(int car, MRPartVisualData p, out string pesan)
        {
            var d = GameSave.Data; car = Car(car);
            if (p == null) { pesan = "Part tidak dikenal."; return false; }
            if (!MREkonomi.SudahTerbuka(car)) { pesan = "Beli mobilnya dulu."; return false; }
            if (!Didukung(p, Bootstrap.CarModelKeys[car])) { pesan = "Mobil ini tidak mendukung part itu."; return false; }
            bool punya = Dimiliki(car, p.id);
            int harga = punya ? 0 : Mathf.Max(0, p.hargaKoin);
            if (d.coins < harga) { pesan = $"Koin kurang {harga - d.coins:N0}."; return false; }
            var lamaKonfig = d.visualPerCar[car].Salin();
            var lamaPunya = d.partDimiliki;
            d.coins -= harga;
            if (!punya) d.partDimiliki = MRSaveV4.Tambah(lamaPunya, Kunci(car, p.id));
            d.visualPerCar[car].Pasang(p.kategori, p.id);
            if (!GameSave.Store())
            {
                d.coins += harga; d.partDimiliki = lamaPunya; d.visualPerCar[car] = lamaKonfig;
                pesan = "Gagal menyimpan. Koin tidak dipotong."; return false;
            }
            pesan = punya ? p.nama + " dipasang." : p.nama + " dibeli dan dipasang.";
            return true;
        }

        public static bool UbahKonfig(int car, Action<MRKonfigVisualMobil> ubah)
        {
            var d = GameSave.Data; car = Car(car);
            var lama = d.visualPerCar[car].Salin();
            ubah(d.visualPerCar[car]);
            if (GameSave.Store()) return true;
            d.visualPerCar[car] = lama;
            return false;
        }
    }
}
