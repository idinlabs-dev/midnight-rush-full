// =============================================================================
//  Pengembangan 11 (H2): GARASI PRIBADI + alur sparepart (ide Idin 05:26).
//  Alur baru: beli part di BENGKEL mode Jelajah -> part masuk INVENTARIS
//  garasi pribadi -> pasang/lepas di GARASI menu. Garasi menu tidak lagi
//  toko: di sana hanya memasang yang sudah dimiliki. Logika murni + save.
// =============================================================================
using System;
using System.Collections.Generic;

namespace MidnightRush
{
    public static class MRGarasiPribadi
    {
        public static MRSparepart[] Inventaris => GameSave.Data.inventarisSparepart;

        public static int JumlahDimiliki(string idPart)
        {
            if (Inventaris == null) return 0;
            foreach (var s in Inventaris)
                if (s != null && s.idPart == idPart) return Math.Max(0, s.jumlah);
            return 0;
        }

        public static bool Dimiliki(string idPart) => JumlahDimiliki(idPart) > 0;

        // Diisi Bootstrap: true hanya saat pemain ada di dalam bengkel mode Jelajah.
        public static Func<bool> PemainDiBengkel = () => false;

        static int Car(int car) => Math.Max(0, Math.Min(car, MRSaveStore.JumlahMobil - 1));
        public static MRKonfigModif Konfig(int car) => GameSave.Data.modifPerCar[Car(car)];

        static bool Cek(int car, MRPartModif p, out string pesan)
        {
            pesan = "";
            if (p == null) pesan = "Part tidak dikenal.";
            else if (!MREkonomi.SudahTerbuka(car)) pesan = "Beli mobilnya dulu.";
            else if (!MRKatalogPart.Didukung(p, Bootstrap.CarModelKeys[Car(car)])) pesan = "Mobil ini tidak mendukung part itu.";
            return pesan.Length == 0;
        }

        // Beli sekali di bengkel Jelajah -> masuk inventaris. Koin dipotong sekali.
        public static bool BeliDiBengkel(int car, MRPartModif p, out string pesan)
        {
            if (!PemainDiBengkel()) { pesan = "Beli sparepart hanya di BENGKEL mode Jelajah."; return false; }
            if (!Cek(car, p, out pesan)) return false;
            if (Dimiliki(p.id)) { pesan = "Sudah di garasi pribadi. Tidak perlu beli lagi."; return false; }
            if (!MRProgresPart.Terbuka(p)) { pesan = MRProgresPart.TeksSyarat(p); return false; }
            var d = GameSave.Data;
            int harga = Math.Max(0, p.hargaKoin);
            if (d.coins < harga) { pesan = $"Koin kurang {harga - d.coins:N0}."; return false; }
            var lama = d.inventarisSparepart;
            d.coins -= harga;
            d.inventarisSparepart = Tambah(lama, p.id);
            if (!GameSave.Store())
            {
                d.coins += harga; d.inventarisSparepart = lama;
                pesan = "Gagal menyimpan. Koin tidak dipotong."; return false;
            }
            pesan = $"{p.nama} masuk garasi pribadi (-{harga:N0} koin).";
            return true;
        }

        public static MRSparepart[] Tambah(MRSparepart[] a, string id)
        {
            int n = a != null ? a.Length : 0;
            var b = new MRSparepart[n + 1];
            if (a != null) Array.Copy(a, b, n);
            b[n] = new MRSparepart { idPart = id, jumlah = 1 };
            return b;
        }

        // Pasang dari inventaris: gratis, part lama di slot tetap milik pemain.
        public static bool Pasang(int car, MRPartModif p, out string pesan)
        {
            if (!Cek(car, p, out pesan)) return false;
            if (!Dimiliki(p.id)) { pesan = "Belum punya part ini. Beli di bengkel Jelajah."; return false; }
            car = Car(car);
            var k = Konfig(car).Salin();
            k.Isi(p.kategori, p.id, p.gaya);
            if (!SimpanKonfig(car, k)) { pesan = "Gagal menyimpan."; return false; }
            pesan = p.nama + " terpasang.";
            return true;
        }

        public static bool Lepas(int car, string kategori)
        {
            car = Car(car);
            if (Konfig(car).Slot(kategori).Length == 0) return false;
            var k = Konfig(car).Salin();
            k.Isi(kategori, "", "");
            return SimpanKonfig(car, k);
        }

        // satu pintu tulis konfig mobil: gagal simpan = kembali seperti semula
        public static bool SimpanKonfig(int car, MRKonfigModif k)
        {
            var d = GameSave.Data; car = Car(car);
            var lama = d.modifPerCar[car];
            int ecuLama = d.ecuPerCar[car];
            MRSaveV7.Rapikan(k);
            d.modifPerCar[car] = k;
            d.ecuPerCar[car] = MRKonfigModif.Tingkat(k.ecu);
            if (GameSave.Store()) return true;
            d.modifPerCar[car] = lama; d.ecuPerCar[car] = ecuLama;
            return false;
        }

        // Daftar part inventaris yang cocok untuk mobil + kategori (UI garasi).
        public static List<MRPartModif> UntukMobil(int car, string kategori)
        {
            var hasil = new List<MRPartModif>();
            string key = Bootstrap.CarModelKeys[Math.Max(0, Math.Min(car, Bootstrap.CarModelKeys.Length - 1))];
            if (Inventaris == null) return hasil;
            foreach (var s in Inventaris)
            {
                var p = MRKatalogPart.Cari(s.idPart);
                if (p != null && p.kategori == kategori && MRKatalogPart.Didukung(p, key))
                    hasil.Add(p);
            }
            return hasil;
        }
    }
}
