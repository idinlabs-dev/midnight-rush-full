// =============================================================================
//  Pengembangan 11 (H4): body kit MODULAR per bagian. Tiap id katalog punya
//  bentuk sendiri (_01 ramping, _02 lebar, spoiler_03 sayap besar). Efek
//  downforce/kecepatan datang dari delta katalog lewat H7.
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public static class MRBodyKitModular
    {
        public static readonly string[] Bagian =
            { "bumperDepan", "bumperBelakang", "sideSkirt", "kapMesin", "spoiler", "diffuser" };

        public static void Terapkan(CarRig rig, MRKonfigModif k)
        {
            var akar = MRPartRig.Akar(rig.transform, "PartP11").transform;
            if (!MRBodi.Aktif) return;   // modifikasi body sudah dihapus
            float w = rig.Bounds.size.x, h = rig.Bounds.size.y, l = rig.Bounds.size.z;
            // saat ceper, bagian terbawah tidak boleh menembus tanah
            float lantai = 0.035f - Mathf.Min(0f, k.tinggiSuspensi * MRModifRig.NaikTurunMaks);
            var cat = rig.Look != null && rig.Look.Paint != null ? rig.Look.Paint : MRPartRig.Bahan("KitCat", Color.gray);
            var karbon = MRPartRig.Bahan("KitKarbon", new Color(0.025f, 0.028f, 0.035f), 0.4f, 0.55f);

            float Y(float y) => Mathf.Max(lantai, y);

            if (k.bumperDepan.Length > 0)
            {
                bool lebar = k.bumperDepan.EndsWith("02");
                MRPartRig.Balok(akar, new Vector3(0f, Y(h * 0.1f), l * 0.49f), new Vector3(w * (lebar ? 0.98f : 0.86f), 0.045f, lebar ? 0.24f : 0.18f), karbon);
                MRPartRig.Balok(akar, new Vector3(0f, Y(h * 0.18f), l * 0.488f), new Vector3(w * (lebar ? 0.8f : 0.64f), 0.1f, 0.07f), cat);
                if (lebar)
                    for (int s = -1; s <= 1; s += 2)
                        MRPartRig.Balok(akar, new Vector3(s * w * 0.46f, Y(h * 0.23f), l * 0.455f), new Vector3(0.13f, 0.03f, 0.22f), karbon, new Vector3(-14f, 0f, s * 18f));
            }
            if (k.bumperBelakang.Length > 0)
            {
                bool lebar = k.bumperBelakang.EndsWith("02");
                MRPartRig.Balok(akar, new Vector3(0f, Y(h * 0.19f), -l * 0.49f), new Vector3(w * (lebar ? 0.96f : 0.82f), lebar ? 0.15f : 0.11f, 0.13f), cat);
                if (lebar)
                    for (int s = -1; s <= 1; s += 2)
                        MRPartRig.Balok(akar, new Vector3(s * w * 0.475f, Y(h * 0.22f), -l * 0.43f), new Vector3(0.07f, 0.16f, 0.28f), karbon);
            }
            if (k.sideSkirt.Length > 0)
            {
                bool lebar = k.sideSkirt.EndsWith("02");
                for (int s = -1; s <= 1; s += 2)
                {
                    MRPartRig.Balok(akar, new Vector3(s * w * 0.47f, Y(h * 0.15f), 0f), new Vector3(0.09f, lebar ? 0.13f : 0.09f, l * 0.46f), cat);
                    if (lebar) MRPartRig.Balok(akar, new Vector3(s * w * 0.5f, Y(h * 0.1f), 0f), new Vector3(0.13f, 0.025f, l * 0.48f), karbon);
                }
            }
            if (k.kapMesin.Length > 0)
            {
                if (k.kapMesin.EndsWith("02"))
                {
                    MRPartRig.Balok(akar, new Vector3(0f, h * 0.62f, l * 0.28f), new Vector3(w * 0.56f, 0.025f, l * 0.2f), karbon, new Vector3(5f, 0f, 0f));
                    MRPartRig.Balok(akar, new Vector3(0f, h * 0.66f, l * 0.25f), new Vector3(w * 0.24f, 0.06f, l * 0.09f), karbon, new Vector3(5f, 0f, 0f));
                }
                else
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 3; i++)
                            MRPartRig.Balok(akar, new Vector3(s * w * 0.18f, h * 0.625f, l * (0.24f + i * 0.035f)), new Vector3(w * 0.14f, 0.018f, 0.035f), karbon, new Vector3(5f, 0f, 0f));
            }
            if (k.spoiler.Length > 0)
            {
                int tipe = MRKonfigModif.Tingkat(k.spoiler);   // 1 rendah, 2 tinggi, 3 sayap raja
                float y = h * (tipe == 1 ? 0.82f : tipe == 2 ? 1.02f : 1.12f), z = -l * 0.44f, tiang = tipe == 1 ? 0.16f : tipe == 2 ? 0.34f : 0.46f;
                float lebar = w * (tipe == 3 ? 1.04f : 0.86f);
                for (int s = -1; s <= 1; s += 2)
                {
                    MRPartRig.Balok(akar, new Vector3(s * w * 0.28f, y - tiang * 0.5f, z), new Vector3(0.06f, tiang, 0.12f), karbon);
                    if (tipe == 3) MRPartRig.Balok(akar, new Vector3(s * lebar * 0.5f, y, z), new Vector3(0.035f, 0.24f, 0.44f), karbon);
                }
                MRPartRig.Balok(akar, new Vector3(0f, y, z), new Vector3(lebar, 0.05f, tipe == 1 ? 0.28f : 0.36f), cat, new Vector3(-7f, 0f, 0f));
                if (tipe == 3) MRPartRig.Balok(akar, new Vector3(0f, y - 0.11f, z + 0.05f), new Vector3(lebar * 0.96f, 0.03f, 0.2f), karbon, new Vector3(-12f, 0f, 0f));
            }
            if (k.diffuser.Length > 0)
            {
                int sirip = k.diffuser.EndsWith("02") ? 5 : 3;
                MRPartRig.Balok(akar, new Vector3(0f, Y(h * 0.11f), -l * 0.485f), new Vector3(w * 0.66f, 0.03f, 0.2f), karbon, new Vector3(12f, 0f, 0f));
                for (int i = 0; i < sirip; i++)
                    MRPartRig.Balok(akar, new Vector3(w * 0.58f * (i / (float)(sirip - 1) - 0.5f), Y(h * 0.1f), -l * 0.5f),
                        new Vector3(0.022f, sirip == 5 ? 0.12f : 0.08f, 0.2f), karbon);
            }
        }
    }
}
