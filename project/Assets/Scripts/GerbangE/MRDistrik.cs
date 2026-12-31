// =============================================================================
//  Gerbang E (E1): distrik modular Kota <-> Tol <-> Perkampungan
//  Roadmap: Fase 4, §13, §15 E. Data: Resources/GerbangE/distrik.json
//  Distrik = lapisan jelajah di atas arena lama. Kota = arena 0, Tol = arena 1,
//  Perkampungan = dunia baru (arenaIndex -1, dibangun MRDuniaKampung).
//  Berkas Resources/Distrik/<id>.glb.bytes opsional: dipakai bila ada dan
//  tidak melewati anggaranMb.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public enum MRDistrikId { Kota = 0, Tol = 1, Kampung = 2 }

    [Serializable]
    public class MRDistrikData
    {
        public string id;
        public string nama;
        public int arenaIndex;
        public string berkasGlb;
        public float anggaranMb = 3f;
        public int trafficPerKualitas0, trafficPerKualitas1, trafficPerKualitas2;
        public string suasana;
    }

    [Serializable]
    public class MRGerbangTransisi
    {
        public string dari, ke, jenis;      // jenis: terowongan | jembatan
        public float splineS = -1f, splineSTujuan = -1f;
    }

    [Serializable]
    public class MRDistrikKatalog
    {
        public MRDistrikData[] distrik;
        public MRGerbangTransisi[] gerbangTransisi;
    }

    public static class MRDistrik
    {
        static readonly string[] Id = { "distrik_kota", "distrik_tol", "distrik_kampung" };
        public static MRDistrikKatalog Katalog { get; private set; } = Bawaan();
        public static MRDistrikId Aktif { get; private set; } = MRDistrikId.Kota;

        public static string IdTeks(MRDistrikId d) => Id[(int)d];
        public static bool TryId(string s, out MRDistrikId d)
        {
            int i = Array.IndexOf(Id, s);
            d = i < 0 ? MRDistrikId.Kota : (MRDistrikId)i;
            return i >= 0;
        }
        public static void SetAktif(MRDistrikId d) => Aktif = d;

        // dipakai bila JSON hilang/rusak: game tetap jalan
        public static MRDistrikKatalog Bawaan() => new MRDistrikKatalog
        {
            distrik = new[]
            {
                new MRDistrikData { id = "distrik_kota", nama = "Kota Neon", arenaIndex = 0, anggaranMb = 3f, trafficPerKualitas0 = 3, trafficPerKualitas1 = 5, trafficPerKualitas2 = 7 },
                new MRDistrikData { id = "distrik_tol", nama = "Jalan Tol", arenaIndex = 1, anggaranMb = 3f, trafficPerKualitas0 = 4, trafficPerKualitas1 = 6, trafficPerKualitas2 = 9 },
                new MRDistrikData { id = "distrik_kampung", nama = "Perkampungan", arenaIndex = -1, anggaranMb = 2.5f, trafficPerKualitas0 = 2, trafficPerKualitas1 = 3, trafficPerKualitas2 = 5 },
            },
            gerbangTransisi = new[]
            {
                new MRGerbangTransisi { dari = "distrik_kota", ke = "distrik_tol", jenis = "terowongan" },
                new MRGerbangTransisi { dari = "distrik_tol", ke = "distrik_kota", jenis = "terowongan" },
                new MRGerbangTransisi { dari = "distrik_tol", ke = "distrik_kampung", jenis = "jembatan" },
                new MRGerbangTransisi { dari = "distrik_kampung", ke = "distrik_tol", jenis = "jembatan" },
            },
        };

        public static bool Valid(MRDistrikKatalog k)
        {
            if (k == null || k.distrik == null || k.distrik.Length != 3 || k.gerbangTransisi == null) return false;
            for (int i = 0; i < 3; i++)
            {
                var d = k.distrik[i];
                if (d == null || d.id != Id[i] || d.anggaranMb <= 0f || d.arenaIndex < -1 || d.arenaIndex > 4) return false;
            }
            foreach (var g in k.gerbangTransisi)
                if (g == null || !TryId(g.dari, out var a) || !TryId(g.ke, out var b) || a == b) return false;
            return true;
        }

        public static bool MuatKatalog()
        {
            var ta = Resources.Load<TextAsset>("GerbangE/distrik");
            MRDistrikKatalog k = null;
            try { if (ta != null) k = JsonUtility.FromJson<MRDistrikKatalog>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[MR_DISTRIK] " + e.Message); }
            bool ok = Valid(k);
            Katalog = ok ? k : Bawaan();
            return ok;
        }

        public static MRDistrikData Data(MRDistrikId d) => Katalog.distrik[(int)d];
        public static string Nama(MRDistrikId d) => Data(d).nama;

        // arena lama untuk pencahayaan/atmosfer; kampung memakai suasana arena 0
        public static int ArenaBasis(MRDistrikId d) => Mathf.Max(0, Data(d).arenaIndex);

        public static int JumlahTraffic(MRDistrikId d, int kualitas)
        {
            var x = Data(d);
            return kualitas <= 0 ? x.trafficPerKualitas0 : kualitas == 1 ? x.trafficPerKualitas1 : x.trafficPerKualitas2;
        }

        public static bool SesuaiAnggaran(MRDistrikId d, long byteBerkas) =>
            byteBerkas <= (long)(Data(d).anggaranMb * 1024f * 1024f);
    }
}
