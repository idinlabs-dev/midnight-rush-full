// =============================================================================
//  Midnight Rush - JELAJAH KARAWANG: streaming distrik per ubin 1 km + siluet LOD.
//  Hanya ubin dekat pemain yang dimuat; sisanya dihancurkan (target RAM 4 GB).
// =============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.Karawang
{
    public class MRKarawangDunia : MonoBehaviour
    {
        public const float Ubin = 1000f;
        public const float RadiusMuat = 450f, RadiusBuang = 650f, RadiusSiluet = 1100f;
        static readonly string[] NamaTekstur = { "aspal2", "aspal1", "aspal", "trotoar", "kota", "papan", "pohon", "sawah", "tanah", "industri", "air", "rel" };

        public Vector3 Asal;                 // koordinat global dari titik (0,0,0) Unity
        public int UbinAktif => aktif.Count;
        public int SegitigaAktif { get; private set; }

        class Data { public GameObject go; public int tri; public readonly List<Mesh> mesh = new List<Mesh>(); }
        readonly Dictionary<Vector2Int, Data> aktif = new Dictionary<Vector2Int, Data>();
        readonly Dictionary<Vector2Int, Data> siluet = new Dictionary<Vector2Int, Data>();
        readonly Dictionary<Vector2Int, int> indeksSiluet = new Dictionary<Vector2Int, int>();
        readonly HashSet<Vector2Int> kosong = new HashSet<Vector2Int>();
        readonly List<Vector2Int> buang = new List<Vector2Int>();
        byte[] dataSiluet;
        Material[] bahan, bahanSiluet;

        public void Siapkan()
        {
            var shader = Resources.Load<Shader>("MRShaders/MRKota");
            if (shader == null) throw new System.InvalidOperationException("Shader MRShaders/MRKota tidak ada");
            bahan = new Material[NamaTekstur.Length];
            for (int i = 0; i < bahan.Length; i++)
            {
                var m = new Material(shader) { name = "MRKw_" + NamaTekstur[i] };
                m.mainTexture = Resources.Load<Texture2D>("Karawang/tex/" + NamaTekstur[i]);
                if (NamaTekstur[i] == "pohon") { m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_Cull", (float)CullMode.Off); }
                if (NamaTekstur[i] == "kota" || NamaTekstur[i] == "papan") m.SetFloat("_Emis", 1f);
                if (NamaTekstur[i] == "papan" || NamaTekstur[i] == "trotoar") m.SetFloat("_Cull", (float)CullMode.Off);
                bahan[i] = m;
            }
            var dinding = new Material(shader) { name = "MRKw_siluet" };
            dinding.mainTexture = bahan[4].mainTexture;
            bahanSiluet = new[] { bahan[2], dinding, dinding };

            var ta = Resources.Load<TextAsset>("Karawang/siluet");
            dataSiluet = ta.bytes;
            Resources.UnloadAsset(ta);
            int o = 2, n = dataSiluet[0] | dataSiluet[1] << 8;
            for (int i = 0; i < n; i++)
            {
                var k = new Vector2Int(S16(dataSiluet, o), S16(dataSiluet, o + 2));
                indeksSiluet[k] = o + 4;
                o += 6 + (ushort)S16(dataSiluet, o + 4) * 25;
            }
        }

        static short S16(byte[] b, int o) => (short)(b[o] | b[o + 1] << 8);

        public static float JarakKeUbin(Vector3 global, Vector2Int k)
        {
            float dx = Mathf.Max(k.x * Ubin - global.x, 0f, global.x - (k.x + 1) * Ubin);
            float dz = Mathf.Max(k.y * Ubin - global.z, 0f, global.z - (k.y + 1) * Ubin);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // maks = jumlah ubin penuh yang dimuat per panggilan (1 saat jalan, banyak saat start/teleport)
        public void Perbarui(Vector3 global, int maks = 1)
        {
            buang.Clear();
            foreach (var kv in aktif) if (JarakKeUbin(global, kv.Key) > RadiusBuang) buang.Add(kv.Key);
            foreach (var k in buang) { Hancurkan(aktif[k]); aktif.Remove(k); }
            buang.Clear();
            foreach (var kv in siluet) if (JarakKeUbin(global, kv.Key) > RadiusSiluet + 150f) buang.Add(kv.Key);
            foreach (var k in buang) { Hancurkan(siluet[k]); siluet.Remove(k); }

            int ci = Mathf.FloorToInt(global.x / Ubin), cj = Mathf.FloorToInt(global.z / Ubin);
            int dimuat = 0, siluetBaru = 0;
            for (int i = ci - 2; i <= ci + 2; i++)
                for (int j = cj - 2; j <= cj + 2; j++)
                {
                    var k = new Vector2Int(i, j);
                    float d = JarakKeUbin(global, k);
                    if (d < RadiusMuat && dimuat < maks && !aktif.ContainsKey(k) && !kosong.Contains(k))
                    {
                        var u = Muat(k);
                        if (u == null) kosong.Add(k); else { aktif[k] = u; dimuat++; }
                    }
                    bool perlu = d < RadiusSiluet && !aktif.ContainsKey(k);
                    if (perlu && !siluet.ContainsKey(k) && siluetBaru < maks && indeksSiluet.ContainsKey(k)) { siluet[k] = MuatSiluet(k); siluetBaru++; }
                }
            foreach (var kv in siluet) kv.Value.go.SetActive(!aktif.ContainsKey(kv.Key));
            SegitigaAktif = 0;
            foreach (var u in aktif.Values) SegitigaAktif += u.tri;
            foreach (var u in siluet.Values) if (u.go.activeSelf) SegitigaAktif += u.tri;
        }

        Data BuatGo(string nama, Vector2Int k)
        {
            var d = new Data { go = new GameObject(nama) };
            d.go.transform.SetParent(transform, false);
            d.go.transform.localPosition = new Vector3(k.x * Ubin, 0f, k.y * Ubin) - Asal;
            return d;
        }

        void Pasang(Data d, Mesh mesh, Material[] mats)
        {
            var go = new GameObject("m");
            go.transform.SetParent(d.go.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            d.mesh.Add(mesh);
        }

        Data Muat(Vector2Int k)
        {
            var ta = Resources.Load<TextAsset>($"Karawang/ubin/{k.x}_{k.y}");
            if (ta == null) return null;
            var d = BuatGo($"Ubin_{k.x}_{k.y}", k);
            using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                r.ReadBytes(4);
                int n = r.ReadByte();
                for (int m = 0; m < n; m++)
                {
                    int mat = r.ReadByte(), nv = r.ReadUInt16(), ni = (int)r.ReadUInt32();
                    var v = new Vector3[nv]; var uv = new Vector2[nv]; var teduh = new Vector2[nv];
                    for (int i = 0; i < nv; i++)
                    {
                        v[i] = new Vector3(r.ReadInt16() / 20f, r.ReadInt16() / 20f, r.ReadInt16() / 20f);
                        uv[i] = new Vector2(r.ReadInt16() / 2048f, r.ReadInt16() / 2048f);
                        teduh[i] = new Vector2(r.ReadInt16() / 1000f, 0f);
                    }
                    var t = new int[ni];
                    for (int i = 0; i < ni; i++) t[i] = r.ReadUInt16();
                    var mesh = new Mesh { name = "kw" };
                    mesh.vertices = v; mesh.uv = uv; mesh.uv2 = teduh; mesh.triangles = t;
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);   // salinan CPU dilepas, hemat RAM
                    Pasang(d, mesh, new[] { bahan[mat] });
                    d.tri += ni / 3;
                }
            }
            Resources.UnloadAsset(ta);
            return d;
        }

        Data MuatSiluet(Vector2Int k)
        {
            var d = BuatGo($"Siluet_{k.x}_{k.y}", k);
            int o = indeksSiluet[k], n = (ushort)S16(dataSiluet, o);
            o += 2;
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var teduh = new Vector2[n * 4];
            var tri = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int q = 0; q < n; q++, o += 25)
            {
                int jenis = dataSiluet[o + 24], b = q * 4;
                for (int i = 0; i < 4; i++)
                {
                    v[b + i] = new Vector3(S16(dataSiluet, o + i * 6), S16(dataSiluet, o + i * 6 + 2), S16(dataSiluet, o + i * 6 + 4)) / 10f;
                    // sel atlas "dinding gelap" (3,2) atau "atap dak" (2,3)
                    uv[b + i] = jenis == 1 ? new Vector2(0.87f, 0.37f) : jenis == 2 ? new Vector2(0.62f, 0.12f) : new Vector2(i == 0 || i == 1 ? 0.3f : 0.7f, i == 1 || i == 2 ? 1f : 0f);
                    teduh[b + i] = new Vector2(jenis == 1 ? 0.7f : 0.9f, 0f);
                }
                tri[jenis].AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var mesh = new Mesh { name = "kw_siluet" };
            mesh.vertices = v; mesh.uv = uv; mesh.uv2 = teduh; mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(tri[i], i);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            Pasang(d, mesh, bahanSiluet);
            d.tri = n * 2;
            return d;
        }

        static void Hancurkan(Data d)
        {
            foreach (var m in d.mesh) Destroy(m);
            Destroy(d.go);
        }

        // dipanggil sebelum akar dunia dihancurkan: mesh runtime tidak ikut terhapus otomatis
        public void Bersihkan()
        {
            foreach (var d in aktif.Values) Hancurkan(d);
            foreach (var d in siluet.Values) Hancurkan(d);
            aktif.Clear(); siluet.Clear(); kosong.Clear();
            if (bahan == null) return;
            var tekstur = new List<Texture>();
            foreach (var m in bahan) { tekstur.Add(m.mainTexture); Destroy(m); }
            Destroy(bahanSiluet[1]);
            foreach (var t in tekstur) if (t != null) Resources.UnloadAsset(t);
            bahan = null;
        }
    }
}
