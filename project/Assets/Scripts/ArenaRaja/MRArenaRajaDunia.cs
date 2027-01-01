// =============================================================================
//  Midnight Rush - dunia arena Raja (target HP RAM 4 GB).
//  - Satu atlas per arena: objek digabung per sektor 80 m -> maks 2 draw call
//    per sektor (solid + alpha-cut).
//  - Streaming: maks 1 sektor dibangun/ganti LOD per frame; yang jauh dibuang.
//  - LOD0 dekat kamera, LOD1 jauh (dibuat tools/buat_arena_raja.py).
//  - Tanpa collider, tanpa bayangan real-time. Log: [MR_RAJA]
// =============================================================================
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using MidnightRush.Arenas;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.World
{
    public class MRArenaRajaDunia : MonoBehaviour
    {
        const float Sektor = 80f, Ruas = 96f, Maju = 100f;

        class Sub { public Vector3[] v, n; public Vector2[] uv; public int[] t; }
        class Prefab { public readonly Sub[,] lod = new Sub[2, 2]; }   // [lod, 0=solid 1=cut]
        struct Inst { public Prefab p; public Vector3 pos; public Quaternion rot; public float skala; }
        class Aktif { public GameObject go; public int lod; }

        readonly Dictionary<Vector2Int, List<Inst>> sektor = new Dictionary<Vector2Int, List<Inst>>();
        readonly Dictionary<Vector2Int, Aktif> aktif = new Dictionary<Vector2Int, Aktif>();
        readonly List<Vector2Int> buang = new List<Vector2Int>();
        readonly List<GameObject> ruasJalan = new List<GameObject>();
        readonly List<Vector3> pusatRuas = new List<Vector3>();
        readonly Material[] matObjek = new Material[2];
        Material matJalan, matTanah, sky;
        Texture2D langit;
        MRArenaRajaInfo info;

        int Kualitas => Mathf.Clamp(GameSave.Data.quality, 0, 2);
        float RadiusPandang => (Kualitas == 0 ? 190f : Kualitas == 1 ? 240f : 300f) * info.jarakPandang;
        float RadiusDekat => Kualitas == 0 ? 90f : Kualitas == 1 ? 120f : 150f;

        public static void Build(GameObject track, Spline spline, MRArenaRajaInfo info)
        {
            var go = new GameObject("MR_World");   // nama ini membuat DayLookFix tidak menimpa material
            go.transform.SetParent(track.transform, false);
            var d = go.AddComponent<MRArenaRajaDunia>();
            d.info = info;
            d.Buat(spline);
        }

        Texture2D Tex(string nama)
        {
            var t = Resources.Load<Texture2D>(info.folder + nama);
            if (t == null) throw new System.InvalidOperationException("[MR_RAJA] tekstur hilang: " + info.folder + nama);
            return t;
        }

        TextAsset Teks(string nama)
        {
            var t = Resources.Load<TextAsset>(info.folder + nama);
            if (t == null) throw new System.InvalidOperationException("[MR_RAJA] file hilang: " + info.folder + nama);
            return t;
        }

        void Buat(Spline sp)
        {
            float t0 = Time.realtimeSinceStartup;
            var pbr = Resources.Load<Shader>("MRShaders/MRCkPbr");
            var pano = Resources.Load<Shader>("MRShaders/MRPano");
            if (pbr == null || pano == null) throw new System.InvalidOperationException("[MR_RAJA] shader tidak ditemukan");
            var atlas = Tex("atlas");
            atlas.wrapMode = TextureWrapMode.Clamp;
            var jalan = Tex("jalan"); jalan.wrapMode = TextureWrapMode.Repeat;
            var tanah = Tex("tanah"); tanah.wrapMode = TextureWrapMode.Repeat;
            langit = Tex("langit"); langit.wrapModeU = TextureWrapMode.Repeat; langit.wrapModeV = TextureWrapMode.Clamp;

            matObjek[0] = Bahan(pbr, "raja_solid", atlas, 0.85f, false);
            matObjek[1] = Bahan(pbr, "raja_cut", atlas, 0.9f, true);
            var nyala = new Vector4(info.batasNyala, info.kuatNyala, 0f, 0f);
            foreach (var m in matObjek) m.SetVector("_Glow", nyala);
            matJalan = Bahan(pbr, "raja_jalan", jalan, info.kilapJalan, false);
            matTanah = Bahan(pbr, "raja_tanah", tanah, 0.95f, false);
            // detail permukaan timbul (normal map foto) + genangan mengkilap (peta kekasaran)
            PasangNormal(matJalan, "jalan_n");
            PasangNormal(matTanah, "tanah_n");
            var arm = Resources.Load<Texture2D>(info.folder + "jalan_arm");   // hanya arena basah
            if (arm != null) { arm.wrapMode = TextureWrapMode.Repeat; matJalan.SetTexture("_ArmMap", arm); }
            sky = new Material(pano);

            BacaLayout(BacaPrefab(Teks("prefabs").bytes), Teks("layout").text);
            BuatJalan(sp);
            Terapkan();
            sp.SampleAt(MRArenaRajaRute.Muat(info).startS, out var p0, out var maju, out _);
            Stream(p0, p0 + maju * Maju, int.MaxValue);
            Debug.Log($"[MR_RAJA] {info.key} siap dalam {Time.realtimeSinceStartup - t0:0.00} s, sektor {sektor.Count}");
        }

        void PasangNormal(Material m, string nama)
        {
            var n = Resources.Load<Texture2D>(info.folder + nama);
            if (n == null) return;   // arena tanpa normal map (#10) tetap bisa dimuat
            n.wrapMode = TextureWrapMode.Repeat;
            m.SetTexture("_BumpMap", n);
            var p = m.GetVector("_Params"); p.z = 1f; m.SetVector("_Params", p);
        }

        static Material Bahan(Shader s, string nama, Texture t, float kasar, bool cut)
        {
            var m = new Material(s) { name = nama };
            m.SetTexture("_BaseMap", t);
            m.SetVector("_Col", Vector4.one);
            m.SetVector("_Params", new Vector4(kasar, 0f, 0f, cut ? 1f : 0f));
            return m;
        }

        // ---------------------------------------------------------------- data
        static Dictionary<string, Prefab> BacaPrefab(byte[] data)
        {
            var hasil = new Dictionary<string, Prefab>();
            using (var r = new BinaryReader(new MemoryStream(data)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "MRR1") throw new System.InvalidOperationException("[MR_RAJA] prefabs rusak");
                int n = r.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    string nama = Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
                    var p = new Prefab();
                    for (int l = 0; l < 2; l++)
                        for (int j = 0; j < 2; j++)
                        {
                            int nv = r.ReadUInt16(), ni = r.ReadUInt16();
                            var s = p.lod[l, j] = new Sub { v = new Vector3[nv], n = new Vector3[nv], uv = new Vector2[nv], t = new int[ni] };
                            for (int k = 0; k < nv; k++)
                            {
                                s.v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                                s.n[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                                s.uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                            }
                            for (int k = 0; k < ni; k++) s.t[k] = r.ReadUInt16();
                        }
                    hasil[nama] = p;
                }
            }
            return hasil;
        }

        void BacaLayout(Dictionary<string, Prefab> prefab, string teks)
        {
            var inv = CultureInfo.InvariantCulture;
            foreach (var baris in teks.Split('\n'))
            {
                var f = baris.Trim().Split(' ');
                if (f.Length < 6) continue;
                if (!prefab.TryGetValue(f[0], out var p)) { Debug.LogWarning("[MR_RAJA] prefab tidak ada: " + f[0]); continue; }
                var pos = new Vector3(float.Parse(f[1], inv), float.Parse(f[2], inv), float.Parse(f[3], inv));
                var key = new Vector2Int(Mathf.FloorToInt(pos.x / Sektor), Mathf.FloorToInt(pos.z / Sektor));
                if (!sektor.TryGetValue(key, out var list)) sektor[key] = list = new List<Inst>();
                list.Add(new Inst { p = p, pos = pos, rot = Quaternion.Euler(0f, float.Parse(f[4], inv), 0f), skala = float.Parse(f[5], inv) });
            }
        }

        // ---------------------------------------------------------------- jalan
        void BuatJalan(Spline sp)
        {
            float e = info.setengahLebar + info.bahu;
            var min = new Vector3(float.MaxValue, 0f, float.MaxValue); var max = -min;
            for (float c0 = 0f; c0 < sp.Length - 1f; c0 += Ruas)
            {
                float c1 = Mathf.Min(c0 + Ruas, sp.Length);
                int n = Mathf.Max(1, Mathf.CeilToInt((c1 - c0) / 4f));
                var v = new Vector3[(n + 1) * 2]; var nrm = new Vector3[v.Length]; var uv = new Vector2[v.Length];
                var t = new int[n * 6];
                // tekstur jalan = 20 m; v dimulai dari kelipatan utuh supaya presisi UV terjaga
                float v0 = Mathf.Floor(c0 / 20f);
                for (int i = 0; i <= n; i++)
                {
                    float s = Mathf.Lerp(c0, c1, i / (float)n);
                    sp.SampleAt(s, out var p, out var arah, out _);
                    var kanan = Vector3.Cross(Vector3.up, arah).normalized;
                    v[i * 2] = p - kanan * e; v[i * 2 + 1] = p + kanan * e;
                    nrm[i * 2] = nrm[i * 2 + 1] = Vector3.up;
                    uv[i * 2] = new Vector2(0f, s / 20f - v0); uv[i * 2 + 1] = new Vector2(1f, s / 20f - v0);
                    min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                }
                for (int i = 0; i < n; i++)
                {
                    int k = i * 2, o = i * 6;
                    t[o] = k; t[o + 1] = k + 2; t[o + 2] = k + 3; t[o + 3] = k; t[o + 4] = k + 3; t[o + 5] = k + 1;
                }
                ruasJalan.Add(Jadikan(transform, "Ruas", matJalan, v, nrm, uv, null, t));
                sp.SampleAt((c0 + c1) * 0.5f, out var tengah, out _, out _);
                pusatRuas.Add(tengah);
            }
            float x0 = min.x - 700f, x1 = max.x + 700f, z0 = min.z - 700f, z1 = max.z + 700f, y = -0.12f;
            var g = new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) };
            var guv = new Vector2[4];
            for (int i = 0; i < 4; i++) guv[i] = new Vector2((g[i].x - x0) / 8f, (g[i].z - z0) / 8f);
            Jadikan(transform, "Tanah", matTanah, g, new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, guv, null, new[] { 0, 1, 2, 0, 2, 3 });
        }

        static GameObject Jadikan(Transform induk, string nama, Material mat, Vector3[] v, Vector3[] n, Vector2[] uv, Color32[] c, int[] t)
        {
            if (c == null) { c = new Color32[v.Length]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255); }
            var mesh = new Mesh { name = nama };
            if (v.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.colors32 = c; mesh.triangles = t;
            mesh.RecalculateBounds();
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // ---------------------------------------------------------------- sektor
        GameObject BangunSektor(Vector2Int key, int lod)
        {
            var go = new GameObject($"Sektor_{key.x}_{key.y}_L{lod}");
            go.transform.SetParent(transform, false);
            for (int j = 0; j < 2; j++)
            {
                int nv = 0, ni = 0;
                foreach (var it in sektor[key]) { nv += it.p.lod[lod, j].v.Length; ni += it.p.lod[lod, j].t.Length; }
                if (ni == 0) continue;
                var v = new Vector3[nv]; var n = new Vector3[nv]; var uv = new Vector2[nv]; var c = new Color32[nv]; var t = new int[ni];
                int iv = 0, it2 = 0;
                foreach (var it in sektor[key])
                {
                    var s = it.p.lod[lod, j];
                    for (int k = 0; k < s.v.Length; k++)
                    {
                        var w = it.pos + it.rot * (s.v[k] * it.skala);
                        v[iv + k] = w; n[iv + k] = it.rot * s.n[k]; uv[iv + k] = s.uv[k];
                        byte ao = j == 1 ? (byte)255 : (byte)(255f * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(w.y / 1.8f)));
                        c[iv + k] = new Color32(ao, ao, ao, 255);
                    }
                    foreach (var idx in s.t) t[it2++] = iv + idx;
                    iv += s.v.Length;
                }
                Jadikan(go.transform, j == 0 ? "Solid" : "Cut", matObjek[j], v, n, uv, c, t);
            }
            return go;
        }

        static float JarakDatar(Vector2Int key, Vector3 p)
        {
            float dx = (key.x + 0.5f) * Sektor - p.x, dz = (key.y + 0.5f) * Sektor - p.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static void Hancurkan(GameObject go)
        {
            foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
            Destroy(go);
        }

        // pusat = pusat streaming (di depan kamera); budget = maks sektor dibangun per panggilan
        void Stream(Vector3 kamera, Vector3 pusat, int budget)
        {
            float R = RadiusPandang, D = RadiusDekat;
            while (budget-- > 0)
            {
                Vector2Int pilih = default; float terdekat = float.MaxValue; int lodPilih = 0; bool ada = false;
                foreach (var key in sektor.Keys)
                {
                    if (JarakDatar(key, pusat) >= R) continue;
                    float d = JarakDatar(key, kamera);
                    bool punya = aktif.TryGetValue(key, out var a);
                    int mau = d < D ? 0 : 1;
                    if (punya && (mau == a.lod || (mau == 1 && d < D + 20f))) continue;   // histeresis LOD
                    if (d < terdekat) { terdekat = d; pilih = key; lodPilih = mau; ada = true; }
                }
                if (!ada) break;
                if (aktif.TryGetValue(pilih, out var lama)) Hancurkan(lama.go);
                aktif[pilih] = new Aktif { go = BangunSektor(pilih, lodPilih), lod = lodPilih };
            }
            buang.Clear();
            foreach (var key in aktif.Keys) if (JarakDatar(key, pusat) > R + 80f) buang.Add(key);
            foreach (var key in buang) { Hancurkan(aktif[key].go); aktif.Remove(key); }
            for (int i = 0; i < ruasJalan.Count; i++)
            {
                bool tampil = (pusatRuas[i] - pusat).sqrMagnitude < (R + 60f) * (R + 60f);
                if (ruasJalan[i].activeSelf != tampil) ruasJalan[i].SetActive(tampil);
            }
        }

        // ---------------------------------------------------------------- cahaya
        static Vector4 V(float[] a, float w = 0f) => new Vector4(a[0], a[1], a[2], w);

        void Terapkan()
        {
            var arah = new Vector3(info.arahMatahari[0], info.arahMatahari[1], info.arahMatahari[2]).normalized;
            Shader.SetGlobalVector("_MRW_SunDir", arah);
            Shader.SetGlobalVector("_MRW_Sun", V(info.matahari));
            Shader.SetGlobalVector("_MRW_AmbSky", V(info.ambLangit));
            Shader.SetGlobalVector("_MRW_AmbGround", V(info.ambTanah));
            Shader.SetGlobalVector("_MRW_Fog", V(info.kabut, info.kabutRapat));
            Shader.SetGlobalVector("_MRW_Look", new Vector4(1f, 0f, 0f, 0f));
            Shader.SetGlobalVector("_MRW_Haze", Vector4.zero);
            Shader.SetGlobalTexture("_MRW_SkyTex", langit);
        }

        void OnEnable() { if (langit != null) Terapkan(); }
        void OnDisable() { Shader.SetGlobalVector("_MRW_Look", Vector4.zero); }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || cam.GetComponent<MRRaceCamera>() == null) return;
            if (RenderSettings.skybox != sky) RenderSettings.skybox = sky;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 1200f;
            Terapkan();
            var f = cam.transform.forward; f.y = 0f;
            Stream(cam.transform.position, cam.transform.position + f.normalized * Maju, 1);
        }

        void OnDestroy()
        {
            foreach (var f in GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Destroy(f.sharedMesh);
            foreach (var m in new[] { matObjek[0], matObjek[1], matJalan, matTanah, sky }) if (m != null) Destroy(m);
        }
    }
}
