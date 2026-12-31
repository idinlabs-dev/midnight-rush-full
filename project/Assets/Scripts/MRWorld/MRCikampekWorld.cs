// =============================================================================
//  Midnight Rush - MRCikampekWorld: dunia arena Cikampek -> Purwakarta.
//  Prefab detail buatan Blender (World/prefabs.glb.bytes) + tekstur foto PBR.
//  Objek digabung per sektor+material dan di-stream di sekitar kamera supaya
//  memori dan draw call tetap rendah di HP. Log: [MR_CK]
// =============================================================================
using System.Collections.Generic;
using System.Globalization;
using MidnightRush.Arenas;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.World
{
    public class MRCikampekWorld : MonoBehaviour
    {
        const float Sector = 80f;

        [System.Serializable] class MatDef { public string name, d, n, a; public float[] col; public float rough, metal; public bool cut; }
        [System.Serializable] class MatList { public MatDef[] items; }
        struct Inst { public List<MRPart> parts; public Matrix4x4 m; public Quaternion rot; }
        class Batch
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color32> c = new List<Color32>();
            public readonly List<int> t = new List<int>();
        }

        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, Material> sunShadows = new Dictionary<string, Material>();
        readonly Dictionary<Vector2Int, List<Inst>> sectors = new Dictionary<Vector2Int, List<Inst>>();
        readonly Dictionary<Vector2Int, GameObject> active = new Dictionary<Vector2Int, GameObject>();
        readonly List<Vector2Int> drop = new List<Vector2Int>();
        readonly Dictionary<Vector2Int, bool> shaded = new Dictionary<Vector2Int, bool>();
        Material sky;
        Texture2D skyTex;
        Transform staticRoot;
        static Dictionary<string, List<MRPart>> prefabs;

        // permukaan datar di tanah tidak perlu melempar bayangan
        static readonly string[] NoShadow = { "aspal", "jalan", "marka", "marka_kuning", "tanah", "kerikil", "rumput", "lumpur",
            "paving", "beton_gelap", "padi", "ilalang" };

        float ViewRadius => GameSave.Data.quality <= 0 ? 220f : GameSave.Data.quality == 1 ? 270f : 340f;

        static TextAsset Text(string name)
        {
            var t = Resources.Load<TextAsset>(ArenaCikampekPurwakarta.WorldPath + name);
            if (t == null) throw new System.InvalidOperationException("[MR_CK] File hilang: " + name);
            return t;
        }

        static Texture2D Tex(string name) => string.IsNullOrEmpty(name) ? null : Resources.Load<Texture2D>("ArenaCikampek/Tex/" + name);

        public static void Build(GameObject track, Spline spline)
        {
            var go = new GameObject(MRWorld.NodeName);   // nama ini membuat DayLookFix tidak menimpa material
            go.transform.SetParent(track.transform, false);
            go.AddComponent<MRCikampekWorld>().Make(spline);
        }

        void Make(Spline spline)
        {
            float t0 = Time.realtimeSinceStartup;
            var shader = Resources.Load<Shader>("MRShaders/MRCkPbr");
            var shadow = Resources.Load<Shader>("MRShaders/MRCkShadow");
            var skyShader = Resources.Load<Shader>("MRShaders/MRPano");
            var sunShader = Resources.Load<Shader>("MRShaders/MRCkSunShadow");
            skyTex = Tex("langit");
            if (shader == null || shadow == null || skyShader == null || skyTex == null)
                throw new System.InvalidOperationException("[MR_CK] Shader/langit tidak ditemukan");
            skyTex.wrapModeU = TextureWrapMode.Repeat;
            skyTex.wrapModeV = TextureWrapMode.Clamp;
            sky = new Material(skyShader);

            foreach (var d in JsonUtility.FromJson<MatList>(Text("mats").text).items)
            {
                var m = new Material(shader) { name = d.name };
                var baseMap = Tex(d.d); var normal = Tex(d.n); var arm = Tex(d.a);
                if (baseMap != null) m.SetTexture("_BaseMap", baseMap);
                if (normal != null) m.SetTexture("_BumpMap", normal);
                if (arm != null) m.SetTexture("_ArmMap", arm);
                m.SetVector("_Col", new Vector4(Mathf.Pow(d.col[0], 2.2f), Mathf.Pow(d.col[1], 2.2f), Mathf.Pow(d.col[2], 2.2f), 1f));
                m.SetVector("_Params", new Vector4(d.rough, d.metal, normal != null ? 1f : 0f, d.cut ? 1f : 0f));
                materials[d.name] = m;
                if (sunShader != null && GameSave.Data.quality > 0 && System.Array.IndexOf(NoShadow, d.name) < 0)
                {
                    var sm = new Material(sunShader) { name = d.name + "_bayangan" };
                    if (baseMap != null) sm.SetTexture("_BaseMap", baseMap);
                    sm.SetVector("_Params", new Vector4(0f, 0f, 0f, d.cut ? 1f : 0f));
                    sunShadows[d.name] = sm;
                }
            }
            var bay = new Material(shadow) { name = "bayang" };
            bay.SetTexture("_BaseMap", Tex("bayang"));
            materials["bayang"] = bay;

            if (prefabs == null) prefabs = MRGlb.Load(Text("prefabs.glb").bytes);
            ReadLayout();
            staticRoot = new GameObject("Jalan").transform;
            staticRoot.SetParent(transform, false);
            BuildRoad(spline);
            ApplyGlobals();
            spline.SampleAt(ArenaCikampekPurwakarta.Load().start, out var p0, out var fwd, out _);
            Stream(p0 + fwd * 100f, int.MaxValue);
            Debug.Log($"[MR_CK] dunia siap dalam {(Time.realtimeSinceStartup - t0):0.0} s, sektor {sectors.Count}");
        }

        void ReadLayout()
        {
            var inv = CultureInfo.InvariantCulture;
            foreach (var line in Text("layout").text.Split('\n'))
            {
                var f = line.Trim().Split(' ');
                if (f.Length < 6) continue;
                if (!prefabs.TryGetValue(f[0], out var parts)) { Debug.LogWarning("[MR_CK] prefab tidak ada: " + f[0]); continue; }
                var pos = new Vector3(float.Parse(f[1], inv), float.Parse(f[2], inv), float.Parse(f[3], inv));
                var rot = Quaternion.Euler(0f, float.Parse(f[4], inv), 0f);
                float s = float.Parse(f[5], inv);
                var key = new Vector2Int(Mathf.FloorToInt(pos.x / Sector), Mathf.FloorToInt(pos.z / Sector));
                if (!sectors.TryGetValue(key, out var list)) sectors[key] = list = new List<Inst>();
                list.Add(new Inst { parts = parts, m = Matrix4x4.TRS(pos, rot, Vector3.one * s), rot = rot });
            }
        }

        // bangun sektor terdekat yang belum ada (maks "budget" per panggilan), buang yang jauh
        void Stream(Vector3 center, int budget)
        {
            float r = ViewRadius;
            while (budget-- > 0)
            {
                Vector2Int best = default; float bd = r * r; bool found = false;
                foreach (var key in sectors.Keys)
                {
                    if (active.ContainsKey(key)) continue;
                    float dx = (key.x + 0.5f) * Sector - center.x, dz = (key.y + 0.5f) * Sector - center.z;
                    float d = dx * dx + dz * dz;
                    if (d < bd) { bd = d; best = key; found = true; }
                }
                if (!found) break;
                active[best] = BuildSector(best);
            }
            drop.Clear();
            float far = (r + 100f) * (r + 100f);
            foreach (var key in active.Keys)
            {
                float dx = (key.x + 0.5f) * Sector - center.x, dz = (key.y + 0.5f) * Sector - center.z;
                if (dx * dx + dz * dz > far) drop.Add(key);
            }
            foreach (var key in drop)
            {
                var go = active[key];
                foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
                Destroy(go);
                active.Remove(key);
                shaded.Remove(key);
            }
            UpdateShadows(center);
        }

        // bayangan matahari hanya untuk sektor dekat: menghemat draw call dan segitiga
        void UpdateShadows(Vector3 center)
        {
            if (sunShadows.Count == 0) return;
            float near = GameSave.Data.quality >= 2 ? 150f : 95f;
            foreach (var kv in active)
            {
                float dx = (kv.Key.x + 0.5f) * Sector - center.x, dz = (kv.Key.y + 0.5f) * Sector - center.z;
                bool want = dx * dx + dz * dz < near * near;
                if (shaded.TryGetValue(kv.Key, out var now) && now == want) continue;
                shaded[kv.Key] = want;
                foreach (var r in kv.Value.GetComponentsInChildren<MeshRenderer>())
                {
                    var name = r.gameObject.name;
                    if (!sunShadows.TryGetValue(name, out var shade)) continue;
                    r.sharedMaterials = want ? new[] { materials[name], shade } : new[] { materials[name] };
                }
            }
        }

        GameObject BuildSector(Vector2Int key)
        {
            var batches = new Dictionary<string, Batch>();
            foreach (var inst in sectors[key])
                foreach (var part in inst.parts)
                {
                    if (!batches.TryGetValue(part.material, out var b)) batches[part.material] = b = new Batch();
                    int first = b.v.Count;
                    bool foliage = part.material == "daun" || part.material == "semak" || part.material == "pelepah" || part.material == "pisang";
                    for (int i = 0; i < part.v.Length; i++)
                    {
                        var w = inst.m.MultiplyPoint3x4(part.v[i]);
                        b.v.Add(w);
                        b.n.Add(inst.rot * part.n[i]);
                        b.uv.Add(part.uv[i]);
                        byte ao = foliage ? (byte)255 : (byte)(255f * Mathf.Lerp(0.68f, 1f, Mathf.Clamp01(w.y / 1.8f)));
                        b.c.Add(new Color32(ao, ao, ao, 255));
                    }
                    foreach (var t in part.t) b.t.Add(first + t);
                }
            var go = new GameObject($"Sektor_{key.x}_{key.y}");
            go.transform.SetParent(transform, false);
            foreach (var kv in batches) Spawn(go.transform, kv.Key, kv.Value);
            return go;
        }

        void Spawn(Transform parent, string material, Batch b)
        {
            if (b.v.Count == 0 || !materials.TryGetValue(material, out var mat)) return;
            var mesh = new Mesh { name = material };
            if (b.v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(b.v); mesh.SetNormals(b.n); mesh.SetUVs(0, b.uv); mesh.SetColors(b.c);
            mesh.SetTriangles(b.t, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(material);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            // bayangan sektor ditambahkan belakangan oleh UpdateShadows (material ke-2,
            // Unity menggambar ulang submesh terakhir untuk setiap material tambahan)
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ---------------------------------------------------------------- jalan
        // Penampang: aspal, marka, bahu, lalu (kota) selokan + trotoar paving atau (desa) tanah, lalu rumput.
        Dictionary<string, Batch> road;

        void BuildRoad(Spline sp)
        {
            var rt = ArenaCikampekPurwakarta.Load();
            var tiles = new Dictionary<string, float> { { "aspal", 6f }, { "jalan", 6f }, { "tanah", 4f }, { "rumput", 5f }, { "kerikil", 2.5f },
                { "beton", 3f }, { "beton_gelap", 3f }, { "paving", 2.5f }, { "lumpur", 5f }, { "marka", 1.2f }, { "marka_kuning", 1.2f } };
            const float chunk = 96f;
            for (float c0 = rt.visibleFrom; c0 < rt.visibleTo; c0 += chunk)
            {
                float c1 = Mathf.Min(c0 + chunk, rt.visibleTo);
                road = new Dictionary<string, Batch>();
                Strip(sp, tiles, c0, c1, -5.5f, 0f, 5.5f, 0f, "jalan");
                foreach (var x in new[] { -5.25f, 5.1f }) Strip(sp, tiles, c0, c1, x, 0.012f, x + 0.15f, 0.012f, "marka");
                foreach (var x in new[] { -0.17f, 0.05f }) Strip(sp, tiles, c0, c1, x, 0.012f, x + 0.12f, 0.012f, "marka_kuning");
                for (float s = c0; s < c1; s += 9f)
                    foreach (var x in new[] { -2.75f, 2.65f }) Strip(sp, tiles, s, Mathf.Min(s + 3f, c1), x, 0.012f, x + 0.12f, 0.012f, "marka");
                foreach (var z in rt.zones)
                {
                    float a = Mathf.Max(z.from, c0), b = Mathf.Min(z.to, c1);
                    if (a >= b) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        void Band(float x0, float y0, float x1, float y1, string mat)
                        {
                            if (side > 0) Strip(sp, tiles, a, b, x0, y0, x1, y1, mat);
                            else Strip(sp, tiles, a, b, -x1, y1, -x0, y0, mat);
                        }
                        Band(5.5f, 0f, 7f, -0.005f, z.town ? "beton_gelap" : "kerikil");
                        if (z.town)
                        {
                            Band(7f, -0.005f, 7.15f, 0.1f, "beton"); Band(7.15f, 0.1f, 7.2f, -0.35f, "beton_gelap");
                            Band(7.2f, -0.35f, 7.7f, -0.35f, "lumpur"); Band(7.7f, -0.35f, 7.75f, 0.12f, "beton_gelap");
                            Band(7.75f, 0.12f, 10.6f, 0.12f, "paving"); Band(10.6f, 0.12f, 11f, -0.02f, "beton");
                            Band(11f, -0.02f, 70f, -0.02f, "rumput");
                        }
                        else
                        {
                            Band(7f, -0.005f, 9.2f, -0.02f, "tanah");
                            Band(9.2f, -0.02f, 70f, -0.02f, "rumput");
                        }
                    }
                }
                var go = new GameObject("Ruas");
                go.transform.SetParent(staticRoot, false);
                foreach (var kv in road) { Spawn(go.transform, kv.Key, kv.Value); }
            }

            // tanah dasar luas di bawah semuanya
            var min = new Vector3(float.MaxValue, 0, float.MaxValue); var max = -min;
            for (float s = rt.visibleFrom; s < rt.visibleTo; s += 50f)
            {
                sp.SampleAt(s, out var p, out _, out _);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            road = new Dictionary<string, Batch>();
            var g = road["rumput"] = new Batch();
            float x0g = min.x - 700f, x1g = max.x + 700f, z0g = min.z - 700f, z1g = max.z + 700f, y = -0.12f;
            foreach (var p in new[] { new Vector3(x0g, y, z0g), new Vector3(x0g, y, z1g), new Vector3(x1g, y, z1g), new Vector3(x1g, y, z0g) })
                AddVert(g, p, new Vector2(p.x / 5f, p.z / 5f));
            g.t.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            Spawn(staticRoot, "rumput", g);
            road = null;
        }

        static void AddVert(Batch b, Vector3 p, Vector2 uv)
        {
            b.v.Add(p); b.n.Add(Vector3.up); b.uv.Add(uv); b.c.Add(new Color32(255, 255, 255, 255));
        }

        void Strip(Spline sp, Dictionary<string, float> tiles, float s0, float s1, float a, float ya, float b, float yb, string mat)
        {
            if (s1 - s0 < 0.05f) return;
            if (!road.TryGetValue(mat, out var batch)) road[mat] = batch = new Batch();
            int n = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / 3f));
            float tile = tiles[mat], width = new Vector2(b - a, yb - ya).magnitude;
            int first = batch.v.Count;
            for (int i = 0; i <= n; i++)
            {
                float s = Mathf.Lerp(s0, s1, i / (float)n);
                sp.SampleAt(s, out var p, out var t, out _);
                var r = Vector3.Cross(Vector3.up, t).normalized;
                // "jalan" = satu tekstur utuh selebar aspal (11 m) x 22 m panjang
                bool whole = mat == "jalan";
                float v = whole ? s / 22f : s / tile;
                AddVert(batch, p + r * a + Vector3.up * ya, new Vector2(0f, v));
                AddVert(batch, p + r * b + Vector3.up * yb, new Vector2(whole ? 1f : width / tile, v));
            }
            for (int i = 0; i < n; i++)
            {
                int k = first + i * 2;
                batch.t.AddRange(new[] { k, k + 2, k + 3, k, k + 3, k + 1 });
            }
        }

        // ---------------------------------------------------------------- cahaya
        void ApplyGlobals()
        {
            Shader.SetGlobalVector("_MRW_SunDir", new Vector4(0.533f, 0.755f, -0.382f, 0f));   // sama dengan matahari di HDRI
            Shader.SetGlobalVector("_MRW_Sun", new Vector4(2.05f, 1.78f, 1.40f, 0f));
            Shader.SetGlobalVector("_MRW_AmbSky", new Vector4(0.46f, 0.58f, 0.82f, 0f));
            Shader.SetGlobalVector("_MRW_AmbGround", new Vector4(0.30f, 0.26f, 0.19f, 0f));
            Shader.SetGlobalVector("_MRW_Fog", new Vector4(0.36f, 0.46f, 0.60f, 0.0028f));
            Shader.SetGlobalVector("_MRW_Look", new Vector4(1f, 0f, 0f, 0f));
            Shader.SetGlobalTexture("_MRW_SkyTex", skyTex);
        }

        void OnEnable() { if (skyTex != null) ApplyGlobals(); }
        void OnDisable() { Shader.SetGlobalVector("_MRW_Look", Vector4.zero); }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || cam.GetComponent<MRRaceCamera>() == null) return;
            if (RenderSettings.skybox != sky) RenderSettings.skybox = sky;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 1200f;
            ApplyGlobals();
            var f = cam.transform.forward; f.y = 0f;
            Stream(cam.transform.position + f.normalized * 110f, 1);
        }

        void OnDestroy()
        {
            foreach (var f in GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) Destroy(f.sharedMesh);
            foreach (var m in materials.Values) if (m != null) Destroy(m);
            foreach (var m in sunShadows.Values) if (m != null) Destroy(m);
            if (sky != null) Destroy(sky);
        }
    }
}
