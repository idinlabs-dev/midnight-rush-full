using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MidnightRush
{
    // Tombol tahan (multi-touch): gas/rem/belok/nitro bersamaan.
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held;
        Image img;
        Color normal, pressed;
        void Awake() { img = GetComponent<Image>(); }
        public void SetColors(Color n, Color p) { normal = n; pressed = p; if (img) img.color = n; }
        public void OnPointerDown(PointerEventData e) { Held = true; if (img) img.color = pressed; }
        public void OnPointerUp(PointerEventData e) { Held = false; if (img) img.color = normal; }
        public void OnPointerExit(PointerEventData e) { Held = false; if (img) img.color = normal; }
    }

    public class Bootstrap : MonoBehaviour
    {
        enum Screen { Splash, Menu, Arena, Mobil, Garasi, Pengaturan, Balap, Hasil }
        Screen screen = Screen.Splash;

        Camera cam;
        Canvas canvas;
        Font font;
        readonly Dictionary<Screen, GameObject> panels = new Dictionary<Screen, GameObject>();
        Text coinText, profileText;
        Image splashBar;

        // showroom
        GameObject showroom;
        CarRig showCar;
        float showAngle = 35f;

        // race
        Spline spline;
        GameObject trackRoot;
        CarRig playerRig;
        CarPhysics player = new CarPhysics();
        readonly List<AICar> aiCars = new List<AICar>();
        SkidTrail skidL, skidR;
        ParticleSystem sparks;
        enum RacePhase { Countdown, Racing, Finished }
        RacePhase phase;
        float countdownT, raceTime, lapTime, bestLapRace, finishTimer;
        int playerLap, playerIdx;
        float playerProgress, lastProgressS;
        float driftBanked;
        bool paused;
        Vector3 camPosSmooth;
        float camFov = 62f;
        float shake;

        // HUD refs
        Text hudPos, hudLap, hudSpeed, hudDrift, hudCount, hudMsg;
        Image nitroFill;
        RectTransform minimapDots;
        Image[] mapDots;
        HoldButton btnLeft, btnRight, btnGas, btnBrake, btnNitro;
        GameObject pausePanel, hudRoot;

        // audio
        AudioSource engineSrc, fxSrc, driftSrc;
        AudioClip clipNitro, clipCrash, clipBeep, clipGo;

        // hasil
        Text hasilTitle, hasilBody;

        // garasi/pengaturan label
        Text paintNameText, liveryNameText, qualityNameText, qualityDescText;
        readonly List<Image> paintSwatches = new List<Image>();

        class AICar
        {
            public CarRig Rig;
            public float S;          // jarak sepanjang spline
            public float Speed;
            public float Lane;       // offset lateral
            public float LaneTarget;
            public float Skill;      // 0.9..1.02
            public int Lap = 1;
            public float Progress;
            public bool Finished;
            public float FinishTime;
        }

        void Awake()
        {
            GameSave.Load();
            QualityApplier.BuildPost();
            QualityApplier.Apply(GameSave.Data.quality);

            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f);
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 900f;
            cam.fieldOfView = 62f;
            var camData = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (camData == null) camData = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildSplash(); BuildMenu(); BuildArena(); BuildMobil(); BuildGarasi(); BuildPengaturan(); BuildHud(); BuildHasil();
            BuildAudio();
            BuildShowroom();
            Show(Screen.Splash);
            Invoke(nameof(ToMenu), 2.4f);
        }

        // ================= UI helpers =================
        void BuildCanvas()
        {
            var go = new GameObject("Canvas");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        GameObject Panel(Screen s)
        {
            var go = new GameObject("Panel_" + s);
            go.transform.SetParent(canvas.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            // Semua layar memakai satu root fullscreen. CanvasGroup memastikan layar
            // nonaktif tidak ikut menerima raycast walaupun ada child Graphic aktif.
            go.AddComponent<CanvasGroup>();
            panels[s] = go;
            return go;
        }

        RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }

        Image Img(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            Color color, Texture2D tex = null)
        {
            var rt = Rect(parent, name, aMin, aMax, oMin, oMax);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = color;
            if (tex != null)
            {
                im.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                im.preserveAspect = false;
            }
            return im;
        }

        Text Txt(Transform parent, string text, int size, Color color, TextAnchor anchor,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool italic = true)
        {
            var rt = Rect(parent, "Txt", aMin, aMax, oMin, oMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = color;
            t.alignment = anchor;
            t.fontStyle = italic ? FontStyle.BoldAndItalic : FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.75f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        Button Btn(Transform parent, string label, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            System.Action onClick, bool primary = false, int fontSize = 40)
        {
            var rt = Rect(parent, "Btn_" + label, aMin, aMax, oMin, oMax);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = primary ? Palette.Cyan : new Color(0.05f, 0.08f, 0.13f, 0.88f);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = im;
            var colors = btn.colors;
            colors.highlightedColor = primary ? new Color(0.5f, 1f, 1f) : new Color(0.10f, 0.22f, 0.32f, 0.95f);
            colors.pressedColor = Palette.Magenta;
            btn.colors = colors;
            // garis aksen kiri
            Img(rt, "Aksen", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(7, 0),
                primary ? Color.white : Palette.Cyan);
            Txt(rt, label, fontSize, primary ? new Color(0.02f, 0.08f, 0.10f) : Color.white,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(34, 0), new Vector2(-10, 0));
            btn.onClick.AddListener(() => { PlayBeep(880f); onClick(); });
            return btn;
        }

        void Header(Transform parent, string title, System.Action back)
        {
            Img(parent, "HeaderBg", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -104), Vector2.zero,
                new Color(0.03f, 0.05f, 0.09f, 0.92f));
            Btn(parent, "‹ KEMBALI", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(24, -88), new Vector2(300, -20), back, false, 32);
            Txt(parent, title, 52, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.25f, 1), new Vector2(0.75f, 1), new Vector2(0, -96), new Vector2(0, -8));
            coinText = Txt(parent, "", 38, Palette.Gold, TextAnchor.MiddleRight,
                new Vector2(0.72f, 1), new Vector2(1, 1), new Vector2(0, -88), new Vector2(-36, -16));
            RefreshCoins();
        }

        void RefreshCoins()
        {
            string s = "● " + GameSave.Data.coins.ToString("N0").Replace(",", ".");
            if (coinText != null) coinText.text = s;
            if (profileText != null)
                profileText.text = $"PEMBALAP 01\nLV {GameSave.Data.level}    {s} koin";
        }

        void Show(Screen s)
        {
            screen = s;
            // Matikan semua layar lebih dulu, lalu aktifkan tepat satu layar.
            // SetActive(false) + CanvasGroup menutup render, input, dan raycast layar lama.
            foreach (var kv in panels)
            {
                bool active = kv.Key == s;
                var cg = kv.Value.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = active ? 1f : 0f;
                    cg.interactable = active;
                    cg.blocksRaycasts = active;
                }
                kv.Value.SetActive(active);
            }
            if (panels.TryGetValue(s, out var activePanel))
                activePanel.transform.SetAsLastSibling();
            bool showroomVisible = s == Screen.Menu || s == Screen.Mobil || s == Screen.Garasi;
            if (showroom != null) showroom.SetActive(showroomVisible);
            if (trackRoot != null) trackRoot.SetActive(s == Screen.Balap || s == Screen.Hasil);
            RefreshCoins();
        }

        void ToMenu() { Show(Screen.Menu); }

        // ================= Layar =================
        void BuildSplash()
        {
            var p = Panel(Screen.Splash);
            Img(p.transform, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                Color.white, Res.Ui("splash_bg"));
            Img(p.transform, "Gelap", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.02f, 0.05f, 0.45f));
            Txt(p.transform, "MIDNIGHT RUSH", 118, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.58f), new Vector2(0, -70), new Vector2(0, 70));
            Txt(p.transform, "S T R E E T   R A C I N G", 42, Palette.Cyan, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.50f), new Vector2(0.9f, 0.50f), new Vector2(0, -34), new Vector2(0, 34));
            Txt(p.transform, "Memuat Kota Neon…", 32, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.16f), new Vector2(0.7f, 0.16f), new Vector2(0, -26), new Vector2(0, 26), italic: false);
            var barBg = Img(p.transform, "BarBg", new Vector2(0.32f, 0.11f), new Vector2(0.68f, 0.11f),
                new Vector2(0, -9), new Vector2(0, 9), new Color(1, 1, 1, 0.18f));
            splashBar = Img(barBg.transform, "Bar", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero,
                Palette.Cyan);
        }

        void BuildMenu()
        {
            var p = Panel(Screen.Menu);
            // latar: turunan konsep (kanan) + gradasi gelap kiri; mobil 3D showroom di kanan bawah
            Img(p.transform, "Bg", new Vector2(0.30f, 0), Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.75f, 0.8f, 0.9f, 1f), Res.Ui("menu_bg"));
            Img(p.transform, "GelapKiri", Vector2.zero, new Vector2(0.46f, 1), Vector2.zero, Vector2.zero,
                new Color(0.015f, 0.03f, 0.06f, 0.96f));
            Img(p.transform, "GelapBawah", new Vector2(0, 0), new Vector2(1, 0.20f), Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.02f, 0.05f, 0.55f));

            Txt(p.transform, "MIDNIGHT RUSH", 92, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.80f), new Vector2(0.62f, 0.80f), new Vector2(0, -58), new Vector2(0, 58));
            Txt(p.transform, "S T R E E T   R A C I N G", 34, Palette.Cyan, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.735f), new Vector2(0.5f, 0.735f), new Vector2(0, -26), new Vector2(0, 26));

            float y = 0.645f;
            Btn(p.transform, "MULAI BALAP", new Vector2(0.04f, y), new Vector2(0.36f, y),
                new Vector2(0, -46), new Vector2(0, 46), () => Show(Screen.Mobil), primary: true, fontSize: 46);
            y -= 0.128f;
            Btn(p.transform, "GARASI", new Vector2(0.04f, y), new Vector2(0.36f, y),
                new Vector2(0, -42), new Vector2(0, 42), () => Show(Screen.Garasi));
            y -= 0.118f;
            Btn(p.transform, "PILIH ARENA", new Vector2(0.04f, y), new Vector2(0.36f, y),
                new Vector2(0, -42), new Vector2(0, 42), () => Show(Screen.Arena));
            y -= 0.118f;
            Btn(p.transform, "PENGATURAN", new Vector2(0.04f, y), new Vector2(0.36f, y),
                new Vector2(0, -42), new Vector2(0, 42), () => Show(Screen.Pengaturan));

            profileText = Txt(p.transform, "", 34, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.045f), new Vector2(0.45f, 0.045f), new Vector2(0, -46), new Vector2(0, 46));
            Txt(p.transform, "Kota Neon • Balap Cepat • 2 Lap", 30, new Color(0.75f, 0.88f, 1f),
                TextAnchor.MiddleRight, new Vector2(0.55f, 0.045f), new Vector2(0.97f, 0.045f),
                new Vector2(0, -30), new Vector2(0, 30), italic: false);
        }

        void BuildArena()
        {
            var p = Panel(Screen.Arena);
            Img(p.transform, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.035f, 0.07f, 1f));
            Header(p.transform, "PILIH ARENA", () => Show(Screen.Menu));
            string[] names = { "KOTA NEON", "JALAN TOL", "PEGUNUNGAN", "NGARAI GURUN" };
            string[] subs = { "Malam • Aspal Basah • 1,25 km", "Kejaran Polisi • Segera", "Drift Golden Hour • Segera", "Ngarai • Segera" };
            string[] imgs = { "arena_kota", "arena_tol", "arena_gunung", "arena_gurun" };
            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.035f + (i % 2) * 0.475f, y1 = 0.845f - (i / 2) * 0.40f;
                var card = Img(p.transform, "Kartu" + i, new Vector2(x0, y1 - 0.365f), new Vector2(x0 + 0.455f, y1),
                    Vector2.zero, Vector2.zero, Color.white, Res.Ui(imgs[i]));
                if (i > 0)
                    Img(card.transform, "Redup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                        new Color(0.02f, 0.03f, 0.06f, 0.62f));
                Img(card.transform, "Strip", new Vector2(0, 0), new Vector2(1, 0.20f), Vector2.zero, Vector2.zero,
                    new Color(0.02f, 0.04f, 0.08f, 0.88f));
                Txt(card.transform, names[i], 44, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.04f, 0.02f), new Vector2(0.7f, 0.19f), Vector2.zero, Vector2.zero);
                Txt(card.transform, subs[i], 28, Palette.Cyan, TextAnchor.MiddleRight,
                    new Vector2(0.45f, 0.02f), new Vector2(0.96f, 0.19f), Vector2.zero, Vector2.zero, italic: false);
                if (i == 0)
                {
                    var btn = card.gameObject.AddComponent<Button>();
                    btn.targetGraphic = card;
                    btn.onClick.AddListener(() => Show(Screen.Mobil));
                    Txt(card.transform, "▶ BALAP", 36, Palette.Cyan, TextAnchor.MiddleRight,
                        new Vector2(0.6f, 0.80f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero);
                }
                else
                {
                    Txt(card.transform, "SEGERA", 40, Palette.Gold, TextAnchor.MiddleCenter,
                        new Vector2(0.3f, 0.42f), new Vector2(0.7f, 0.60f), Vector2.zero, Vector2.zero);
                }
            }
        }

        void BuildMobil()
        {
            var p = Panel(Screen.Mobil);
            // Fullscreen base: panel ini berdiri sendiri dan tidak memperlihatkan menu lama.
            Img(p.transform, "BgFull", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.012f, 0.022f, 0.045f, 0.34f));
            // Panel kanan transparan agar showroom 3D tetap terlihat di sisi kiri.
            Img(p.transform, "GelapKanan", new Vector2(0.60f, 0), Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.035f, 0.07f, 0.88f));
            Img(p.transform, "GelapBawah", new Vector2(0, 0), new Vector2(0.62f, 0.30f), Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.02f, 0.05f, 0.45f));
            Header(p.transform, "PILIH MOBIL", () => Show(Screen.Menu));

            Txt(p.transform, "STREET TUNER", 64, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.635f, 0.74f), new Vector2(0.98f, 0.74f), new Vector2(0, -42), new Vector2(0, 42));
            Txt(p.transform, "Seimbang • RWD • Turbo", 30, Palette.Cyan, TextAnchor.MiddleLeft,
                new Vector2(0.64f, 0.685f), new Vector2(0.98f, 0.685f), new Vector2(0, -24), new Vector2(0, 24), italic: false);

            string[] statNames = { "Kecepatan", "Akselerasi", "Handling", "Nitro" };
            float[] statVals = { 0.78f, 0.82f, 0.80f, 0.74f };
            for (int i = 0; i < 4; i++)
            {
                float y = 0.605f - i * 0.082f;
                Txt(p.transform, statNames[i], 30, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.64f, y), new Vector2(0.80f, y), new Vector2(0, -22), new Vector2(0, 22), italic: false);
                var bg = Img(p.transform, "StatBg", new Vector2(0.795f, y), new Vector2(0.965f, y),
                    new Vector2(0, -10), new Vector2(0, 10), new Color(1, 1, 1, 0.16f));
                Img(bg.transform, "StatFill", Vector2.zero, new Vector2(statVals[i], 1), Vector2.zero, Vector2.zero,
                    i == 3 ? Palette.Magenta : Palette.Cyan);
            }
            Btn(p.transform, "GUNAKAN MOBIL  ▶", new Vector2(0.64f, 0.20f), new Vector2(0.965f, 0.20f),
                new Vector2(0, -48), new Vector2(0, 48), () => StartRace(), primary: true, fontSize: 42);
            Txt(p.transform, "Arena: Kota Neon • Mode: Balap Cepat • 2 Lap", 28,
                new Color(0.8f, 0.9f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.64f, 0.115f), new Vector2(0.965f, 0.115f), new Vector2(0, -24), new Vector2(0, 24), italic: false);

            // kartu 6 kelas di bawah kiri
            string[] cls = { "STREET\nTUNER", "MUSCLE\nV8", "HYPERCAR", "RALLY\nAWD", "TRACK GT", "DRIFT\nSPEC" };
            string[] cimg = { "car_street", "car_muscle", "car_hyper", "car_rally", "car_track", "car_drift" };
            for (int i = 0; i < 6; i++)
            {
                float x0 = 0.025f + i * 0.0965f;
                var card = Img(p.transform, "Kelas" + i, new Vector2(x0, 0.035f), new Vector2(x0 + 0.089f, 0.245f),
                    Vector2.zero, Vector2.zero, Color.white, Res.Ui(cimg[i]));
                if (i > 0)
                    Img(card.transform, "Redup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                        new Color(0.02f, 0.03f, 0.06f, 0.66f));
                else
                    Img(card.transform, "Tepi", new Vector2(0, 0.965f), new Vector2(1, 1), Vector2.zero, Vector2.zero,
                        Palette.Cyan);
                Txt(card.transform, cls[i], 25, Color.white, TextAnchor.LowerCenter,
                    new Vector2(0, 0.03f), Vector2.one, Vector2.zero, Vector2.zero);
                if (i > 0)
                    Txt(card.transform, "SEGERA", 24, Palette.Gold, TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, 30));
            }
        }

        void BuildGarasi()
        {
            var p = Panel(Screen.Garasi);
            Img(p.transform, "BgFull", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.012f, 0.022f, 0.045f, 0.34f));
            Img(p.transform, "GelapKanan", new Vector2(0.60f, 0), Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.035f, 0.07f, 0.88f));
            Header(p.transform, "GARASI", () => Show(Screen.Menu));
            Txt(p.transform, "CAT METALIK", 38, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.64f, 0.765f), new Vector2(0.96f, 0.765f), new Vector2(0, -28), new Vector2(0, 28));
            paintNameText = Txt(p.transform, "", 30, Palette.Cyan, TextAnchor.MiddleLeft,
                new Vector2(0.64f, 0.715f), new Vector2(0.96f, 0.715f), new Vector2(0, -24), new Vector2(0, 24), italic: false);
            for (int i = 0; i < Palette.Paints.Length; i++)
            {
                int idx = i;
                float x0 = 0.64f + (i % 4) * 0.082f;
                float y1 = 0.675f - (i / 4) * 0.115f;
                var sw = Img(p.transform, "Cat" + i, new Vector2(x0, y1 - 0.095f), new Vector2(x0 + 0.072f, y1),
                    Vector2.zero, Vector2.zero, Palette.Paints[i].col);
                paintSwatches.Add(sw);
                var btn = sw.gameObject.AddComponent<Button>();
                btn.targetGraphic = sw;
                btn.onClick.AddListener(() => SetPaint(idx));
            }
            Txt(p.transform, "LIVERY / STIKER", 38, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.64f, 0.415f), new Vector2(0.96f, 0.415f), new Vector2(0, -28), new Vector2(0, 28));
            liveryNameText = Txt(p.transform, "", 30, Palette.Magenta, TextAnchor.MiddleLeft,
                new Vector2(0.64f, 0.365f), new Vector2(0.96f, 0.365f), new Vector2(0, -24), new Vector2(0, 24), italic: false);
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float x0 = 0.64f + i * 0.082f;
                var card = Img(p.transform, "Livery" + i, new Vector2(x0, 0.225f), new Vector2(x0 + 0.072f, 0.32f),
                    Vector2.zero, Vector2.zero,
                    i == 0 ? new Color(0.12f, 0.14f, 0.18f) : Color.white,
                    i == 0 ? null : Res.Tex($"livery{i - 1}_side"));
                if (i == 0)
                    Txt(card.transform, "POLOS", 24, Color.white, TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                btn.onClick.AddListener(() => SetLivery(idx));
            }
            Btn(p.transform, "BALAP SEKARANG  ▶", new Vector2(0.64f, 0.115f), new Vector2(0.965f, 0.115f),
                new Vector2(0, -44), new Vector2(0, 44), () => StartRace(), primary: true, fontSize: 38);
            RefreshGarageLabels();
        }

        void SetPaint(int idx)
        {
            GameSave.Data.paintIndex = idx;
            GameSave.Store();
            if (showCar != null) showCar.SetPaint(Palette.Paints[idx].col);
            if (playerRig != null) playerRig.SetPaint(Palette.Paints[idx].col);
            RefreshGarageLabels();
            PlayBeep(990f);
        }

        void SetLivery(int idx)
        {
            GameSave.Data.liveryIndex = idx;
            GameSave.Store();
            if (showCar != null) showCar.SetLivery(idx);
            if (playerRig != null) playerRig.SetLivery(idx);
            RefreshGarageLabels();
            PlayBeep(990f);
        }

        void RefreshGarageLabels()
        {
            if (paintNameText != null)
                paintNameText.text = Palette.Paints[GameSave.Data.paintIndex].name;
            if (liveryNameText != null)
                liveryNameText.text = Palette.LiveryNames[GameSave.Data.liveryIndex];
            for (int i = 0; i < paintSwatches.Count; i++)
            {
                var c = Palette.Paints[i].col;
                paintSwatches[i].color = i == GameSave.Data.paintIndex
                    ? Color.Lerp(c, Color.white, 0.35f) : c;
            }
        }

        void BuildPengaturan()
        {
            var p = Panel(Screen.Pengaturan);
            Img(p.transform, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.035f, 0.07f, 0.97f));
            Header(p.transform, "PENGATURAN", () => Show(Screen.Menu));
            Txt(p.transform, "KUALITAS GRAFIK", 44, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.72f), new Vector2(0.75f, 0.72f), new Vector2(0, -34), new Vector2(0, 34));
            qualityNameText = Txt(p.transform, "", 64, Palette.Cyan, TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.615f), new Vector2(0.75f, 0.615f), new Vector2(0, -46), new Vector2(0, 46));
            qualityDescText = Txt(p.transform, "", 30, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.50f), new Vector2(0.85f, 0.50f), new Vector2(0, -60), new Vector2(0, 60), italic: false);
            Btn(p.transform, "‹  TURUNKAN", new Vector2(0.24f, 0.34f), new Vector2(0.475f, 0.34f),
                new Vector2(0, -46), new Vector2(0, 46), () => SetQuality(GameSave.Data.quality - 1), false, 38);
            Btn(p.transform, "NAIKKAN  ›", new Vector2(0.525f, 0.34f), new Vector2(0.76f, 0.34f),
                new Vector2(0, -46), new Vector2(0, 46), () => SetQuality(GameSave.Data.quality + 1), true, 38);
            Txt(p.transform, "Progres (koin, cat, livery, kualitas, rekor) tersimpan otomatis di perangkat.",
                28, new Color(0.7f, 0.8f, 0.92f), TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.20f), new Vector2(0.85f, 0.20f), new Vector2(0, -30), new Vector2(0, 30), italic: false);
            Txt(p.transform, "Model mobil: \"Car Concept\" © Darmstadt Graphics Group GmbH — CC BY 4.0 (glTF Sample Assets).",
                24, new Color(0.55f, 0.65f, 0.78f), TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.12f), new Vector2(0.9f, 0.12f), new Vector2(0, -26), new Vector2(0, 26), italic: false);
            RefreshQualityLabels();
        }

        void SetQuality(int q)
        {
            q = Mathf.Clamp(q, 0, 2);
            GameSave.Data.quality = q;
            GameSave.Store();
            QualityApplier.Apply(q);
            RefreshQualityLabels();
        }

        void RefreshQualityLabels()
        {
            if (qualityNameText == null) return;
            int q = GameSave.Data.quality;
            qualityNameText.text = Palette.QualityNames[q].ToUpper();
            qualityDescText.text = q == 2
                ? "Resolusi penuh • bayangan lembut • bloom + motion blur nitro • partikel penuh"
                : q == 1
                ? "Resolusi 85% • bayangan sedang • bloom aktif • partikel sedang"
                : "Resolusi 68% • tanpa bayangan • tanpa post-processing • partikel hemat";
        }

        HoldButton HoldBtn(Transform parent, string label, int fontSize, Vector2 aMin, Vector2 aMax,
            Vector2 oMin, Vector2 oMax, Color normal, Color pressed, Color textColor)
        {
            var rt = Rect(parent, "Hold_" + label, aMin, aMax, oMin, oMax);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = normal;
            var hb = rt.gameObject.AddComponent<HoldButton>();
            hb.SetColors(normal, pressed);
            Txt(rt, label, fontSize, textColor, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return hb;
        }

        void BuildHud()
        {
            var p = Panel(Screen.Balap);
            hudRoot = p;
            // posisi + lap kiri atas
            Img(p.transform, "PosBg", new Vector2(0.018f, 0.855f), new Vector2(0.155f, 0.975f),
                Vector2.zero, Vector2.zero, Palette.Panel);
            hudPos = Txt(p.transform, "POSISI\n1/4", 44, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.018f, 0.855f), new Vector2(0.155f, 0.975f), Vector2.zero, Vector2.zero);
            hudLap = Txt(p.transform, "LAP 1/2", 34, Palette.Cyan, TextAnchor.MiddleLeft,
                new Vector2(0.175f, 0.915f), new Vector2(0.35f, 0.975f), Vector2.zero, Vector2.zero);

            // minimap
            var mapBg = Img(p.transform, "MinimapBg", new Vector2(0.018f, 0.575f), new Vector2(0.155f, 0.835f),
                Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.08f, 0.78f));
            minimapDots = mapBg.rectTransform;
            mapDots = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var d = Img(mapBg.transform, "Dot" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-7, -7), new Vector2(7, 7),
                    i == 0 ? Palette.Cyan : new Color(1f, 0.45f, 0.2f));
                mapDots[i] = d;
            }

            // jeda kanan atas
            Btn(p.transform, "❚❚", new Vector2(0.925f, 0.885f), new Vector2(0.982f, 0.975f),
                Vector2.zero, Vector2.zero, PauseRace, false, 40);

            // speedometer tengah bawah
            hudSpeed = Txt(p.transform, "0", 84, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.42f, 0.035f), new Vector2(0.58f, 0.035f), new Vector2(0, -10), new Vector2(0, 96));
            Txt(p.transform, "KM/JAM", 28, Palette.Cyan, TextAnchor.MiddleCenter,
                new Vector2(0.42f, 0.035f), new Vector2(0.58f, 0.035f), new Vector2(0, -44), new Vector2(0, -8));
            // bar nitro
            var nitroBg = Img(p.transform, "NitroBg", new Vector2(0.425f, 0.185f), new Vector2(0.575f, 0.185f),
                new Vector2(0, -8), new Vector2(0, 8), new Color(1, 1, 1, 0.18f));
            nitroFill = Img(nitroBg.transform, "NitroFill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                Palette.Cyan);
            hudDrift = Txt(p.transform, "", 40, Palette.Magenta, TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.24f), new Vector2(0.65f, 0.24f), new Vector2(0, -30), new Vector2(0, 30));

            hudCount = Txt(p.transform, "", 190, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.42f), new Vector2(0.7f, 0.42f), new Vector2(0, -130), new Vector2(0, 130));
            hudMsg = Txt(p.transform, "", 54, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.68f), new Vector2(0.8f, 0.68f), new Vector2(0, -44), new Vector2(0, 44));

            // kontrol sentuh persis konsep
            var btnNormal = new Color(0.04f, 0.07f, 0.12f, 0.72f);
            var btnPressed = new Color(0f, 0.75f, 0.9f, 0.85f);
            btnLeft = HoldBtn(p.transform, "‹", 130, new Vector2(0.025f, 0.045f), new Vector2(0.145f, 0.045f),
                new Vector2(0, 0), new Vector2(0, 205), btnNormal, btnPressed, Color.white);
            btnRight = HoldBtn(p.transform, "›", 130, new Vector2(0.165f, 0.045f), new Vector2(0.285f, 0.045f),
                new Vector2(0, 0), new Vector2(0, 205), btnNormal, btnPressed, Color.white);
            btnBrake = HoldBtn(p.transform, "REM", 44, new Vector2(0.735f, 0.045f), new Vector2(0.845f, 0.045f),
                new Vector2(0, 0), new Vector2(0, 250), btnNormal, new Color(0.9f, 0.2f, 0.25f, 0.9f), Color.white);
            btnGas = HoldBtn(p.transform, "GAS", 48, new Vector2(0.865f, 0.045f), new Vector2(0.975f, 0.045f),
                new Vector2(0, 0), new Vector2(0, 290),
                new Color(0f, 0.55f, 0.7f, 0.82f), new Color(0f, 0.95f, 1f, 0.95f), Color.white);
            btnNitro = HoldBtn(p.transform, "⚡\nNITRO", 38, new Vector2(0.862f, 0.40f), new Vector2(0.975f, 0.40f),
                new Vector2(0, 0), new Vector2(0, 175),
                new Color(0.05f, 0.25f, 0.45f, 0.85f), Palette.Magenta, Color.white);

            // panel jeda
            pausePanel = new GameObject("PanelJeda");
            pausePanel.transform.SetParent(p.transform, false);
            var prt = pausePanel.AddComponent<RectTransform>();
            prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            Img(pausePanel.transform, "Gelap", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.02f, 0.05f, 0.78f));
            Txt(pausePanel.transform, "JEDA", 84, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.70f), new Vector2(0.7f, 0.70f), new Vector2(0, -60), new Vector2(0, 60));
            Btn(pausePanel.transform, "LANJUTKAN", new Vector2(0.36f, 0.52f), new Vector2(0.64f, 0.52f),
                new Vector2(0, -46), new Vector2(0, 46), ResumeRace, primary: true, fontSize: 42);
            Btn(pausePanel.transform, "ULANG BALAP", new Vector2(0.36f, 0.38f), new Vector2(0.64f, 0.38f),
                new Vector2(0, -46), new Vector2(0, 46), () => { ResumeRace(); StartRace(); }, false, 42);
            Btn(pausePanel.transform, "KELUAR KE MENU", new Vector2(0.36f, 0.24f), new Vector2(0.64f, 0.24f),
                new Vector2(0, -46), new Vector2(0, 46), ExitRace, false, 42);
            pausePanel.SetActive(false);
        }

        void BuildHasil()
        {
            var p = Panel(Screen.Hasil);
            Img(p.transform, "Gelap", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.02f, 0.05f, 0.72f));
            hasilTitle = Txt(p.transform, "FINIS!", 110, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.76f), new Vector2(0.8f, 0.76f), new Vector2(0, -80), new Vector2(0, 80));
            hasilBody = Txt(p.transform, "", 42, new Color(0.9f, 0.95f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.30f), new Vector2(0.8f, 0.68f), Vector2.zero, Vector2.zero, italic: false);
            Btn(p.transform, "BALAP LAGI", new Vector2(0.27f, 0.16f), new Vector2(0.485f, 0.16f),
                new Vector2(0, -48), new Vector2(0, 48), StartRace, primary: true, fontSize: 44);
            Btn(p.transform, "KEMBALI KE MENU", new Vector2(0.515f, 0.16f), new Vector2(0.73f, 0.16f),
                new Vector2(0, -48), new Vector2(0, 48), ExitRace, false, 44);
        }

        // ================= Showroom =================
        void BuildShowroom()
        {
            showroom = new GameObject("Showroom");
            showroom.transform.position = new Vector3(0, 0, -600f);
            // lantai reflektif gelap + ring neon
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(floor.GetComponent<Collider>());
            floor.name = "Podium";
            floor.transform.SetParent(showroom.transform, false);
            floor.transform.localPosition = new Vector3(0, -0.16f, 0);
            floor.transform.localScale = new Vector3(9f, 0.16f, 9f);
            floor.GetComponent<MeshRenderer>().sharedMaterial =
                Res.LitMat("Podium", new Color(0.05f, 0.06f, 0.09f), "asphalt_albedo", "asphalt_normal",
                    smoothness: 0.92f, metallic: 0.25f, tiling: new Vector2(4, 4));
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(showroom.transform, false);
            ring.transform.localPosition = new Vector3(0, 0.02f, 0);
            ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
            ring.transform.localScale = new Vector3(10.5f, 10.5f, 1f);
            ring.GetComponent<MeshRenderer>().sharedMaterial =
                Res.FxMat("RingNeon", new Color(0f, 0.85f, 1f, 0.30f), "halo");

            // backdrop kota konsep
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(back.GetComponent<Collider>());
            back.transform.SetParent(showroom.transform, false);
            back.transform.localPosition = new Vector3(0, 7f, 26f);
            back.transform.localRotation = Quaternion.Euler(0, 180, 0);
            back.transform.localScale = new Vector3(85f, 26f, 1f);
            var backMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Backdrop" };
            backMat.mainTexture = Res.Ui("splash_bg");
            backMat.color = new Color(0.55f, 0.62f, 0.78f);
            back.GetComponent<MeshRenderer>().sharedMaterial = backMat;

            void Spot(Vector3 pos, Color col, float intensity)
            {
                var g = new GameObject("SpotShowroom");
                g.transform.SetParent(showroom.transform, false);
                g.transform.localPosition = pos;
                g.transform.LookAt(showroom.transform.position + Vector3.up * 0.5f);
                var l = g.AddComponent<Light>();
                l.type = LightType.Spot; l.color = col; l.intensity = intensity;
                l.range = 30f; l.spotAngle = 46f;
                l.shadows = LightShadows.Soft;
            }
            Spot(new Vector3(-7, 8, -7), new Color(0.6f, 0.85f, 1f), 420f);
            Spot(new Vector3(7, 7, 6), new Color(1f, 0.4f, 0.85f), 380f);
            Spot(new Vector3(0, 10, -3), Color.white, 300f);

            showCar = CarRig.Create("CarPlayer", Palette.Paints[GameSave.Data.paintIndex].col,
                GameSave.Data.liveryIndex, isPlayer: false);
            showCar.transform.SetParent(showroom.transform, false);
            showCar.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            showCar.transform.localScale = Vector3.one * 1.25f;
            showCar.SetPaint(Palette.Paints[Mathf.Clamp(GameSave.Data.paintIndex, 0, Palette.Paints.Length - 1)].col);
            showCar.SetLivery(Mathf.Clamp(GameSave.Data.liveryIndex, 0, 3));
        }

        // ================= Audio =================
        void BuildAudio()
        {
            engineSrc = gameObject.AddComponent<AudioSource>();
            engineSrc.clip = AudioGen.Engine();
            engineSrc.loop = true; engineSrc.volume = 0f; engineSrc.playOnAwake = false;
            fxSrc = gameObject.AddComponent<AudioSource>();
            driftSrc = gameObject.AddComponent<AudioSource>();
            driftSrc.clip = AudioGen.Noise("drift", 1f, 0f, 0.55f);
            driftSrc.loop = true; driftSrc.volume = 0f; driftSrc.playOnAwake = false;
            clipNitro = AudioGen.Noise("nitro", 0.7f, 1.6f, 0.35f);
            clipCrash = AudioGen.Noise("crash", 0.45f, 3.2f, 0.22f);
            clipBeep = AudioGen.Beep(660f, 0.22f);
            clipGo = AudioGen.Beep(1180f, 0.5f);
        }

        void PlayBeep(float freq)
        {
            if (fxSrc != null) fxSrc.PlayOneShot(freq > 1000f ? clipGo : clipBeep, 0.5f);
        }

        // ================= Balap =================
        bool startingRace;
        public void StartRace()
        {
            if (startingRace) return;
            startingRace = true;
            try
            {
            if (spline == null) spline = TrackBuilder.MakeSpline();
            if (spline == null || spline.Pts == null || spline.Pts.Length < 2)
                throw new System.InvalidOperationException("TrackBuilder menghasilkan spline kosong. Periksa Track.cs.");
            if (trackRoot == null) trackRoot = TrackBuilder.Build(spline);
            BuildMinimapTexture();

            if (playerRig == null)
            {
                playerRig = CarRig.Create("CarPlayer", Palette.Paints[GameSave.Data.paintIndex].col,
                    GameSave.Data.liveryIndex, isPlayer: true);
                skidL = new SkidTrail(null); skidR = new SkidTrail(null);
                BuildSparks();
            }
            playerRig.SetPaint(Palette.Paints[GameSave.Data.paintIndex].col);
            playerRig.SetLivery(GameSave.Data.liveryIndex);

            // bersihkan AI lama
            foreach (var ai in aiCars) if (ai.Rig != null) Destroy(ai.Rig.gameObject);
            aiCars.Clear();
            Color[] aiPaints = { new Color(0.75f, 0.05f, 0.08f), new Color(0.05f, 0.25f, 0.9f), new Color(0.95f, 0.55f, 0.05f) };
            for (int i = 0; i < 3; i++)
            {
                var rig = CarRig.Create("CarAI", aiPaints[i], (i % 3) + 1, isPlayer: false);
                aiCars.Add(new AICar { Rig = rig, Skill = 0.90f + i * 0.045f, Lane = (i - 1) * 3.2f, LaneTarget = (i - 1) * 3.2f });
            }

            // grid start: pemain paling belakang (tantangan), AI di depan
            PlaceOnGrid(player, -26f, 0f);
            player.NitroMeter = 0.65f; player.DriftScore = 0; player.DriftChain = 0;
            playerLap = 1; playerIdx = 0; driftBanked = 0;
            playerProgress = -26f; lastProgressS = -26f;
            for (int i = 0; i < aiCars.Count; i++)
            {
                var ai = aiCars[i];
                ai.S = -8f - i * 7f;
                ai.Speed = 0; ai.Lap = 1; ai.Finished = false; ai.Progress = ai.S;
                PositionAI(ai, 0f);
            }
            skidL.Clear(); skidR.Clear();
            raceTime = 0; lapTime = 0; bestLapRace = 0; finishTimer = 0;
            phase = RacePhase.Countdown;
            countdownT = 3.6f;
            paused = false;
            pausePanel.SetActive(false);
            Time.timeScale = 1f;
            hudMsg.text = "";
            engineSrc.Play(); driftSrc.Play();
            Show(Screen.Balap);
            SnapCamera();
            }
            catch (System.Exception ex)
            {
                Debug.LogError("StartRace gagal: " + ex);
                if (engineSrc != null) engineSrc.Stop();
                if (driftSrc != null) driftSrc.Stop();
                if (screen == Screen.Balap) Show(Screen.Mobil);
            }
            finally { startingRace = false; }
        }

        void PlaceOnGrid(CarPhysics car, float s, float lane)
        {
            spline.SampleAt(s, out var p, out var t, out _);
            Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
            car.Pos = p + r * lane;
            car.Vel = Vector3.zero;
            car.HeadingDeg = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
            car.Drifting = false;
        }

        void PositionAI(AICar ai, float dt)
        {
            spline.SampleAt(ai.S, out var p, out var t, out _);
            Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
            Vector3 pos = p + r * ai.Lane;
            ai.Rig.transform.position = pos;
            float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
            ai.Rig.transform.rotation = Quaternion.Euler(0, yaw, 0);
            ai.Rig.Animate(ai.Speed, 0f, false, false, dt, Time.time);
        }

        void BuildSparks()
        {
            var go = new GameObject("Percikan");
            sparks = go.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.loop = false; main.playOnAwake = false;
            main.startLifetime = 0.45f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = new Color(1f, 0.75f, 0.35f, 1f);
            main.gravityModifier = 1.6f;
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = sparks.emission;
            emission.rateOverTime = 0f;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = Res.FxMat("Percikan", new Color(2f, 1.5f, 0.7f, 1f), "spark");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Texture2D minimapTex;
        Vector2 mapMin, mapMax;
        void BuildMinimapTexture()
        {
            if (minimapTex != null) return;
            int W = 256, H = 256;
            minimapTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 0, 0, 0);
            mapMin = new Vector2(float.MaxValue, float.MaxValue);
            mapMax = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in spline.Pts)
            {
                mapMin = Vector2.Min(mapMin, new Vector2(p.x, p.z));
                mapMax = Vector2.Max(mapMax, new Vector2(p.x, p.z));
            }
            Vector2 pad = (mapMax - mapMin) * 0.08f;
            mapMin -= pad; mapMax += pad;
            for (int i = 0; i < spline.Count; i++)
            {
                Vector2 uv = WorldToMap(spline.Pts[i]);
                int cx = (int)(uv.x * W), cy = (int)(uv.y * H);
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (x >= 0 && x < W && y >= 0 && y < H)
                            px[y * W + x] = new Color(0.75f, 0.92f, 1f, 0.95f);
                    }
            }
            minimapTex.SetPixels(px);
            minimapTex.Apply();
            var mapImg = minimapDots.GetComponent<Image>();
            // gambar trek di atas latar: pakai child image
            var trackImg = Img(minimapDots, "TrekMap", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                Color.white, minimapTex);
            trackImg.transform.SetAsFirstSibling();
        }

        Vector2 WorldToMap(Vector3 p)
        {
            return new Vector2(
                (p.x - mapMin.x) / (mapMax.x - mapMin.x),
                (p.z - mapMin.y) / (mapMax.y - mapMin.y));
        }

        void PauseRace()
        {
            if (screen != Screen.Balap) return;
            paused = true; Time.timeScale = 0f;
            pausePanel.SetActive(true);
            engineSrc.volume = 0f; driftSrc.volume = 0f;
        }

        void ResumeRace()
        {
            paused = false; Time.timeScale = 1f;
            pausePanel.SetActive(false);
        }

        void ExitRace()
        {
            ResumeRace();
            engineSrc.Stop(); driftSrc.Stop();
            Show(Screen.Menu);
        }

        CarInput ReadInput()
        {
            var input = new CarInput
            {
                Throttle = btnGas.Held ? 1f : 0f,
                Brake = btnBrake.Held ? 1f : 0f,
                Steer = (btnRight.Held ? 1f : 0f) - (btnLeft.Held ? 1f : 0f),
                Nitro = btnNitro.Held,
            };
            // keyboard untuk uji di editor
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.Throttle = 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.Brake = 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.Steer -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.Steer += 1f;
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift)) input.Nitro = true;
            input.Steer = Mathf.Clamp(input.Steer, -1f, 1f);
            return input;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (screen == Screen.Splash && splashBar != null)
            {
                var rt = splashBar.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Clamp01(Time.time / 2.4f), 1f);
            }
            if (showroom != null && showroom.activeSelf)
            {
                showAngle += dt * 14f;
                if (screen == Screen.Menu)
                {
                    // kamera menu: mobil 3D di kanan, UI di kiri
                    Vector3 center = showroom.transform.position;
                    cam.transform.position = center + new Vector3(4.6f, 1.9f, -6.4f);
                    cam.transform.LookAt(center + new Vector3(-1.6f, 0.55f, 0));
                    if (showCar != null) showCar.transform.localRotation = Quaternion.Euler(0, 128f, 0);
                }
                else
                {
                    Vector3 center = showroom.transform.position;
                    float a = showAngle * Mathf.Deg2Rad;
                    cam.transform.position = center + new Vector3(Mathf.Sin(a) * 7.4f, 2.65f, Mathf.Cos(a) * 7.4f);
                    cam.transform.LookAt(center + new Vector3(0f, 0.72f, 0f));
                    if (showCar != null) showCar.transform.localRotation = Quaternion.Euler(0, 24f, 0);
                }
                cam.fieldOfView = 55f;
            }
            if (screen == Screen.Balap && !paused) UpdateRace(dt);
            if (screen == Screen.Hasil && playerRig != null)
            {
                // kamera orbit podium sederhana di garis finis
                float a = Time.time * 0.35f;
                Vector3 c = playerRig.transform.position;
                cam.transform.position = c + new Vector3(Mathf.Sin(a) * 7.5f, 2.4f, Mathf.Cos(a) * 7.5f);
                cam.transform.LookAt(c + Vector3.up * 0.6f);
            }
        }

        void UpdateRace(float dt)
        {
            if (phase == RacePhase.Countdown)
            {
                countdownT -= dt;
                int n = Mathf.CeilToInt(countdownT - 0.6f);
                hudCount.text = countdownT > 0.6f ? n.ToString() : "GO!";
                hudCount.color = countdownT > 0.6f ? Color.white : Palette.Cyan;
                if (countdownT <= 0f)
                {
                    phase = RacePhase.Racing;
                    hudCount.text = "";
                }
                UpdateCarVisuals(dt);
                UpdateCamera(dt);
                UpdateHud();
                return;
            }

            raceTime += dt;
            lapTime += dt;
            var input = ReadInput();
            bool wasNitro = player.NitroActive;

            // fisika substep tetap
            float step = 1f / 120f;
            float remain = dt;
            while (remain > 0f)
            {
                float h = Mathf.Min(step, remain);
                player.Step(input, h);
                remain -= h;
            }
            if (player.NitroActive && !wasNitro) fxSrc.PlayOneShot(clipNitro, 0.55f);

            CollideWithTrack();
            CollideWithAI();
            UpdateProgress();
            UpdateAI(dt);
            UpdateCarVisuals(dt);
            UpdateCamera(dt);
            UpdateHud();
            UpdateAudio(input);

            if (phase == RacePhase.Finished)
            {
                finishTimer += dt;
                if (finishTimer > 2.2f) ShowResults();
            }
        }

        void CollideWithTrack()
        {
            playerIdx = spline.NearestIndex(player.Pos, playerIdx);
            float lat = spline.Lateral(player.Pos, playerIdx);
            float limit = Spline.RoadHalfWidth - 1.05f;
            if (Mathf.Abs(lat) > limit)
            {
                Vector3 center = spline.Pts[playerIdx];
                Vector3 r = spline.Right(playerIdx);
                float excess = Mathf.Abs(lat) - limit;
                player.Pos -= r * Mathf.Sign(lat) * excess;
                float vr = Vector3.Dot(player.Vel, r);
                float impact = Mathf.Abs(vr);
                if (impact > 2.2f)
                {
                    // percikan + pantulan + perlambatan
                    Vector3 hitPos = player.Pos + r * Mathf.Sign(lat) * 1.0f + Vector3.up * 0.45f;
                    sparks.transform.position = hitPos;
                    sparks.Emit(Mathf.RoundToInt(26f * QualityApplier.ParticleScale) + 6);
                    fxSrc.PlayOneShot(clipCrash, Mathf.Clamp01(impact / 14f));
                    shake = Mathf.Min(0.5f, impact * 0.03f);
                    player.Vel -= r * vr * 1.55f;                 // pantul
                    player.Vel *= Mathf.Clamp01(1f - impact * 0.028f);
                    player.DriftChain = 0f;
                }
                else player.Vel -= r * vr; // gesek dinding
            }
        }

        void CollideWithAI()
        {
            foreach (var ai in aiCars)
            {
                Vector3 d = player.Pos - ai.Rig.transform.position;
                d.y = 0;
                float dist = d.magnitude;
                if (dist < 3.4f && dist > 0.01f)
                {
                    Vector3 push = d / dist;
                    player.Pos += push * (3.4f - dist) * 0.7f;
                    float closing = Vector3.Dot(player.Vel, -push);
                    if (closing > 3f)
                    {
                        sparks.transform.position = player.Pos + Vector3.up * 0.5f;
                        sparks.Emit(18);
                        fxSrc.PlayOneShot(clipCrash, 0.5f);
                        shake = 0.28f;
                    }
                    player.Vel += push * Mathf.Max(0f, closing) * 0.55f;
                    player.Vel *= 0.94f;
                }
            }
        }

        void UpdateProgress()
        {
            float s = spline.CumLen[playerIdx];
            // tangani wrap lap
            float delta = s - lastProgressS;
            if (delta < -spline.Length * 0.5f) delta += spline.Length;
            if (delta > spline.Length * 0.5f) delta -= spline.Length;
            playerProgress += delta;
            lastProgressS = s;

            int lap = Mathf.Clamp(Mathf.FloorToInt(playerProgress / spline.Length) + 1, 1, 3);
            if (lap > playerLap && phase == RacePhase.Racing)
            {
                playerLap = lap;
                if (bestLapRace == 0f || lapTime < bestLapRace) bestLapRace = lapTime;
                lapTime = 0f;
                if (playerLap == 2) { hudMsg.text = "LAP TERAKHIR!"; PlayBeep(1180f); }
                if (playerLap >= 3)
                {
                    phase = RacePhase.Finished;
                    finishTimer = 0f;
                    hudMsg.text = "FINIS!";
                }
                Invoke(nameof(ClearMsg), 2.4f);
            }
        }

        void ClearMsg() { if (hudMsg != null && phase != RacePhase.Finished) hudMsg.text = ""; }

        void UpdateAI(float dt)
        {
            foreach (var ai in aiCars)
            {
                // kecepatan target dari kelengkungan di depan
                spline.SampleAt(ai.S + 34f, out _, out _, out float curv);
                float cornerSpeed = curv > 0.0005f ? Mathf.Sqrt(18.5f / curv) : 70f;
                float target = Mathf.Min(52f * ai.Skill, Mathf.Max(15f, cornerSpeed));
                // rubber-banding halus
                float diff = playerProgress - ai.Progress;
                target *= Mathf.Clamp(1f + diff * 0.00045f, 0.93f, 1.07f);
                float accel = target > ai.Speed ? 11f : 24f;
                ai.Speed = Mathf.MoveTowards(ai.Speed, target, accel * dt);
                ai.S += ai.Speed * dt;
                ai.Progress = ai.S;
                ai.Lap = Mathf.Clamp(Mathf.FloorToInt(ai.S / spline.Length) + 1, 1, 3);
                if (!ai.Finished && ai.S >= spline.Length * 2f)
                {
                    ai.Finished = true;
                    ai.FinishTime = raceTime;
                }
                // pindah jalur perlahan, hindari pemain
                if (Random.value < dt * 0.08f)
                    ai.LaneTarget = Random.Range(-3.6f, 3.6f);
                float distToPlayer = Mathf.Abs(ai.Progress - playerProgress);
                if (distToPlayer < 14f)
                {
                    float playerLat = spline.Lateral(player.Pos, playerIdx);
                    if (Mathf.Abs(ai.Lane - playerLat) < 2.4f)
                        ai.LaneTarget = Mathf.Clamp(playerLat + (ai.Lane >= playerLat ? 3.2f : -3.2f), -4.2f, 4.2f);
                }
                ai.Lane = Mathf.MoveTowards(ai.Lane, ai.LaneTarget, dt * 1.6f);
                PositionAI(ai, dt);
            }
        }

        int PlayerPosition()
        {
            int pos = 1;
            foreach (var ai in aiCars)
                if (ai.Progress > playerProgress) pos++;
            return pos;
        }

        void UpdateCarVisuals(float dt)
        {
            playerRig.transform.position = player.Pos;
            playerRig.transform.rotation = Quaternion.Euler(0, player.HeadingDeg, 0);
            playerRig.Animate(player.SpeedForward, player.SteerVisual, player.Drifting,
                player.NitroActive, dt, Time.time);

            if (player.Drifting && player.SpeedForward > 12f)
            {
                skidL.AddPoint(playerRig.RearWheelWorld(true), player.Right, 0.17f);
                skidR.AddPoint(playerRig.RearWheelWorld(false), player.Right, 0.17f);
            }
            else { skidL.Break(); skidR.Break(); }
        }

        void SnapCamera()
        {
            Vector3 back = player.Pos - player.Forward * 8.6f + Vector3.up * 3.1f;
            camPosSmooth = back;
            cam.transform.position = back;
            cam.transform.LookAt(player.Pos + player.Forward * 7f + Vector3.up * 1.1f);
        }

        void UpdateCamera(float dt)
        {
            float speedK = Mathf.Clamp01(player.Vel.magnitude / 70f);
            float dist = 8.2f + speedK * 2.2f;
            Vector3 desired = player.Pos - player.Forward * dist + Vector3.up * (2.9f + speedK * 0.5f);
            camPosSmooth = Vector3.Lerp(camPosSmooth, desired, 1f - Mathf.Exp(-5.2f * dt));
            shake = Mathf.Max(0f, shake - dt * 1.4f);
            Vector3 shakeOff = Random.insideUnitSphere * shake * 0.35f;
            cam.transform.position = camPosSmooth + shakeOff;
            Vector3 look = player.Pos + player.Forward * (6f + speedK * 5f) + player.Vel * 0.06f + Vector3.up * 1.15f;
            cam.transform.LookAt(look);

            float targetFov = 62f + speedK * 7f + (player.NitroActive ? 9f : 0f);
            camFov = Mathf.Lerp(camFov, targetFov, 1f - Mathf.Exp(-4.5f * dt));
            cam.fieldOfView = camFov;

            if (QualityApplier.Level == 2)
            {
                if (QualityApplier.ChromaFx != null)
                    QualityApplier.ChromaFx.intensity.value =
                        Mathf.Lerp(QualityApplier.ChromaFx.intensity.value, player.NitroActive ? 0.32f : 0f, dt * 5f);
                if (QualityApplier.MotionFx != null)
                    QualityApplier.MotionFx.intensity.value =
                        Mathf.Lerp(QualityApplier.MotionFx.intensity.value, player.NitroActive ? 0.45f : 0.12f, dt * 4f);
            }
        }

        void UpdateHud()
        {
            hudPos.text = $"POSISI\n{PlayerPosition()}/4";
            hudLap.text = $"LAP {Mathf.Min(playerLap, 2)}/2";
            hudSpeed.text = Mathf.RoundToInt(player.SpeedKmh).ToString();
            nitroFill.rectTransform.anchorMax = new Vector2(player.NitroMeter, 1f);
            nitroFill.color = player.NitroActive ? Palette.Magenta : Palette.Cyan;
            hudDrift.text = player.Drifting && player.DriftChain > 30f
                ? $"DRIFT +{Mathf.RoundToInt(player.DriftChain)}" : "";
            // minimap dots
            SetMapDot(0, player.Pos);
            for (int i = 0; i < aiCars.Count; i++)
                SetMapDot(i + 1, aiCars[i].Rig.transform.position);
        }

        void SetMapDot(int i, Vector3 world)
        {
            if (mapDots == null || i >= mapDots.Length || mapDots[i] == null) return;
            Vector2 uv = WorldToMap(world);
            var rt = mapDots[i].rectTransform;
            rt.anchorMin = rt.anchorMax = uv;
        }

        void UpdateAudio(CarInput input)
        {
            float rpm = Mathf.Clamp01(Mathf.Abs(player.SpeedForward) / 68f);
            engineSrc.pitch = 0.75f + rpm * 1.9f + (player.NitroActive ? 0.25f : 0f);
            engineSrc.volume = 0.16f + input.Throttle * 0.16f;
            driftSrc.volume = player.Drifting ? 0.20f : 0f;
            driftSrc.pitch = 0.9f + rpm * 0.5f;
        }

        void ShowResults()
        {
            int pos = PlayerPosition();
            int baseReward = pos == 1 ? 2500 : pos == 2 ? 1800 : pos == 3 ? 1300 : 900;
            int driftBonus = Mathf.RoundToInt(player.DriftScore * 0.6f);
            int total = baseReward + driftBonus;
            GameSave.Data.coins += total;
            GameSave.Data.races++;
            if (pos == 1) { GameSave.Data.wins++; GameSave.Data.level++; }
            if (bestLapRace > 0f && (GameSave.Data.bestLap == 0f || bestLapRace < GameSave.Data.bestLap))
                GameSave.Data.bestLap = bestLapRace;
            GameSave.Store();
            driftBanked = driftBonus;

            hasilTitle.text = pos == 1 ? "JUARA 1! 🏆" : $"FINIS POSISI {pos}";
            hasilTitle.color = pos == 1 ? Palette.Gold : Color.white;
            string best = bestLapRace > 0f ? FormatTime(bestLapRace) : "-";
            hasilBody.text =
                $"Posisi finis: {pos} dari 4\n" +
                $"Waktu total: {FormatTime(raceTime)}   •   Lap tercepat: {best}\n" +
                $"Hadiah posisi: +{baseReward:N0} koin\n" +
                $"Bonus drift: +{driftBonus:N0} koin  (skor {Mathf.RoundToInt(player.DriftScore):N0})\n" +
                $"Total hadiah: +{total:N0} koin\n" +
                $"Saldo: {GameSave.Data.coins:N0} koin";
            engineSrc.Stop(); driftSrc.Stop();
            Show(Screen.Hasil);
        }

        static string FormatTime(float t)
        {
            int m = (int)(t / 60f);
            float s = t - m * 60f;
            return $"{m}:{s:00.0}";
        }
    }
}
