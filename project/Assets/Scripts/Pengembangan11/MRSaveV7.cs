// =============================================================================
//  Pengembangan 11 (H0): save v7 — inventaris sparepart garasi pribadi,
//  konfig modifikasi mendalam per mobil, preset Street/Drift/Police Chase,
//  preset livery pemain. Migrasi v6 -> v7 di MRSaveStore (cadangan .v6.bak).
//  Koin/mobil/rekor/heat/stiker lama tidak disentuh.
// =============================================================================
using System;
using System.Collections.Generic;

namespace MidnightRush
{
    // Satu baris inventaris garasi pribadi: part yang SUDAH dibeli di bengkel
    // Jelajah dan menunggu/dipakai dari garasi menu. jumlah >= 1.
    [Serializable]
    public class MRSparepart
    {
        public string idPart = "";
        public int jumlah = 1;
    }

    // Konfig modifikasi mendalam per mobil (di atas MRKonfigVisualMobil E8).
    // String kosong = stok/bawaan. Angka = indeks katalog atau nilai slider.
    [Serializable]
    public class MRKonfigModif
    {
        // H3 velg & ban
        public string velg = "";            // id katalog velg (racing/mesh/deepdish/rally)
        public int warnaVelg;               // indeks palet warna velg
        public int warnaKaliper;            // indeks palet warna kaliper rem
        public int ukuranVelg = 1;          // 0 kecil, 1 standar, 2 besar
        public int ketebalanBan = 1;        // 0 tipis, 1 standar, 2 tebal
        // H4 body kit modular per bagian (bukan satu paket)
        public string bumperDepan = "", bumperBelakang = "", sideSkirt = "";
        public string kapMesin = "", spoiler = "", diffuser = "";
        // H5 stance
        public float tinggiSuspensi;        // -1 ceper .. 0 standar .. +1 tinggi
        public float camber;                // 0 tegak .. 1 miring ekstrem (stance)
        // H6 lampu & detail
        public string neonKolong = "";
        public int warnaLampuDepan, warnaLampuBelakang;
        public string ujungKnalpot = "";
        public int kacaFilm;                // 0 bening .. 3 paling gelap
        // H7 pilihan performa yang bukan level
        public int jenisBan;                // 0 grip, 1 drift, 2 rally
        public int jenisSuspensi;           // 0 grip, 1 drift
        public int fokusNitro;              // 0 kuat sebentar, 1 lama tapi lembut
        public int modeTransmisi;           // 0 seimbang, 1 akselerasi, 2 kecepatan
        // id part terpasang untuk kategori performa (kosong = stok)
        public string ban = "", mesin = "", turbo = "", ecu = "";
        public string transmisi = "", suspensi = "", rem = "", nitro = "";
        public MRKonfigModif Salin() => (MRKonfigModif)MemberwiseClone();

        public string Slot(string kategori)
        {
            switch (kategori)
            {
                case "velg": return velg ?? "";
                case "ban": return ban ?? "";
                case "bumperDepan": return bumperDepan ?? "";
                case "bumperBelakang": return bumperBelakang ?? "";
                case "sideSkirt": return sideSkirt ?? "";
                case "kapMesin": return kapMesin ?? "";
                case "spoiler": return spoiler ?? "";
                case "diffuser": return diffuser ?? "";
                case "neon": return neonKolong ?? "";
                case "knalpot": return ujungKnalpot ?? "";
                case "kacaFilm": return kacaFilm > 0 ? "kacafilm_" + kacaFilm : "";
                case "mesin": return mesin ?? "";
                case "turbo": return turbo ?? "";
                case "ecu": return ecu ?? "";
                case "transmisi": return transmisi ?? "";
                case "suspensi": return suspensi ?? "";
                case "rem": return rem ?? "";
                case "nitro": return nitro ?? "";
                default: return "";
            }
        }

        // id kosong = lepas. gaya dipakai kategori yang punya "jenis".
        public void Isi(string kategori, string id, string gaya)
        {
            id = id ?? "";
            bool ada = id.Length > 0;
            switch (kategori)
            {
                case "velg": velg = id; break;
                case "ban": ban = id; jenisBan = gaya == "drift" ? 1 : gaya == "rally" ? 2 : 0; break;
                case "bumperDepan": bumperDepan = id; break;
                case "bumperBelakang": bumperBelakang = id; break;
                case "sideSkirt": sideSkirt = id; break;
                case "kapMesin": kapMesin = id; break;
                case "spoiler": spoiler = id; break;
                case "diffuser": diffuser = id; break;
                case "neon": neonKolong = id; break;
                case "knalpot": ujungKnalpot = id; break;
                case "kacaFilm": kacaFilm = ada ? Tingkat(id) : 0; break;
                case "mesin": mesin = id; break;
                case "turbo": turbo = id; break;
                case "ecu": ecu = id; break;
                case "transmisi": transmisi = id; modeTransmisi = gaya == "akselerasi" ? 1 : gaya == "kecepatan" ? 2 : 0; break;
                case "suspensi": suspensi = id; jenisSuspensi = gaya == "drift" ? 1 : 0; break;
                case "rem": rem = id; break;
                case "nitro": nitro = id; fokusNitro = gaya == "lama" ? 1 : 0; break;
            }
        }

