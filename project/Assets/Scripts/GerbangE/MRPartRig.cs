// =============================================================================
//  Gerbang E (E8 + E10): wujud 3D part visual dan kerusakan di CarRig.
//  Velg/tint bergantung pada nama material model ("Velg", "Kaca").
//  Melepas part membutuhkan rig baru (Bootstrap.mobilKotor).
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public static class MRPartRig
    {
        static readonly Dictionary<string, Material> bahan = new Dictionary<string, Material>();

        // shader sama dengan yang dipakai game (Resources/MRShaders di project utama), cadangan URP Lit
        public static Material Bahan(string nama, Color warna, float metal = 0.3f, float halus = 0.5f, string shader = "MRCar")
        {
            string kunci = nama + warna;
            if (bahan.TryGetValue(kunci, out var m) && m != null) return m;
            var sh = MidnightRush.Graphics.DayLookFix.Load(shader);
            m = new Material(sh != null ? sh : Shader.Find("Universal Render Pipeline/Lit")) { name = nama };
            m.SetColor("_BaseColor", warna);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", halus);
            bahan[kunci] = m;
            return m;
        }

        public static GameObject Akar(Transform induk, string nama)
        {
            var lama = induk.Find(nama);
            if (lama != null) { lama.gameObject.SetActive(false); lama.name = "Buang"; Object.Destroy(lama.gameObject); }
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.layer = induk.gameObject.layer;
            return go;
        }

        public static Transform Balok(Transform induk, Vector3 pos, Vector3 skala, Material m, Vector3 rot = default)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = g.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            g.transform.SetParent(induk, false);
            g.transform.localPosition = pos;
            g.transform.localScale = skala;
            g.transform.localRotation = Quaternion.Euler(rot);
            g.layer = induk.gameObject.layer;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g.transform;
        }

        public static TextMesh Tulisan(Transform induk, string teks, Vector3 pos, float yaw, float ukuran, Color warna)
        {
            var go = new GameObject("Teks");
            go.transform.SetParent(induk, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = induk.gameObject.layer;
            var t = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            t.text = teks; t.color = warna;
            t.fontSize = 64; t.characterSize = ukuran;
            t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
            return t;
        }

        // jenis cat hanya mengubah kilap; warna & tekstur bodi tidak disentuh
        public static void TerapkanJenisCat(CarRig rig, MRKonfigVisualMobil k)
        {
            var cat = rig != null && rig.Look != null ? rig.Look.Paint : null;
            if (cat == null || k == null) return;
            if (k.jenisCat == (int)MRJenisCat.Solid) { cat.SetFloat("_Metallic", 0.02f); cat.SetFloat("_Smoothness", 0.72f); }
            else if (k.jenisCat == (int)MRJenisCat.Matte) { cat.SetFloat("_Metallic", 0.18f); cat.SetFloat("_Smoothness", 0.22f); cat.SetFloat("_ClearCoatMask", 0f); }
            else cat.SetFloat("_Smoothness", 0.90f);
        }

        public static void Terapkan(CarRig rig, MRKonfigVisualMobil k)
        {
            if (rig == null || k == null) return;
            var akar = Akar(rig.transform, "PartE").transform;
            float w = rig.Bounds.size.x, h = rig.Bounds.size.y, l = rig.Bounds.size.z;
            var aksen = Palette.Paints[Mathf.Clamp(k.warnaAksen, 0, Palette.Paints.Length - 1)].col;
            var mAksen = Bahan("PartAksen", aksen, 0.5f, 0.7f);
            var mGelap = Bahan("PartGelap", new Color(0.025f, 0.028f, 0.035f), 0.4f, 0.45f);

            // cat: 0 solid, 1 bawaan metallic, 2 matte
            TerapkanJenisCat(rig, k);

            bool velg = !string.IsNullOrEmpty(k.velg), tint = !string.IsNullOrEmpty(k.tint);
            if (velg || tint)
                foreach (var r in rig.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        if (velg && m.name.StartsWith("Velg"))
                            m.SetColor("_BaseColor", k.velg == "velg_02" ? new Color(0.9f, 0.92f, 0.95f) : new Color(0.85f, 0.62f, 0.18f));
                        if (tint && m.name.StartsWith("Kaca"))
                            m.SetColor("_BaseColor", new Color(0.01f, 0.012f, 0.016f, 0.94f));
                    }

            if (MRBodi.Aktif && !string.IsNullOrEmpty(k.spoiler))
            {
                bool tinggi = k.spoiler == "spoiler_02";
                float y = h * (tinggi ? 1.02f : 0.82f), z = -l * 0.44f, tiang = tinggi ? 0.34f : 0.16f;
                Balok(akar, new Vector3(-w * 0.28f, y - tiang * 0.5f, z), new Vector3(0.07f, tiang, 0.12f), mGelap);
                Balok(akar, new Vector3(w * 0.28f, y - tiang * 0.5f, z), new Vector3(0.07f, tiang, 0.12f), mGelap);
                Balok(akar, new Vector3(0f, y, z), new Vector3(w * 0.86f, 0.055f, tinggi ? 0.36f : 0.28f), mAksen, new Vector3(-7f, 0f, 0f));
            }
            if (MRBodi.Aktif && !string.IsNullOrEmpty(k.bodyKit))
            {
                for (int s = -1; s <= 1; s += 2)
                    Balok(akar, new Vector3(s * w * 0.47f, h * 0.17f, 0f), new Vector3(0.1f, 0.12f, l * 0.5f), mAksen);
                Balok(akar, new Vector3(0f, h * 0.11f, l * 0.49f), new Vector3(w * 0.86f, 0.06f, 0.22f), mGelap);
                Balok(akar, new Vector3(0f, h * 0.14f, -l * 0.49f), new Vector3(w * 0.78f, 0.1f, 0.14f), mGelap);
            }
            if (!string.IsNullOrEmpty(k.neonKolong))
            {
                var c = k.neonKolong == "neon_02" ? Palette.Magenta : Palette.Cyan;
                var m = Res.FxMat("NeonPart", new Color(c.r, c.g, c.b, 0.85f));
                for (int s = -1; s <= 1; s += 2)
                    Balok(akar, new Vector3(s * w * 0.42f, 0.1f, 0f), new Vector3(0.09f, 0.03f, l * 0.68f), m);
                var lg = new GameObject("NeonCahaya");
                lg.transform.SetParent(akar, false);
                lg.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                var cahaya = lg.AddComponent<Light>();
                cahaya.type = LightType.Point; cahaya.color = c; cahaya.intensity = 8f; cahaya.range = 4f;
            }
            if (k.nomorBalap > 0)
                for (int s = -1; s <= 1; s += 2)
                    Tulisan(akar, k.nomorBalap.ToString(), new Vector3(s * (w * 0.5f + 0.02f), h * 0.46f, 0f), -s * 90f, 0.075f, Color.white);
        }

        // ringan = goresan; sedang = + penyok & retak; berat = + part miring & asap (depan)
        public static void Kerusakan(CarRig rig, MRTingkatDamage[] area)
        {
            return;   // fitur kerusakan dimatikan total (perintah Idin 1 Jan 2027)
#pragma warning disable CS0162
            if (rig == null || area == null) return;
            var akar = Akar(rig.transform, "DamageE").transform;
            float w = rig.Bounds.size.x, h = rig.Bounds.size.y, l = rig.Bounds.size.z;
            var gores = Bahan("Gores", new Color(0.55f, 0.56f, 0.58f), 0.8f, 0.3f);
            var penyok = Bahan("Penyok", new Color(0.02f, 0.02f, 0.025f), 0.2f, 0.15f);
            var retak = Bahan("Retak", new Color(0.8f, 0.9f, 0.95f), 0f, 0.8f);
            for (int a = 0; a < 4; a++)
            {
                int tk = (int)area[a];
                if (tk == 0) continue;
                bool samping = a >= 2;
                float tanda = a == (int)MRAreaDamage.Depan || a == (int)MRAreaDamage.Kanan ? 1f : -1f;
                Vector3 muka = samping ? new Vector3(tanda * w * 0.5f, h * 0.42f, 0f) : new Vector3(0f, h * 0.4f, tanda * l * 0.5f);
                Vector3 lebar = samping ? Vector3.forward : Vector3.right;
                for (int i = 0; i < 1 + tk; i++)
                {
                    var p = muka + lebar * (i - tk * 0.5f) * 0.32f + Vector3.up * (i % 2) * 0.09f;
                    Balok(akar, p, samping ? new Vector3(0.015f, 0.018f, 0.5f) : new Vector3(0.5f, 0.018f, 0.015f), gores,
                        samping ? new Vector3(14f + i * 9f, 0f, 0f) : new Vector3(0f, 0f, 14f + i * 9f));
                }
                if (tk >= 2)
                {
                    Balok(akar, muka - Vector3.up * 0.1f, samping ? new Vector3(0.05f, 0.24f, 0.8f) : new Vector3(0.8f, 0.24f, 0.05f), penyok,
                        samping ? new Vector3(9f, 0f, 0f) : new Vector3(0f, 0f, 9f));
                    var kaca = samping ? new Vector3(tanda * w * 0.41f, h * 0.74f, -0.1f) : new Vector3(0f, h * 0.76f, tanda * l * 0.17f);
                    for (int i = 0; i < 4; i++)
                        Balok(akar, kaca, samping ? new Vector3(0.012f, 0.012f, 0.42f) : new Vector3(0.42f, 0.012f, 0.012f), retak,
                            samping ? new Vector3(i * 45f, 0f, 0f) : new Vector3(0f, 0f, i * 45f));
                }
                if (tk >= 3)
                {
                    Balok(akar, muka - Vector3.up * h * 0.22f, samping ? new Vector3(0.09f, 0.14f, l * 0.3f) : new Vector3(w * 0.75f, 0.14f, 0.09f), penyok,
                        samping ? new Vector3(17f, 0f, 0f) : new Vector3(0f, 0f, 13f));
                    if (a == (int)MRAreaDamage.Depan) Asap(akar, new Vector3(0f, h * 0.65f, l * 0.34f));
                }
            }
        }

#pragma warning restore CS0162
        static void Asap(Transform induk, Vector3 pos)
        {
            var go = new GameObject("AsapMesin");
            go.transform.SetParent(induk, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.startLifetime = 1.2f; m.startSpeed = 0.9f; m.startSize = 0.4f; m.maxParticles = 30;
            m.startColor = new Color(0.45f, 0.45f, 0.48f, 0.4f);
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = 14f;
            var s = ps.shape; s.angle = 12f; s.radius = 0.15f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Res.FxMat("AsapMesin", new Color(0.5f, 0.5f, 0.55f, 0.35f), additive: false);
        }
    }

    // serpihan/percikan: pool kecil, umur terbatas, tanpa Rigidbody
    public class MRPecahan : MonoBehaviour
    {
        class Item { public Transform t; public Vector3 v; public float sisa; }
        readonly List<Item> pool = new List<Item>();
        int berikut;

        public void Sembur(Vector3 pos, Vector3 arah, int jumlah, int maks, bool serpihan)
        {
            maks = Mathf.Clamp(maks, 1, 12);
            var m = serpihan ? MRPartRig.Bahan("Serpih", new Color(0.06f, 0.06f, 0.07f)) : MRPartRig.Bahan("Percik", new Color(1f, 0.62f, 0.15f), 0f, 0.9f);
            for (int i = 0; i < Mathf.Min(jumlah, maks); i++)
            {
                if (pool.Count < maks) pool.Add(new Item { t = MRPartRig.Balok(transform, pos, Vector3.one, m) });
                var p = pool[berikut++ % pool.Count];
                p.t.gameObject.SetActive(true);
                p.t.GetComponent<MeshRenderer>().sharedMaterial = m;
                p.t.localScale = Vector3.one * (serpihan ? 0.16f : 0.06f);
                p.t.position = pos;
                p.v = -arah * Random.Range(1f, 4f) + Random.insideUnitSphere * 3f + Vector3.up * Random.Range(1.5f, 4f);
                p.sisa = serpihan ? 1.6f : 0.45f;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var p in pool)
            {
                if (p.sisa <= 0f) continue;
                p.sisa -= dt;
                p.v += Vector3.down * 9.8f * dt;
                var q = p.t.position + p.v * dt;
                if (q.y < 0.05f) { q.y = 0.05f; p.v *= 0.4f; }
                p.t.position = q;
                if (p.sisa <= 0f) p.t.gameObject.SetActive(false);
            }
        }
    }
}
