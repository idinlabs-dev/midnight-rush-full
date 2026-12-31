// =============================================================================
//  Pengembangan 11 (H6): neon kolong, warna lampu depan/belakang, ujung
//  knalpot, kaca film bertingkat. Kokpit dibangun terpisah, jadi kaca film
//  tidak menggelapkan pandangan pemain.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRLampuDetail
    {
        // warnaLampu* : 0 = bawaan, 1.. = palet
        public static readonly Color[] PaletNeon =
        {
            new Color(0f, 0.9f, 1f), new Color(1f, 0.2f, 0.9f),
            new Color(0.3f, 1f, 0.4f), new Color(1f, 0.6f, 0.1f),
            new Color(0.6f, 0.3f, 1f), Color.white,
        };
        public static readonly string[] NamaWarna = { "Bawaan", "Cyan", "Magenta", "Hijau", "Jingga", "Ungu", "Putih" };
        public const int TingkatKacaFilmMaks = 3;   // 0 bening .. 3 gelap

        static readonly Dictionary<int, Material> film = new Dictionary<int, Material>();

        public static void Terapkan(CarRig rig, MRKonfigModif k)
        {
            var akar = rig.transform.Find("PartP11");
            if (akar == null) akar = MRPartRig.Akar(rig.transform, "PartP11").transform;
            float w = rig.Bounds.size.x, h = rig.Bounds.size.y, l = rig.Bounds.size.z;

            var neon = MRKatalogPart.Cari(k.neonKolong);
            if (neon != null)
            {
                var c = PaletNeon[neon.gaya == "magenta" ? 1 : neon.gaya == "hijau" ? 2 : 0];
                rig.SetNeon(c);
                var m = Res.FxMat("NeonP11_" + neon.gaya, new Color(c.r, c.g, c.b, 0.85f));
                for (int s = -1; s <= 1; s += 2)
                    MRPartRig.Balok(akar, new Vector3(s * w * 0.42f, 0.11f, 0f), new Vector3(0.09f, 0.03f, l * 0.68f), m);
                var lg = new GameObject("NeonCahaya");
                lg.transform.SetParent(akar, false);
                lg.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                var cahaya = lg.AddComponent<Light>();
                cahaya.type = LightType.Point; cahaya.color = c; cahaya.intensity = 8f; cahaya.range = 4f;
            }

            if (rig.Look != null)
            {
                if (k.warnaLampuDepan > 0 && rig.Look.Head != null)
                    rig.Look.Head.SetColor("_EmissionColor", PaletNeon[Mathf.Clamp(k.warnaLampuDepan - 1, 0, 5)] * 3.6f);
                if (k.warnaLampuBelakang > 0 && rig.Look.Tail != null)
                {
                    var c = PaletNeon[Mathf.Clamp(k.warnaLampuBelakang - 1, 0, 5)] * 2.4f;
                    rig.Look.WarnaRem = c;
                    rig.Look.Tail.SetColor("_EmissionColor", c);
                }
            }

            var knalpot = MRKatalogPart.Cari(k.ujungKnalpot);
            if (knalpot != null) Knalpot(akar, knalpot.gaya, w, h, l);

            if (k.kacaFilm > 0)
                foreach (var r in rig.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var bahan = r.sharedMaterials;
                    bool ganti = false;
                    for (int i = 0; i < bahan.Length; i++)
                    {
                        if (bahan[i] == null || !bahan[i].name.StartsWith("Kaca")) continue;
                        bahan[i] = Film(bahan[i], Mathf.Min(k.kacaFilm, TingkatKacaFilmMaks));
                        ganti = true;
                    }
                    if (ganti) r.sharedMaterials = bahan;
                }
        }

        // material kaca bisa dipakai bersama: pakai salinan per tingkat
        static Material Film(Material asal, int tingkat)
        {
            if (film.TryGetValue(tingkat, out var m) && m != null) return m;
            m = new Material(asal) { name = "Kaca_Film" + tingkat };
            float g = 0.022f - tingkat * 0.006f;
            m.SetColor("_BaseColor", new Color(g, g, g * 1.3f, 0.8f + tingkat * 0.06f));
            film[tingkat] = m;
            return m;
        }

        static void Knalpot(Transform akar, string gaya, float w, float h, float l)
        {
            var krom = MRPartRig.Bahan("KnalpotKrom", new Color(0.8f, 0.82f, 0.86f), 1f, 0.85f);
            var titan = MRPartRig.Bahan("KnalpotTitan", new Color(0.42f, 0.4f, 0.75f), 1f, 0.8f);
            var lubang = MRPartRig.Bahan("KnalpotLubang", new Color(0.01f, 0.01f, 0.012f), 0f, 0.1f);
            var maju = new Vector3(0f, 90f, 0f);
            if (gaya == "samping")
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    MRModifRig.Silinder(akar, new Vector3(s * w * 0.5f, h * 0.17f, -l * 0.16f), 0.11f, 0.2f, krom, new Vector3(0f, s * 20f, 0f));
                    MRModifRig.Silinder(akar, new Vector3(s * (w * 0.5f + 0.095f), h * 0.17f, -l * 0.172f), 0.075f, 0.02f, lubang, new Vector3(0f, s * 20f, 0f));
                }
                return;
            }
            var posisi = gaya == "ganda" ? new[] { -0.34f, -0.25f, 0.25f, 0.34f } : new[] { -0.28f, 0.28f };
            float d = gaya == "titanium" ? 0.15f : 0.1f;
            foreach (var x in posisi)
            {
                MRModifRig.Silinder(akar, new Vector3(x * w, h * 0.22f, -l * 0.505f), d, 0.16f, gaya == "titanium" ? titan : krom, maju);
                MRModifRig.Silinder(akar, new Vector3(x * w, h * 0.22f, -l * 0.505f - 0.085f), d * 0.7f, 0.012f, lubang, maju);
            }
        }
    }
}