        // angka di ujung id ("ecu_2" -> 2)
        public static int Tingkat(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int n; return int.TryParse(id.Substring(id.LastIndexOf('_') + 1), out n) ? n : 0;
        }
    }

    // H10: satu slot preset per mobil (Street / Drift / Police Chase).
    [Serializable]
    public class MRPresetMobil
    {
        public string nama = "";            // kosong = slot belum diisi
        public MRKonfigModif konfig = new MRKonfigModif();
        public float tuningGripDrift, tuningAkselTop, tuningNitro;
        public float tuningRem;             // H10 slider rem -1..1
    }

    // H9: preset livery buatan pemain (cat + stiker per panel berlapis).
    [Serializable]
    public class MRPresetLivery
    {
        public string nama = "";
        public int paintIndex, liveryIndex;
        public MRStikerSet stiker = new MRStikerSet();
    }

    public static class MRSaveV7
    {
        public const int VersiBaru = 7;
        public static bool PerluMigrasi(int versiSave) => versiSave < VersiBaru;
        public static int JumlahMobil => Bootstrap.CarNames.Length;

        public const int SlotPreset = 3;            // Street / Drift / Police Chase
        public const int MaksPresetLivery = 6;

        // dipanggil MRSaveStore.Migrasi, hanya untuk save < v7
        public static void Migrasi(SaveData d)
        {
            var inv = new List<MRSparepart>();
            var konfig = new MRKonfigModif[JumlahMobil];
            for (int i = 0; i < JumlahMobil; i++) konfig[i] = new MRKonfigModif();

            // kepemilikan lama "indeksMobil:idPart" -> inventaris global unik (partDimiliki tidak dihapus)
            if (d.partDimiliki != null)
                foreach (var kunci in d.partDimiliki)
                {
                    if (string.IsNullOrEmpty(kunci)) continue;
                    string id = kunci.Substring(kunci.IndexOf(':') + 1);
                    foreach (var baru in PadananLama(id)) TambahUnik(inv, baru);
                }

            // part E8 yang sedang terpasang pindah ke slot v7 supaya tidak tergambar dobel
            if (d.visualPerCar != null)
                for (int i = 0; i < d.visualPerCar.Length && i < JumlahMobil; i++)
                {
                    var v = d.visualPerCar[i];
                    if (v == null) continue;
                    var k = konfig[i];
                    foreach (var id in new[] { v.velg, v.spoiler, v.neonKolong, v.tint, v.bodyKit })
                        foreach (var baru in PadananLama(id))
                        {
                            TambahUnik(inv, baru);
                            string kat = KategoriDari(baru);
                            if (kat.Length > 0) k.Isi(kat, baru, "");
                        }
                    v.velg = v.spoiler = v.neonKolong = v.tint = v.bodyKit = "";
                }

            // stiker P10: panel 0 (kedua pintu), lapisan mengikuti urutan lama
            if (d.stikerPerCar != null)
                foreach (var set in d.stikerPerCar)
                    if (set != null && set.isi != null)
                        for (int i = 0; i < set.isi.Length; i++)
                            if (set.isi[i] != null) { set.isi[i].panel = 0; set.isi[i].lapisan = i; }

            // unlock tahap pengembangan: mobil yang "terbukaAwal" di katalog ekonomi ikut terbuka
            var eko = MREkonomi.Katalog;
            if (eko != null && d.unlockedCars != null)
                for (int i = 0; i < d.unlockedCars.Length && i < eko.mobil.Length; i++)
                    d.unlockedCars[i] |= eko.mobil[i].terbukaAwal;

            d.inventarisSparepart = inv.ToArray();
            d.modifPerCar = konfig;
            d.ecuPerCar = new int[JumlahMobil];
            d.tuningRem = new float[JumlahMobil];
            d.presetPerCar = null;
            d.presetLiveryPemain = new MRPresetLivery[0];
            d.version = VersiBaru;
        }

        static string[] PadananLama(string id)
        {
            switch (id)
            {
                case "velg_01": return new[] { "velg_racing_01" };
                case "velg_02": return new[] { "velg_mesh_01" };
                case "spoiler_01": case "spoiler_02": return new[] { id };
                case "neon_01": return new[] { "neon_cyan" };
                case "neon_02": return new[] { "neon_magenta" };
                case "tint_01": return new[] { "kacafilm_2" };
                case "bodykit_01": return new[] { "bumperDepan_01", "bumperBelakang_01", "sideSkirt_01" };
                default: return new string[0];   // nomor balap dll tetap di visualPerCar
            }
        }

        static string KategoriDari(string id)
        {
            if (id.StartsWith("velg")) return "velg";
            if (id.StartsWith("neon")) return "neon";
            if (id.StartsWith("kacafilm")) return "kacaFilm";
            int i = id.IndexOf('_');
            return i > 0 ? id.Substring(0, i) : "";
        }

