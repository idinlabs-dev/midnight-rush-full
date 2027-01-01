// =============================================================================
//  Midnight Rush - Gerbang B (B1): save berversi, atomik, backup, migrasi.
//
//  File di persistentDataPath:
//    midnight-rush-save.json       file utama
//    midnight-rush-save.json.tmp   tulis dulu ke sini, lalu rename (atomik)
//    midnight-rush-save.json.bak   salinan save terakhir yang valid
//    midnight-rush-save.json.v1.bak  salinan asli sebelum migrasi v1 -> v2
//    midnight-rush-save.json.rusak*  file rusak disimpan, tidak pernah dihapus
//
//  Urutan pulih: utama -> .tmp -> .bak. MRSaveStore tidak memakai API scene
//  Unity supaya bisa diuji di luar Unity (lihat folder tests/).
// =============================================================================
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;          // nilai default = save lama tanpa field versi
        public int coins = 24500;
        public int level = 12;
        public int paintIndex = 0;
        public int liveryIndex = 0;      // 0 = polos, 1..3 decal
        public int quality = 2;          // 0 Rendah 1 Sedang 2 Tinggi
        public float bestLap = 0f;
        public int races = 0;
        public int wins = 0;
        public int cameraMode = 0;       // 0 Medium 1 Kokpit
        public int arenaIndex = 4;   // Cikampek-Purwakarta, arena tunggal
        public int carIndex = 0;

        // ---- v2 ----
        public bool[] unlockedCars;
        public int[] upgradeMesin, upgradeBan, upgradeRem, upgradeNitro;
        public int[] paintPerCar, liveryPerCar;
        public bool[] menangPertama;     // bonus kemenangan pertama per arena
        public int bounty = 0;           // skor progres, tidak bisa dibelanjakan

        // ---- v3 (Gerbang C) ----
        public bool[] rajaTerkalahkan;   // indeks = rank - 1 (Raja #1 Mr. Idin -> 0)
        // Mr. Idin The Dragon, Raja #1 terkuat terakhir diduel (15 -> 1). Field terpisah
        // pembuka Dragon March.
        public bool idinTerkalahkan;

        // ---- v4 (Gerbang E) ----
        public int[] turboPerCar;
        public float[] tuningGripDrift, tuningAkselTop, tuningNitro;
        public MRKonfigVisualMobil[] visualPerCar;
        public string[] partDimiliki;    // "indeksMobil:idPart"
        public string distrikTerakhir = "distrik_cikampek";
        public string[] aktivitasSelesai;
        public string[] rekorId;
        public float[] rekorNilai;
        public int[] damageArea;         // 9 mobil x 4 area
        public string kontrakGiliranTanggal = "";
        public int kontrakGiliranKe;

        // ---- v5 (Pengembangan 9) ----
        public int[] rematchMenang;          // 15, indeks = rank - 1
        public string[] kelasSelesai;
        public string[] kontrakSulitSelesai;
        public float[] heatPerCar;           // heat TERSIMPAN, 0..3
        public bool[] heatCatSiap;           // ganti cat boleh menurunkan heat (sekali per lolos)
        public int[] impoundStrike;
        public bool[] mobilDitahan;
        public int[] tahanSisa;              // sesi dengan mobil lain sampai mobil dilepas
        public int modeCuaca;                // 0 Cerah, 1 Otomatis, 2 Berawan, 3 Hujan, 4 Kabut
        public bool ghostAktif = true;
        public bool opsiPenaltiDamage;

        // ---- v6 (Pengembangan 10) ----
        public MRStikerSet[] stikerPerCar;           // per mobil
        public MRPengaturanKenyamanan kenyamanan;
        public int langkahPembuka;                   // bit MRPembukaKarier
        public bool pembukaSelesai;

        // ---- v7 (Pengembangan 11) ----
        public MRSparepart[] inventarisSparepart;    // garasi pribadi: sparepart dari bengkel Jelajah
        public MRKonfigModif[] modifPerCar;          // modifikasi mendalam per mobil
        public int[] ecuPerCar;                      // tingkat ECU 0..3 per mobil
        public float[] tuningRem;                    // slider rem -1..1 per mobil (H10)
        public MRPresetMobil[] presetPerCar;         // datar: mobil*3 + slot (JsonUtility tidak bisa array bersarang)
        public MRPresetLivery[] presetLiveryPemain;  // preset livery buatan pemain (H9)
    }

    public enum MRSumberMuat { PemainBaru, Utama, Sementara, Cadangan, ResetKarenaRusak }

    public class MRSaveStore
    {
        public const int Versi = 9;
        public const int JumlahRaja = 15;
        public static int JumlahMobil => Bootstrap.CarNames.Length;
        public const int JumlahArena = 6;   // Cikampek(4) + Bukit Halimun(5); slot lama dipertahankan
        public const int TingkatMaks = 3;
        public const string NamaFile = "midnight-rush-save.json";

        readonly Func<SaveData, string> keJson;
        readonly Func<string, SaveData> dariJson;
        public readonly string Utama, Sementara, Cadangan;

        public int KoinAwal = 3000;
        public int MobilAwal = 9;        // KENCANA SAGA (9 mobil pertama arsip museum)
        public int[] CatBawaan = { 1, 6, 0, 5, 7, 2, 4, 2, 5, 3, 1, 4, 7, 5, 1, 5, 5, 6, 1, 2, 3, 1, 6, 0, 0, 2, 5, 1, 5, 5, 6, 1, 1, 6, 6, 5, 2, 5, 7, 6, 6, 7, 0 };

        public MRSumberMuat Sumber { get; private set; }
        public bool Dimigrasi { get; private set; }

        public MRSaveStore(string folder, Func<SaveData, string> keJson, Func<string, SaveData> dariJson)
        {
            this.keJson = keJson;
            this.dariJson = dariJson;
            Utama = Path.Combine(folder, NamaFile);
            Sementara = Utama + ".tmp";
            Cadangan = Utama + ".bak";
        }

        public SaveData PemainBaru()
        {
            var d = new SaveData { version = Versi, coins = KoinAwal, level = 1, carIndex = MobilAwal };
            d.paintIndex = CatBawaan[MobilAwal];
            Normalisasi(d);
            MRMobilRaja.Sinkron(d);   // mobil raja terkunci sampai rajanya kalah
            return d;
        }

        public SaveData Muat()
        {
            Dimigrasi = false;
            bool adaFile = File.Exists(Utama) || File.Exists(Sementara) || File.Exists(Cadangan);
            SaveData d = Baca(Utama);
            string asal = Utama;
            Sumber = MRSumberMuat.Utama;
            if (d == null)
            {
                Amankan(Utama);   // simpan salinan file rusak sebelum ditimpa
                if ((d = Baca(Sementara)) != null) { Sumber = MRSumberMuat.Sementara; asal = Sementara; }
                else if ((d = Baca(Cadangan)) != null) { Sumber = MRSumberMuat.Cadangan; asal = Cadangan; }
                else
                {
                    Amankan(Sementara); Amankan(Cadangan);
                    d = PemainBaru();
                    Sumber = adaFile ? MRSumberMuat.ResetKarenaRusak : MRSumberMuat.PemainBaru;
                    Simpan(d);
                    return d;
                }
            }

            if (d.version < Versi)
            {
                // cadangan asli (.v1.bak / .v2.bak) dibuat sekali, tidak pernah ditimpa
                string salinan = Utama + ".v" + Mathf.Max(1, d.version) + ".bak";
                Coba(() => { if (!File.Exists(salinan)) File.Copy(asal, salinan); });
                Migrasi(d);
                Dimigrasi = true;
            }
            else if (d.version > Versi)
            {
                int v = d.version;
                Coba(() => File.Copy(asal, Utama + ".v" + v + ".bak", true));
            }
            Normalisasi(d);
            if (Sumber != MRSumberMuat.Utama || Dimigrasi || !File.Exists(Cadangan)) Simpan(d);
            return d;
        }

        // Pemain lama (v1) tidak dirampas: semua mobil tetap terbuka, koin & level utuh.
        // Berantai per versi: langkah v1 TIDAK boleh jalan untuk save v2
        // (kalau jalan, semua mobil yang masih terkunci jadi terbuka gratis).
        void Migrasi(SaveData d)
        {
            if (d.version < 2) MigrasiV1(d);
            if (d.version < 3) MigrasiV2(d);
            if (d.version < 4) MigrasiV3(d);
            if (d.version < 5) MigrasiV4(d);
            if (d.version < 6) MRSaveV6.Migrasi(d);
            if (d.version < 7) MRSaveV7.Migrasi(d);
            if (d.version < 8) MigrasiV7(d);
            if (d.version < 9) MigrasiV8(d);
        }

        // v8 -> v9: urutan duel Blacklist dibetulkan jadi 15,14,...,2,1
        // (Mr. Idin #1 terkuat terakhir). Identitas/nomor raja TIDAK berubah,
        // jadi progres per rank, rematch, mobil raja terbuka, koin, upgrade,
        // dan cat tetap persis. Save lama yang sudah mengalahkan raja mana
        // pun (termasuk #1 di urutan lama) tidak dirampas: tanda itu tetap,
        // rantai 15 -> 1 tetap bisa diselesaikan tanpa soft-lock.
        // Hanya menyelaraskan dua tanda Mr. Idin supaya selalu sama.
        void MigrasiV8(SaveData d)
        {
            if (d.rajaTerkalahkan != null && d.rajaTerkalahkan.Length == JumlahRaja)
            {
                bool idin = d.idinTerkalahkan || d.rajaTerkalahkan[0];
                d.idinTerkalahkan = idin;
                d.rajaTerkalahkan[0] = idin;
            }
            d.version = 9;
        }

        // v7 -> v8: penomoran Blacklist dibetulkan. Identitas raja tetap:
        // Mr. Idin lama #15 -> #1, Raka #14 -> #15, Dimas #13 -> #14, dst.
        // Array progres/rematch dirotasi kanan satu supaya progres mengikuti
        // identitas raja dan mobilnya, bukan nomor lamanya.
        void MigrasiV7(SaveData d)
        {
            d.rajaTerkalahkan = RotasiRaja(d.rajaTerkalahkan);
            d.rematchMenang = RotasiRaja(d.rematchMenang);
            d.version = 8;
        }

        static T[] RotasiRaja<T>(T[] a)
        {
            if (a == null || a.Length != JumlahRaja) return a;
            var b = new T[JumlahRaja];
            b[0] = a[JumlahRaja - 1];
            for (int i = 1; i < JumlahRaja; i++) b[i] = a[i - 1];
            return b;
        }

        // v4 -> v5: hanya menambah field netral. Isi v4 (koin, mobil, rekor, damage) tidak disentuh.
        void MigrasiV4(SaveData d)
        {
            d.rematchMenang = null; d.kelasSelesai = null; d.kontrakSulitSelesai = null;
            d.heatPerCar = null; d.heatCatSiap = null; d.impoundStrike = null; d.mobilDitahan = null; d.tahanSisa = null;
            d.modeCuaca = 0; d.ghostAktif = true; d.opsiPenaltiDamage = false;
            d.version = 5;
        }

        // v2 -> v3: hanya menambah progres rival; semua data lain tidak disentuh.
        void MigrasiV2(SaveData d)
        {
            d.rajaTerkalahkan = new bool[JumlahRaja];
            d.version = 3;
        }

        // v3 -> v4: hanya menambah field netral; koin/bounty/mobil/Raja tidak disentuh.
        void MigrasiV3(SaveData d)
        {
            d.turboPerCar = null; d.tuningGripDrift = d.tuningAkselTop = d.tuningNitro = null;
            d.visualPerCar = null; d.damageArea = null;
            d.distrikTerakhir = "distrik_cikampek";
            d.version = 4;
        }

        public string KeJson(SaveData d) => keJson(d);
        public SaveData DariJson(string s) => dariJson(s);

        // import: save lama disalin dulu ke .sebelum-impor.bak
        public bool Impor(SaveData d)
        {
            try { if (File.Exists(Utama)) File.Copy(Utama, Utama + ".sebelum-impor.bak", true); }
            catch (Exception e) { Debug.LogWarning("[MR_SAVE] " + e.Message); return false; }
            if (d.version < Versi) Migrasi(d);
            Normalisasi(d);
            return Simpan(d);
        }

        void MigrasiV1(SaveData d)
        {
            d.unlockedCars = new bool[JumlahMobil];
            for (int i = 0; i < JumlahMobil; i++) d.unlockedCars[i] = true;
            d.paintPerCar = (int[])CatBawaan.Clone();
            d.liveryPerCar = new int[JumlahMobil];
            int c = Mathf.Clamp(d.carIndex, 0, JumlahMobil - 1);
            d.paintPerCar[c] = d.paintIndex;
            d.liveryPerCar[c] = d.liveryIndex;
            d.version = 2;
        }

        public void Normalisasi(SaveData d)
        {
            if (d.version < Versi) d.version = Versi;
            d.coins = Mathf.Max(0, d.coins);
            d.wins = Mathf.Max(0, d.wins);
            d.rajaTerkalahkan = Pas(d.rajaTerkalahkan, JumlahRaja, i => false);
            d.bounty = 0;   // bounty dibuang total, field save lama dinolkan/diabaikan
            d.level = Mathf.Max(1, d.level);
            d.paintIndex = Mathf.Clamp(d.paintIndex, 0, Palette.Paints.Length - 1);
            d.liveryIndex = 0;   // livery/stiker dihapus: save lama dinolkan aman
            d.quality = Mathf.Clamp(d.quality, 0, Palette.QualityNames.Length - 1);
            d.cameraMode = Mathf.Clamp(d.cameraMode, 0, 1);
            d.arenaIndex = Arenas.MRArenaResmi.PetakanPilihan(d.arenaIndex);   // 4/5 tetap, arena lama -> Cikampek

            // save lama 9 mobil: slot baru mengikuti terbukaAwal katalog (unlock tahap pengembangan)
            if (d.unlockedCars != null && d.unlockedCars.Length == Bootstrap.JumlahMobilLama)
                d.unlockedCars = Pas(d.unlockedCars, JumlahMobil, i =>
                    MREkonomi.Katalog == null || MREkonomi.Katalog.mobil[i].terbukaAwal);
            d.unlockedCars = Pas(d.unlockedCars, JumlahMobil, i => false);
            // Aturan Idin 1 Jan 2027: mobil raja tidak bisa dibeli, terbuka
            // permanen sesudah rajanya kalah. Save lama aman: data per-mobil
            // (upgrade/cat/koin) tidak disentuh, kunci mengikuti progres raja.
            MRMobilRaja.Sinkron(d);
            d.pembukaSelesai = true;   // Blacklist langsung terbuka
            d.upgradeMesin = Tingkat(d.upgradeMesin);
            d.upgradeBan = Tingkat(d.upgradeBan);
            d.upgradeRem = Tingkat(d.upgradeRem);
            d.upgradeNitro = Tingkat(d.upgradeNitro);
            d.paintPerCar = Pas(d.paintPerCar, JumlahMobil, i => CatBawaan[i]);
            d.liveryPerCar = Pas(d.liveryPerCar, JumlahMobil, i => 0);
            for (int i = 0; i < JumlahMobil; i++)
            {
                d.paintPerCar[i] = Mathf.Clamp(d.paintPerCar[i], 0, Palette.Paints.Length - 1);
                d.liveryPerCar[i] = 0;   // livery/stiker dihapus
            }
            d.menangPertama = Pas(d.menangPertama, JumlahArena, i => false);
            d.turboPerCar = Tingkat(d.turboPerCar);
            d.tuningGripDrift = Geser(d.tuningGripDrift);
            d.tuningAkselTop = Geser(d.tuningAkselTop);
            d.tuningNitro = Geser(d.tuningNitro);
            d.visualPerCar = Pas(d.visualPerCar, JumlahMobil, i => new MRKonfigVisualMobil());
            for (int i = 0; i < JumlahMobil; i++)
            {
                var v = d.visualPerCar[i] ?? (d.visualPerCar[i] = new MRKonfigVisualMobil());
                v.jenisCat = Mathf.Clamp(v.jenisCat, 0, 2);
                v.warnaAksen = Mathf.Clamp(v.warnaAksen, 0, Palette.Paints.Length - 1);
                v.nomorBalap = Mathf.Clamp(v.nomorBalap, 0, 99);
            }
            d.partDimiliki = d.partDimiliki ?? new string[0];
            d.aktivitasSelesai = d.aktivitasSelesai ?? new string[0];
            d.rekorId = d.rekorId ?? new string[0];
            d.rekorNilai = Pas(d.rekorNilai, d.rekorId.Length, i => 0f);
            if (!MRDistrik.TryId(d.distrikTerakhir, out _)) d.distrikTerakhir = "distrik_cikampek";
            d.damageArea = Pas(d.damageArea, JumlahMobil * 4, i => 0);
            for (int i = 0; i < d.damageArea.Length; i++) d.damageArea[i] = Mathf.Clamp(d.damageArea[i], 0, 3);
            d.kontrakGiliranTanggal = d.kontrakGiliranTanggal ?? "";
            MRSaveV5.Normalisasi(d);
            MRSaveV6.Normalisasi(d);
            MRSaveV7.Normalisasi(d);
            d.carIndex = Mathf.Clamp(d.carIndex, 0, JumlahMobil - 1);
            // Museum Mobil: save lama yang menunjuk 9 mobil pertama (arsip)
            // dimigrasi ke mobil aktif padanannya; data per-mobil tidak digeser.
            if (MRMuseumMobil.IsArsip(d.carIndex))
                d.carIndex = MRMuseumMobil.MigrasiIndeks(d.carIndex);
            MRMobilRaja.Sinkron(d);
            if (!d.unlockedCars[d.carIndex])
            {
                d.carIndex = MobilAwal;
                d.paintIndex = d.paintPerCar[MobilAwal];
                d.liveryIndex = d.liveryPerCar[MobilAwal];
            }
        }

        static T[] Pas<T>(T[] a, int n, Func<int, T> isi)
        {
            if (a != null && a.Length == n) return a;
            var b = new T[n];
            for (int i = 0; i < n; i++) b[i] = a != null && i < a.Length ? a[i] : isi(i);
            return b;
        }

        static float[] Geser(float[] a)
        {
            a = Pas(a, JumlahMobil, i => 0f);
            for (int i = 0; i < a.Length; i++) a[i] = float.IsNaN(a[i]) ? 0f : Mathf.Clamp(a[i], -1f, 1f);
            return a;
        }

        static int[] Tingkat(int[] a)
        {
            a = Pas(a, JumlahMobil, i => 0);
            for (int i = 0; i < a.Length; i++) a[i] = Mathf.Clamp(a[i], 0, TingkatMaks);
            return a;
        }

        SaveData Baca(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string s = File.ReadAllText(path).Trim();
                // JSON terpotong / kosong / asing ditolak, jangan jadi save default diam-diam
                if (s.Length < 2 || s[0] != '{' || s[s.Length - 1] != '}' || !s.Contains("\"coins\"")) return null;
                return dariJson(s);
            }
            catch (Exception e) { Debug.LogWarning("[MR_SAVE] tidak terbaca " + path + ": " + e.Message); return null; }
        }

        // tulis .tmp + flush -> verifikasi -> rename atomik -> segarkan .bak
        public bool Simpan(SaveData d)
        {
            try
            {
                TulisFlush(Sementara, keJson(d));
                if (Baca(Sementara) == null) throw new IOException("verifikasi file sementara gagal");
                Ganti(Sementara, Utama);
            }
            catch (Exception e) { Debug.LogWarning("[MR_SAVE] gagal menyimpan: " + e.Message); return false; }
            // gagal menulis cadangan tidak membatalkan save utama yang sudah jadi
            Coba(() =>
            {
                string t = Cadangan + ".tmp";
                File.Copy(Utama, t, true);
                Ganti(t, Cadangan);
            });
            return true;
        }

        static void TulisFlush(string path, string isi)
        {
            var bytes = new UTF8Encoding(false).GetBytes(isi);
            using (var f = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write(bytes, 0, bytes.Length);
                f.Flush(true);
            }
        }

        static void Ganti(string dari, string ke)
        {
            if (!File.Exists(ke)) { File.Move(dari, ke); return; }
            try { File.Replace(dari, ke, null); }
            catch (PlatformNotSupportedException) { File.Delete(ke); File.Move(dari, ke); }
        }

        void Amankan(string path)
        {
            Coba(() =>
            {
                if (!File.Exists(path)) return;
                string t = path + ".rusak";
                for (int i = 2; File.Exists(t) && i < 20; i++) t = path + ".rusak" + i;
                File.Copy(path, t, true);
            });
        }

        static void Coba(Action a)
        {
            try { a(); }
            catch (Exception e) { Debug.LogWarning("[MR_SAVE] " + e.Message); }
        }
    }

    // Pintu save yang dipakai seluruh game.
    public static class GameSave
    {
        public static SaveData Data = new SaveData();
        static MRSaveStore store;
        // P10 G2: diberi tahu saldo setiap kali save BERHASIL (telemetri lokal)
        public static Action<int> SetelahSimpan;
        public static MRSumberMuat Sumber => store != null ? store.Sumber : MRSumberMuat.PemainBaru;

        public static void Load()
        {
            MREkonomi.MuatKatalog();
            Pakai(new MRSaveStore(Application.persistentDataPath,
                d => JsonUtility.ToJson(d, true), s => JsonUtility.FromJson<SaveData>(s)));
        }

        public static void Pakai(MRSaveStore s)
        {
            store = s;
            store.KoinAwal = MREkonomi.KoinAwal;
            store.MobilAwal = MREkonomi.MobilAwal;
            Data = store.Muat();
            Debug.Log($"[MR_SAVE] sumber={store.Sumber} migrasi={store.Dimigrasi} koin={Data.coins}");
        }

        public static bool Store()
        {
            if (store == null) return false;
            store.Normalisasi(Data);
            if (!store.Simpan(Data)) return false;
            SetelahSimpan?.Invoke(Data.coins);
            return true;
        }

        public static string KeJson(SaveData d) => store != null ? store.KeJson(d) : JsonUtility.ToJson(d, true);
        public static SaveData DariJson(string s) => store != null ? store.DariJson(s) : JsonUtility.FromJson<SaveData>(s);

        public static bool Impor(SaveData d)
        {
            if (store == null || d == null || !store.Impor(d)) return false;
            Data = d;
            return true;
        }

        // round-trip murni untuk sim test
        public static bool RoundTripTest(out string detail)
        {
            var a = new SaveData { coins = 31337, paintIndex = 4, liveryIndex = 2, quality = 1, bestLap = 87.5f, races = 9, wins = 3 };
            string json = JsonUtility.ToJson(a);
            var b = JsonUtility.FromJson<SaveData>(json);
            bool ok = b.coins == 31337 && b.paintIndex == 4 && b.liveryIndex == 2 && b.quality == 1
                      && Mathf.Abs(b.bestLap - 87.5f) < 0.001f && b.races == 9 && b.wins == 3;
            detail = json.Replace("\n", " ");
            return ok;
        }
    }
}
