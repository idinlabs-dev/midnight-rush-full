// =============================================================================
//  Pengembangan 10 (G1): editor stiker bebas §11.
//  GERBANG: tetap TERKUNCI sampai Idin memberi vonis HP untuk preset part E8,
//  lalu ubah "presetPartVonisHp" di Resources/Pengembangan10/stiker.json.
//  Bentuk orisinal dari katalog saja; tidak ada unggah gambar pemain.
//  Logika murni di sini, wujud 3D di MRStikerRig.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRStikerMobil
    {
        public string idBentuk = "";   // dari katalog bentuk orisinal, bukan gambar bebas
        public float x, y;             // x: -1 (buntut) .. 1 (hidung); y: 0 (bawah) .. 1 (atas)
        public float skala = 1f;
        public float rotasi;           // derajat, kelipatan 5
        public int warnaAksen;
        public int panel;              // P11: MRPanelStiker, 0 = kedua pintu
        public int lapisan;            // P11: kecil = bawah

        public MRStikerMobil Salin() => (MRStikerMobil)MemberwiseClone();
    }

    // pembungkus: JsonUtility tidak bisa menyimpan array di dalam array
    [Serializable]
    public class MRStikerSet { public MRStikerMobil[] isi = new MRStikerMobil[0]; }

    [Serializable]
    public class MRKatalogStiker
    {
        public bool presetPartVonisHp;
        public int maksStikerPerMobil = 6;
        public int hargaKoinPerStiker = 500;
        public string[] bentuk = MRBentukStiker.Semua;
    }

    public static class MREditorStiker
    {
        public const int BatasKeras = 12;      // save tidak pernah menyimpan lebih dari ini
        public const float SkalaMin = 0.5f, SkalaMaks = 2f, LangkahRotasi = 5f;

        static MRKatalogStiker katalog;
        public static MRKatalogStiker Katalog
        {
            get
            {
                if (katalog == null) Muat();
                return katalog;
            }
        }

        public static void Muat()
        {
            katalog = null;
            var ta = Resources.Load<TextAsset>("Pengembangan10/stiker");
            try { if (ta != null) katalog = JsonUtility.FromJson<MRKatalogStiker>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[MR_P10] stiker.json rusak: " + e.Message); }
            Pakai(katalog ?? new MRKatalogStiker());
        }

        public static void Pakai(MRKatalogStiker k)
        {
            katalog = k;
            k.maksStikerPerMobil = Mathf.Clamp(k.maksStikerPerMobil, 0, BatasKeras);
            k.hargaKoinPerStiker = Mathf.Max(0, k.hargaKoinPerStiker);
            if (k.bentuk == null || k.bentuk.Length == 0) k.bentuk = MRBentukStiker.Semua;
        }

        public static bool BolehDibuka(bool presetPartVonisHp) => presetPartVonisHp;
        public static bool Terbuka => BolehDibuka(Katalog.presetPartVonisHp);
        public static MRKonfigVisualMobil Konfig(int car) => MRPartVisual.Konfig(car);

        static int Car(int car) => Mathf.Clamp(car, 0, MRSaveStore.JumlahMobil - 1);
        public static MRStikerSet Set(int car) => GameSave.Data.stikerPerCar[Car(car)];

        static float Aman(float v, float a, float b, float bawaan) => float.IsNaN(v) ? bawaan : Mathf.Clamp(v, a, b);

        public static void Rapikan(MRStikerMobil s)
        {
            s.x = Aman(s.x, -1f, 1f, 0f);
            s.y = Aman(s.y, 0f, 1f, 0.5f);
            s.skala = Aman(s.skala, SkalaMin, SkalaMaks, 1f);
            float r = float.IsNaN(s.rotasi) || float.IsInfinity(s.rotasi) ? 0f : s.rotasi % 360f;
            if (r < 0f) r += 360f;
            s.rotasi = (Mathf.RoundToInt(r / LangkahRotasi) * LangkahRotasi) % 360f;
            s.warnaAksen = Mathf.Clamp(s.warnaAksen, 0, Palette.Paints.Length - 1);
            s.panel = Mathf.Clamp(s.panel, 0, 6);
            s.lapisan = Mathf.Clamp(s.lapisan, 0, 11);
        }

        // buang entri kosong/bentuk tak dikenal; dipakai juga untuk save impor
        public static void Rapikan(MRStikerSet set)
        {
            var sumber = set.isi ?? new MRStikerMobil[0];
            var hasil = new System.Collections.Generic.List<MRStikerMobil>();
            foreach (var s in sumber)
            {
                if (s == null || !MRBentukStiker.Dikenal(s.idBentuk) || hasil.Count >= BatasKeras) continue;
                Rapikan(s);
                hasil.Add(s);
            }
            set.isi = hasil.ToArray();
        }

        // beli satu stiker; gagal simpan = koin & daftar kembali seperti semula
        public static bool Tambah(int car, string idBentuk, out string pesan)
        {
            var d = GameSave.Data; car = Car(car);
            if (!Terbuka) { pesan = "Editor stiker belum dibuka (menunggu vonis preset part)."; return false; }
            if (!MREkonomi.SudahTerbuka(car)) { pesan = "Beli mobilnya dulu."; return false; }
            if (Array.IndexOf(Katalog.bentuk, idBentuk) < 0 || !MRBentukStiker.Dikenal(idBentuk)) { pesan = "Bentuk tidak dikenal."; return false; }
            var lama = d.stikerPerCar[car].isi;
            if (lama.Length >= Katalog.maksStikerPerMobil) { pesan = $"Maksimal {Katalog.maksStikerPerMobil} stiker per mobil."; return false; }
            int harga = Katalog.hargaKoinPerStiker;
            if (d.coins < harga) { pesan = $"Koin kurang {harga - d.coins:N0}."; return false; }
            d.coins -= harga;
            d.stikerPerCar[car].isi = MRSaveV4.Tambah(lama, new MRStikerMobil { idBentuk = idBentuk, y = 0.5f, skala = 1f });
            if (!GameSave.Store())
            {
                d.coins += harga; d.stikerPerCar[car].isi = lama;
                pesan = "Gagal menyimpan. Koin tidak dipotong."; return false;
            }
            pesan = $"Stiker dipasang (-{harga:N0} koin). Geser dan putar gratis.";
            return true;
        }

        // geser/putar/ukuran/warna: gratis
        public static bool Ubah(int car, int index, Action<MRStikerMobil> ubah)
        {
            var set = Set(car);
            if (!Terbuka || index < 0 || index >= set.isi.Length) return false;
            var s = set.isi[index];
            var lama = s.Salin();
            ubah(s);
            Rapikan(s);
            if (GameSave.Store()) return true;
            Set(car).isi[index] = lama;
            return false;
        }

        // hapus: tidak ada pengembalian koin (mencegah beli-jual berulang)
        public static bool Hapus(int car, int index)
        {
            var set = Set(car);
            var lama = set.isi;
            if (!Terbuka || index < 0 || index >= lama.Length) return false;
            var baru = new MRStikerMobil[lama.Length - 1];
            Array.Copy(lama, 0, baru, 0, index);
            Array.Copy(lama, index + 1, baru, index, lama.Length - index - 1);
            set.isi = baru;
            if (GameSave.Store()) return true;
            Set(car).isi = lama;
            return false;
        }
    }
}
