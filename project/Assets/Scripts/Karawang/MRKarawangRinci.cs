// =============================================================================
//  Midnight Rush - streaming detail Karawang: tata dibangkitkan di thread latar,
//  mesh per sel 250 m dipasang di thread utama (maks. 1 per frame).
//    bangunan  < 340 m (buang > 420 m)
//    properti  < 150 m (buang > 210 m)
//    siluet    < 900 m untuk sel yang belum punya mesh bangunan
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.Karawang
{
    public class MRKarawangRinci : MonoBehaviour
    {
        const float RTata = 450f, RBuangTata = 800f, RBangun = 340f, RBuangBangun = 420f, RDekat = 150f, RBuangDekat = 210f, RJauh = 900f;

        public Vector3 Asal;
        public int SegitigaAktif { get; private set; }

        MRKarawangGraf graf;
        MRKwPengecualian kecuali;
        MRKwLandmark[] landmark;
        Material bahanBangun, bahanProp, bahanKilau;

        class Isi { public GameObject go; public Mesh mesh; public int tri; }
        struct Kunci : IEquatable<Kunci>
        {
            public int i, j, s;
            public bool Equals(Kunci o) => i == o.i && j == o.j && s == o.s;
            public override int GetHashCode() => (i * 397 ^ j) * 31 + s;
        }
        readonly Dictionary<Vector2Int, MRKwTata> tata = new Dictionary<Vector2Int, MRKwTata>();
        readonly Dictionary<Vector2Int, Task<MRKwTata>> antre = new Dictionary<Vector2Int, Task<MRKwTata>>();
        readonly Dictionary<Kunci, Isi> bangun = new Dictionary<Kunci, Isi>();
        readonly Dictionary<Kunci, Isi[]> dekat = new Dictionary<Kunci, Isi[]>();

        struct Blok { public float x, z, w, d, h, sudut; public byte warna; }
        class Jauh { public Isi isi; public int topeng = -1; }
        readonly Dictionary<Vector2Int, Jauh> jauh = new Dictionary<Vector2Int, Jauh>();
        readonly Dictionary<Vector2Int, int> indeksJauh = new Dictionary<Vector2Int, int>();
        byte[] dataJauh;

        readonly List<Vector2Int> buangU = new List<Vector2Int>();
        readonly List<Kunci> buangS = new List<Kunci>();

        public void Siapkan(MRKarawangGraf g, MRKwPengecualian k, MRKwLandmark[] l)
        {
            graf = g; kecuali = k; landmark = l;
            bahanBangun = Bahan("MRShaders/MRKotaRinci", "bangun");
            bahanBangun.SetFloat("_Emis", 1f);
            bahanProp = Bahan("MRShaders/MRKotaRinci", "prop");
            bahanProp.SetFloat("_Cutoff", 0.5f);
            bahanProp.SetFloat("_Cull", (float)CullMode.Off);
            bahanKilau = Bahan("MRShaders/MRKotaKilau", "kilau");

            var ta = Resources.Load<TextAsset>("Karawang/jauh");
            if (ta != null)
            {
                dataJauh = ta.bytes;
                Resources.UnloadAsset(ta);
                int n = BitConverter.ToUInt16(dataJauh, 0), o = 2;
                for (int i = 0; i < n; i++)
                {
                    var key = new Vector2Int(BitConverter.ToInt16(dataJauh, o), BitConverter.ToInt16(dataJauh, o + 2));
                    indeksJauh[key] = o + 4;
                    o += 6 + BitConverter.ToUInt16(dataJauh, o + 4) * 9;
                }
            }
        }

        static Material Bahan(string shader, string tekstur)
        {
            var s = Resources.Load<Shader>(shader);
            if (s == null) throw new InvalidOperationException("Shader " + shader + " tidak ada");
            return new Material(s) { name = "MRKw_" + tekstur, mainTexture = Resources.Load<Texture2D>("Karawang/tex/" + tekstur) };
        }

        public MRKwTata Tata(int i, int j) => tata.TryGetValue(new Vector2Int(i, j), out var t) ? t : null;

        static float Jarak(Vector3 g, float x0, float z0, float sisi)
        {
            float dx = Mathf.Max(x0 - g.x, 0f, g.x - x0 - sisi), dz = Mathf.Max(z0 - g.z, 0f, g.z - z0 - sisi);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // sinkron = true saat start/teleport: semua yang dekat langsung jadi
        public void Perbarui(Vector3 global, bool sinkron = false)
        {
            PerbaruiTata(global, sinkron);
            PerbaruiSel(global, sinkron);
            PerbaruiJauh(global, sinkron);
            SegitigaAktif = 0;
            foreach (var b in bangun.Values) SegitigaAktif += b.tri;
            foreach (var d in dekat.Values) foreach (var x in d) if (x != null) SegitigaAktif += x.tri;
            foreach (var x in jauh.Values) if (x.isi != null) SegitigaAktif += x.isi.tri;
        }

        void PerbaruiTata(Vector3 g, bool sinkron)
        {
            int ci = Mathf.FloorToInt(g.x / 1000f), cj = Mathf.FloorToInt(g.z / 1000f);
            for (int i = ci - 1; i <= ci + 1; i++)
                for (int j = cj - 1; j <= cj + 1; j++)
                {
                    var k = new Vector2Int(i, j);
                    float d = Jarak(g, i * 1000f, j * 1000f, 1000f);
                    if (d > RTata || tata.ContainsKey(k)) continue;
                    bool perluSekarang = sinkron && d < RBangun;
                    if (!antre.TryGetValue(k, out var tugas))
                    {
                        if (antre.Count >= 2 && !perluSekarang) continue;
                        var ta = Resources.Load<TextAsset>($"Karawang/lingkungan/{i}_{j}");
                        byte[] bytes = ta != null ? ta.bytes : null;
                        if (ta != null) Resources.UnloadAsset(ta);
                        var gr = graf; var kc = kecuali; var lm = landmark;
                        int ii = i, jj = j;
                        tugas = Task.Run(() => MRKwBangkit.Buat(MRKwUbinData.Baca(ii, jj, bytes), gr, kc, lm));
                        antre[k] = tugas;
                    }
                    if (perluSekarang) try { tugas.Wait(); } catch (AggregateException) { }
                }
            buangU.Clear();
            foreach (var kv in antre) if (kv.Value.IsCompleted) buangU.Add(kv.Key);
            foreach (var k in buangU)
            {
                var t = antre[k]; antre.Remove(k);
                if (t.IsFaulted) { Debug.LogError("[MR_KARAWANG] tata " + k + ": " + t.Exception); tata[k] = new MRKwTata(new MRKwUbinData { i = k.x, j = k.y }); }
                else tata[k] = t.Result;
            }
            buangU.Clear();
            foreach (var kv in tata) if (Jarak(g, kv.Key.x * 1000f, kv.Key.y * 1000f, 1000f) > RBuangTata) buangU.Add(kv.Key);
            foreach (var k in buangU) tata.Remove(k);
        }

        void PerbaruiSel(Vector3 g, bool sinkron)
        {
            const float S = MRKwTata.Sel;
            buangS.Clear();
            foreach (var kv in bangun) if (Jarak(g, kv.Key.i * 1000f + kv.Key.s % 4 * S, kv.Key.j * 1000f + kv.Key.s / 4 * S, S) > RBuangBangun) buangS.Add(kv.Key);
            foreach (var k in buangS) { Hancurkan(bangun[k]); bangun.Remove(k); }
            buangS.Clear();
            foreach (var kv in dekat) if (Jarak(g, kv.Key.i * 1000f + kv.Key.s % 4 * S, kv.Key.j * 1000f + kv.Key.s / 4 * S, S) > RBuangDekat) buangS.Add(kv.Key);
            foreach (var k in buangS) { foreach (var x in dekat[k]) Hancurkan(x); dekat.Remove(k); }

            int jatah = sinkron ? 999 : 1;
            while (jatah-- > 0)
            {
                // sel terdekat yang belum jadi; properti didahulukan bila sama dekat
                float best = float.MaxValue; Kunci pilih = default; bool detail = false; MRKwTata tp = null;
                foreach (var kv in tata)
                    for (int s = 0; s < 16; s++)
                    {
                        float d = Jarak(g, kv.Key.x * 1000f + s % 4 * S, kv.Key.y * 1000f + s / 4 * S, S);
                        var k = new Kunci { i = kv.Key.x, j = kv.Key.y, s = s };
                        if (d < RDekat && d - 1f < best && !dekat.ContainsKey(k)) { best = d - 1f; pilih = k; detail = true; tp = kv.Value; }
                        if (d < RBangun && d < best && !bangun.ContainsKey(k)) { best = d; pilih = k; detail = false; tp = kv.Value; }
                    }
                if (tp == null) break;
                if (detail)
                {
                    MRKwMesh.SelDekat(tp, pilih.s, out var prop, out var kilau);
                    dekat[pilih] = new[] { Pasang("Prop", prop, bahanProp), Pasang("Kilau", kilau, bahanKilau) };
                }
                else bangun[pilih] = Pasang("Bangun", MRKwMesh.SelBangun(tp, pilih.s), bahanBangun) ?? new Isi();
            }
        }

        void PerbaruiJauh(Vector3 g, bool sinkron)
        {
            if (dataJauh == null) return;
            buangU.Clear();
            foreach (var kv in jauh) if (Jarak(g, kv.Key.x * 1000f, kv.Key.y * 1000f, 1000f) > RJauh + 200f) buangU.Add(kv.Key);
            foreach (var k in buangU) { Hancurkan(jauh[k].isi); jauh.Remove(k); }
            int ci = Mathf.FloorToInt(g.x / 1000f), cj = Mathf.FloorToInt(g.z / 1000f), jatah = sinkron ? 99 : 1;
            for (int i = ci - 2; i <= ci + 2 && jatah > 0; i++)
                for (int j = cj - 2; j <= cj + 2 && jatah > 0; j++)
                {
                    var k = new Vector2Int(i, j);
                    if (!indeksJauh.TryGetValue(k, out int o) || Jarak(g, i * 1000f, j * 1000f, 1000f) > RJauh) continue;
                    int topeng = 0;
                    for (int s = 0; s < 16; s++) if (bangun.ContainsKey(new Kunci { i = i, j = j, s = s })) topeng |= 1 << s;
                    if (!jauh.TryGetValue(k, out var x)) jauh[k] = x = new Jauh();
                    if (x.topeng == topeng) continue;
                    x.topeng = topeng; jatah--;
                    Hancurkan(x.isi);
                    var m = new MRKwMesh { asal = new Vector3(i * 1000f, 0f, j * 1000f) };
                    int n = BitConverter.ToUInt16(dataJauh, o);
                    for (int q = 0, p = o + 2; q < n; q++, p += 9)
                    {
                        float rx = BitConverter.ToInt16(dataJauh, p) / 10f, rz = BitConverter.ToInt16(dataJauh, p + 2) / 10f;
                        int s = Mathf.Clamp((int)(rz / 250f), 0, 3) * 4 + Mathf.Clamp((int)(rx / 250f), 0, 3);
                        if ((topeng & (1 << s)) != 0) continue;
                        float sudut = dataJauh[p + 7] / 256f * Mathf.PI * 2f;
                        m.Blok(i * 1000f + rx, j * 1000f + rz, Mathf.Sin(sudut), Mathf.Cos(sudut), dataJauh[p + 4] / 2f, dataJauh[p + 5] / 2f, dataJauh[p + 6] / 4f, dataJauh[p + 8]);
                    }
                    x.isi = Pasang("Jauh", m, bahanBangun);
                }
        }

        // objek menjadi anak langsung akar dunia agar ikut digeser floating origin
        Isi Pasang(string nama, MRKwMesh m, Material bahan)
        {
            if (m.t.Count == 0) return null;
            var mesh = new Mesh { name = "kw_" + nama };
            if (m.v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(m.v); mesh.SetUVs(0, m.uv); mesh.SetUVs(1, m.uv2); mesh.SetColors(m.warna);
            mesh.SetTriangles(m.t, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var go = new GameObject(nama);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = m.asal - Asal;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = bahan;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return new Isi { go = go, mesh = mesh, tri = m.Segitiga };
        }

        static void Hancurkan(Isi x)
        {
            if (x == null || x.go == null) return;
            Destroy(x.mesh);
            Destroy(x.go);
        }

        public void Bersihkan()
        {
            foreach (var x in bangun.Values) Hancurkan(x);
            foreach (var a in dekat.Values) foreach (var x in a) Hancurkan(x);
            foreach (var x in jauh.Values) Hancurkan(x.isi);
            bangun.Clear(); dekat.Clear(); jauh.Clear(); tata.Clear(); antre.Clear();
            var bahan = new[] { bahanBangun, bahanProp, bahanKilau };
            foreach (var m in bahan)
                if (m != null) { var t = m.mainTexture; Destroy(m); if (t != null) Resources.UnloadAsset(t); }
        }
    }
}
