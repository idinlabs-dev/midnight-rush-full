// =============================================================================
//  Midnight Rush - DayLookFix.cs  (v0.3.0 Day Look, PENGGANTI NightLookFix)
//  Look terang normal: sore/siang per arena, langit procedural, matahari + bayangan
//  lembut, ambient SH, pantulan langit, fog wajar, post Neutral tanpa bloom neon,
//  material PBR wajar (albedo 0.04-0.85, emisi 0). Mematikan SEMUA sisa gaya neon:
//  NightLookFix, NeonPuddleReflection, probe neon, objek neon/glow, volume lama.
//  Matikan DayLookFix: define MR_DAYLOOK_OFF  atau PlayerPrefs MR_DAYLOOK_OFF=1.
//  Log: [MR_ENV]
// =============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using MidnightRush.Arenas;

namespace MidnightRush.Graphics
{
    [DefaultExecutionOrder(10050)]
    public class DayLookFix : MonoBehaviour
    {
        public static DayLookFix Instance { get; private set; }
        public static bool Disabled
        {
            get
            {
#if MR_DAYLOOK_OFF
                return true;
#else
                return PlayerPrefs.GetInt("MR_DAYLOOK_OFF", 0) == 1;
#endif
            }
        }

        [Header("Post (tanpa bloom neon)")]
        public float exposure = 0.22f, contrast = 6f, saturation = 4f;
        public float bloomThreshold = 1.3f, bloomIntensity = 0.1f, bloomScatter = 0.5f, vignette = 0.12f;
        [Header("Material")]
        public float maxAlbedoLuma = 0.85f, paintMetallic = 0.5f, paintSmoothness = 0.78f, clearcoat = 0.5f;
        public bool allowComplexLitSwap = false; // v0.3.1: swap shader runtime = varian tak terjaga di Android
        public Color floorShowroom = new Color(0.38f, 0.38f, 0.37f);
        public Color roadCity = new Color(0.40f, 0.40f, 0.42f);
        public Color concrete = new Color(0.56f, 0.55f, 0.52f);

        static readonly string[] NeonWords = { "neon", "glow", "puddle", "lightpool", "light_pool", "lightstrip", "light_strip", "emissivestrip", "ledstrip", "led_strip" };
        static readonly string[] OldNightObjects = { "MR_NightVolume", "MR_NightProbe", "MR_HeroLight", "MR_HeroFill", "MR_Headlight", "MR_GarageKey", "MR_GarageFill", "MR_GarageRim", "MR_Softbox", "MR_NightLookFix" };
        static readonly string[] Paint = { "paint", "carpaint", "body", "cat", "livery" };
        static readonly string[] Glass = { "glass", "kaca", "window", "windshield" };
        static readonly string[] Tire = { "tire", "tyre", "ban", "rubber" };
        static readonly string[] CarLight = { "headlight", "taillight", "brakelight", "lampu", "lamp", "light" };
        static readonly string[] Floor = { "floor", "lantai", "stage", "ground" };
        static readonly string[] Road = { "asphalt", "aspal", "road", "jalan", "track" };
        static readonly string[] Marking = { "marking", "marka", "lane", "stripe", "dash", "kerb", "curb" };
        static readonly string[] Barrier = { "barrier", "pembatas", "guard", "jersey", "fence", "railwall", "wall" };
        static readonly string[] Building = { "building", "gedung", "facade", "fasad", "tower", "window", "jendela", "skyline" };
        static readonly string[] Board = { "billboard", "papan", "board", "sign", "ad_", "banner", "poster" };
        static readonly string[] Street = { "streetlight", "lamppost", "lamp", "lampu", "pole" };
        static readonly string[] CarNames = { "car", "mobil", "vehicle", "racer", "wheel", "velg", "rim" };

