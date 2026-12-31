// =============================================================================
//  Midnight Rush - NightLookFix.cs  (v0.2.2 "matikan yang meledak, nyalakan yang mati")
//  Overlay runtime di atas v0.2.1. TIDAK mengubah file lama. Unity 6 + URP.
//  Taruh di: Assets/Scripts/Graphics/NightLookFix.cs  (tidak perlu dipasang ke scene,
//  bootstrap otomatis lewat RuntimeInitializeOnLoadMethod).
//  Matikan: tambah Scripting Define Symbol  MR_NIGHTLOOK_OFF
//           atau PlayerPrefs.SetInt("MR_NIGHTLOOK_OFF",1)  atau NightLookFix.SetEnabled(false)
//  Semua log diawali [MR_ENV] -> adb logcat -s Unity | grep MR_ENV
//  INTEGRASI v0.2.2 (adaptasi arsitektur proyek, dicatat di KOREKSI-V0.2.2.md):
//  proyek satu scene (menu/garasi/balap ganti panel), jadi mode dipantau berkala
//  dan overlay diterapkan ulang tiap ganti mode; root mobil MobilPemain/MobilAI;
//  material mobil diubah di tempat (SetPaint garasi tetap live); aspal/barrier
//  bertekstur tidak dikalikan albedo gelap; banner poster Idin + tiang lampu +
//  skyline jendela kota dikecualikan dari normalisasi emisi.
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

namespace MidnightRush.Graphics
{
    [DefaultExecutionOrder(10000)]
    public class NightLookFix : MonoBehaviour
    {
        // ------------------------------------------------------------------ CONFIG
        [Serializable]
        public class Config
        {
            [Header("Deteksi scene")]
            public string[] garageSceneKeywords = { "garage", "garasi", "showroom" };
            public string[] garageComponentNames = { "ShowroomStage" };

            [Header("Environment (probe Custom global neon)")]
            public float reflectionIntensityGarage = 1.0f;
            public float reflectionIntensityRace = 1.15f;
            public Color sky = new Color(0.35f, 0.22f, 0.55f);
            public Color equator = new Color(0.30f, 0.16f, 0.38f);
            public Color ground = new Color(0.06f, 0.05f, 0.09f);
            public float stripMin = 1.2f, stripMax = 1.8f;
            public int cubemapSize = 128;

            [Header("Post (Neutral)")]
            public float exposureRace = 0.45f, exposureGarage = 0.6f;
            public float contrast = -8f, saturation = 6f;
            public float bloomThreshold = 1.0f, bloomIntensity = 0.35f, bloomScatter = 0.55f;
            public float vignette = 0.18f;
            public int volumePriority = 1000;

            [Header("Lampu balap")]
            public float heroRange = 14f, heroIntensity = 6.5f;
            public Color heroColor = new Color(0.72f, 0.80f, 1f);
            public float fillIntensity = 3.5f;
            public Color fillColor = new Color(1f, 0.25f, 0.85f);
            public float headRange = 38f, headIntensity = 22f, headAngle = 48f;
            public float cockpitHeroScale = 0.25f; // POV kokpit: hero diredam supaya dasbor tidak meledak

            [Header("Lampu garasi")]
            public float keyIntensity = 2.2f; public Color keyColor = new Color(1f, 0.96f, 0.90f);
            public Vector3 keyEuler = new Vector3(35f, -40f, 0f);
            public float garageFillIntensity = 0.85f; public Color garageFillColor = new Color(0.30f, 0.85f, 1f);
            public Vector3 garageFillEuler = new Vector3(20f, 140f, 0f);
            public float rimIntensity = 1.6f; public Color rimColor = new Color(1f, 0.20f, 0.80f);
            public Vector3 rimEuler = new Vector3(15f, 175f, 0f);
            public Vector2 softboxSize = new Vector2(2.4f, 1.2f);
            public float softboxHeight = 3.2f, softboxEmission = 1.5f;
            public bool disableOldGarageDirectional = true;
            public float clampOldGaragePointSpot = 2.0f;

            [Header("Material")]
            public Color floorAlbedo = new Color(0.10f, 0.10f, 0.11f); public float floorRoughness = 0.32f;
            public Color paintMinAlbedo = new Color(0.16f, 0.17f, 0.20f);
            public float paintMetallic = 0.45f, paintRoughness = 0.28f, clearcoat = 0.6f;
            public bool allowComplexLitSwap = true;
            public float glassOpacity = 0.25f;
            public Color tire = new Color(0.03f, 0.03f, 0.03f);
            public Color asphalt = new Color(0.045f, 0.047f, 0.055f);
            public float asphaltRoughness = 0.22f, streak = 0.35f, puddle = 0.18f;
            public Color barrierJersey = new Color(0.32f, 0.33f, 0.36f); public float barrierRoughness = 0.72f;
            public float barrierLed = 0.8f; public Color ledColor = new Color(0f, 0.9f, 1f);
            public bool addBarrierDetails = true;
            public int chevronEvery = 6;

            [Header("Emisi ternormalisasi luma")]
            public float neonLuma = 1.35f, boardLuma = 0.95f, windowLuma = 0.22f, streetLuma = 1.1f;
            public Color windowColor = new Color(1f, 0.72f, 0.32f);
            public Color yellowBoardColor = new Color(0.95f, 0.72f, 0.10f); public float yellowBoardLuma = 0.9f;
        }

        // Kata kunci nama (huruf kecil; dicocokkan ke nama material DAN nama GameObject + 3 parent)
        public static class Keys
        {
            public static readonly string[] Car = { "playercar", "car_", "car-", "mobil", "vehicle", "aicar", "racer", "opponent" };
            public static readonly string[] Paint = { "paint", "carpaint", "body", "cat" }; // integrasi: "livery" dibuang, itu decal stiker bukan cat
            public static readonly string[] Glass = { "glass", "kaca", "window", "windshield" };
            public static readonly string[] Tire = { "tire", "tyre", "ban", "rubber" };
            public static readonly string[] Floor = { "floor", "lantai", "showroomfloor", "stagefloor" };
            public static readonly string[] Asphalt = { "asphalt", "aspal", "road", "jalan", "trackroad", "tracksurface" };
            public static readonly string[] Barrier = { "barrier", "pembatas", "guard", "jersey", "fence", "railwall" };
            public static readonly string[] Neon = { "neon", "tube", "strip", "edge" };
            public static readonly string[] Board = { "billboard", "papan", "board", "sign", "ad_", "banner" };
            public static readonly string[] Window = { "window", "jendela", "facade", "fasad", "building", "gedung", "tower" };
            public static readonly string[] Street = { "streetlight", "lamppost", "lampu", "lamp", "light_" };
        }

