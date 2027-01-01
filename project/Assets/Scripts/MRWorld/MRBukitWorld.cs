// =============================================================================
//  Midnight Rush - MRBukitWorld: dunia arena Bukit Halimun.
//  Memuat Resources/ArenaBukit/World/seg_XXX.bytes (mesh dipanggang offline),
//  streaming + 2 tingkat LOD per segmen 120 m. Tanpa collider: batas jalan dan
//  ketinggian mobil mengikuti spline, sama seperti arena lain.
// =============================================================================
using System.Collections.Generic;
using MidnightRush.Arenas;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.World
{
    public class MRBukitWorld : MonoBehaviour
    {
        class Seg
        {
            public Vector3 pusat;
            public int indeks;
            public GameObject akar;
            public GameObject[] lod = new GameObject[2];
            public byte[] data;
        }

        static readonly Color Kabut = new Color(0.66f, 0.72f, 0.72f);
        const float Histeresis = 15f;

        Seg[] segs;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Object> milik = new List<Object>();
        Material[] mats;
        Transform cincin;

        float Radius0 => GameSave.Data.quality <= 0 ? 100f : GameSave.Data.quality == 1 ? 140f : 190f;
        float Radius1 => GameSave.Data.quality <= 0 ? 260f : GameSave.Data.quality == 1 ? 330f : 380f;

        public static void Build(GameObject track, Spline spline)
        {
            var go = new GameObject("MR_World");   // nama sama dgn Cikampek: DayLookFix tidak menimpa material
            go.transform.SetParent(track.transform, false);
            go.AddComponent<MRBukitWorld>().Make(spline);
        }

        void Make(Spline spline)
        {
            float t0 = Time.realtimeSinceStartup;
            var route = ArenaBukitHalimun.Load();
            var shader = Resources.Load<Shader>("ArenaBukit/Shader/MRBukit");
            if (shader == null) throw new System.InvalidOperationException("[MR_BUKIT] shader MRBukit tidak ada");

            mats = new Material[6];
            mats[0] = Bahan(shader, "jalan", "jalan_d", 0f);
            var normal = Resources.Load<Texture2D>("ArenaBukit/Tex/jalan_n");
            if (normal != null) mats[0].SetTexture("_BumpMap", normal);
            mats[0].SetFloat("_Road", 1f);
            mats[1] = Bahan(shader, "tanah", "tanah_d", 0f);
            mats[2] = Bahan(shader, "tebing", "tebing_d", 0f);
            mats[3] = Bahan(shader, "kayu", "kayu_d", 0f);
            mats[4] = Bahan(shader, "daun", "daun_a", 0.42f);
            mats[5] = Bahan(shader, "plang", "plang", 0f);

            var kabut = QualitySettings.activeColorSpace == ColorSpace.Linear ? Kabut.linear : Kabut;
            Shader.SetGlobalVector("_MRB_Fog", new Vector4(kabut.r, kabut.g, kabut.b, 0.0065f));
            Shader.SetGlobalVector("_MRB_SunDir", new Vector4(0.35f, 0.82f, 0.45f, 0f).normalized);

            segs = new Seg[route.segmen.Length];
            for (int i = 0; i < segs.Length; i++)
                segs[i] = new Seg { pusat = route.segmen[i].pusat, indeks = route.segmen[i].indeks };

            BuatCincinBukit(shader);
            Stream(route.Titik(route.startS), int.MaxValue);

            // kamera kejar tidak boleh menembus tanjakan/turunan di belakang mobil
            var r = route; int hint = -1;
            MRRaceCamera.Lantai = p => r.Titik(r.JarakRute(p, ref hint)).y + 1.1f;
            Debug.Log($"[MR_BUKIT] dunia siap dalam {Time.realtimeSinceStartup - t0:0.00} s, segmen {segs.Length}");
        }

        Material Bahan(Shader shader, string nama, string tex, float cutoff)
        {
            var t = Resources.Load<Texture2D>("ArenaBukit/Tex/" + tex);
            if (t == null) throw new System.InvalidOperationException("[MR_BUKIT] tekstur hilang: " + tex);
            var m = new Material(shader) { name = "MR_Bukit_" + nama };
            m.SetTexture("_BaseMap", t);
            m.SetFloat("_Cutoff", cutoff);
            milik.Add(m);
            return m;
        }

        // Punggung bukit jauh berkabut: satu silinder 96 segitiga + tekstur 512x128 buatan kode.
        void BuatCincinBukit(Shader shader)
        {
            const int W = 512, H = 128, N = 48;
            const float R = 420f;
            var px = new Color32[W * H];
            for (int x = 0; x < W; x++)
            {
                float a = x / (float)W * Mathf.PI * 2f;
                float jauh = 0.62f + 0.10f * Mathf.Sin(a * 3f + 1f) + 0.07f * Mathf.Sin(a * 7f) + 0.02f * Mathf.Sin(a * 61f);
                float dekat = 0.44f + 0.09f * Mathf.Sin(a * 5f + 2f) + 0.05f * Mathf.Sin(a * 11f) + 0.025f * Mathf.Abs(Mathf.Sin(a * 97f));
                for (int y = 0; y < H; y++)
                {
                    float v = y / (float)(H - 1);
                    Color c = new Color(0, 0, 0, 0);
                    if (v < jauh) { c = Color.Lerp(Kabut, new Color(0.40f, 0.50f, 0.48f), Mathf.Clamp01((v - 0.25f) * 2f)); c.a = 1f; }
                    if (v < dekat) { c = Color.Lerp(Kabut, new Color(0.24f, 0.36f, 0.28f), Mathf.Clamp01((v - 0.2f) * 2.6f)); c.a = 1f; }
                    px[y * W + x] = c;
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            tex.SetPixels32(px); tex.Apply(false, true);
            milik.Add(tex);

            var v3 = new Vector3[(N + 1) * 2]; var uv = new Vector2[v3.Length]; var tri = new int[N * 6];
            for (int i = 0; i <= N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R);
                v3[i * 2] = d + Vector3.down * 110f; v3[i * 2 + 1] = d + Vector3.up * 70f;
                uv[i * 2] = new Vector2(i / (float)N, 0f); uv[i * 2 + 1] = new Vector2(i / (float)N, 1f);
                if (i == N) continue;
                int k = i * 2, t = i * 6;
                tri[t] = k; tri[t + 1] = k + 1; tri[t + 2] = k + 2; tri[t + 3] = k + 2; tri[t + 4] = k + 1; tri[t + 5] = k + 3;
            }
            var mesh = new Mesh { name = "MR_CincinBukit", vertices = v3, uv = uv, triangles = tri };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            meshes.Add(mesh);
            var m = new Material(shader) { name = "MR_Bukit_cincin", renderQueue = 1990 };
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_Sky", 1f); m.SetFloat("_ZWrite", 0f);
            milik.Add(m);
            cincin = Objek("CincinBukit", transform, mesh, m).transform;
        }

        static GameObject Objek(string nama, Transform induk, Mesh mesh, Material mat)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || segs == null) return;
            if (cam.clearFlags != CameraClearFlags.SolidColor) cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Kabut;
            var p = cam.transform.position;
            if (cincin != null) cincin.position = p;
            Stream(p, 1);   // paling banyak satu mesh baru per frame (hindari tersendat)
        }

        void Stream(Vector3 p, int anggaran)
        {
            float r0 = Radius0, r1 = Radius1;
            foreach (var s in segs)
            {
                float d = Vector3.Distance(p, s.pusat);
                int mau = d <= r0 ? 0 : d <= r1 ? 1 : -1;
                if (s.akar != null)
                {
                    if (d > r1 + Histeresis * 3f) { Bongkar(s); continue; }
                    // histeresis: jangan bolak-balik di garis batas LOD
                    if (mau == 1 && s.lod[0] != null && s.lod[0].activeSelf && d < r0 + Histeresis) mau = 0;
                    if (mau == -1) mau = 1;
                }
                if (mau < 0) continue;
                if (s.lod[mau] == null)
                {
                    if (anggaran <= 0) continue;        // LOD lama tetap tampil sampai yang baru siap
                    anggaran--;
                    Muat(s, mau);
                }
                for (int i = 0; i < 2; i++)
                    if (s.lod[i] != null && s.lod[i].activeSelf != (i == mau)) s.lod[i].SetActive(i == mau);
            }
        }

        void Bongkar(Seg s)
        {
            foreach (var mf in s.akar.GetComponentsInChildren<MeshFilter>(true))
            {
                meshes.Remove(mf.sharedMesh);
                Destroy(mf.sharedMesh);
            }
            Destroy(s.akar);
            s.akar = null; s.lod[0] = s.lod[1] = null; s.data = null;
        }

        // Format: "MRBK", u8 versi, 3f origin, u8 jumlahLOD; per LOD: u8 jumlahSub;
        // per sub: u8 material, u32 nv, u32 ni, nv x (3 i16 cm, 2 i16 uv/512, u8 ao, u8), ni x u16.
        void Muat(Seg s, int lod)
        {
            if (s.data == null)
            {
                var ta = Resources.Load<TextAsset>(ArenaBukitHalimun.WorldPath + "seg_" + s.indeks.ToString("000"));
                if (ta == null) throw new System.InvalidOperationException("[MR_BUKIT] segmen hilang: " + s.indeks);
                s.data = ta.bytes;
                Resources.UnloadAsset(ta);
                if (s.data.Length < 18 || s.data[0] != 'M' || s.data[1] != 'R' || s.data[2] != 'B' || s.data[3] != 'K')
                    throw new System.InvalidOperationException("[MR_BUKIT] segmen rusak: " + s.indeks);
            }
            if (s.akar == null)
            {
                s.akar = new GameObject("Seg" + s.indeks);
                s.akar.transform.SetParent(transform, false);
            }
            var b = s.data;
            var origin = new Vector3(System.BitConverter.ToSingle(b, 5), System.BitConverter.ToSingle(b, 9), System.BitConverter.ToSingle(b, 13));
            int o = 18;
            var akarLod = new GameObject("LOD" + lod);
            akarLod.transform.SetParent(s.akar.transform, false);
            akarLod.transform.localPosition = origin;
            for (int l = 0; l <= lod; l++)
            {
                int subs = b[o++];
                for (int k = 0; k < subs; k++)
                {
                    int mat = b[o];
                    int nv = (int)System.BitConverter.ToUInt32(b, o + 1), ni = (int)System.BitConverter.ToUInt32(b, o + 5);
                    o += 9;
                    if (l < lod) { o += nv * 12 + ni * 2; continue; }
                    var v = new Vector3[nv]; var uv = new Vector2[nv]; var c = new Color32[nv]; var t = new int[ni];
                    for (int i = 0; i < nv; i++, o += 12)
                    {
                        v[i] = new Vector3(System.BitConverter.ToInt16(b, o), System.BitConverter.ToInt16(b, o + 2), System.BitConverter.ToInt16(b, o + 4)) * 0.01f;
                        uv[i] = new Vector2(System.BitConverter.ToInt16(b, o + 6), System.BitConverter.ToInt16(b, o + 8)) / 512f;
                        byte ao = b[o + 10];
                        c[i] = new Color32(ao, ao, ao, 255);
                    }
                    for (int i = 0; i < ni; i++, o += 2) t[i] = System.BitConverter.ToUInt16(b, o);
                    var mesh = new Mesh { name = "bukit_" + s.indeks + "_" + lod + "_" + mat };
                    mesh.vertices = v; mesh.uv = uv; mesh.colors32 = c; mesh.triangles = t;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    meshes.Add(mesh);
                    Objek(mats[mat].name, akarLod.transform, mesh, mats[mat]);
                }
            }
            s.lod[lod] = akarLod;
        }

        void OnDestroy()
        {
            MRRaceCamera.Lantai = null;
            foreach (var m in meshes) if (m != null) Destroy(m);
            foreach (var o in milik) if (o != null) Destroy(o);
            meshes.Clear(); milik.Clear();
        }
    }
}