        SceneKind _kind; LightProfile _prof;
        Volume _volume; VolumeProfile _vp; Light _sun, _fill; Cubemap _cube; Material _sky;
        readonly Dictionary<Material, Material> _clones = new Dictionary<Material, Material>();
        readonly HashSet<Material> _ours = new HashSet<Material>();
        readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        readonly List<string> _warn = new List<string>();
        Shader _complexLit;
        float _origShadowDist = -1; int _origCascades = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Disabled) { Debug.Log("[MR_ENV] DayLookFix DISABLED."); return; }
            if (Instance != null) return;
            var go = new GameObject("MR_DayLookFix"); DontDestroyOnLoad(go); Instance = go.AddComponent<DayLookFix>();
        }

        void Awake()
        {
            PlayerPrefs.SetInt("MR_NIGHTLOOK_OFF", 1); PlayerPrefs.Save(); // gaya neon lama mati permanen
            _complexLit = Shader.Find("Universal Render Pipeline/Complex Lit"); if (_complexLit != null && !_complexLit.isSupported) _complexLit = null;
            SceneManager.sceneLoaded += OnLoaded; StartCoroutine(Run());
        }
        void OnDestroy() { SceneManager.sceneLoaded -= OnLoaded; RestoreUrp(); }
        void OnApplicationQuit() { RestoreUrp(); }
        void OnLoaded(Scene s, LoadSceneMode m) { if (m != LoadSceneMode.Single) return; StopAllCoroutines(); _volume = null; _sun = _fill = null; StartCoroutine(Run()); }

        IEnumerator Run()
        {
            yield return null; yield return null;
            ApplyAll("pass1");
            yield return new WaitForSeconds(1f); ApplyAll("pass2");
            yield return new WaitForSeconds(2f); ApplyAll("pass3");
            while (_kind != SceneKind.Race) { yield return new WaitForSecondsRealtime(0.5f); try { ApplyMaterials(true); } catch { } } // garasi/menu: warna cat yang baru dipilih ikut dipetakan
        }

        public static void Refresh() { if (Instance != null) Instance.ApplyAll("refresh"); }
        public void ApplyNowForTest() { Instance = this; ApplyAll("test"); }
        void ApplyAll(string pass)
        {
            _counts.Clear(); _warn.Clear();
            _kind = MRScene.Detect();
            _prof = _kind == SceneKind.Race ? ArenaDefs.Current.light : new LightProfile();
            Try(KillNeon, "KillNeon"); Try(ApplySun, "Sun"); Try(ApplyEnvironment, "Environment"); Try(ApplyPost, "Post");
            Try(() => ApplyMaterials(false), "Material"); Try(ApplyCameras, "Camera");
            Log(pass);
        }
        void Try(Action a, string n) { try { a(); } catch (Exception e) { Warn(n + " gagal: " + e.Message); } }

        // ------------------------------------------------------------------ NEON OFF
        void KillNeon()
        {
            var t = MRUtil.FindType("NightLookFix");
            if (t != null)
            {
                var m = t.GetMethod("SetEnabled", BindingFlags.Public | BindingFlags.Static);
                if (m != null) { m.Invoke(null, new object[] { false }); Count("nightlookfix_off"); }
                foreach (var o in FindObjectsByType(t, FindObjectsSortMode.None)) if (o is Component c) { Destroy(c.gameObject); Count("nightlookfix_destroyed"); }
            }
            foreach (var n in OldNightObjects) { var go = GameObject.Find(n); if (go != null) { Destroy(go); Count("old_night_obj"); } }
            foreach (var go in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (go != null && go.name == "MR_BarrierDetail") { Destroy(go.gameObject); Count("old_barrier_detail"); }

            foreach (var mb in MRUtil.AllBehaviours())
            {
                if (mb == null || !mb.enabled) continue; string tn = mb.GetType().Name;
                if (tn == "NeonPuddleReflection" || tn == "CarReflectionProbe" || tn.Contains("Neon") || tn.Contains("Glow") || tn.Contains("Flicker"))
                { mb.enabled = false; Count("comp_off_" + tn); }
            }
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v != null && v != _volume && v.weight > 0f) { v.weight = 0f; Count("old_volume_off"); }

            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || r.name.StartsWith("MR_") || r.transform.root.name.StartsWith("MR_") || r.GetComponentInParent<Canvas>() != null) continue;
                if (IsBanner(r)) continue;
                string n = r.name.ToLowerInvariant(); string mn = r.sharedMaterial != null ? r.sharedMaterial.name.ToLowerInvariant() : "";
                if (MRUtil.Has(n, NeonWords) || MRUtil.Has(mn, NeonWords)) { r.enabled = false; Count("neon_renderer_off"); }
            }
            var cars = CarRoots();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || l.name.StartsWith("MR_Day")) continue;
                bool onCar = MRUtil.IsUnderAny(l.transform, cars);
                if (l.type == LightType.Directional) { if (l.enabled) { l.enabled = false; Count("old_dir_off"); } }
                else if (onCar) { if (l.intensity > 1.5f) { l.intensity *= 0.3f; Count("car_light_dimmed"); } }
                else if (l.enabled) { l.enabled = false; Count("old_point_spot_off"); }
            }
        }

        // ------------------------------------------------------------------ MATAHARI
        void ApplySun()
        {
            if (_sun == null)
            {
                var go = new GameObject("MR_DaySun"); _sun = go.AddComponent<Light>(); _sun.type = LightType.Directional;
                _sun.shadows = LightShadows.Soft; _sun.shadowStrength = 0.85f; _sun.shadowBias = 0.05f; _sun.shadowNormalBias = 0.4f;
            }
            _sun.transform.rotation = Quaternion.Euler(_prof.sunEuler); _sun.color = _prof.sunColor; _sun.intensity = _prof.sunIntensity; _sun.enabled = true;
            RenderSettings.sun = _sun;
            if (_kind != SceneKind.Race && _fill == null)
            {
                var go = new GameObject("MR_DayFill"); _fill = go.AddComponent<Light>(); _fill.type = LightType.Directional; _fill.shadows = LightShadows.None;
                _fill.color = new Color(0.70f, 0.80f, 1f); _fill.intensity = 0.35f;
                _fill.transform.rotation = Quaternion.Euler(25f, _prof.sunEuler.y + 160f, 0f);
            }
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                if (_origShadowDist < 0) { _origShadowDist = urp.shadowDistance; _origCascades = urp.shadowCascadeCount; }
                urp.shadowDistance = _kind == SceneKind.Race ? _prof.shadowDistance : 25f; urp.shadowCascadeCount = _kind == SceneKind.Race ? 2 : 1;
                if (!urp.supportsMainLightShadows) Warn("URP asset: Main Light Shadows OFF -> bayangan matahari tidak tampil.");
            }
        }
        void RestoreUrp()
        {
#if UNITY_EDITOR
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null && _origShadowDist >= 0) { urp.shadowDistance = _origShadowDist; urp.shadowCascadeCount = _origCascades; }
#endif
        }

        // ------------------------------------------------------------------ LANGIT / AMBIENT / PANTULAN / FOG
        void ApplyEnvironment()
        {
            var p = _prof;
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                if (_sky == null) _sky = new Material(skyShader) { name = "MR_DaySky" };
                MRUtil.SetFloat(_sky, "_SunDisk", 2f); MRUtil.SetFloat(_sky, "_SunSize", p.sunSize); MRUtil.SetFloat(_sky, "_SunSizeConvergence", 5f);
                MRUtil.SetFloat(_sky, "_AtmosphereThickness", p.atmosphere); MRUtil.SetColor(_sky, "_SkyTint", p.skyTint);
                MRUtil.SetColor(_sky, "_GroundColor", p.skyGround); MRUtil.SetFloat(_sky, "_Exposure", p.skyExposure);
                RenderSettings.skybox = _sky;
            }
            else Warn("Shader Skybox/Procedural tidak ada di build -> langit warna polos. Tambahkan ke Always Included Shaders.");

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.ambSky; RenderSettings.ambientEquatorColor = p.ambEquator; RenderSettings.ambientGroundColor = p.ambGround;
            var sh = new SphericalHarmonicsL2(); sh.Clear();
            sh.AddAmbientLight(p.ambEquator);
            sh.AddDirectionalLight(Vector3.up, p.ambSky, 1.2f);
            sh.AddDirectionalLight(Vector3.down, p.ambGround, 1.2f);
            RenderSettings.ambientProbe = sh;

            _cube = BuildSkyCube(64, p);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = _cube; RenderSettings.reflectionIntensity = 1f;
            foreach (var pr in FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
            {
                if (pr == null) continue;
                if (pr.mode == ReflectionProbeMode.Realtime) { pr.refreshMode = ReflectionProbeRefreshMode.ViaScripting; pr.RenderProbe(); Count("probe_rerender"); }
                else { pr.mode = ReflectionProbeMode.Custom; pr.customBakedTexture = _cube; pr.intensity = 1f; Count("probe_to_sky"); }
            }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = p.fogColor; RenderSettings.fogDensity = _kind == SceneKind.Race ? p.fogDensity : p.fogDensity * 0.5f;
            DynamicGI.UpdateEnvironment();
        }

        Cubemap BuildSkyCube(int size, LightProfile p)
        {
            bool half = SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf);
            var cube = new Cubemap(size, half ? TextureFormat.RGBAHalf : TextureFormat.RGBA32, true) { name = "MR_DaySkyCube", filterMode = FilterMode.Trilinear };
            Vector3 sunDir = -(Quaternion.Euler(p.sunEuler) * Vector3.forward);
            var px = new Color[size * size];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = -((y + 0.5f) / size * 2f - 1f);
                    Vector3 d;
                    switch ((CubemapFace)f)
                    {
                        case CubemapFace.PositiveX: d = new Vector3(1, v, -u); break;
                        case CubemapFace.NegativeX: d = new Vector3(-1, v, u); break;
                        case CubemapFace.PositiveY: d = new Vector3(u, 1, -v); break;
                        case CubemapFace.NegativeY: d = new Vector3(u, -1, v); break;
                        case CubemapFace.PositiveZ: d = new Vector3(u, v, 1); break;
                        default: d = new Vector3(-u, v, -1); break;
                    }
                    d.Normalize();
                    Color c;
                    if (d.y >= 0) c = Color.Lerp(Color.Lerp(p.fogColor, p.ambEquator, 0.3f) * 1.05f, p.ambSky * 1.1f, Mathf.Pow(d.y, 0.6f));
                    else c = Color.Lerp(p.ambEquator * 0.8f, p.ambGround * 0.9f, Mathf.Clamp01(-d.y * 4f));
                    float s = Mathf.Max(0f, Vector3.Dot(d, sunDir));
                    c += p.sunColor * (Mathf.Pow(s, 8f) * 0.35f + Mathf.Pow(s, 400f) * (half ? 6f : 1f));
                    if (!half) { c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); }
                    c.a = 1f; px[y * size + x] = c;
                }
                cube.SetPixels(px, (CubemapFace)f);
            }
            cube.Apply(true, true); return cube;
        }

        // ------------------------------------------------------------------ POST
        void ApplyPost()
        {
            if (_volume == null)
            {
                var go = new GameObject("MR_DayVolume"); _volume = go.AddComponent<Volume>(); _volume.isGlobal = true; _volume.priority = 1001; _volume.weight = 1f;
                _vp = ScriptableObject.CreateInstance<VolumeProfile>(); _vp.name = "MR_DayProfile"; _volume.sharedProfile = _vp;
            }
            Get<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var ca = Get<ColorAdjustments>(); ca.postExposure.Override(exposure); ca.contrast.Override(contrast); ca.saturation.Override(saturation);
            ca.colorFilter.Override(Color.white); ca.hueShift.Override(0f);
            Get<WhiteBalance>().temperature.Override(_prof.whiteBalance);
            var b = Get<Bloom>(); b.threshold.Override(bloomThreshold); b.intensity.Override(bloomIntensity); b.scatter.Override(bloomScatter); b.tint.Override(Color.white);
            Get<Vignette>().intensity.Override(vignette);
            Get<ChromaticAberration>().intensity.Override(0f);
            Get<FilmGrain>().intensity.Override(0f);
            Get<LensDistortion>().intensity.Override(0f);
            Get<MotionBlur>().intensity.Override(0f);
            Get<DepthOfField>().mode.Override(DepthOfFieldMode.Off);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null && !urp.supportsHDR) Warn("URP HDR OFF: tidak fatal untuk day look, tapi disarankan ON.");
        }
        T Get<T>() where T : VolumeComponent { if (!_vp.TryGet(out T c)) c = _vp.Add<T>(true); c.active = true; return c; }

        void ApplyCameras()
        {
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null && data.renderType != CameraRenderType.Base) continue;
                if (cam.targetTexture != null) continue;
                if (RenderSettings.skybox != null) cam.clearFlags = CameraClearFlags.Skybox; else { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = _prof.ambSky; }
                if (_kind == SceneKind.Race) cam.farClipPlane = Mathf.Max(cam.nearClipPlane + 1f, _prof.farClip);
                if (data != null) data.renderPostProcessing = true;
            }
        }

        // ------------------------------------------------------------------ MATERIAL
        List<Transform> CarRoots()
        {
            var l = new List<Transform>(); foreach (var rb in MRUtil.FindCars()) l.Add(rb.transform);
            var p = MRUtil.FindPlayerCar(); if (p != null && !l.Contains(p)) l.Add(p);
            foreach (var mb in MRUtil.AllBehaviours())
                if (mb != null && mb.GetType().Name == "ShowroomStage")
                    foreach (var f in mb.GetType().GetFields(MRUtil.F))
                    {
                        if (!f.Name.ToLowerInvariant().Contains("car")) continue; var v = f.GetValue(mb);
                        if (v is GameObject go && go != null) l.Add(go.transform); else if (v is Transform t && t != null) l.Add(t);
                    }
            return l;
        }

        void ApplyMaterials(bool carsOnly)
        {
            var cars = CarRoots();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.name.StartsWith("MR_") || r.transform.root.name.StartsWith("MR_") || r.GetComponentInParent<Canvas>() != null) continue;
                if (r.GetComponent<TextMesh>() != null || IsBanner(r)) continue;
                string path = MRUtil.PathName(r.transform);
                bool isCar = MRUtil.IsUnderAny(r.transform, cars) || (_kind != SceneKind.Race && MRUtil.Has(path, CarNames));
                if (carsOnly && !isCar) continue;
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i]; if (src == null) continue;
                    if (src.shader != null && (src.shader.name.Contains("TextMeshPro") || src.shader.name.Contains("UI/"))) continue;
                    string self = src.name.ToLowerInvariant() + " " + r.name.ToLowerInvariant();
                    Material m = _ours.Contains(src) ? src : Clone(src);
                    if (isCar) FixCar(m, self + " " + path);
                    else FixWorld(m, Cat(self) ?? Cat(path), r);
                    if (m != src) { mats[i] = m; changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        Material Clone(Material src)
        {
            if (_clones.TryGetValue(src, out var m) && m != null) return m;
            m = new Material(src) { name = src.name + "_Day" }; _clones[src] = m; _ours.Add(m); return m;
        }

        void FixCar(Material m, string n)
        {
            if (MRUtil.Has(n, Glass)) { var g = new Color(0.05f, 0.06f, 0.07f, m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").a : 1f); MRUtil.SetColor(m, "_BaseColor", g); MRUtil.SetFloat(m, "_Smoothness", 0.95f); MRUtil.SetFloat(m, "_Metallic", 0f); MRUtil.KillEmission(m); Count("car_glass"); return; }
            if (MRUtil.Has(n, Tire)) { MRUtil.SetColor(m, "_BaseColor", new Color(0.05f, 0.05f, 0.05f)); MRUtil.SetFloat(m, "_Smoothness", 0.2f); MRUtil.SetFloat(m, "_Metallic", 0f); MRUtil.KillEmission(m); Count("car_tire"); return; }
            if (MRUtil.Has(n, CarLight))
            {
                if (m.HasProperty("_EmissionColor")) { var e = m.GetColor("_EmissionColor"); float l = MRUtil.Luma(e); if (l > 0.6f) m.SetColor("_EmissionColor", e * (0.6f / l)); }
                Count("car_light"); return;
            }
            if (!MRUtil.Has(n, Paint)) { ClampAlbedo(m, 0.85f, 1f); KillEmissionIfBright(m); return; }
            // cat: peta ke palet metalik wajar
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.gray);
            Color mapped = MapPaint(c); mapped.a = c.a;
            MRUtil.SetColor(m, "_BaseColor", mapped); MRUtil.SetColor(m, "_Color", mapped);
            bool cc = false;
            if (_complexLit != null)
            {
                var lit = MRUtil.Lit;
                if (allowComplexLitSwap && m.shader == lit) { m.shader = _complexLit; Count("paint_complexlit"); }
                if (m.shader == _complexLit && m.HasProperty("_ClearCoatMask")) { m.SetFloat("_ClearCoatMask", clearcoat); MRUtil.SetFloat(m, "_ClearCoatSmoothness", 0.92f); MRUtil.SetFloat(m, "_ClearCoat", 1f); m.EnableKeyword("_CLEARCOAT"); cc = true; }
            }
            MRUtil.SetFloat(m, "_Metallic", paintMetallic); MRUtil.SetFloat(m, "_Smoothness", cc ? paintSmoothness : Mathf.Min(0.84f, paintSmoothness + 0.04f));
            MRUtil.SetFloat(m, "_EnvironmentReflections", 1f); m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            MRUtil.KillEmission(m); Count("car_paint");
        }

        // putih (0.80,0.80,0.78), perak, grafit (0.28,0.29,0.31), warna: hue tetap, S<=0.92, V 0.35-0.62
        public static Color MapPaint(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < 0.15f)
            {
                if (v > 0.7f) return new Color(0.80f, 0.80f, 0.78f);
                if (v > 0.4f) return new Color(0.55f, 0.56f, 0.58f);
                return new Color(0.28f, 0.29f, 0.31f);
            }
            return Color.HSVToRGB(h, Mathf.Min(s, 0.92f), Mathf.Clamp(v, 0.35f, 0.62f));
        }

        // kategori dunia: nama material+objek dulu, baru path parent (urutan penting)
        string Cat(string n)
        {
            if (_kind != SceneKind.Race && MRUtil.Has(n, Floor)) return "floor";
            if (MRUtil.Has(n, Marking)) return "marking";
            if (MRUtil.Has(n, Barrier)) return "barrier";
            if (MRUtil.Has(n, Board)) return "board";
            if (MRUtil.Has(n, Street)) return "street";
            if (MRUtil.Has(n, Building)) return "building";
            if (MRUtil.Has(n, Road)) return "road";
            return null;
        }

        void FixWorld(Material m, string cat, Renderer r)
        {
            bool unlit = m.shader != null && m.shader.name.Contains("Unlit");
            bool hasTex = (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) || (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null);
            var lit = MRUtil.Lit;
            switch (cat)
            {
                case "floor":
                    ToLit(m, unlit, lit); MRUtil.SetColor(m, "_BaseColor", floorShowroom); MRUtil.SetFloat(m, "_Smoothness", 0.55f); MRUtil.SetFloat(m, "_Metallic", 0f); MRUtil.KillEmission(m); Count("floor"); return;
                case "marking":
                {
                    ToLit(m, unlit, lit); Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; Color.RGBToHSV(c, out float h, out float s, out _);
                    MRUtil.SetColor(m, "_BaseColor", (s > 0.3f && h > 0.08f && h < 0.2f) ? new Color(0.85f, 0.65f, 0.12f) : new Color(0.80f, 0.80f, 0.78f));
                    MRUtil.SetFloat(m, "_Smoothness", 0.35f); MRUtil.KillEmission(m); ClearMpb(r); Count("marking"); return;
                }
                case "barrier":
                    ToLit(m, unlit, lit); MRUtil.SetColor(m, "_BaseColor", concrete); MRUtil.SetColor(m, "_Color", concrete); MRUtil.SetFloat(m, "_Smoothness", 0.15f); MRUtil.SetFloat(m, "_Metallic", 0f); if (!hasTex) SetTex(m, Tex.Noise(128, Color.white, 0.18f, 16), 1f); MRUtil.KillEmission(m); ClearMpb(r); Count("barrier"); return;
                case "road":
                    ToLit(m, unlit, lit); MRUtil.SetColor(m, "_BaseColor", roadCity); MRUtil.SetFloat(m, "_Smoothness", 0.25f); MRUtil.SetFloat(m, "_Metallic", 0f); if (!hasTex) SetTex(m, Tex.Asphalt(256, 3), 0.2f); MRUtil.KillEmission(m); ClearMpb(r); Count("road"); return;
                case "board":
                    ToLit(m, unlit, lit); if (!hasTex) MRUtil.SetColor(m, "_BaseColor", Desat(m, 0.6f, 0.75f)); else MRUtil.SetColor(m, "_BaseColor", new Color(0.85f, 0.85f, 0.85f)); MRUtil.SetFloat(m, "_Smoothness", 0.3f); MRUtil.KillEmission(m); ClearMpb(r); Count("board"); return;
                case "street":
                    ToLit(m, unlit, lit); MRUtil.SetColor(m, "_BaseColor", new Color(0.45f, 0.46f, 0.48f)); MRUtil.SetFloat(m, "_Smoothness", 0.4f); MRUtil.SetFloat(m, "_Metallic", 0.6f); MRUtil.KillEmission(m); ClearMpb(r); Count("streetlight"); return;
                case "building":
                {
                    ToLit(m, unlit, lit);
                    int k = Mathf.Abs(r.name.GetHashCode()) % 4;
                    var fac = ArenaProps.Mat("facade" + k);
                    if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", fac.GetTexture("_BaseMap")); m.SetTextureScale("_BaseMap", new Vector2(2f, 4f)); }
                    MRUtil.SetColor(m, "_BaseColor", Color.white); MRUtil.SetFloat(m, "_Smoothness", 1f); MRUtil.SetFloat(m, "_Metallic", 0.05f);
                    // v0.3.1: keyword smoothness-channel runtime dibuang (varian tidak terjaga)
                    MRUtil.SetFloat(m, "_Smoothness", 0.35f);
                    MRUtil.KillEmission(m); ClearMpb(r); Count("building"); return;
                }
            }
            // lain-lain: tidak ada yang menyala di siang hari, warna neon diredam
            if (unlit && !hasTex) { ToLit(m, true, lit); MRUtil.SetColor(m, "_BaseColor", Desat(m, 0.55f, 0.7f)); Count("unlit_to_lit"); }
            else ClampAlbedo(m, maxAlbedoLuma, 0.75f);
            if (m.HasProperty("_EmissionColor") && MRUtil.Luma(m.GetColor("_EmissionColor")) > 0.01f) { MRUtil.KillEmission(m); Count("emission_killed"); }
            if (r.HasPropertyBlock()) { var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); if (b.HasColor("_EmissionColor") || b.HasColor("_BaseColor")) { r.SetPropertyBlock(null); Count("mpb_cleared"); } }
        }

        void ToLit(Material m, bool unlit, Shader lit)
        {
            if (!unlit || lit == null) return;
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; Texture t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            m.shader = lit; MRUtil.SetColor(m, "_BaseColor", c); if (t != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        }
        static void SetTex(Material m, Texture t, float tiling) { if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling)); } }
        static void ClearMpb(Renderer r) { if (r.HasPropertyBlock()) r.SetPropertyBlock(null); }
        static Color Desat(Material m, float maxS, float maxV)
        {
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.gray; Color.RGBToHSV(c, out float h, out float s, out float v);
            var o = Color.HSVToRGB(h, Mathf.Min(s, maxS), Mathf.Min(v, maxV)); o.a = c.a; return o;
        }
        void ClampAlbedo(Material m, float maxLuma, float maxSat)
        {
            if (!m.HasProperty("_BaseColor")) return; var c = m.GetColor("_BaseColor");
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s > maxSat && v > 0.7f) { c = Color.HSVToRGB(h, maxSat, 0.7f); c.a = m.GetColor("_BaseColor").a; Count("neon_color_desat"); }
            float l = MRUtil.Luma(c); if (l > maxLuma) { float a = c.a; c *= maxLuma / l; c.a = a; Count("albedo_clamped"); }
            m.SetColor("_BaseColor", c);
        }
        void KillEmissionIfBright(Material m) { if (m.HasProperty("_EmissionColor") && MRUtil.Luma(m.GetColor("_EmissionColor")) > 0.3f) MRUtil.KillEmission(m); }

        static bool IsBanner(Renderer r)
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                var t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                if (t != null && t.name.ToLowerInvariant().Contains(StartBanner.TextureName)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ LOG
        void Warn(string w) { _warn.Add(w); Debug.LogWarning("[MR_ENV][WARN] " + w); }
        void Count(string k) { _counts.TryGetValue(k, out int v); _counts[k] = v + 1; }
        void Log(string pass)
        {
            var sb = new StringBuilder();
            sb.Append($"[MR_ENV] DayLookFix v0.3.0 {pass} scene='{SceneManager.GetActiveScene().name}' jenis={_kind} arena={(_kind == SceneKind.Race ? ArenaDefs.Current.displayName : "-")}\n");
            sb.Append($"[MR_ENV] sun={_prof.sunEuler} int={_prof.sunIntensity} sky={(RenderSettings.skybox != null ? RenderSettings.skybox.name : "NULL")} fog={RenderSettings.fogDensity:0.0000} refl={RenderSettings.defaultReflectionMode} post: exp={exposure} bloomThr={bloomThreshold} wb={_prof.whiteBalance}\n");
            sb.Append("[MR_ENV] counts:"); foreach (var kv in _counts) sb.Append($" {kv.Key}={kv.Value}");
            sb.Append($"\n[MR_ENV] warnings={_warn.Count}");
            Debug.Log(sb.ToString());
        }
    }
}
