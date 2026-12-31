// =============================================================================
//  Pengembangan 11 (H1): katalog part modifikasi mendalam. Satu entri =
//  satu part yang bisa dibeli di bengkel Jelajah, masuk inventaris garasi
//  pribadi (H2), lalu dipasang di garasi menu. Delta stat + kompromi wajib:
//  tidak ada part yang menaikkan semua stat (ide Idin 31 Des 2026 05:30).
//  Logika murni (hanya Resources/JsonUtility) supaya bisa dites di tests/.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    // Enam stat yang ditampilkan sebelum membeli (H8).
    [Serializable]
    public class MRDeltaStat
    {
        public int kecepatan, akselerasi, handling, grip, rem, nitro;
        public bool AdaKompromi =>
            kecepatan < 0 || akselerasi < 0 || handling < 0 ||
            grip < 0 || rem < 0 || nitro < 0;
        public bool SemuaNaik =>
            kecepatan > 0 && akselerasi > 0 && handling > 0 &&
            grip > 0 && rem > 0 && nitro > 0;
    }

    // Syarat buka part (H11). TAHAP PENGEMBANGAN: terbuka=true untuk semua
    // (perintah Idin: semua unlock). Struktur syarat tetap disimpan untuk nanti.
    [Serializable]
    public class MRSyaratPart
    {
        public bool terbuka = true;         // unlock pengembangan; jangan dikunci
        public int menangBalapan;           // syarat nanti: total kemenangan
        public int bounty;                  // syarat nanti: bounty karier
        public string misiId = "";          // syarat nanti: kontrak/misi selesai
        public bool langka;                 // part hadiah khusus, bukan toko biasa
    }

    [Serializable]
    public class MRPartModif
    {
        public string id = "";
        public string kategori = "";        // velg|ban|bumperDepan|bumperBelakang|sideSkirt|kapMesin|spoiler|diffuser|neon|knalpot|kacaFilm|mesin|turbo|ecu|transmisi|suspensi|rem|nitro
        public string nama = "";
        public string gaya = "";            // velg: racing|mesh|deepdish|rally; ban: grip|drift|rally; dst
        public int hargaKoin;
        public string[] mobilDidukung;      // CarModelKeys; kosong = semua mobil
        public MRDeltaStat delta = new MRDeltaStat();
        public MRSyaratPart syarat = new MRSyaratPart();
    }

    [Serializable]
    public class MRKatalogPartData
    {
        public MRPartModif[] part = new MRPartModif[0];
    }

    public static class MRKatalogPart
    {
        public static MRKatalogPartData Katalog { get; private set; } = new MRKatalogPartData();

        public static readonly string[] Kategori =
        {
            "velg", "ban", "bumperDepan", "bumperBelakang", "sideSkirt", "kapMesin", "spoiler", "diffuser",
            "neon", "knalpot", "kacaFilm", "mesin", "turbo", "ecu", "transmisi", "suspensi", "rem", "nitro"
        };
        public static readonly string[] NamaKategori =
        {
            "Velg", "Ban", "Bumper Depan", "Bumper Belakang", "Side Skirt", "Kap Mesin", "Spoiler", "Diffuser",
            "Neon Kolong", "Ujung Knalpot", "Kaca Film", "Mesin", "Turbo", "ECU", "Transmisi", "Suspensi", "Rem", "Nitro"
        };
        static readonly string[] Berkas = { "katalog-velg-ban", "katalog-bodykit", "katalog-detail", "katalog-upgrade" };

        public static void Muat()
        {
            var semua = new List<MRPartModif>();
            var ids = new HashSet<string>();
            foreach (var nama in Berkas)
            {
                var ta = Resources.Load<TextAsset>("Pengembangan11/" + nama);
                if (ta == null) { Debug.LogWarning("[MR_P11] katalog hilang: " + nama); continue; }
                try
                {
                    var k = JsonUtility.FromJson<MRKatalogPartData>(ta.text);
                    if (k == null || k.part == null) continue;
                    foreach (var p in k.part)
                    {
                        if (p == null || string.IsNullOrEmpty(p.id)) continue;
                        if (!ids.Add(p.id)) { Debug.LogWarning("[MR_P11] id part ganda diabaikan: " + p.id); continue; }
                        p.delta = p.delta ?? new MRDeltaStat();
                        p.syarat = p.syarat ?? new MRSyaratPart();
                        semua.Add(p);
                    }
                }
                catch (Exception e) { Debug.LogWarning("[MR_P11] " + nama + " rusak: " + e.Message); }
            }
            Katalog = new MRKatalogPartData { part = semua.ToArray() };
        }

        public static void Pakai(MRKatalogPartData k) => Katalog = k ?? new MRKatalogPartData();

        public static MRPartModif Cari(string id)
        {
            if (string.IsNullOrEmpty(id) || Katalog.part == null) return null;
            foreach (var p in Katalog.part) if (p != null && p.id == id) return p;
            return null;
        }

        // Part dibatasi per mobil supaya tiap mobil punya karakter.
        public static bool Didukung(MRPartModif p, string modelKey)
        {
            if (p == null) return false;
            if (p.mobilDidukung == null || p.mobilDidukung.Length == 0) return true;
            return Array.IndexOf(p.mobilDidukung, modelKey) >= 0;
        }

        // daftar masalah katalog; kosong = bersih
        public static string[] Validasi()
        {
            var salah = new List<string>();
            var ids = new HashSet<string>();
            foreach (var p in Katalog.part)
            {
                if (!ids.Add(p.id)) salah.Add(p.id + ": id ganda");
                if (Array.IndexOf(Kategori, p.kategori) < 0) salah.Add(p.id + ": kategori tidak dikenal");
                if (p.hargaKoin <= 0) salah.Add(p.id + ": harga harus > 0");
                var d = p.delta;
                bool performa = d.kecepatan != 0 || d.akselerasi != 0 || d.handling != 0 || d.grip != 0 || d.rem != 0 || d.nitro != 0;
                if (performa && !d.AdaKompromi) salah.Add(p.id + ": part performa tanpa kompromi");
                if (d.SemuaNaik) salah.Add(p.id + ": semua stat naik");
            }
            return salah.ToArray();
        }
    }
}
