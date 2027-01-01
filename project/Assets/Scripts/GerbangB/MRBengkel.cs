// =============================================================================
//  Midnight Rush - Gerbang B (B3): bangunan bengkel drive-in Cikampek-Purwakarta.
//  Bangunan PBR prosedural + rolling door + zona cyan + beacon + papan nama.
//  Aturan masuk ada di MRBengkelLogika; penyambungan UI di BootstrapGerbangB.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public enum MRBengkelState { Tertutup, Masuk, Terbuka, Keluar }

    [Serializable]
    public class MRBengkelData
    {
        public string namaBengkel = "BENGKEL MIDNIGHT";
        public float splineS = -1f;          // -1 = pilih otomatis ruas paling lurus
        public string sisi = "kanan";
        public float kecepatanMaksMasuk = 3f, tahanDetikUntukMasuk = 0.5f;
    }

    public class MRBengkel : MonoBehaviour
    {
        public MRBengkelState State = MRBengkelState.Tertutup;
        public readonly MRBengkelLogika Logika = new MRBengkelLogika();
        public MRBengkelData Data { get; private set; }
        public float S { get; private set; }
        public Vector3 Pusat { get; private set; }     // titik di garis tengah jalan
        public Vector3 Maju { get; private set; }      // searah jalan
        public Vector3 Samping { get; private set; }   // menuju bengkel

        const float TinggiPintu = 3.6f, LebarBay = 6.4f;
        readonly List<Transform> bilah = new List<Transform>();
        float buka, targetBuka;

        public static MRBengkel Bangun(Transform induk, Spline spline, Font font)
        {
            var root = new GameObject("MR_Bengkel");
            root.transform.SetParent(induk, false);
            var b = root.AddComponent<MRBengkel>();
            var ta = Resources.Load<TextAsset>("GerbangB/bengkel-kota-neon");
            b.Data = ta != null ? JsonUtility.FromJson<MRBengkelData>(ta.text) : new MRBengkelData();
            b.Logika.KecepatanMaksMasuk = b.Data.kecepatanMaksMasuk;
            b.Logika.TahanDetik = b.Data.tahanDetikUntukMasuk;
            b.S = b.Data.splineS >= 0f ? b.Data.splineS : MRBengkelLogika.PilihTitik(spline.Length,
                s => { spline.SampleAt(s, out _, out _, out float k); return k; });
            spline.SampleAt(b.S, out var p, out var t, out _);
            t.y = 0f; t.Normalize();
            b.Pusat = p;
            b.Maju = t;
            b.Samping = Vector3.Cross(Vector3.up, t).normalized * (b.Data.sisi == "kiri" ? -1f : 1f);
            b.BangunVisual(font);
            Debug.Log($"[MR_BENGKEL] dibangun di s={b.S:0} m sisi={b.Data.sisi}");
            return b;
        }

        // Jelajah Karawang: bengkel di titik mana pun tanpa spline
        public static MRBengkel BangunDi(Transform induk, Vector3 pusat, Vector3 maju, Vector3 samping, Font font)
        {
            var root = new GameObject("MR_Bengkel");
            root.transform.SetParent(induk, false);
            var b = root.AddComponent<MRBengkel>();
            var ta = Resources.Load<TextAsset>("GerbangB/bengkel-kota-neon");
            b.Data = ta != null ? JsonUtility.FromJson<MRBengkelData>(ta.text) : new MRBengkelData();
            b.Logika.KecepatanMaksMasuk = b.Data.kecepatanMaksMasuk;
            b.Logika.TahanDetik = b.Data.tahanDetikUntukMasuk;
            b.Pusat = pusat;
            b.Maju = maju.normalized;
            b.Samping = samping.normalized;
            b.teksturFoto = true;   // mode Jelajah: material foto nyata
            b.BangunVisual(font);
            return b;
        }

        public Vector3 Titik(float ds, float lat) => Pusat + Maju * ds + Samping * lat;

        public void Lokal(Vector3 pos, out float ds, out float lat)
        {
            var d = pos - Pusat;
            ds = Vector3.Dot(d, Maju);
            lat = Vector3.Dot(d, Samping);
        }

        // Bengkel selalu boleh dimasuki (kejaran polisi dibuang).
        public bool BolehMasuk() => true;

        public void BukaPintu(bool ya) => targetBuka = ya ? 1f : 0f;

        void Update()
        {
            buka = Mathf.MoveTowards(buka, targetBuka, Time.deltaTime / 0.7f);
            // bilah naik lalu tergulung di kotak atas pintu
            for (int i = 0; i < bilah.Count; i++)
            {
                float dasar = TinggiPintu / bilah.Count * (i + 0.5f);
                float y = dasar + buka * TinggiPintu;
                bilah[i].gameObject.SetActive(y < TinggiPintu);
                var p = bilah[i].localPosition; p.y = y; bilah[i].localPosition = p;
            }
        }

        // ---------------- visual ----------------
        // ruang lokal: x = sepanjang jalan, y = atas, z = menjauhi jalan (z = lat)
        Transform lokal;

        bool teksturFoto;

        // tempel foto (bata, plester, beton, seng) di atas material PBR bawaan
        Material Foto(Material m, string nama)
        {
            if (!teksturFoto) return m;
            var t = Resources.Load<Texture2D>("Karawang/tex/" + nama);
            if (t == null) return m;
            m.mainTexture = t;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            return m;
        }

        void BangunVisual(Font font)
        {
            lokal = new GameObject("Lokal").transform;
            lokal.SetParent(transform, false);
            lokal.position = Pusat;
            lokal.rotation = Quaternion.LookRotation(Samping, Vector3.up);
            // Tata letak bay simetris terhadap x; hanya tiang penunjuk yang digeser ke arah datang.

            var bata = Foto(Pbr(SurfaceId.FacadeBrick, new Vector2(2f, 1.5f)), "bengkel_bata");
            var plester = Foto(Pbr(SurfaceId.FacadePlaster, new Vector2(2f, 1f)), "bengkel_plester");
            var atap = Foto(Pbr(SurfaceId.RoofTileMetal, new Vector2(4f, 2f)), "bengkel_seng");
            var beton = Foto(Pbr(SurfaceId.ConcreteSidewalk, new Vector2(4f, 2f)), "bengkel_beton");
            var baja = Pbr(SurfaceId.GuardrailSteel, new Vector2(4f, 0.3f));
            var cyan = Res.LitMat("MR_BengkelCyan", new Color(0f, 0.6f, 0.7f), emissive: new Color(0f, 2.6f, 3f));
            var magenta = Res.LitMat("MR_BengkelMagenta", new Color(0.6f, 0.05f, 0.4f), emissive: new Color(2.6f, 0.2f, 1.7f));
            var gelap = Res.LitMat("MR_BengkelPapan", new Color(0.02f, 0.03f, 0.06f), smoothness: 0.6f);
            var zona = Res.FxMat("MR_BengkelZona", new Color(0f, 0.9f, 1f, 0.30f));
            var sinar = Res.FxMat("MR_BengkelBeacon", new Color(0f, 0.9f, 1f, 0.16f));

            float depan = 9f, belakang = 15.5f, tengah = (depan + belakang) * 0.5f, dalam = belakang - depan;
            float setengah = LebarBay * 0.5f;

            // lantai bay + pelataran
            Kotak("Pelataran", new Vector3(0f, 0.02f, 8f), new Vector3(20f, 0.04f, 2.2f), beton);
            Kotak("Lantai", new Vector3(0f, 0.025f, tengah), new Vector3(LebarBay, 0.05f, dalam), beton);
            // dinding
            Kotak("DindingBelakang", new Vector3(0f, 2.3f, belakang), new Vector3(LebarBay + 0.8f, 4.6f, 0.4f), bata);
            foreach (float sisi in new[] { -1f, 1f })
            {
                Kotak("DindingSamping", new Vector3(sisi * (setengah + 0.2f), 2.3f, tengah), new Vector3(0.4f, 4.6f, dalam), bata);
                Kotak("Sayap", new Vector3(sisi * (setengah + 2.4f), 1.8f, depan + 1.6f), new Vector3(4f, 3.6f, 3.2f), plester);
                Kotak("SayapAtap", new Vector3(sisi * (setengah + 2.4f), 3.7f, depan + 1.6f), new Vector3(4.3f, 0.2f, 3.5f), atap);
                Kotak("Jendela", new Vector3(sisi * (setengah + 2.4f), 1.9f, depan - 0.02f), new Vector3(2.6f, 1.2f, 0.06f), gelap);
                Kotak("NeonPintu", new Vector3(sisi * (setengah + 0.05f), 1.85f, depan - 0.08f), new Vector3(0.12f, 3.7f, 0.12f), cyan);
                Kotak("GarisLantai", new Vector3(sisi * 1.75f, 0.06f, 11.6f), new Vector3(0.12f, 0.02f, 4.6f), cyan);
            }
            Kotak("Atap", new Vector3(0f, 4.75f, tengah), new Vector3(LebarBay + 1.2f, 0.3f, dalam + 0.6f), atap);
            Kotak("KotakGulung", new Vector3(0f, TinggiPintu + 0.25f, depan), new Vector3(LebarBay + 0.1f, 0.5f, 0.6f), baja);
            Kotak("NeonAtas", new Vector3(0f, TinggiPintu + 0.02f, depan - 0.32f), new Vector3(LebarBay, 0.1f, 0.1f), magenta);
            Kotak("Papan", new Vector3(0f, 4.9f, depan - 0.15f), new Vector3(LebarBay + 0.6f, 1.2f, 0.25f), gelap);
            Kotak("LampuBay", new Vector3(0f, 4.55f, tengah), new Vector3(2.6f, 0.08f, 0.25f), cyan);

            // rolling door: bilah baja
            for (int i = 0; i < 12; i++)
            {
                float h = TinggiPintu / 12f;
                bilah.Add(Kotak("Bilah" + i, new Vector3(0f, h * (i + 0.5f), depan + 0.05f),
                    new Vector3(LebarBay, h - 0.03f, 0.1f), baja));
            }

            // papan nama terbaca dari jalan (menghadap -z) dan dari arah datang
            Tulisan(font, Data.namaBengkel, new Vector3(0f, 4.9f, depan - 0.3f), Quaternion.identity, 0.09f, new Color(0f, 0.95f, 1f));
            // x lokal bisa searah / berlawanan arah jalan tergantung sisi: taruh tiang di sisi datang
            float arah = Vector3.Dot(lokal.right, Maju) >= 0f ? -1f : 1f;
            var tiang = new Vector3(arah * 10f, 0f, 8.6f);
            Kotak("Tiang", tiang + Vector3.up * 2.6f, new Vector3(0.18f, 5.2f, 0.18f), baja);
            Kotak("PapanArah", tiang + Vector3.up * 5.6f, new Vector3(0.2f, 1f, 3.2f), gelap);
            Tulisan(font, "BENGKEL", tiang + new Vector3(-0.12f, 5.6f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.085f, new Color(1f, 0.3f, 0.75f));
            Tulisan(font, "BENGKEL", tiang + new Vector3(0.12f, 5.6f, 0f), Quaternion.Euler(0f, -90f, 0f), 0.085f, new Color(1f, 0.3f, 0.75f));

            // zona trigger cyan + beacon
            Kotak("ZonaCyan", new Vector3(0f, 0.07f, 10.8f), new Vector3(4.2f, 0.02f, 3.6f), zona);
            foreach (float x in new[] { -2.15f, 2.15f })
                Kotak("TepiZona", new Vector3(x, 0.08f, 10.8f), new Vector3(0.12f, 0.03f, 3.6f), cyan);
            Kotak("TepiZonaDepan", new Vector3(0f, 0.08f, 9f), new Vector3(4.4f, 0.03f, 0.14f), cyan);
            Kotak("Beacon", new Vector3(0f, 18f, tengah), new Vector3(0.7f, 26f, 0.7f), sinar);

            Lampu(new Vector3(0f, 3.9f, tengah), new Color(0.75f, 0.92f, 1f), 9f, 2.2f);
            Lampu(new Vector3(0f, 3.4f, depan - 2f), new Color(0f, 0.85f, 1f), 12f, 2.5f);
        }

        static Material Pbr(SurfaceId id, Vector2 tiling)
        {
            var m = new Material(PbrLibrary.Get(id));
            m.mainTextureScale = tiling;
            if (m.HasProperty("_BumpMap")) m.SetTextureScale("_BumpMap", tiling);
            return m;
        }

        Transform Kotak(string nama, Vector3 pos, Vector3 ukuran, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nama;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(lokal, false);
            go.transform.localPosition = pos;
            go.transform.localScale = ukuran;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return go.transform;
        }

        void Tulisan(Font font, string isi, Vector3 pos, Quaternion rot, float ukuran, Color warna)
        {
            var go = new GameObject("Tulisan");
            go.transform.SetParent(lokal, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var t = go.AddComponent<TextMesh>();
            t.font = font;
            t.text = isi;
            t.fontSize = 72;
            t.characterSize = ukuran;
            t.fontStyle = FontStyle.BoldAndItalic;
            t.anchor = TextAnchor.MiddleCenter;
            t.color = warna;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        void Lampu(Vector3 pos, Color c, float jangkau, float kuat)
        {
            var go = new GameObject("Lampu");
            go.transform.SetParent(lokal, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = jangkau;
            l.intensity = kuat;
            l.shadows = LightShadows.None;
        }
    }
}
