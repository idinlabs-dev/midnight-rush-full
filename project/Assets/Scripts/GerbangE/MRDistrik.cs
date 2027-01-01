// =============================================================================
//  Gerbang E (E1): distrik tunggal Cikampek-Purwakarta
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
    public enum MRDistrikId { Cikampek = 0 }   // distrik tunggal sejak 1 Jan 2027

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
        static readonly string[] Id = { "distrik_cikampek" };
        public static MRDistrikKatalog Katalog { get; private set; } = Bawaan();
        public static MRDistrikId Aktif { get; private set; } = MRDistrikId.Cikampek;

        public static string IdTeks(MRDistrikId d) => Id[(int)d];
        // id distrik lama (kota/tol/kampung) dari save lama diarahkan ke Cikampek
        public static bool TryId(string s, out MRDistrikId d)
        {
            d = MRDistrikId.Cikampek;
            return true;
        }
        public static void SetAktif(MRDistrikId d) => Aktif = MRDistrikId.Cikampek;

        // dipakai bila JSON hilang/rusak: game tetap jalan
        public static MRDistrikKatalog Bawaan() => new MRDistrikKatalog
        {
            distrik = new[]
            {
                new MRDistrikData { id = "distrik_cikampek", nama = "Cikampek-Purwakarta", arenaIndex = 4, anggaranMb = 3f, trafficPerKualitas0 = 3, trafficPerKualitas1 = 5, trafficPerKualitas2 = 7 },
            },
            gerbangTransisi = new MRGerbangTransisi[0],
        };

        public static bool Valid(MRDistrikKatalog k)
        {
            if (k == null || k.distrik == null || k.distrik.Length != 1 || k.gerbangTransisi == null) return false;
            var d = k.distrik[0];
            return d != null && d.id == Id[0] && d.anggaranMb > 0f && d.arenaIndex == 4 && k.gerbangTransisi.Length == 0;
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
        public static int ArenaBasis(MRDistrikId d) => 4;   // Cikampek-Purwakarta

        public static int JumlahTraffic(MRDistrikId d, int kualitas)
        {
            var x = Data(d);
            return kualitas <= 0 ? x.trafficPerKualitas0 : kualitas == 1 ? x.trafficPerKualitas1 : x.trafficPerKualitas2;
        }

        public static bool SesuaiAnggaran(MRDistrikId d, long byteBerkas) =>
            byteBerkas <= (long)(Data(d).anggaranMb * 1024f * 1024f);
    }
}
