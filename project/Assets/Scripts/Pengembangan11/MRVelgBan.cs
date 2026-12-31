// =============================================================================
//  Pengembangan 11 (H3): velg racing/mesh/deep dish/rally, warna velg +
//  kaliper, ukuran velg, ketebalan ban. Ditempel sebagai anak roda model,
//  jadi ikut berputar & belok. Butuh node WheelFrontL/R + WheelRearL/R.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRVelgBan
    {
        public static readonly string[] GayaVelg = { "racing", "mesh", "deepdish", "rally" };
        // indeks 0 = warna bawaan; 1.. = palet
        public static readonly Color[] PaletVelg =
        {
            new Color(0.75f, 0.76f, 0.80f), new Color(0.08f, 0.08f, 0.10f),
            new Color(0.85f, 0.65f, 0.25f), Color.white,
            new Color(0.10f, 0.45f, 0.95f), new Color(0.90f, 0.15f, 0.20f),
        };
        public static readonly string[] NamaWarnaVelg = { "Bawaan", "Perak", "Hitam", "Emas", "Putih", "Biru", "Merah" };
        public static readonly Color[] PaletKaliper =
        {
            new Color(0.90f, 0.15f, 0.20f), new Color(0.95f, 0.80f, 0.10f),
            new Color(0.10f, 0.45f, 0.95f), new Color(0.15f, 0.80f, 0.35f),
        };
        public static readonly string[] NamaWarnaKaliper = { "Tanpa", "Merah", "Kuning", "Biru", "Hijau" };

        public static void Bersihkan(CarRig rig)
        {
            var buang = new List<Transform>();
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (t.name == "VelgP11" || t.name == "KaliperP11") buang.Add(t);
            foreach (var t in buang) { t.name = "Buang"; t.gameObject.SetActive(false); Object.Destroy(t.gameObject); }
        }

        public static void Terapkan(CarRig rig, MRKonfigModif k)
        {
            var part = MRKatalogPart.Cari(k.velg);
            bool ubahBan = k.ukuranVelg != 1 || k.ketebalanBan != 1;
            Color? warna = k.warnaVelg > 0 ? PaletVelg[Mathf.Clamp(k.warnaVelg - 1, 0, PaletVelg.Length - 1)] : (Color?)null;

            if (warna != null)
                foreach (var r in rig.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null && m.name.StartsWith("Velg")) m.SetColor("_BaseColor", warna.Value);

            if (part == null && !ubahBan && k.warnaKaliper == 0) return;

            var roda = new List<Transform>(rig.FrontWheels);
            roda.AddRange(rig.RearWheels);
            foreach (var w in roda)
            {
                if (!Ukur(rig, w, out var pusat, out float radius, out float setengahLebar)) continue;
                float sisi = pusat.x >= 0f ? 1f : -1f;
                // velg besar / ban tipis = radius logam lebih lebar
                float rVelg = radius * Mathf.Clamp(0.66f + (k.ukuranVelg - 1) * 0.08f - (k.ketebalanBan - 1) * 0.05f, 0.5f, 0.82f);

                var h = new GameObject("VelgP11").transform;
                h.gameObject.layer = rig.gameObject.layer;
                h.position = rig.transform.TransformPoint(pusat);
                h.rotation = rig.transform.rotation;
                h.localScale = rig.transform.lossyScale;
                h.SetParent(w, true);

                float muka = sisi * (setengahLebar + 0.008f);
                if (ubahBan)
                {
                    var karet = MRPartRig.Bahan("BanP11", new Color(0.03f, 0.03f, 0.035f), 0f, 0.3f);
                    float lebar = 0.035f + k.ketebalanBan * 0.03f;
                    MRModifRig.Bentuk(h, MRModifRig.Cincin(rVelg / radius), new Vector3(muka, 0f, 0f),
                        new Vector3(lebar, radius * 2.02f, radius * 2.02f), karet);
                }
                if (part != null)
                {
                    var logam = MRPartRig.Bahan("VelgPart", warna ?? PaletVelg[0], 0.9f, 0.75f);
                    var gelap = MRPartRig.Bahan("VelgDalam", new Color(0.03f, 0.03f, 0.04f), 0.5f, 0.4f);
                    bool dalam = part.gaya == "deepdish";
                    float xSpoke = muka + sisi * (dalam ? 0.004f : 0.03f);
                    MRModifRig.Silinder(h, new Vector3(muka, 0f, 0f), rVelg * 1.96f, 0.01f, gelap);
                    MRModifRig.Bentuk(h, MRModifRig.Cincin(dalam ? 0.72f : 0.88f), new Vector3(muka + sisi * 0.02f, 0f, 0f),
                        new Vector3(dalam ? 0.075f : 0.035f, rVelg * 2f, rVelg * 2f), logam);
                    int jumlah = part.gaya == "mesh" ? 14 : part.gaya == "rally" ? 6 : 5;
                    float tebal = part.gaya == "mesh" ? 0.1f : part.gaya == "rally" ? 0.28f : part.gaya == "racing" ? 0.13f : 0.2f;
                    for (int i = 0; i < jumlah; i++)
                    {
                        float a = i * 360f / jumlah;
                        // mesh: palang menyilang; racing: palang ganda
                        float serong = part.gaya == "mesh" ? (i % 2 == 0 ? 22f : -22f) : 0f;
                        int ganda = part.gaya == "racing" ? 2 : 1;
                        for (int g = 0; g < ganda; g++)
                        {
                            float aa = a + (ganda == 2 ? (g == 0 ? -7f : 7f) : 0f);
                            var putar = Quaternion.Euler(aa, 0f, 0f);
                            var pos = new Vector3(xSpoke, 0f, 0f) + putar * new Vector3(0f, rVelg * 0.45f, 0f);
                            MRPartRig.Balok(h, pos, new Vector3(0.022f, rVelg * 0.9f, rVelg * tebal / ganda), logam, new Vector3(aa + serong, 0f, 0f));
                        }
                    }
                    MRModifRig.Silinder(h, new Vector3(xSpoke + sisi * 0.01f, 0f, 0f), rVelg * 0.34f, 0.03f, logam);
                }
                if (k.warnaKaliper > 0)
                {
                    var c = PaletKaliper[Mathf.Clamp(k.warnaKaliper - 1, 0, PaletKaliper.Length - 1)];
                    var kal = MRPartRig.Balok(rig.transform,
                        pusat + new Vector3(sisi * (setengahLebar + 0.022f), rVelg * 0.35f, -rVelg * 0.5f),
                        new Vector3(0.03f, rVelg * 0.62f, rVelg * 0.3f), MRPartRig.Bahan("Kaliper", c, 0.3f, 0.6f), new Vector3(-55f, 0f, 0f));
                    kal.name = "KaliperP11";
                }
            }
        }

        // pusat/radius/lebar roda dalam koordinat lokal mobil (dari mesh, tidak terpengaruh yaw)
        static bool Ukur(CarRig rig, Transform roda, out Vector3 pusat, out float radius, out float setengahLebar)
        {
            var b = new Bounds();
            bool ada = false;
            foreach (var mf in roda.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var sudut = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var p = rig.transform.InverseTransformPoint(mf.transform.TransformPoint(sudut));
                    if (!ada) { b = new Bounds(p, Vector3.zero); ada = true; }
                    else b.Encapsulate(p);
                }
            }
            pusat = b.center;
            radius = Mathf.Max(b.size.y, b.size.z) * 0.5f;
            setengahLebar = b.size.x * 0.5f;
            return ada && radius > 0.1f && radius < 0.8f;
        }
    }
}