        public Config config = new Config();

        // ------------------------------------------------------------------ STATE
        static NightLookFix _inst;
        public static bool Disabled
        {
            get
            {
#if MR_NIGHTLOOK_OFF
                return true;
#else
                return PlayerPrefs.GetInt("MR_NIGHTLOOK_OFF", 0) == 1;
#endif
            }
        }

        bool _isGarage;
        readonly Dictionary<Material, Material> _clones = new Dictionary<Material, Material>();
        readonly HashSet<Material> _ours = new HashSet<Material>();
        readonly List<(Renderer r, Material[] mats)> _origMats = new List<(Renderer r, Material[] mats)>();
        readonly List<GameObject> _spawned = new List<GameObject>();
        readonly List<(Light l, bool en, float inten)> _origLights = new List<(Light l, bool en, float inten)>();
        readonly HashSet<Renderer> _detailed = new HashSet<Renderer>();
        readonly List<string> _warn = new List<string>();
        readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        readonly Dictionary<string, Material> _sharedMats = new Dictionary<string, Material>();

        AmbientMode _oAmbMode; SphericalHarmonicsL2 _oProbe; DefaultReflectionMode _oReflMode;
        Texture _oReflTex; float _oReflInt; Color _oSky, _oEq, _oGround; bool _savedRS;

        Volume _volume; VolumeProfile _profile;
        Light _hero, _fill, _head; Cubemap _cube; Texture2D _grainTex, _chevronTex;
        Shader _lit, _complexLit, _unlit;
        float _nextCheck;
        bool _appliedOnce; bool _lastGarage; float _nextModeCheck;
        readonly List<GameObject> _garageLights = new List<GameObject>();