        static void TambahUnik(List<MRSparepart> inv, string id)
        {
            foreach (var s in inv) if (s.idPart == id) return;
            inv.Add(new MRSparepart { idPart = id, jumlah = 1 });
        }

        // dipanggil MRSaveStore.Normalisasi (setiap simpan: harus idempoten)
        public static void Normalisasi(SaveData d)
        {
            var inv = new List<MRSparepart>();
            if (d.inventarisSparepart != null)
                foreach (var s in d.inventarisSparepart)
                    if (s != null && !string.IsNullOrEmpty(s.idPart) && s.jumlah >= 1) TambahUnik(inv, s.idPart);
            d.inventarisSparepart = inv.ToArray();

            d.modifPerCar = Pas(d.modifPerCar, JumlahMobil);
            for (int i = 0; i < JumlahMobil; i++) Rapikan(d.modifPerCar[i] ?? (d.modifPerCar[i] = new MRKonfigModif()));

            var ecu = new int[JumlahMobil];
            var rem = new float[JumlahMobil];
            for (int i = 0; i < JumlahMobil; i++)
            {
                if (d.ecuPerCar != null && i < d.ecuPerCar.Length) ecu[i] = Math.Max(0, Math.Min(3, d.ecuPerCar[i]));
                if (d.tuningRem != null && i < d.tuningRem.Length) rem[i] = Jepit(d.tuningRem[i], -1f, 1f);
            }
            d.ecuPerCar = ecu; d.tuningRem = rem;

            d.presetPerCar = Pas(d.presetPerCar, JumlahMobil * SlotPreset);
            for (int i = 0; i < d.presetPerCar.Length; i++)
            {
                var p = d.presetPerCar[i] ?? (d.presetPerCar[i] = new MRPresetMobil());
                p.nama = p.nama ?? "";
                Rapikan(p.konfig ?? (p.konfig = new MRKonfigModif()));
            }

            var livery = new List<MRPresetLivery>();
            if (d.presetLiveryPemain != null)
                foreach (var p in d.presetLiveryPemain)
                {
                    if (p == null || string.IsNullOrEmpty(p.nama) || livery.Count >= MaksPresetLivery) continue;
                    p.stiker = p.stiker ?? new MRStikerSet();
                    MREditorStiker.Rapikan(p.stiker);
                    livery.Add(p);
                }
            d.presetLiveryPemain = livery.ToArray();
        }

        static T[] Pas<T>(T[] a, int n)
        {
            if (a != null && a.Length == n) return a;
            var b = new T[n];
            if (a != null) Array.Copy(a, b, Math.Min(n, a.Length));
            return b;
        }

        static float Jepit(float v, float a, float b) => float.IsNaN(v) ? 0f : Math.Max(a, Math.Min(b, v));
        static int Jepit(int v, int a, int b) => Math.Max(a, Math.Min(b, v));

        public static void Rapikan(MRKonfigModif k)
        {
            k.tinggiSuspensi = Jepit(k.tinggiSuspensi, -1f, 1f);
            k.camber = Jepit(k.camber, 0f, 1f);
            k.ukuranVelg = Jepit(k.ukuranVelg, 0, 2);
            k.ketebalanBan = Jepit(k.ketebalanBan, 0, 2);
            k.kacaFilm = Jepit(k.kacaFilm, 0, 3);
            k.warnaVelg = Jepit(k.warnaVelg, 0, 6);
            k.warnaKaliper = Jepit(k.warnaKaliper, 0, 4);
            k.warnaLampuDepan = Jepit(k.warnaLampuDepan, 0, 6);
            k.warnaLampuBelakang = Jepit(k.warnaLampuBelakang, 0, 6);
            k.jenisBan = Jepit(k.jenisBan, 0, 2);
            k.jenisSuspensi = Jepit(k.jenisSuspensi, 0, 1);
            k.fokusNitro = Jepit(k.fokusNitro, 0, 1);
            k.modeTransmisi = Jepit(k.modeTransmisi, 0, 2);
            k.velg = k.velg ?? ""; k.ban = k.ban ?? "";
            k.bumperDepan = k.bumperDepan ?? ""; k.bumperBelakang = k.bumperBelakang ?? ""; k.sideSkirt = k.sideSkirt ?? "";
            k.kapMesin = k.kapMesin ?? ""; k.spoiler = k.spoiler ?? ""; k.diffuser = k.diffuser ?? "";
            k.neonKolong = k.neonKolong ?? ""; k.ujungKnalpot = k.ujungKnalpot ?? "";
            k.mesin = k.mesin ?? ""; k.turbo = k.turbo ?? ""; k.ecu = k.ecu ?? "";
            k.transmisi = k.transmisi ?? ""; k.suspensi = k.suspensi ?? ""; k.rem = k.rem ?? ""; k.nitro = k.nitro ?? "";
        }
    }
}
