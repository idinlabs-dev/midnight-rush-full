// =============================================================================
//  Midnight Rush - DayLookFix.cs  v0.4.0 "Neon Look"
//  Nama class dipertahankan (dipanggil file lain), isinya diganti total:
//   - 4 suasana sesuai konsep: Kota Neon malam hujan, Jalan Tol senja biru,
//     Pegunungan sunset emas, Ngarai Gurun siang hangat.
//   - Semua material dunia memakai shader di Resources/MRShaders (tidak ter-strip),
//     tidak bergantung pada HDR / post-processing / reflection probe.
//  Log: [MR_LOOK]
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.Graphics
{
    public class LookPreset
    {
        public Color zenith, horizon, ground, neonA, neonB, sun, amb, ambGround, fog, cloud, ridge, road;
        public Vector3 sunDir;
        public float fogDensity, night, wet, city, ridgeOn, mesa, stars, clouds;
    }

    public class DayLookFix : MonoBehaviour
    {
        public static DayLookFix Instance { get; private set; }
        public static bool Disabled { get { return PlayerPrefs.GetInt("MR_DAYLOOK_OFF", 0) == 1; } }

        // field lama dipertahankan agar tes/kode lama tetap kompilasi
        public float exposure = 0f, contrast = 0f, saturation = 0f;
        public float bloomThreshold = 1.1f, bloomIntensity = 0.45f, bloomScatter = 0.55f, vignette = 0.2f;
        public float maxAlbedoLuma = 0.85f, paintMetallic = 0.5f, paintSmoothness = 0.9f, clearcoat = 1f;
        public bool allowComplexLitSwap = false;
        public Color floorShowroom = new Color(0.035f, 0.045f, 0.065f);
        public Color roadCity = new Color(0.14f, 0.16f, 0.22f);
        public Color concrete = new Color(0.36f, 0.38f, 0.42f);

        static bool _race;
        static int _arena;
        static GameObject _track;
        static readonly Dictionary<string, Shader> _shaders = new Dictionary<string, Shader>();
        readonly Dictionary<Material, Material> _converted = new Dictionary<Material, Material>();
        Material _sky;
        Light _sun;

        public static Shader Load(string name)
        {
            Shader s;
            if (_shaders.TryGetValue(name, out s) && s != null) return s;
            s = Resources.Load<Shader>("MRShaders/" + name);
            if (s == null) Debug.LogError("[MR_LOOK] Shader hilang: Resources/MRShaders/" + name);
            _shaders[name] = s;
            return s;
        }

        static DayLookFix Ensure()
        {
            if (Instance == null)
            {
                var go = new GameObject("MR_DayLookFix");
                if (Application.isPlaying) DontDestroyOnLoad(go);
                Instance = go.AddComponent<DayLookFix>();
            }
            return Instance;
        }

        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        static Color C3(float[] a) { return new Color(a[0], a[1], a[2], 1f); }

        public static LookPreset Preset(int arena)
        {
            var raja = MidnightRush.Arenas.MRArenaRajaDaftar.CariArena(arena);
            if (raja != null)
            {
                bool basah = raja.kilapJalan < 0.5f;
                return new LookPreset { zenith = C3(raja.langitAtas), horizon = C3(raja.cakrawala), ground = C3(raja.ambTanah),
                    neonA = C3(raja.cakrawala), neonB = C3(raja.cakrawala), sun = C(Mathf.Min(1f, raja.matahari[0]), Mathf.Min(1f, raja.matahari[1]), Mathf.Min(1f, raja.matahari[2])),
                    sunDir = new Vector3(raja.arahMatahari[0], raja.arahMatahari[1], raja.arahMatahari[2]),
                    amb = C3(raja.ambLangit), ambGround = C3(raja.ambTanah), fog = C3(raja.cakrawala), fogDensity = 0.003f,
                    cloud = C3(raja.cakrawala), ridge = C3(raja.ambTanah), road = C(0.18f, 0.18f, 0.20f),
                    night = raja.malam ? 1f : 0f, wet = basah ? 0.4f : 0f, city = 0f, ridgeOn = 0f, mesa = 0f, stars = raja.malam ? 0.5f : 0f, clouds = 0.6f };
            }
            switch (arena)
            {
                case 4: // Cikampek-Purwakarta: siang cerah (dunia memakai MRCikampekWorld)
                    return new LookPreset { zenith = C(0.24f, 0.45f, 0.80f), horizon = C(0.66f, 0.76f, 0.88f), ground = C(0.22f, 0.25f, 0.16f),
                        neonA = C(1f, 0.85f, 0.6f), neonB = C(1f, 0.6f, 0.4f), sun = C(1.0f, 0.94f, 0.83f), sunDir = new Vector3(0.533f, 0.755f, -0.382f),
                        amb = C(0.62f, 0.70f, 0.86f), ambGround = C(0.40f, 0.36f, 0.28f), fog = C(0.63f, 0.71f, 0.80f), fogDensity = 0.0022f,
                        cloud = C(1f, 0.98f, 0.95f), ridge = C(0.20f, 0.32f, 0.30f), road = C(0.20f, 0.20f, 0.21f),
                        night = 0f, wet = 0f, city = 0f, ridgeOn = 1f, mesa = 0f, stars = 0f, clouds = 0.6f };
                case 5: // Bukit Halimun: mendung berkabut habis hujan (dunia memakai MRBukitWorld)
                    return new LookPreset { zenith = C(0.52f, 0.60f, 0.66f), horizon = C(0.66f, 0.72f, 0.72f), ground = C(0.10f, 0.11f, 0.07f),
                        neonA = C(0.50f, 0.58f, 0.52f), neonB = C(0.52f, 0.56f, 0.60f), sun = C(0.72f, 0.74f, 0.72f), sunDir = new Vector3(0.35f, 0.82f, 0.45f),
                        amb = C(0.58f, 0.66f, 0.68f), ambGround = C(0.22f, 0.22f, 0.15f), fog = C(0.66f, 0.72f, 0.72f), fogDensity = 0.0045f,
                        cloud = C(0.80f, 0.83f, 0.84f), ridge = C(0.14f, 0.24f, 0.18f), road = C(0.14f, 0.10f, 0.07f),
                        night = 0f, wet = 0.3f, city = 0f, ridgeOn = 1f, mesa = 0f, stars = 0f, clouds = 0.9f };
                default: // showroom/menu: malam neon
                    return new LookPreset { zenith = C(0.012f, 0.022f, 0.085f), horizon = C(0.17f, 0.11f, 0.36f), ground = C(0.015f, 0.02f, 0.045f),
                        neonA = C(0.04f, 0.82f, 1f), neonB = C(1f, 0.10f, 0.70f), sun = C(0.22f, 0.30f, 0.55f), sunDir = new Vector3(-0.4f, 0.7f, -0.55f),
                        amb = C(0.30f, 0.36f, 0.64f), ambGround = C(0.17f, 0.11f, 0.25f), fog = C(0.085f, 0.07f, 0.21f), fogDensity = 0.0034f,
                        cloud = C(0.13f, 0.10f, 0.24f), ridge = C(0.02f, 0.03f, 0.08f), road = C(0.055f, 0.062f, 0.088f),
                        night = 1f, wet = 1f, city = 1f, ridgeOn = 0f, stars = 0.6f, clouds = 0.7f };
            }
        }

        static LookPreset Showroom()
        {
            var p = Preset(0);
            p.sun = C(0.55f, 0.66f, 0.88f); p.sunDir = new Vector3(-0.3f, 0.8f, -0.5f);
            p.amb = C(0.36f, 0.44f, 0.68f); p.ambGround = C(0.14f, 0.12f, 0.24f);
            p.fog = C(0.02f, 0.03f, 0.07f); p.fogDensity = 0.006f; p.road = C(0.02f, 0.026f, 0.045f);
            return p;
        }

        public void ApplyGlobals(LookPreset p)
        {
            Shader.SetGlobalColor("_MR_Zenith", p.zenith); Shader.SetGlobalColor("_MR_Horizon", p.horizon);
            Shader.SetGlobalColor("_MR_Ground", p.ground); Shader.SetGlobalColor("_MR_NeonA", p.neonA);
            Shader.SetGlobalColor("_MR_NeonB", p.neonB); Shader.SetGlobalColor("_MR_SunColor", p.sun);
            Shader.SetGlobalColor("_MR_Amb", p.amb); Shader.SetGlobalColor("_MR_AmbGround", p.ambGround);
            Shader.SetGlobalColor("_MR_Fog", p.fog); Shader.SetGlobalVector("_MR_SunDir", p.sunDir.normalized);
            Shader.SetGlobalFloat("_MR_FogDensity", p.fogDensity); Shader.SetGlobalFloat("_MR_Night", p.night);
            Shader.SetGlobalFloat("_MR_Wet", p.wet);

            var skyShader = Load("MRSky");
            if (skyShader != null)
            {
                if (_sky == null) _sky = new Material(skyShader) { name = "MR_Sky" };
                _sky.SetFloat("_PanoOn", 0f); _sky.SetFloat("_City", p.city); _sky.SetFloat("_Ridge", p.ridgeOn); _sky.SetFloat("_Mesa", p.mesa);
                _sky.SetFloat("_Stars", p.stars); _sky.SetFloat("_Cloud", p.clouds);
                _sky.SetColor("_CloudColor", p.cloud); _sky.SetColor("_RidgeColor", p.ridge);
                RenderSettings.skybox = _sky;
            }

            // untuk material URP/Lit yang tersisa (poster, rangka)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.amb; RenderSettings.ambientEquatorColor = Color.Lerp(p.amb, p.ambGround, 0.5f);
            RenderSettings.ambientGroundColor = p.ambGround;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = p.fog; RenderSettings.fogDensity = p.fogDensity * 0.8f;
        }

        public static void EnterRace(GameObject trackRoot, Spline spline, int arena, float halfWidth)
        {
            if (Disabled || trackRoot == null || spline == null) return;
            var look = Ensure();
            _race = true; _arena = arena; _track = trackRoot;
            var p = Preset(arena);
            look.ApplyGlobals(p);
            look.ApplySun(p, true);
            if (trackRoot.transform.Find("MR_World") == null && trackRoot.transform.Find("MR_NeonDecor") == null)
            {
                look.Convert(trackRoot, arena);
                NeonDecor.Build(trackRoot, spline, arena, halfWidth, p);
            }
            look.ApplyCamera(p, arena == 0);
        }

        // Jelajah Karawang: kota terbuka tanpa spline (tanpa dekorasi neon per trek)
        public static void EnterTerbuka(int arena)
        {
            if (Disabled) return;
            var look = Ensure();
            _race = true; _arena = arena; _track = null;
            var p = Preset(arena);
            look.ApplyGlobals(p);
            look.ApplySun(p, true);
            look.ApplyCamera(p, false);
        }

        // Jelajah Karawang: malam kota (langit gelap berpendar, jalan basah, kabut tipis)
        public static void EnterKarawangMalam()
        {
            if (Disabled) return;
            var look = Ensure();
            _race = true; _arena = 1; _track = null;
            var p = Preset(1);
            p.zenith = C(0.015f, 0.022f, 0.07f); p.horizon = C(0.20f, 0.13f, 0.27f);
            p.amb = C(0.40f, 0.44f, 0.66f); p.ambGround = C(0.20f, 0.15f, 0.20f);
            p.fog = C(0.115f, 0.105f, 0.20f); p.fogDensity = 0.0021f;
            p.night = 1f; p.wet = 0.8f; p.stars = 0.6f; p.clouds = 0.35f; p.ridgeOn = 0f;
            look.ApplyGlobals(p);
            var pano = Resources.Load<Texture2D>("Karawang/tex/langit");
            if (pano != null && RenderSettings.skybox != null)
            {
                RenderSettings.skybox.SetTexture("_Pano", pano);
                RenderSettings.skybox.SetFloat("_PanoOn", 1f);
            }
            look.ApplySun(p, true);
            look.ApplyCamera(p, false);
        }

        public static void EnterShowroom()
        {
            if (Disabled) return;
            var look = Ensure();
            _race = false;
            var p = Showroom();
            look.ApplyGlobals(p);
            look.ApplySun(p, false);
            look.ApplyCamera(p, false);
        }

        public static void Refresh()
        {
            if (Instance == null || Disabled) return;
            var p = _race ? Preset(_arena) : Showroom();
            Instance.ApplyGlobals(p);
            Instance.ApplySun(p, _race);
        }

        public void ApplyNowForTest() { Instance = this; ApplyGlobals(_race ? Preset(_arena) : Showroom()); }

        void ApplySun(LookPreset p, bool race)
        {
            if (_sun == null)
            {
                var go = new GameObject("MR_DaySun"); go.transform.SetParent(transform, false);
                _sun = go.AddComponent<Light>(); _sun.type = LightType.Directional;
                _sun.shadows = LightShadows.None;
            }
            _sun.enabled = race;
            _sun.color = p.sun; _sun.intensity = 1.1f;
            _sun.transform.rotation = Quaternion.LookRotation(-p.sunDir.normalized);
            RenderSettings.sun = _sun;
            if (race)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l != _sun && l.type == LightType.Directional) l.enabled = false;
        }

        void ApplyCamera(LookPreset p, bool rain)
        {
            var cam = Camera.main;
            if (cam == null) return;
            cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = p.fog;
            cam.farClipPlane = 900f;
            cam.nearClipPlane = 0.25f;
            RainOverlay.Set(cam, rain);
        }

        static bool Has(string s, params string[] keys) { foreach (var k in keys) if (s.Contains(k)) return true; return false; }

        // ganti material Lit dunia ke shader v4 (klon, cache material asli tidak diubah)
        void Convert(GameObject root, int arena)
        {
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || src.shader == null) continue;
                    string name = (r.name + " " + src.name).ToLowerInvariant();
                    if (Has(name, "banner", "poster", "billboard", "checker", "startfinish")) continue;
                    // skyline silinder lama & overlay marka lama diganti langit/marka v4
                    if (Has(name, "skyline", "marka", "marking", "lanemark")) { r.enabled = false; continue; }
                    string sn = src.shader.name;
                    if (!sn.Contains("Lit") || sn.Contains("Unlit")) continue;

                    Material m;
                    if (!_converted.TryGetValue(src, out m) || m == null)
                    {
                        bool building = Has(name, "gedung", "fasad", "facade", "building", "tower");
                        var sh = Load(building ? "MRBuilding" : "MRSurface");
                        if (sh == null) continue;
                        m = new Material(sh) { name = src.name + "_v4" };
                        if (!building)
                        {
                            Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.gray;
                            Texture t = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
                            m.SetColor("_BaseColor", c);
                            if (t != null)
                            {
                                m.SetTexture("_BaseMap", t);
                                m.SetTextureScale("_BaseMap", src.GetTextureScale("_BaseMap"));
                                m.SetFloat("_Detail", 0.15f);
                            }
                            if (Has(name, "rock", "cliff", "batu", "tebing", "canyon", "mesa", "wall", "dinding")) m.SetFloat("_Strata", 1f);
                            if (Has(name, "leaf", "daun", "pine", "foliage", "grass", "rumput", "shrub", "tree", "pohon")) m.SetFloat("_Cull", 0f);
                            if (Has(name, "lampujalan", "kepalalampu")) m.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.45f) * 1.6f);
                            if (Has(name, "trotoar")) m.SetColor("_BaseColor", c * 0.45f);
                            if (Has(name, "tanahkota")) m.SetColor("_BaseColor", new Color(0.08f, 0.09f, 0.13f));
                        }
                        _converted[src] = m;
                    }
                    mats[i] = m; changed = true; n++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            Debug.Log("[MR_LOOK] arena " + arena + " material diganti: " + n);
        }
    }
}
