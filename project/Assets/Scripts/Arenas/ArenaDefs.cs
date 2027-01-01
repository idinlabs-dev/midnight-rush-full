// =============================================================================
//  Midnight Rush - ArenaDefs.cs  (v0.3.0 Day Look + 4 Arena)
//  Definisi 5 arena, profil cahaya terang per arena, simpanan pilihan (MR_ARENA),
//  deteksi jenis scene, dan utilitas bersama (reflection aman, teks UI, warna).
//  Taruh semua file v0.3.0 di Assets/Scripts/Arenas/ (DayLookFix & DayHudTheme boleh di Graphics/).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MidnightRush.Arenas
{
    public enum ArenaId { KotaSenja = 0, JalanTol = 1, Pegunungan = 2, NgaraiGurun = 3, CikampekPurwakarta = 4, BukitHalimun = 5 }
    public enum SideKind { CityKeep, TollGrass, MountainCliff, MountainDrop, CanyonWall }

    [Serializable]
    public class LightProfile
    {
        public Vector3 sunEuler = new Vector3(28f, -135f, 0f);
        public Color sunColor = new Color(1f, 0.91f, 0.80f);
        public float sunIntensity = 1.6f;
        public Color skyTint = new Color(0.55f, 0.65f, 0.80f);
        public Color skyGround = new Color(0.40f, 0.38f, 0.36f);
        public float skyExposure = 1.25f, sunSize = 0.04f, atmosphere = 1.0f;
        public Color ambSky = new Color(0.62f, 0.70f, 0.84f);
        public Color ambEquator = new Color(0.60f, 0.58f, 0.55f);
        public Color ambGround = new Color(0.28f, 0.26f, 0.23f);
        public Color fogColor = new Color(0.74f, 0.77f, 0.82f);
        public float fogDensity = 0.004f;
        public float whiteBalance = 0f;
        public float shadowDistance = 80f;
        public float farClip = 650f;
    }

    [Serializable]
    public class ArenaDef
    {
        public ArenaId id;
        public string key, displayName, subtitle;
        public int laps = 2;
        public bool useExistingScene;       // Kota Senja: trek & kota lama dipakai
        public float halfWidth = 5f, shoulder = 1.5f;
        public int lanes = 2;
        public bool centerYellow;           // marka tengah kuning (pegunungan/gurun)
        public Color asphalt = new Color(0.42f, 0.42f, 0.44f);
        public Color shoulderColor = new Color(0.30f, 0.30f, 0.30f);
        public Color groundColor = new Color(0.30f, 0.38f, 0.20f);
        public SideKind innerSide = SideKind.TollGrass, outerSide = SideKind.TollGrass;
        public bool guardrailInner, guardrailOuter;
        public float aiMaxSpeed = 50f;      // m/s
        public float aiLatAcc = 9f;         // m/s^2
        public LightProfile light = new LightProfile();
        public Color thumbTop = Color.white, thumbBottom = Color.gray;
        [NonSerialized] public Func<Vector3[]> controlPoints;
    }

    public static class ArenaDefs
    {
        public static readonly ArenaDef[] All = Build();
        public static ArenaDef Get(ArenaId id) { foreach (var a in All) if (a.id == id) return a; return All[0]; }
        public static ArenaDef Current => Get(ArenaSave.Selected);

        static ArenaDef[] Build()
        {
            // Hanya dua arena resmi: Cikampek-Purwakarta + Bukit Halimun.
            var daftar = new List<ArenaDef> { ArenaCikampekPurwakarta.Def(), ArenaBukitHalimun.Def() };
            // arena khusus duel Raja (tidak muncul di Pilih Arena)
            foreach (var a in MRArenaRajaDaftar.Semua) daftar.Add(MRArenaRajaRute.Def(a));
            return daftar.ToArray();
        }
    }

    // ---------------------------------------------------------------- SIMPANAN
    public static class ArenaSave
    {
        public const string Key = "MR_ARENA";
        public static event Action<ArenaId> Changed;
        public static ArenaId Selected
        {
            get { return (ArenaId)MRArenaResmi.Petakan(PlayerPrefs.GetInt(Key, (int)ArenaId.CikampekPurwakarta)); }
            set
            {
                value = (ArenaId)MRArenaResmi.Petakan((int)value);
                PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.SetString(Key + "_KEY", ArenaDefs.Get(value).key); PlayerPrefs.Save();
                Debug.Log($"[MR_ARENA] Arena dipilih & disimpan: {ArenaDefs.Get(value).displayName} ({(int)value})");
                Changed?.Invoke(value);
            }
        }
    }

    // ---------------------------------------------------------------- SCENE
    public enum SceneKind { Menu, Garage, Race }

    public static class MRScene
    {
        static readonly string[] RaceTypes = { "Track", "CameraRig", "ChaseCamMode", "RaceManager", "LapManager", "RaceController", "LapCounter" };
        public static SceneKind Detect()
        {
            string n = SceneManager.GetActiveScene().name.ToLowerInvariant();
            if (n.Contains("race") || n.Contains("balap") || n.Contains("track") || n.Contains("game")) return SceneKind.Race;
            if (n.Contains("garage") || n.Contains("garasi") || n.Contains("showroom")) return SceneKind.Garage;
            if (n.Contains("menu") || n.Contains("main") || n.Contains("title")) return SceneKind.Menu;
            foreach (var mb in MRUtil.AllBehaviours())
            {
                string t = mb.GetType().Name;
                foreach (var r in RaceTypes) if (t == r) return SceneKind.Race;
            }
            foreach (var g in MRUtil.AllTexts()) { var s = MRUtil.GetText(g); if (s != null && s.ToUpperInvariant().Contains("KM/JAM")) return SceneKind.Race; }
            foreach (var mb in MRUtil.AllBehaviours()) if (mb.GetType().Name == "ShowroomStage") return SceneKind.Garage;
            return SceneKind.Menu;
        }
    }

    // ---------------------------------------------------------------- UTIL
    public static class MRUtil
    {
        public const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly Dictionary<Type, PropertyInfo> _textProp = new Dictionary<Type, PropertyInfo>();

        public static MonoBehaviour[] AllBehaviours() => UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);

        public static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types; try { types = asm.GetTypes(); } catch { continue; }
                foreach (var t in types) if (t.Name == name || t.FullName == name) return t;
            }
            return null;
        }

        // Teks UI generik: UnityEngine.UI.Text dan TMP_Text sama-sama Graphic dengan property "text".
        public static List<UnityEngine.UI.Graphic> AllTexts()
        {
            var list = new List<UnityEngine.UI.Graphic>();
            foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None))
                if (g != null && TextProp(g.GetType()) != null) list.Add(g);
            return list;
        }
        static PropertyInfo TextProp(Type t)
        {
            if (_textProp.TryGetValue(t, out var p)) return p;
            p = t.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
            if (p != null && (p.PropertyType != typeof(string) || !p.CanWrite)) p = null;
            _textProp[t] = p; return p;
        }
        public static string GetText(UnityEngine.UI.Graphic g) { var p = g != null ? TextProp(g.GetType()) : null; return p != null ? p.GetValue(g) as string : null; }
        public static void SetText(UnityEngine.UI.Graphic g, string s) { var p = g != null ? TextProp(g.GetType()) : null; if (p != null) p.SetValue(g, s); }
        public static string LabelOf(Component c)
        {
            foreach (var g in c.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) { var s = GetText(g); if (!string.IsNullOrEmpty(s)) return s; }
            return "";
        }

        public static Transform FindPlayerCar()
        {
            try { var go = GameObject.FindGameObjectWithTag("Player"); if (go != null) return RootWithRb(go.transform); } catch (UnityException) { }
            foreach (var n in new[] { "PlayerCar", "Player", "Car_Player", "MobilPemain" }) { var go = GameObject.Find(n); if (go != null) return RootWithRb(go.transform); }
            var cam = Camera.main; Transform best = null; float bd = 30f;
            if (cam != null)
                foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                { float d = Vector3.Distance(rb.position, cam.transform.position); if (d < bd && rb.mass > 200f) { bd = d; best = rb.transform; } }
            if (best != null) Debug.LogWarning("[MR_ARENA][WARN] Mobil pemain ditebak (Rigidbody terdekat kamera): " + best.name);
            return best;
        }
        static Transform RootWithRb(Transform t) { var rb = t.GetComponentInParent<Rigidbody>(); if (rb == null) rb = t.GetComponentInChildren<Rigidbody>(); return rb != null ? rb.transform : t; }

        public static List<Rigidbody> FindCars()
        {
            var list = new List<Rigidbody>();
            foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (rb == null || rb.name.StartsWith("MR_")) continue;
                string n = rb.name.ToLowerInvariant();
                bool carName = n.Contains("car") || n.Contains("mobil") || n.Contains("vehicle") || n.Contains("racer") || n.Contains("opponent") || n.Contains("player") || n.Contains("ai");
                if ((carName && rb.mass > 100f) || rb.GetComponentInChildren<WheelCollider>() != null)
                    if (rb.GetComponentInParent<Rigidbody>() == rb) list.Add(rb);
            }
            return list;
        }

        public static bool IsUnderAny(Transform t, IList<Transform> roots) { foreach (var r in roots) if (r != null && (t == r || t.IsChildOf(r))) return true; return false; }
        public static bool Has(string s, params string[] keys) { foreach (var k in keys) if (s.Contains(k)) return true; return false; }
        public static string PathName(Transform t) { var sb = new System.Text.StringBuilder(); int d = 0; while (t != null && d < 4) { sb.Append(t.name.ToLowerInvariant()).Append('/'); t = t.parent; d++; } return sb.ToString(); }
        public static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        public static void SetColor(Material m, string p, Color c) { if (m != null && m.HasProperty(p)) m.SetColor(p, c); }
        public static void SetFloat(Material m, string p, float v) { if (m != null && m.HasProperty(p)) m.SetFloat(p, v); }
        public static void KillEmission(Material m) { if (m == null) return; if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black); m.DisableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }

        static Shader _lit, _unlit;
        public static Shader Lit { get { if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit"); if (_lit == null) Debug.LogWarning("[MR_ARENA][WARN] Shader URP/Lit tidak ada di build (tambahkan ke Always Included)."); return _lit; } }
        public static Shader Unlit { get { if (_unlit == null) _unlit = Shader.Find("Universal Render Pipeline/Unlit"); return _unlit != null ? _unlit : Lit; } }

        public static Material NewLit(string name, Color c, float smooth, float metal = 0f, Texture tex = null, Vector2? tiling = null)
        {
            var m = new Material(Lit) { name = name, enableInstancing = true };
            SetColor(m, "_BaseColor", c); SetFloat(m, "_Smoothness", smooth); SetFloat(m, "_Metallic", metal);
            if (tex != null && m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value); }
            KillEmission(m); return m;
        }
    }
}