        // ------------------------------------------------------------------ BOOT
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Disabled) { Debug.Log("[MR_ENV] NightLookFix DISABLED (define/PlayerPrefs)."); return; }
            if (_inst != null) return;
            var existing = FindFirstObjectByType<NightLookFix>();
            if (existing != null) { _inst = existing; return; }
            var go = new GameObject("MR_NightLookFix");
            if (Application.isPlaying) DontDestroyOnLoad(go); // integrasi: edit mode (FlowTest) throw
            _inst = go.AddComponent<NightLookFix>();
        }

        public static void SetEnabled(bool on)
        {
            PlayerPrefs.SetInt("MR_NIGHTLOOK_OFF", on ? 0 : 1); PlayerPrefs.Save();
            if (!on && _inst != null) { _inst.RestoreAll(); Destroy(_inst.gameObject); _inst = null; Debug.Log("[MR_ENV] NightLookFix dimatikan & dikembalikan."); }
            else if (on && _inst == null) Boot();
        }

        void Awake()
        {
            if (Disabled || (_inst != null && _inst != this)) { Destroy(gameObject); return; }
            _inst = this;
            if (transform.parent == null && Application.isPlaying) DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            _lit = Shader.Find("Universal Render Pipeline/Lit");
            _complexLit = Shader.Find("Universal Render Pipeline/Complex Lit");
            _unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (_lit == null) Warn("Shader URP/Lit tidak ditemukan di build! Tambahkan ke ShaderKeeper/Always Included.");
            if (_complexLit != null && !_complexLit.isSupported) _complexLit = null;
            StartCoroutine(ApplyRoutine());
        }

        void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; if (_inst == this) _inst = null; }

        void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (m == LoadSceneMode.Additive) return;
            _origMats.Clear(); _origLights.Clear(); _spawned.Clear(); _detailed.Clear();
            _hero = _fill = _head = null; _volume = null; _savedRS = false;
            StopAllCoroutines(); StartCoroutine(ApplyRoutine());
        }

        IEnumerator ApplyRoutine()
        {
            yield return null; yield return null;           // biarkan GraphicsSetup/ShowroomStage v0.2.1 jalan dulu
            ApplyAll("pass1");
            yield return new WaitForSeconds(1.0f);          // AI car / chunk yang spawn telat + skrip lama yang set ulang
            ApplyAll("pass2");
        }

        // integrasi: bukti untuk FlowTest (probe/hero/exposure aktif)
        public static bool IsGarageMode => _inst != null && _inst._isGarage;
        public static float CurrentExposure => _inst != null && _inst._profile != null &&
            _inst._profile.TryGet(out ColorAdjustments ca) ? ca.postExposure.value : -99f;
        public static bool HeroActive => _inst != null && _inst._hero != null && _inst._hero.gameObject.activeSelf;
        public static bool ProbeActive => GameObject.Find("MR_NightProbe") != null &&
            RenderSettings.defaultReflectionMode == DefaultReflectionMode.Custom &&
            RenderSettings.customReflectionTexture != null &&
            RenderSettings.customReflectionTexture.name == "MR_NeonCube";
        public void ApplyNowForTest() => ApplyAll("flowtest");

        // ------------------------------------------------------------------ APPLY
        void ApplyAll(string pass)
        {
            _inst = this; // integrasi: edit mode Awake tidak dipanggil
            if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit");
            if (_unlit == null) _unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (_complexLit == null)
            {
                var cl = Shader.Find("Universal Render Pipeline/Complex Lit");
                if (cl != null && cl.isSupported) _complexLit = cl;
            }
            _warn.Clear(); _counts.Clear();
            _isGarage = DetectGarage();
            try { ApplyEnvironment(); } catch (Exception e) { Warn("Environment gagal: " + e.Message); }
            try { ApplyPost(); } catch (Exception e) { Warn("Post gagal: " + e.Message); }
            try { if (_isGarage) ApplyGarageLights(); else ApplyRaceLights(); } catch (Exception e) { Warn("Lampu gagal: " + e.Message); }
            try { ApplyMaterials(); } catch (Exception e) { Warn("Material gagal: " + e.Message); }
            try { ApplyPuddleComponents(); } catch (Exception e) { Warn("NeonPuddleReflection gagal: " + e.Message); }
            // integrasi satu scene: lampu garasi (directional global) tidak boleh
            // menerangi trek, hero/headlight balap tidak boleh masuk showroom.
            foreach (var g in _garageLights) if (g != null) g.SetActive(_isGarage);
            if (_hero != null) _hero.gameObject.SetActive(!_isGarage);
            if (_fill != null) _fill.gameObject.SetActive(!_isGarage);
            if (_head != null) _head.gameObject.SetActive(!_isGarage);
            _appliedOnce = true; _lastGarage = _isGarage;
            LogSummary(pass);
        }

        bool DetectGarage()
        {
            string n = SceneManager.GetActiveScene().name.ToLowerInvariant();
            foreach (var k in config.garageSceneKeywords) if (n.Contains(k)) return true;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb != null) foreach (var c in config.garageComponentNames) if (mb.GetType().Name == c) return true;
            return false;
        }

        // ---------------- Environment: SH manual + cubemap neon prosedural + probe global
        void ApplyEnvironment()
        {
            if (!_savedRS)
            {
                _oAmbMode = RenderSettings.ambientMode; _oProbe = RenderSettings.ambientProbe;
                _oReflMode = RenderSettings.defaultReflectionMode; _oReflTex = RenderSettings.customReflectionTexture;
                _oReflInt = RenderSettings.reflectionIntensity; _oSky = RenderSettings.ambientSkyColor;
                _oEq = RenderSettings.ambientEquatorColor; _oGround = RenderSettings.ambientGroundColor; _savedRS = true;
            }
            var c = config;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = c.sky; RenderSettings.ambientEquatorColor = c.equator; RenderSettings.ambientGroundColor = c.ground;

            // SH manual: Trilight di URP runtime tidak selalu diterjemahkan ke ambientProbe -> isi sendiri.
            var sh = new SphericalHarmonicsL2();
            sh.Clear();
            sh.AddAmbientLight(c.equator);
            sh.AddDirectionalLight(Vector3.up, c.sky - c.equator, 1.5f); // integrasi: Unity 6 butuh argumen intensity
            sh.AddDirectionalLight(Vector3.down, c.ground - c.equator, 1.5f);
            RenderSettings.ambientProbe = sh;

            if (_cube == null) _cube = BuildNeonCubemap(c.cubemapSize);
            float refl = _isGarage ? c.reflectionIntensityGarage : c.reflectionIntensityRace;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = _cube;
            RenderSettings.reflectionIntensity = refl;

            // Probe global: URP memakai probe ini untuk specular cat metalik
            var probeGo = GameObject.Find("MR_NightProbe");
            if (probeGo == null) { probeGo = new GameObject("MR_NightProbe"); _spawned.Add(probeGo); }
            var p = probeGo.GetComponent<ReflectionProbe>();
            if (p == null) p = probeGo.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Custom; p.customBakedTexture = _cube;
            p.size = new Vector3(4000f, 1000f, 4000f); p.boxProjection = false;
            p.importance = 0; p.intensity = refl; p.blendDistance = 0f;
            var cam = Camera.main; probeGo.transform.position = cam != null ? cam.transform.position : Vector3.zero;

            Count("probes_total", FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Length);
            DynamicGI.UpdateEnvironment();
        }

        Cubemap BuildNeonCubemap(int size)
        {
            bool half = SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf);
            var cube = new Cubemap(size, half ? TextureFormat.RGBAHalf : TextureFormat.RGBA32, true)
            { name = "MR_NeonCube", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color[size * size];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                        Vector3 d = FaceDir((CubemapFace)f, u, -v).normalized;
                        px[y * size + x] = EnvColor(d, half);
                    }
                cube.SetPixels(px, (CubemapFace)f);
            }
            cube.Apply(true, true);
            return cube;
        }

        static Vector3 FaceDir(CubemapFace f, float u, float v)
        {
            switch (f)
            {
                case CubemapFace.PositiveX: return new Vector3(1, v, -u);
                case CubemapFace.NegativeX: return new Vector3(-1, v, u);
                case CubemapFace.PositiveY: return new Vector3(u, 1, -v);
                case CubemapFace.NegativeY: return new Vector3(u, -1, v);
                case CubemapFace.PositiveZ: return new Vector3(u, v, 1);
                default: return new Vector3(-u, v, -1);
            }
        }

        Color EnvColor(Vector3 d, bool hdr)
        {
            var c = config; float y = d.y;
            Color col = y >= 0 ? Color.Lerp(c.equator, c.sky, Mathf.SmoothStep(0, 1, y))
                               : Color.Lerp(c.equator, c.ground, Mathf.SmoothStep(0, 1, -y * 3f));
            float az = Mathf.Atan2(d.x, d.z);
            // strip neon horizontal dekat horizon -> garis pantulan panjang di bodi
            float band1 = Mathf.Exp(-Mathf.Pow((y - 0.08f) / 0.025f, 2));
            float band2 = Mathf.Exp(-Mathf.Pow((y - 0.22f) / 0.018f, 2));
            float seg = Mathf.Abs(Mathf.Sin(az * 3f)) > 0.35f ? 1f : 0f;
            Color mag = new Color(1f, 0.22f, 0.85f), cy = new Color(0.25f, 0.85f, 1f);
            col += mag * band1 * seg * c.stripMax + cy * band2 * (1 - seg * 0.5f) * c.stripMin;
            // softbox putih hangat di atas-depan -> highlight kap & atap
            if (y > 0.55f && Mathf.Abs(d.x) < 0.35f && d.z > 0.05f && d.z < 0.55f) col += new Color(1f, 0.97f, 0.92f) * 1.6f;
            // pendar lampu jalan oranye tipis di bawah horizon
            col += new Color(1f, 0.6f, 0.25f) * Mathf.Exp(-Mathf.Pow((y + 0.04f) / 0.03f, 2)) * 0.35f;
            if (!hdr) { col.r = Mathf.Clamp01(col.r); col.g = Mathf.Clamp01(col.g); col.b = Mathf.Clamp01(col.b); }
            col.a = 1f; return col;
        }

        // ---------------- Post: volume overlay prioritas tinggi
        void ApplyPost()
        {
            var c = config;
            if (_volume == null)
            {
                var go = new GameObject("MR_NightVolume"); _spawned.Add(go);
                _volume = go.AddComponent<Volume>(); _volume.isGlobal = true; _volume.priority = c.volumePriority; _volume.weight = 1f;
                _profile = ScriptableObject.CreateInstance<VolumeProfile>(); _profile.name = "MR_NightProfile";
                _volume.sharedProfile = _profile;
            }
            var tm = Get<Tonemapping>(); tm.mode.Override(TonemappingMode.Neutral);
            var ca = Get<ColorAdjustments>();
            ca.postExposure.Override(_isGarage ? c.exposureGarage : c.exposureRace);
            ca.contrast.Override(c.contrast); ca.saturation.Override(c.saturation);
            var b = Get<Bloom>(); b.threshold.Override(c.bloomThreshold); b.intensity.Override(c.bloomIntensity); b.scatter.Override(c.bloomScatter);
            var vg = Get<Vignette>(); vg.intensity.Override(c.vignette);

            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null && data.renderType == CameraRenderType.Base && !data.renderPostProcessing)
                { data.renderPostProcessing = true; Warn("Post-processing dinyalakan di kamera " + cam.name); }
            }
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) Warn("URP asset tidak terdeteksi!");
            else if (!urp.supportsHDR) Warn("URP asset HDR OFF -> bloom threshold 1.0 tidak bermakna. Nyalakan HDR di URP asset.");
        }

        T Get<T>() where T : VolumeComponent
        {
            if (!_profile.TryGet(out T comp)) comp = _profile.Add<T>(true);
            comp.active = true; return comp;
        }

        // ---------------- Lampu balap
        void ApplyRaceLights()
        {
            var c = config; var cam = Camera.main;
            if (cam == null) { Warn("Camera.main tidak ada -> hero light dilewati."); return; }
            if (_hero == null) _hero = MakeLight("MR_HeroLight", LightType.Point, cam.transform, new Vector3(0.3f, 0.6f, 0.6f), Quaternion.identity, c.heroColor, c.heroIntensity, c.heroRange);
            if (_fill == null) _fill = MakeLight("MR_HeroFill", LightType.Point, cam.transform, new Vector3(-1.6f, 0.2f, 2.0f), Quaternion.identity, c.fillColor, c.fillIntensity, c.heroRange);
            var car = FindPlayerCar();
            if (car == null) Warn("Mobil pemain tidak ditemukan (tag Player / nama PlayerCar) -> lampu depan dilewati.");
            else if (_head == null)
            {
                var b = BoundsOf(car);
                Vector3 local = car.InverseTransformPoint(b.center);
                local.z += b.extents.z * 0.95f / Mathf.Max(0.001f, car.lossyScale.z); local.y = 0.65f;
                _head = MakeLight("MR_Headlight", LightType.Spot, car, local, Quaternion.Euler(6f, 0f, 0f), new Color(0.95f, 0.97f, 1f), c.headIntensity, c.headRange);
                _head.spotAngle = c.headAngle; _head.innerSpotAngle = c.headAngle * 0.55f;
            }
        }

        void Update()
        {
            // integrasi satu scene: Bootstrap ganti panel Menu/Garasi/Balap tanpa
            // ganti scene, dan trek+mobil balap baru dibuat saat StartRace.
            // Pantau mode; tiap berubah terapkan ulang overlay ke objek yang ada.
            if (Time.unscaledTime >= _nextModeCheck)
            {
                _nextModeCheck = Time.unscaledTime + 0.5f;
                bool g = DetectGarage();
                if (_appliedOnce && g != _lastGarage) ApplyAll(g ? "mode-garasi" : "mode-balap");
            }
            if (_isGarage || _hero == null || Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.25f;
            float s = IsCockpitActive() ? config.cockpitHeroScale : 1f;
            _hero.intensity = config.heroIntensity * s;
            if (_fill != null) _fill.intensity = config.fillIntensity * s;
            var cam = Camera.main;
            if (cam != null && _hero.transform.parent != cam.transform)
            {
                _hero.transform.SetParent(cam.transform, false);
                if (_fill != null) _fill.transform.SetParent(cam.transform, false);
            }
        }

        static bool IsCockpitActive()
        {
            const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb != null && mb.isActiveAndEnabled && mb.GetType().Name == "CockpitCamMode")
                {
                    var f = mb.GetType().GetField("isActive", F) ?? mb.GetType().GetField("active", F);
                    if (f != null && f.FieldType == typeof(bool)) return (bool)f.GetValue(mb);
                    var pr = mb.GetType().GetProperty("IsActive", F);
                    if (pr != null && pr.PropertyType == typeof(bool)) return (bool)pr.GetValue(mb);
                    return true;
                }
            return false;
        }

        // ---------------- Lampu garasi (key/fill/rim + softbox)
        void ApplyGarageLights()
        {
            var c = config;
            if (GameObject.Find("MR_GarageKey") != null) return;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.name.StartsWith("MR_")) continue;
                _origLights.Add((l, l.enabled, l.intensity));
                if (l.type == LightType.Directional && c.disableOldGarageDirectional) { l.enabled = false; Count("old_dir_off"); }
                // integrasi: spot ShowroomStage (26/38, falloff fisik) adalah lampu
                // utama garasi v0.2.1, bukan penyebab lantai putih -> jangan di-clamp.
                else if ((l.type == LightType.Point || l.type == LightType.Spot) && l.intensity > c.clampOldGaragePointSpot
                         && !PathName(l.transform).Contains("showroom"))
                { Warn($"Lampu lama '{l.name}' {l.intensity:0.##} di-clamp ke {c.clampOldGaragePointSpot} (penyebab lantai putih?)"); l.intensity = c.clampOldGaragePointSpot; }
            }
            var key = MakeLight("MR_GarageKey", LightType.Directional, null, Vector3.zero, Quaternion.Euler(c.keyEuler), c.keyColor, c.keyIntensity, 0);
            key.shadows = LightShadows.Soft; key.shadowStrength = 0.8f;
            _garageLights.Add(key.gameObject);
            _garageLights.Add(MakeLight("MR_GarageFill", LightType.Directional, null, Vector3.zero, Quaternion.Euler(c.garageFillEuler), c.garageFillColor, c.garageFillIntensity, 0).gameObject);
            _garageLights.Add(MakeLight("MR_GarageRim", LightType.Directional, null, Vector3.zero, Quaternion.Euler(c.rimEuler), c.rimColor, c.rimIntensity, 0).gameObject);

            var car = FindGarageCar();
            Vector3 center = car != null ? BoundsOf(car).center : Vector3.zero;
            if (car == null) Warn("Mobil garasi tidak ditemukan -> softbox di (0,0,0).");
            var sb = GameObject.CreatePrimitive(PrimitiveType.Quad); sb.name = "MR_Softbox"; _spawned.Add(sb); _garageLights.Add(sb);
            Destroy(sb.GetComponent<Collider>());
            sb.transform.position = center + Vector3.up * c.softboxHeight;   // di atas mobil, di luar frame kamera garasi
            sb.transform.rotation = Quaternion.Euler(90f, 0f, 0f);           // menghadap ke bawah
            sb.transform.localScale = new Vector3(c.softboxSize.x, c.softboxSize.y, 1f);
            var r = sb.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off;
            var m = new Material(_unlit != null ? _unlit : _lit) { name = "MR_SoftboxMat" }; _ours.Add(m);
            SetColor(m, "_BaseColor", new Color(1f, 0.97f, 0.92f) * c.softboxEmission);
            r.sharedMaterial = m;
        }

        Light MakeLight(string n, LightType t, Transform parent, Vector3 lp, Quaternion lr, Color col, float inten, float range)
        {
            var go = new GameObject(n); _spawned.Add(go);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = lp; go.transform.localRotation = lr;
            var l = go.AddComponent<Light>(); l.type = t; l.color = col; l.intensity = inten;
            if (range > 0) l.range = range;
            l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        // ---------------- Material
        void ApplyMaterials()
        {
            var cars = FindCarRoots();
            int barrierIndex = 0; int uiLayer = LayerMask.NameToLayer("UI");
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.name.StartsWith("MR_") || (uiLayer >= 0 && r.gameObject.layer == uiLayer)) continue;
                if (r.GetComponentInParent<Canvas>() != null) continue;
                var shared = r.sharedMaterials; bool changed = false; bool isCar = IsUnder(r.transform, cars);
                string objName = PathName(r.transform);
                // integrasi: poster Idin + rangkanya, tiang lampu (bukan kepala lampu),
                // skyline jendela kota showroom: jangan dinormalisasi emisinya.
                if (objName.Contains("banneridin") || objName.Contains("tianglampu") ||
                    objName.Contains("jendelakota") || objName.Contains("kolamcahaya") ||
                    objName.Contains("pantulan") || objName.Contains("hazekota")) continue;
                // integrasi: root trek bernama KotaNeon membuat semua objek trek
                // terklasifikasi "neon" lewat PathName; buang nama root itu.
                objName = objName.Replace("kotaneon/", "");
                bool isBarrier = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    var src = shared[i]; if (src == null || _ours.Contains(src)) continue;
                    string cat = Classify(src.name.ToLowerInvariant(), objName, isCar);
                    if (cat == null) continue;
                    // integrasi: material mobil sudah instance per-rig (CarMaterials);
                    // clone akan memutus SetPaint garasi -> ubah di tempat.
                    var m = isCar ? src : CloneOf(src);
                    switch (cat)
                    {
                        case "paint": FixPaint(m); break;
                        case "glass": FixGlass(m); break;
                        case "tire": SetColor(m, "_BaseColor", config.tire); SetFloat(m, "_Smoothness", 0.35f); SetFloat(m, "_Metallic", 0f); break;
                        case "floor": { // integrasi: alpha lantai dipertahankan (cermin mobil di bawahnya)
                            Color fa = config.floorAlbedo;
                            if (m.HasProperty("_BaseColor")) fa.a = m.GetColor("_BaseColor").a;
                            SetColor(m, "_BaseColor", fa); SetFloat(m, "_Smoothness", 1f - config.floorRoughness); SetFloat(m, "_Metallic", 0f); KillEmission(m); break; }
                        case "asphalt": FixAsphalt(m); break;
                        case "barrier": FixBarrier(m); isBarrier = true; break;
                        default: FixEmissive(m, cat); break;
                    }
                    if (!isCar) { shared[i] = m; changed = true; }
                    Count(cat);
                }
                if (changed)
                {
                    if (!HasOrig(r)) _origMats.Add((r, r.sharedMaterials));
                    if (isBarrier && r.HasPropertyBlock()) { r.SetPropertyBlock(null); Count("barrier_mpb_cleared"); } // warna flat dari MPB dihapus
                    r.sharedMaterials = shared;
                }
                if (isBarrier && config.addBarrierDetails && !_detailed.Contains(r)) { AddBarrierDetails(r, barrierIndex++); _detailed.Add(r); }
            }
            if (Cnt("paint") == 0) Warn("Tidak ada material CAT ditemukan (kata kunci paint/body/cat di bawah objek mobil).");
            if (!_isGarage && Cnt("asphalt") == 0) Warn("Tidak ada material ASPAL ditemukan (asphalt/aspal/road).");
            if (!_isGarage && Cnt("barrier") == 0) Warn("Tidak ada BARRIER ditemukan (barrier/pembatas/guard).");
            if (_isGarage && Cnt("floor") == 0) Warn("Lantai garasi tidak ditemukan (floor/lantai).");
        }

        string Classify(string mn, string obj, bool isCar)
        {
            string both = mn + " " + obj;
            if (isCar)
            {
                if (Has(both, Keys.Glass)) return "glass";
                if (Has(both, Keys.Tire)) return "tire";
                if (Has(both, Keys.Paint)) return "paint";
                return null; // lampu mobil, velg, interior: dibiarkan
            }
            if (_isGarage && Has(both, Keys.Floor)) return "floor";
            if (Has(both, Keys.Barrier)) return "barrier";
            if (Has(both, Keys.Asphalt)) return "asphalt";
            if (Has(both, Keys.Street)) return "street";
            if (Has(both, Keys.Board)) return "board";
            if (Has(both, Keys.Neon)) return "neon";
            if (Has(both, Keys.Window)) return "window";
            return null;
        }

        void FixPaint(Material m)
        {
            var c = config;
            Color baseC = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.gray);
            float l = Luma(baseC), lMin = Luma(c.paintMinAlbedo);
            if (l < lMin)
            {
                Color lifted = l > 0.005f ? baseC * Mathf.Min(lMin / l, 4f) : c.paintMinAlbedo;
                lifted = new Color(Mathf.Max(lifted.r, c.paintMinAlbedo.r * 0.6f), Mathf.Max(lifted.g, c.paintMinAlbedo.g * 0.6f), Mathf.Max(lifted.b, c.paintMinAlbedo.b * 0.6f), baseC.a);
                if (Luma(lifted) < lMin) lifted = c.paintMinAlbedo;
                SetColor(m, "_BaseColor", lifted); Count("paint_lifted");
            }
            bool cc = false;
            if (_complexLit != null)
            {
                if (m.shader != _complexLit && c.allowComplexLitSwap && m.shader == _lit) { m.shader = _complexLit; Count("paint_to_complexlit"); }
                if (m.shader == _complexLit && m.HasProperty("_ClearCoatMask"))
                {
                    m.SetFloat("_ClearCoatMask", c.clearcoat); SetFloat(m, "_ClearCoatSmoothness", 0.92f);
                    SetFloat(m, "_ClearCoat", 1f); m.EnableKeyword("_CLEARCOAT"); cc = true;
                }
            }
            SetFloat(m, "_Metallic", c.paintMetallic);
            // tanpa clearcoat: sedikit lebih licin sebagai pengganti
            SetFloat(m, "_Smoothness", cc ? 1f - c.paintRoughness : Mathf.Min(0.82f, 1f - c.paintRoughness + 0.08f));
            SetFloat(m, "_EnvironmentReflections", 1f); m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            SetFloat(m, "_SpecularHighlights", 1f); m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            if (!cc) Count("paint_no_clearcoat");
        }

        void FixGlass(Material m)
        {
            Color g = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.black;
            bool transparent = m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f;
            if (transparent) g.a = config.glassOpacity;
            else { g = new Color(0.25f, 0.27f, 0.30f) * 0.35f; g.a = 1f; } // opaque: tint gelap, terang dari pantulan
            SetColor(m, "_BaseColor", g); SetFloat(m, "_Smoothness", 0.95f); SetFloat(m, "_Metallic", 0f);
            m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); SetFloat(m, "_EnvironmentReflections", 1f);
            KillEmission(m);
        }

        void FixAsphalt(Material m)
        {
            var c = config;
            // integrasi: asphalt_albedo proyek sudah gelap (mean 0.08); dikalikan
            // albedo 0.045 = hitam pekat. Bertekstur -> tint terang, tanpa tekstur -> nilai config.
            bool hasTex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
            SetColor(m, "_BaseColor", hasTex ? new Color(0.85f, 0.90f, 1.05f) : c.asphalt);
            SetFloat(m, "_Smoothness", 1f - c.asphaltRoughness); SetFloat(m, "_Metallic", 0f);
            KillEmission(m);
            if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == null)
            {
                if (_grainTex == null) _grainTex = MakeGrain(256);
                m.SetTexture("_BaseMap", _grainTex); m.SetTextureScale("_BaseMap", new Vector2(8f, 8f)); Count("asphalt_grain_added");
            }
            bool s = TrySetAny(m, c.streak, "_StreakIntensity", "_Streak", "_StreakStrength", "_Streaks");
            bool p = TrySetAny(m, c.puddle, "_PuddleIntensity", "_Puddle", "_PuddleAmount", "_PuddleStrength", "_Wetness");
            if (!s) Count("asphalt_no_streak_prop");
            if (!p) Count("asphalt_no_puddle_prop");
        }

        void FixBarrier(Material m)
        {
            var c = config;
            if (m.shader != null && m.shader.name.Contains("Unlit") && _lit != null) { m.shader = _lit; Count("barrier_unlit_to_lit"); }
            SetColor(m, "_BaseColor", c.barrierJersey); SetColor(m, "_Color", c.barrierJersey);
            SetFloat(m, "_Smoothness", 1f - c.barrierRoughness); SetFloat(m, "_Metallic", 0f);
            // integrasi: barrier_albedo proyek berisi balok warna flat hijau/merah/biru
            // (keluhan screenshot v0.2.1) -> ganti grain beton; tekstur emisi reflektor
            // cyan dipertahankan sebagai LED/reflektor, bukan dimatikan.
            if (m.HasProperty("_BaseMap"))
            {
                if (_grainTex == null) _grainTex = MakeGrain(256);
                m.SetTexture("_BaseMap", _grainTex); m.SetTextureScale("_BaseMap", new Vector2(2f, 1f));
            }
            if (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null)
            { m.EnableKeyword("_EMISSION"); SetColor(m, "_EmissionColor", Normalize(c.ledColor, c.barrierLed)); }
            else KillEmission(m);
        }

        void FixEmissive(Material m, string cat)
        {
            var c = config; float target;
            Color e = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            bool unlit = m.shader != null && m.shader.name.Contains("Unlit");
            Color baseC = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            Color hue = (Luma(e) > 0.001f) ? e : baseC;
            switch (cat)
            {
                case "window": target = c.windowLuma; hue = c.windowColor; break;
                case "street": target = c.streetLuma; break;
                case "board":
                    target = c.boardLuma;
                    if (IsYellow(hue)) { hue = c.yellowBoardColor; target = c.yellowBoardLuma; }
                    break;
                default: target = c.neonLuma; break;
            }
            Color norm = Normalize(hue, target);
            if (unlit)
            {
                SetColor(m, "_BaseColor", new Color(norm.r, norm.g, norm.b, baseC.a)); Count(cat + "_unlit");
            }
            else if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", norm);
                if (cat == "window") SetColor(m, "_BaseColor", new Color(0.05f, 0.05f, 0.06f, baseC.a)); // fasad tidak ikut putih
            }
            else Warn($"Material '{m.name}' ({cat}) tanpa _EmissionColor & bukan Unlit -> dilewati.");
        }

        // ---------------- Detail barrier: W-beam metalik, LED cyan, reflektor putih/merah, chevron
        void AddBarrierDetails(Renderer r, int index)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var mesh = mf.sharedMesh;
            if (mesh.vertexCount > 64) { Count("barrier_detail_skipped_complex_mesh"); return; } // mesh gabungan/melengkung: jangan tempel kotak lurus
            var b = mesh.bounds; var c = config;
            bool alongX = b.size.x >= b.size.z;
            float len = alongX ? b.size.x : b.size.z, thick = alongX ? b.size.z : b.size.x, h = b.size.y;
            if (len < 0.3f || h < 0.1f) return;
            var root = new GameObject("MR_BarrierDetail"); root.transform.SetParent(r.transform, false); _spawned.Add(root);

            Material steel = Shared("MR_WBeam", () => { var m = NewLit(new Color(0.62f, 0.64f, 0.68f)); SetFloat(m, "_Metallic", 0.9f); SetFloat(m, "_Smoothness", 0.55f); return m; });
            Material led = Shared("MR_LedCyan", () => NewEmissive(Normalize(c.ledColor, c.barrierLed)));
            Material refW = Shared("MR_ReflW", () => NewEmissive(new Color(0.9f, 0.9f, 0.9f) * 0.6f));
            Material refR = Shared("MR_ReflR", () => NewEmissive(new Color(1f, 0.08f, 0.05f) * 0.6f));

            Vector3 axis = alongX ? Vector3.right : Vector3.forward, side = alongX ? Vector3.forward : Vector3.right;
            Vector3 top = b.center + Vector3.up * (h * 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(root.transform, top - Vector3.up * h * 0.22f + side * s * (thick * 0.5f + 0.02f), axis * len + Vector3.up * 0.18f + side * 0.04f, steel);
                Box(root.transform, b.center - Vector3.up * (h * 0.5f - 0.06f) + side * s * (thick * 0.5f + 0.01f), axis * len + Vector3.up * 0.03f + side * 0.02f, led);
                int n = Mathf.Max(1, Mathf.FloorToInt(len / 4f));
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n - 0.5f;
                    Box(root.transform, top - Vector3.up * h * 0.22f + axis * t * len + side * s * (thick * 0.5f + 0.05f), new Vector3(0.08f, 0.08f, 0.08f), s > 0 ? refW : refR);
                }
                if (c.chevronEvery > 0 && index % c.chevronEvery == 0)
                {
                    if (_chevronTex == null) _chevronTex = MakeChevron(128);
                    Material chev = Shared("MR_Chevron", () =>
                    {
                        var m = NewLit(Color.white);
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", _chevronTex);
                        SetFloat(m, "_Smoothness", 0.4f); m.EnableKeyword("_EMISSION");
                        if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", _chevronTex);
                        SetColor(m, "_EmissionColor", new Color(0.35f, 0.35f, 0.35f)); return m;
                    });
                    Box(root.transform, b.center + Vector3.up * h * 0.05f + side * s * (thick * 0.5f + 0.03f), axis * Mathf.Min(len, 2.4f) + Vector3.up * h * 0.45f + side * 0.01f, chev);
                    Count("barrier_chevron");
                }
            }
            Count("barrier_detailed");
        }

        GameObject Box(Transform parent, Vector3 localPos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "MR_d";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        Material Shared(string key, Func<Material> make)
        {
            if (!_sharedMats.TryGetValue(key, out var m) || m == null) { m = make(); m.name = key; _sharedMats[key] = m; _ours.Add(m); }
            return m;
        }
        Material NewLit(Color c) { var m = new Material(_lit); SetColor(m, "_BaseColor", c); return m; }
        Material NewEmissive(Color e)
        {
            var m = NewLit(Color.black); m.EnableKeyword("_EMISSION"); SetColor(m, "_EmissionColor", e);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; return m;
        }

        // ---------------- NeonPuddleReflection (v0.2.0) lewat reflection, tanpa dependensi compile
        void ApplyPuddleComponents()
        {
            int found = 0;
            const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb == null || mb.GetType().Name != "NeonPuddleReflection") continue; found++;
                foreach (var f in mb.GetType().GetFields(F))
                {
                    if (f.FieldType != typeof(float)) continue; string n = f.Name.ToLowerInvariant();
                    if (n.Contains("streak")) { f.SetValue(mb, config.streak); Count("puddle_comp_streak"); }
                    else if (n.Contains("puddle") && (n.Contains("intens") || n.Contains("amount") || n.Contains("strength"))) { f.SetValue(mb, config.puddle); Count("puddle_comp_puddle"); }
                }
            }
            if (!_isGarage && found == 0) Count("no_NeonPuddleReflection");
        }

        // ------------------------------------------------------------------ RESTORE
        void RestoreAll()
        {
            foreach (var o in _origMats) if (o.r != null) o.r.sharedMaterials = o.mats;
            foreach (var o in _origLights) if (o.l != null) { o.l.enabled = o.en; o.l.intensity = o.inten; }
            foreach (var go in _spawned) if (go != null) Destroy(go);
            if (_savedRS)
            {
                RenderSettings.ambientMode = _oAmbMode; RenderSettings.ambientProbe = _oProbe; RenderSettings.defaultReflectionMode = _oReflMode;
                RenderSettings.customReflectionTexture = _oReflTex; RenderSettings.reflectionIntensity = _oReflInt;
                RenderSettings.ambientSkyColor = _oSky; RenderSettings.ambientEquatorColor = _oEq; RenderSettings.ambientGroundColor = _oGround;
                DynamicGI.UpdateEnvironment();
            }
            _origMats.Clear(); _origLights.Clear(); _spawned.Clear();
        }

        // ------------------------------------------------------------------ FIND HELPERS
        List<Transform> FindCarRoots()
        {
            var list = new List<Transform>();
            var p = FindPlayerCar(); if (p != null) list.Add(p);
            // integrasi: rig proyek bernama MobilPemain/MobilAI, tanpa Rigidbody
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == "CarRig" && !list.Contains(mb.transform))
                    list.Add(mb.transform);
            var g = _isGarage ? FindGarageCar() : null; if (g != null && !list.Contains(g)) list.Add(g);
            foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                string n = rb.name.ToLowerInvariant();
                if ((Has(n, Keys.Car) || rb.GetComponentInChildren<WheelCollider>() != null) && !list.Contains(rb.transform)) list.Add(rb.transform);
            }
            if (list.Count == 0) Warn("Tidak ada root mobil ditemukan (Rigidbody + nama car/mobil/WheelCollider, atau tag Player).");
            Count("car_roots", list.Count);
            return list;
        }

        Transform FindPlayerCar()
        {
            try { var go = GameObject.FindGameObjectWithTag("Player"); if (go != null) return go.transform; } catch (UnityException) { }
            foreach (var n in new[] { "MobilPemain", "PlayerCar", "Player", "Car_Player" }) { var go = GameObject.Find(n); if (go != null) return go.transform; }
            var cam = Camera.main; Transform best = null; float bd = 25f;
            if (cam != null)
                foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                { float d = Vector3.Distance(rb.position, cam.transform.position); if (d < bd && rb.mass > 200f) { bd = d; best = rb.transform; } }
            if (best != null) Warn("Mobil pemain ditebak dari Rigidbody terdekat kamera: " + best.name);
            return best;
        }

        Transform FindGarageCar()
        {
            const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == "ShowroomStage")
                    foreach (var f in mb.GetType().GetFields(F))
                    {
                        if (!f.Name.ToLowerInvariant().Contains("car")) continue;
                        var v = f.GetValue(mb);
                        if (v is GameObject go && go != null) return go.transform;
                        if (v is Transform t && t != null) return t;
                    }
            // integrasi: mobil showroom = CarRig aktif di bawah Showroom
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == "CarRig" &&
                    PathName(mb.transform).Contains("showroom")) return mb.transform;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = PathName(r.transform);
                if (Has(n, Keys.Paint) && Has(n, Keys.Car)) return r.transform.root;
            }
            return FindPlayerCar();
        }

        static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 2f);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        static bool IsUnder(Transform t, List<Transform> roots) { foreach (var r in roots) if (r != null && (t == r || t.IsChildOf(r))) return true; return false; }
        static string PathName(Transform t) { var sb = new StringBuilder(); int d = 0; while (t != null && d < 4) { sb.Append(t.name.ToLowerInvariant()).Append('/'); t = t.parent; d++; } return sb.ToString(); }
        static bool Has(string s, string[] keys) { foreach (var k in keys) if (s.Contains(k)) return true; return false; }
        bool HasOrig(Renderer r) { foreach (var o in _origMats) if (o.r == r) return true; return false; }

        Material CloneOf(Material src)
        {
            // clone: jangan pernah menulis ke asset material asli (aman di Editor Play Mode)
            if (_clones.TryGetValue(src, out var m) && m != null) return m;
            m = new Material(src) { name = src.name + "_MR" }; _clones[src] = m; _ours.Add(m); return m;
        }

        // ------------------------------------------------------------------ SMALL UTILS
        static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        static Color Normalize(Color c, float target) { float l = Luma(c); if (l < 1e-4f) return new Color(target, target, target, 1f); var o = c * (target / l); o.a = 1f; return o; }
        static bool IsYellow(Color c) { Color.RGBToHSV(c, out float h, out float s, out _); return h > 0.09f && h < 0.19f && s > 0.4f; }
        static void SetColor(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
        static void SetFloat(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
        static bool TrySetAny(Material m, float v, params string[] props) { bool ok = false; foreach (var p in props) if (m.HasProperty(p)) { m.SetFloat(p, v); ok = true; } return ok; }
        static void KillEmission(Material m) { if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black); m.DisableKeyword("_EMISSION"); }

        Texture2D MakeGrain(int s)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, true) { name = "MR_Grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[s * s]; var rnd = new System.Random(1337);
            for (int i = 0; i < px.Length; i++)
            {
                int x = i % s, y = i / s;
                float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.5f + Mathf.PerlinNoise(x * 0.23f, y * 0.23f) * 0.3f + (float)rnd.NextDouble() * 0.2f;
                byte v = (byte)Mathf.Clamp(200 + (n - 0.5f) * 110f, 0, 255);
                px[i] = new Color32(v, v, v, 255);
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        Texture2D MakeChevron(int s)
        {
            int hgt = s / 2;
            var t = new Texture2D(s, hgt, TextureFormat.RGBA32, true) { name = "MR_Chevron", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[s * hgt]; var yel = new Color32(242, 184, 26, 255); var blk = new Color32(12, 12, 14, 255);
            for (int y = 0; y < hgt; y++) for (int x = 0; x < s; x++)
            {
                float v = Mathf.Abs(y - hgt / 2f); float k = (x + v) / (s / 4f);
                px[y * s + x] = (Mathf.FloorToInt(k) % 2 == 0) ? yel : blk;
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        void Warn(string w) { _warn.Add(w); Debug.LogWarning("[MR_ENV][WARN] " + w); }
        void Count(string k, int add = 1) { _counts.TryGetValue(k, out int v); _counts[k] = v + add; }
        int Cnt(string k) => _counts.TryGetValue(k, out int v) ? v : 0;

        void LogSummary(string pass)
        {
            var sb = new StringBuilder();
            sb.Append($"[MR_ENV] NightLookFix v0.2.2 {pass} scene='{SceneManager.GetActiveScene().name}' mode={(_isGarage ? "GARASI" : "BALAP")}\n");
            var ap = RenderSettings.ambientProbe; var rt = RenderSettings.customReflectionTexture;
            sb.Append($"[MR_ENV] ambient={RenderSettings.ambientMode} sh0=({ap[0, 0]:0.###},{ap[1, 0]:0.###},{ap[2, 0]:0.###}) refl={RenderSettings.defaultReflectionMode} cube={(rt != null ? rt.name : "NULL")} reflInt={RenderSettings.reflectionIntensity:0.##}\n");
            if (_profile != null && _profile.TryGet(out ColorAdjustments ca) && _profile.TryGet(out Bloom bl))
                sb.Append($"[MR_ENV] post exposure={ca.postExposure.value:0.##} contrast={ca.contrast.value} sat={ca.saturation.value} bloom thr={bl.threshold.value} int={bl.intensity.value} sc={bl.scatter.value} prio={_volume.priority}\n");
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            sb.Append($"[MR_ENV] HDR={(urp != null && urp.supportsHDR)} complexLit={(_complexLit != null)} hero={(_hero != null)} head={(_head != null)} cockpit={IsCockpitActive()}\n");
            sb.Append("[MR_ENV] counts:"); foreach (var kv in _counts) sb.Append($" {kv.Key}={kv.Value}"); sb.Append('\n');
            sb.Append($"[MR_ENV] warnings={_warn.Count}");
            Debug.Log(sb.ToString());
        }
    }
}
