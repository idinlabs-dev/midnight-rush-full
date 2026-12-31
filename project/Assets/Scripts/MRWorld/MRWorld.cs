// =============================================================================
//  Midnight Rush v0.5 - MRWorld: dunia balap dari model GLB (dibuat di Blender)
//  dengan tekstur foto. Menggantikan seluruh dekor prosedural lama.
//  Data: Resources/MRWorld/{prefabs,arenaN}.glb.bytes, layoutN.txt, mats/light.json
//  Log: [MR_WORLD]
// =============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.World
{
    public partial class MRWorld : MonoBehaviour
    {
        public const string NodeName = "MR_World";

        [Serializable] public class MatDef { public string name, d, n; public float rough, metal; public float[] col, emis; public bool et, cut, water; }
        [Serializable] public class LightDef { public float[] sunDir, sun, ambSky, ambGround, fog; public float fogDensity, skyExp, skyRot, night, emis; }
        [Serializable] class MatList { public MatDef[] items; }
        [Serializable] class LightList { public LightDef[] items; }

        LightDef light;
        Vector4 haze;   // Day 2: warna kabut di cakrawala langit
        Material sky;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly List<Mesh> owned = new List<Mesh>();
        static Dictionary<string, List<MRPart>> prefabs;

        static TextAsset Text(string name)
        {
            var t = Resources.Load<TextAsset>("MRWorld/" + name);
            if (t == null) throw new InvalidOperationException("[MR_WORLD] File hilang: Resources/MRWorld/" + name);
            return t;
        }

        static Vector4 V(float[] a, float w = 0f) => new Vector4(a[0], a[1], a[2], w);

        public static bool Has(GameObject track) => track != null && track.transform.Find(NodeName) != null;

        // Matikan visual lama (objek tetap ada supaya data/logikanya tidak rusak).
        public static void HideOld(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            foreach (var l in root.GetComponentsInChildren<Light>(true)) l.enabled = false;
        }

        public static void Build(GameObject track, int arena)
        {
            var go = new GameObject(NodeName);
            go.transform.SetParent(track.transform, false);
            go.AddComponent<MRWorld>().Make(arena);
        }

        void Make(int arena)
        {
            if (TryMakeReal(arena)) return;   // Kota Neon & Jalan Tol: dunia detail bertekstur foto
            float t0 = Time.realtimeSinceStartup;
            light = JsonUtility.FromJson<LightList>(Text("light").text).items[arena];
            haze = ArenaAtmosphere.Tune(arena, light);
            var shader = Resources.Load<Shader>("MRShaders/MRPbr");
            var skyShader = Resources.Load<Shader>("MRShaders/MRPano");
            var skyTex = Resources.Load<Texture2D>("MRWorld/Tex/sky" + arena);
            if (shader == null || skyShader == null || skyTex == null) throw new InvalidOperationException("[MR_WORLD] Shader/langit tidak ditemukan");
            skyTex.wrapModeU = TextureWrapMode.Repeat;
            skyTex.wrapModeV = TextureWrapMode.Clamp;
            sky = new Material(skyShader);

            foreach (var m in JsonUtility.FromJson<MatList>(Text("mats").text).items)
            {
                var mat = new Material(shader) { name = m.name };
                if (!string.IsNullOrEmpty(m.d)) mat.SetTexture("_BaseMap", Resources.Load<Texture2D>("MRWorld/Tex/" + m.d));
                if (!string.IsNullOrEmpty(m.n)) mat.SetTexture("_BumpMap", Resources.Load<Texture2D>("MRWorld/Tex/" + m.n));
                mat.SetVector("_Col", new Vector4(Mathf.Pow(m.col[0], 2.2f), Mathf.Pow(m.col[1], 2.2f), Mathf.Pow(m.col[2], 2.2f), 1f));
                mat.SetVector("_Emis", V(m.emis));
                float normal = string.IsNullOrEmpty(m.n) ? 0f : m.name == "asphaltWet" ? 0.25f : 1f;
                mat.SetVector("_Params", new Vector4(m.rough, m.metal, m.et ? 1f : 0f, normal));
                mat.SetVector("_Flags", new Vector4(m.cut ? 1f : 0f, m.name == "asphaltWet" ? 1f : 0f, m.water ? 1f : 0f, 0f));
                materials[m.name] = mat;
            }
            ApplyGlobals(skyTex);

            if (prefabs == null) prefabs = MRGlb.Load(Text("prefabs.glb").bytes);
            var unique = MRGlb.Load(Text("arena" + arena + ".glb").bytes);
            foreach (var kv in unique)
                foreach (var part in kv.Value)
                    Spawn(kv.Key + "_" + part.material, part.material, part.v, part.n, part.uv, null, part.t);
            Instances(arena);
            if (arena == 0) Poster();
            gameObject.AddComponent<MidnightRush.Graphics.CarLights>();   // lampu mobil + pantulannya
            Debug.Log($"[MR_WORLD] arena {arena} siap dalam {(Time.realtimeSinceStartup - t0):0.0} s");
        }

        class Batch
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color32> c = new List<Color32>();
            public readonly List<int> t = new List<int>();
        }

        // gabungkan semua instan per (sektor, material) supaya draw call rendah dan tetap bisa di-cull
        void Instances(int arena)
        {
            var batches = new Dictionary<string, Batch>();
            var inv = CultureInfo.InvariantCulture;
            foreach (var line in Text("layout" + arena).text.Split('\n'))
            {
                var f = line.Trim().Split(' ');
                if (f.Length < 7) continue;
                List<MRPart> parts;
                if (!prefabs.TryGetValue(f[0], out parts)) { Debug.LogWarning("[MR_WORLD] prefab tidak ada: " + f[0]); continue; }
                var pos = new Vector3(float.Parse(f[2], inv), float.Parse(f[3], inv), float.Parse(f[4], inv));
                var rot = Quaternion.Euler(0f, float.Parse(f[5], inv), 0f);
                float scale = float.Parse(f[6], inv);
                foreach (var p in parts)
                {
                    string key = f[1] + "|" + p.material;
                    Batch b;
                    if (!batches.TryGetValue(key, out b)) batches[key] = b = new Batch();
                    int start = b.v.Count;
                    for (int i = 0; i < p.v.Length; i++)
                    {
                        b.v.Add(pos + rot * (p.v[i] * scale));
                        b.n.Add(rot * p.n[i]);
                        b.uv.Add(p.uv[i]);
                        byte ao = (byte)(255f * (0.55f + 0.45f * Mathf.Clamp01(p.v[i].y / 2.2f)));
                        b.c.Add(new Color32(ao, ao, ao, 255));
                    }
                    for (int i = 0; i < p.t.Length; i++) b.t.Add(start + p.t[i]);
                }
            }
            foreach (var kv in batches)
            {
                var b = kv.Value;
                Spawn("inst_" + kv.Key, kv.Key.Substring(kv.Key.IndexOf('|') + 1), b.v.ToArray(), b.n.ToArray(), b.uv.ToArray(), b.c.ToArray(), b.t.ToArray());
            }
        }

        void Spawn(string name, string material, Vector3[] v, Vector3[] n, Vector2[] uv, Color32[] colors, int[] t)
        {
            Material mat;
            if (!materials.TryGetValue(material, out mat)) { Debug.LogWarning("[MR_WORLD] material tidak ada: " + material); return; }
            if (colors == null)
            {
                colors = new Color32[v.Length];
                for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.colors32 = colors; mesh.triangles = t;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            owned.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // poster WEB DEVELOPER di bingkai billboard dekat start (Kota Neon)
        void Poster()
        {
            var tex = Res.Tex("banner_idin");
            if (tex == null) return;
            foreach (var line in Text("layout0").text.Split('\n'))
            {
                var f = line.Trim().Split(' ');
                if (f.Length < 7 || f[0] != "billboard") continue;
                var inv = CultureInfo.InvariantCulture;
                var pos = new Vector3(float.Parse(f[2], inv), float.Parse(f[3], inv), float.Parse(f[4], inv));
                var rot = Quaternion.Euler(0f, float.Parse(f[5], inv), 0f);
                var mat = new Material(materials["white"]) { name = "poster" };
                mat.SetTexture("_BaseMap", tex);
                mat.SetVector("_Col", Vector4.one);
                mat.SetVector("_Emis", new Vector4(0.45f, 0.45f, 0.45f, 0f));
                mat.SetVector("_Params", new Vector4(0.8f, 0f, 1f, 0f));
                materials["poster"] = mat;
                var v = new Vector3[4];
                var local = new[] { new Vector3(4.5f, 3.5f, -0.05f), new Vector3(-4.5f, 3.5f, -0.05f), new Vector3(-4.5f, 12.5f, -0.05f), new Vector3(4.5f, 12.5f, -0.05f) };
                for (int i = 0; i < 4; i++) v[i] = pos + rot * local[i];
                var normal = rot * Vector3.forward;
                Spawn("poster", "poster", v, new[] { normal, normal, normal, normal },
                    new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, null, new[] { 0, 1, 2, 0, 2, 3 });
            }
        }

        void ApplyGlobals(Texture skyTex = null)
        {
            var d = new Vector3(light.sunDir[0], light.sunDir[1], light.sunDir[2]).normalized;
            Shader.SetGlobalVector("_MRW_SunDir", d);
            Shader.SetGlobalVector("_MRW_Sun", V(light.sun));
            Shader.SetGlobalVector("_MRW_AmbSky", V(light.ambSky));
            Shader.SetGlobalVector("_MRW_AmbGround", V(light.ambGround));
            Shader.SetGlobalVector("_MRW_Fog", V(light.fog, light.fogDensity));
            Shader.SetGlobalVector("_MRW_Haze", haze);
            Shader.SetGlobalVector("_MRW_Look", new Vector4(light.skyExp, light.skyRot, light.night, light.emis));
            if (skyTex != null) { activeSky = skyTex; Shader.SetGlobalTexture("_MRW_SkyTex", skyTex); }
        }

        Texture activeSky;

        void OnEnable() { if (light != null) { ApplyGlobals(); Shader.SetGlobalTexture("_MRW_SkyTex", activeSky); } }
        void OnDisable() { Shader.SetGlobalVector("_MRW_Look", Vector4.zero); Shader.SetGlobalVector("_MRW_Haze", Vector4.zero); }

        void LateUpdate()
        {
            var cam = Camera.main;
            // hanya saat kamera balap aktif, supaya garasi/menu memakai langitnya sendiri
            if (cam == null || cam.GetComponent<MRRaceCamera>() == null) return;
            if (RenderSettings.skybox != sky) RenderSettings.skybox = sky;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 2600f;
            ApplyGlobals();
            Shader.SetGlobalTexture("_MRW_SkyTex", activeSky);
        }

        void OnDestroy()
        {
            foreach (var m in owned) if (m != null) Destroy(m);
            foreach (var m in materials.Values) if (m != null) Destroy(m);
            if (sky != null) Destroy(sky);
        }
    }
}
