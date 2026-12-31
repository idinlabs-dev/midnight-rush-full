// =============================================================================
//  Midnight Rush - DayHudTheme.cs  (v0.3.9 — Midnight Cyan Studio Theme)
//  Selaras dengan referensi UI user (2248082/2248081/2248086): aksen electric
//  cyan (#00E5FF), panel dark translucent slate, teks putih tajam.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MidnightRush.Arenas;

namespace MidnightRush.Graphics
{
    [DefaultExecutionOrder(10100)]
    public class DayHudTheme : MonoBehaviour
    {
        public static readonly Color Cyan = new Color(0f, 0.90f, 1f, 1f);
        public static readonly Color Glass = new Color(0.03f, 0.06f, 0.11f, 0.78f);
        public static readonly Color DarkText = new Color(0.02f, 0.06f, 0.09f, 1f);
        public static readonly Color White = new Color(0.96f, 0.98f, 1f, 1f);

        static DayHudTheme _inst;
        readonly List<Graphic> _g = new List<Graphic>();
        readonly Dictionary<Graphic, Color?> _forced = new Dictionary<Graphic, Color?>();
        float _next;

        static bool Off
        {
            get
            {
#if MR_DAYHUD_OFF
                return true;
#else
                return PlayerPrefs.GetInt("MR_DAYHUD_OFF", 0) == 1;
#endif
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Off || _inst != null) return;
            var go = new GameObject("MR_DayHudTheme"); DontDestroyOnLoad(go); _inst = go.AddComponent<DayHudTheme>();
        }
        void Awake() { SceneManager.sceneLoaded += (s, m) => { _next = 0; }; }

        void LateUpdate()
        {
            if (Time.unscaledTime >= _next) { _next = Time.unscaledTime + 1.2f; Rescan(); }
            for (int i = 0; i < _g.Count; i++)
            {
                var g = _g[i]; if (g == null) continue;
                Color c = g.color;
                Color target = _forced.TryGetValue(g, out var f) && f.HasValue
                    ? new Color(f.Value.r, f.Value.g, f.Value.b, c.a)
                    : Map(c);
                if (target != c) g.color = target;
            }
        }

        void Rescan()
        {
            _g.Clear(); _forced.Clear();
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (b == null || b.name.StartsWith("MR_")) continue;
                string l = MRUtil.LabelOf(b).Trim().ToUpperInvariant();
                if (l.Contains("MULAI BALAP") || l.Contains("GUNAKAN MOBIL") || l.Contains("BALAP LAGI"))
                {
                    if (b.targetGraphic != null) _forced[b.targetGraphic] = Cyan;
                    foreach (var g in b.GetComponentsInChildren<Graphic>(true))
                        if (MRUtil.GetText(g) != null) _forced[g] = DarkText;
                    var cb = b.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(0.85f, 1f, 1f);
                    cb.pressedColor = new Color(0.70f, 0.96f, 1f);
                    cb.selectedColor = Color.white;
                    b.colors = cb;
                }
            }
        }

        public static Color Map(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s > 0.35f && v > 0.35f && h > 0.78f && h < 0.97f)
                return new Color(Cyan.r, Cyan.g, Cyan.b, c.a);
            return c;
        }
    }
}
