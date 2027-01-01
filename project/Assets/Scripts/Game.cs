using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MidnightRush.CameraSystem;
using MidnightRush.Arenas;
using MidnightRush.Graphics;

namespace MidnightRush
{
    // Tombol tahan (multi-touch): gas/rem/belok/nitro bersamaan.
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held;
        Image img;
        Color normal, pressed;
        float skalaDasar = 1f;   // P10 G4: ukuran tombol pilihan pemain
        public void AturSkala(float s) { skalaDasar = s; transform.localScale = Vector3.one * s; }
        public void Lepas() { Held = false; if (img) img.color = normal; transform.localScale = Vector3.one * skalaDasar; }
        void Awake() { img = GetComponent<Image>(); }
        public void SetColors(Color n, Color p) { normal = n; pressed = p; if (img) img.color = n; }
        public void OnPointerDown(PointerEventData e) { Held = true; if (img) img.color = pressed; transform.localScale = Vector3.one * (skalaDasar * 0.94f); }
        public void OnPointerUp(PointerEventData e) { Lepas(); }
        public void OnPointerExit(PointerEventData e) { Lepas(); }
        // jeda / pindah layar saat tombol masih ditekan: jangan tersangkut 'tertahan'
        void OnDisable() { Lepas(); }
    }

    public partial class Bootstrap : MonoBehaviour
    {
        enum Screen { Splash, Menu, Arena, Mobil, Garasi, Pengaturan, Balap, Hasil, Blacklist, Modif, Endgame, Lanjutan, Kenyamanan, Stiker, Toko, Pribadi, Museum, Pameran }
        Screen screen = Screen.Splash;

        Camera cam;
        Canvas canvas;
        Font font;
        readonly Dictionary<Screen, GameObject> panels = new Dictionary<Screen, GameObject>();
        Text coinText, profileText;
        Image splashBar;

        // showroom (v0.2.0: ShowroomStage Lovable)
        GameObject showroom;
        ShowroomStage stage;
        CarRig showCar;
        float showAngle = 35f;
        CarReflectionProbe carProbe;
        float lastBrake, nitroSmooth;

        // race
        Spline spline;
        GameObject trackRoot;
        int builtArena = -1; float startOffset; float roadLimit = 5.95f; float roadHalf = 7f; float aiMaxSpeed = 52f;
        Text menuArenaText, mobilArenaText, carNameText, carSubText, carClassText, autoplayText;
        readonly Image[] statFills = new Image[4];
        readonly Text[] statTexts = new Text[4];
        readonly Outline[] carOutlines = new Outline[CarNames.Length];
        CarThumbnails thumbs;
        bool autoplay; float autoplayManualUntil = -1f;
        public static readonly string[] CarNames = { "VELOCE ROSSO", "BAVARIA GT", "STUTTGART S", "ALBION AERO", "TORO WEDGE", "ALSACE ROYALE", "STREET TUNER", "RALLY", "DRIFT", "KENCANA SAGA", "BANTENG V8", "ARJUNA HYPER", "RIMBA RALLY", "SENJA DRIFT", "VELOCE QUARANTA", "TORO SVJ", "ALBION SENNA", "SENJA SUPRA MK4", "SENJA RX-7 FD", "ALSACE CHIRON", "TORO STO", "VELOCE SF90", "STUTTGART GT3 RS", "SENJA GT-R R35", "BAVARIA M4 CSL", "ALSACE DIVO", "TORO REVUELTO", "VELOCE LAFERRARI", "ALBION P1", "ALBION F1", "STUTTGART TAYCAN", "SENJA GR SUPRA", "SENJA NSX", "BAVARIA R8 V10", "STUTTGART AMG ONE", "STUTTGART AMG GT BS", "ALBION FORD GT", "BANTENG CORVETTE Z06", "BANTENG VIPER ACR", "ARJUNA JESKO", "VELOCE HUAYRA", "ALBION VALKYRIE", "DRAGON MARCH" };
        public static readonly string[] CarSubs = { "Hypercar Italia • garang & lincah", "GT Jerman • stabil & kencang", "Fastback Jerman • tenaga halus", "Aero Inggris • ringan & presisi", "Supercar Italia • bodi baji tajam", "Hypercar mewah • raja top speed", "Tuner JDM • gesit di tikungan", "Rally • mantap di jalan licin", "Penggerak belakang • jago drift", "Coupe kompak • lincah di tikungan kota", "Muscle coupe • tenaga besar, ekor liar", "Mesin tengah • raja kecepatan lurus", "Hatch rally • mantap di jalan rusak", "Coupe RWD • sudut selip besar", "Hypercar • baji klasik bersayap tinggi", "Hypercar • garang dengan aero besar", "Track GT • raja tikungan sirkuit", "Drift Spec • legenda drift bersayap lengkung", "Drift Spec • ringan dan lincah menyamping", "Hypercar • grille tapal kuda, raja top speed", "Track GT • sirip hiu & sayap sirkuit", "Hypercar • lampu C, akselerasi buas", "Track GT • sayap leher angsa raksasa", "Track GT • kekar dengan grille V", "Track GT • grille tegak besar", "Hypercar • aero agresif bersirip", "Hypercar • lampu Y, knalpot tinggi", "Hypercar • hidung runcing bergaya formula", "Hypercar • membulat dengan sayap aktif", "Hypercar • kompak dan legendaris", "Hypercar • empat pintu, empat titik lampu", "Street Tuner • kap panjang, ekor ducktail", "Track GT • ramping dengan intake bahu", "Track GT • blade samping karbon", "Hypercar • sirip formula & velg aero", "Track GT • kap panjang, sayap bertingkat", "Track GT • buttress melayang", "Muscle V8 • intake bumerang mesin tengah", "Muscle V8 • kap panjang, knalpot samping", "Hypercar • sayap bumerang raksasa", "Hypercar • lampu bertumpuk & spion tangkai", "Hypercar • terowongan udara ekstrem", "Hypercar eksklusif • taring naga LED" };
        // stat per kelas: maxSpeed m/s, akselerasi
        public static readonly float[,] CarStats = { {94,19},{85,16},{88,17.5f},{92,19},{96,18},{105,20},{75,15},{67,16.5f},{74,14.5f},{78,16},{88,18.5f},{102,20},{72,17},{80,15.5f},{90,19},{97.2f,20.5f},{93.1f,20},{79.2f,17.5f},{69.4f,16.5f},{116.7f,21.5f},{86.1f,19.5f},{94.4f,21},{82.2f,19},{87.5f,19.5f},{85.3f,18.5f},{105.6f,21},{97.2f,21},{97.2f,21},{97.2f,20.5f},{107.2f,20},{84.7f,21.5f},{69.4f,17},{85.6f,19},{91.7f,19.5f},{97.8f,21},{90.3f,19.5f},{96.4f,20},{86.7f,19.5f},{79.2f,18.5f},{133.3f,21.5f},{106.4f,20.5f},{98.6f,21},{125f,22} };
        public static readonly float[,] CarScale = { {1.0f,0.94f,1.08f},{1.02f,0.98f,1.05f},{1.04f,1.0f,1.04f},{1.0f,0.92f,1.02f},{1.05f,0.9f,1.0f},{1.08f,0.96f,1.1f},{1.1f,0.97f,0.98f},{1.0f,1.1f,0.94f},{1.04f,0.95f,0.96f},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1},{1,1,1} };
        // Mobil lama 0..8; mobil baru 9..13; mobil sport 14..41. GLB baru sudah berskala meter nyata.
        public const int JumlahMobilLama = 9;
        public const int KartuPerHalaman = 9;
        public static readonly float[] CarKelincahan = { 8, 8, 8, 8, 8.6f, 8, 8.6f, 9.1f, 8, 8.52f, 8.03f, 8.94f, 9.15f, 7.82f, 8.73f, 9.01f, 9.29f, 8.45f, 8.59f, 9.08f, 9.22f, 9.15f, 9.32f, 9.22f, 9.15f, 9.22f, 9.15f, 9.15f, 9.22f, 8.94f, 9.22f, 8.87f, 9.22f, 9.15f, 9.29f, 9.26f, 9.22f, 9.15f, 9.26f, 9.15f, 9.08f, 9.36f, 9.36f };
        int halamanMobil;
        Text halamanText;
        public static readonly string[] CarModelKeys = { "veloce_rosso","bavaria_gt","stuttgart_s","albion_aero","toro_wedge","alsace_royale","street_tuner","rally","drift","kencana_saga","banteng_v8","arjuna_hyper","rimba_rally","senja_drift","veloce_quaranta","toro_svj","albion_senna","senja_supra_mk4","senja_rx7_fd","alsace_chiron","toro_sto","veloce_sf90","stuttgart_gt3rs","senja_gtr_r35","bavaria_m4_csl","alsace_divo","toro_revuelto","veloce_laferrari","albion_p1","albion_f1","stuttgart_taycan","senja_gr_supra","senja_nsx","bavaria_r8","stuttgart_amg_one","stuttgart_amg_gt_bs","albion_ford_gt","banteng_corvette_z06","banteng_viper_acr","arjuna_jesko","veloce_huayra","albion_valkyrie","dragon_march" };
        public static readonly int[] CarPaintDef = { 1, 6, 0, 5, 7, 2, 4, 2, 5, 3, 1, 4, 7, 5, 1, 5, 5, 6, 1, 2, 3, 1, 6, 0, 0, 2, 5, 1, 5, 5, 6, 1, 1, 6, 6, 5, 2, 5, 7, 6, 6, 7, 0 }; readonly System.Collections.Generic.List<Image> arenaStrips = new System.Collections.Generic.List<Image>();
        // Arena tunggal sejak 1 Jan 2027: hanya Cikampek-Purwakarta (indeks 4 dipertahankan
        // agar save/data lama tetap terbaca; arena lain dihapus, OSM baru menyusul perintah Idin).
        public const int ArenaCikampek = 4;
        public static readonly string[] ArenaNames = MRArenaRajaDaftar.NamaArena("Cikampek-Purwakarta", "Cikampek-Purwakarta", "Cikampek-Purwakarta", "Cikampek-Purwakarta", "Cikampek-Purwakarta", "Bukit Halimun");   // 0-3 arena lama; 6 dst = arena Raja
        bool pointToPoint; float finishS;   // arena Cikampek-Purwakarta: sekali jalan
        CarRig playerRig; string playerModelKey;
        MRRaceCamera camRig;  // v0.4.2: kamera Kejar/Bumper, pemilik tunggal kamera balap
        CarPhysics player = new CarPhysics();
        readonly List<AICar> aiCars = new List<AICar>();
        SkidTrail skidL, skidR;
        enum RacePhase { Cutscene, Countdown, Racing, Finished }
        RacePhase phase;
        float countdownT, raceTime, lapTime, bestLapRace, finishTimer;
        int lastCountN = 99; // audio countdown v0.8.0
        int playerLap, playerIdx;
        float playerProgress, lastProgressS;
        float driftBanked;
        bool paused;
        Vector3 camPosSmooth;
        float camFov = 62f;
        float shake;

        // HUD refs
        Text hudPos, hudLap, hudSpeed, hudSpeedUnit, hudDrift, hudCount, hudMsg;
        RectTransform nitroBarBg;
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

        readonly List<Text> coinTexts = new List<Text>();
        Image nitroRing;
        Text hudPosTotal;

        // garasi/pengaturan label
        Text paintNameText, liveryNameText, qualityNameText, qualityDescText;
        readonly List<Image> paintSwatches = new List<Image>();

        class AICar
        {
            public CarRig Rig;
            public float S;          // jarak sepanjang spline
            public float Speed;
            public int CarIndex; public float Lane;       // offset lateral
            public float LaneTarget;
            public float Skill;      // 0.9..1.02
            public bool Agresif;     // karakter Raja
            public bool BosIdin;       // Mr. Idin The Dragon: logika laju sendiri
            public MRProfilBalap Profil;   // Blacklist: performa + skill + rubber band
            public readonly MRKeadaanAI Otak = new MRKeadaanAI();
            public int Lap = 1;
            public float Progress;
            public bool Finished;
            public float FinishTime;
        }

        void Awake()
        {
            GameSave.Load();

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
            // v0.2.0: HDR+bloom+ACES+grading dari GraphicsSetup (Lovable),
            // tier mengikuti pilihan kualitas tersimpan pemain.
            QualityApplier.Apply(GameSave.Data.quality);

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildSplash(); BuildMenu(); BuildArena(); BuildMobil(); /* Museum dikosongkan 1 Jan 2027: BuildMuseum(); */ BuildGarasi(); BangunPameran(); BuildPengaturan(); BuildHud(); BuildHasil();
            BuildAudio();
            BuildShowroom();
            SiapGerbangB();
            SiapGerbangC();
            SiapGerbangD();
            SiapkanGerbangE();
            SiapkanPengembangan9();
            SiapkanPengembangan10();
            SiapkanPengembangan11();
            SiapkanMobilBaru();
            SiapkanMobilSport();
            SiapkanKarawang();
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
            UiKit.Style(im, UiKit.Round(14), primary ? UiKit.Cyan : new Color(0.02f, 0.07f, 0.15f, 0.72f));
            UiKit.Skew(im);
            if (!primary)
                UiKit.Skew(UiKit.Fill(rt, UiKit.RoundLine(14, 2.5f), new Color(0f, 0.85f, 1f, 0.75f), 0f, true));
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = im;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.85f, 1f, 1f);
            colors.pressedColor = new Color(0.6f, 0.95f, 1f);
            colors.selectedColor = Color.white;
            btn.colors = colors;
            Txt(rt, label, fontSize, primary ? new Color(0.02f, 0.06f, 0.09f) : Color.white,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(34, 0), new Vector2(-10, 0));
            btn.onClick.AddListener(() => { if (label.Contains("KEMBALI")) MRAudioPack.UiBack(); else MRAudioPack.UiClick(); onClick(); });
            return btn;
        }

        // pil koin kanan atas (semua layar ikut ter-update)
        void CoinPill(Transform parent)
        {
            var rt = Rect(parent, "Koin", Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
            UiKit.Pin(rt, Vector2.one, new Vector2(-175, -58), new Vector2(300, 72));
            var bg = rt.gameObject.AddComponent<Image>();
            UiKit.Style(bg, UiKit.Round(18), new Color(0.015f, 0.045f, 0.10f, 0.90f));
            UiKit.Skew(bg, 0.35f);
            UiKit.Icon(rt, UiKit.Circle, Palette.Gold, 40, new Vector2(-108, 0));
            Txt(rt, "+", 40, Color.white, TextAnchor.MiddleCenter,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-58, -30), new Vector2(-8, 30), italic: false);
            var t = Txt(rt, "", 38, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(-30, 0), new Vector2(-50, 0));
            coinTexts.Add(t);
        }

        // v0.2.0 (audit HUD): tombol kartu/swatch jangan memakai warna default
        // Button (biru royal saat ditekan, di luar palet).
        static void FixButtonColors(Button btn, bool primary = false)
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.75f, 0.97f, 1f);
            colors.pressedColor = primary ? new Color(0.65f, 0.98f, 1f) : Palette.Cyan;
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;
        }

        void Header(Transform parent, string title, System.Action back)
        {
            Img(parent, "HeaderBg", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -116), Vector2.zero,
                new Color(0.01f, 0.03f, 0.07f, 0.72f));
            Img(parent, "HeaderGaris", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -119), new Vector2(0, -116),
                new Color(0f, 0.85f, 1f, 0.55f));
            Btn(parent, "‹ KEMBALI", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(36, -94), new Vector2(286, -22), back, false, 32);
            Txt(parent, title, 56, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0.75f, 1), new Vector2(340, -108), new Vector2(0, -8));
            CoinPill(parent);
            RefreshCoins();
        }

        void RefreshCoins()
        {
            string s = GameSave.Data.coins.ToString("N0").Replace(",", ".");
            foreach (var ct in coinTexts) if (ct != null) ct.text = s;
            if (profileText != null)
                profileText.text = $"PEMBALAP 01\nLV {GameSave.Data.level}  •  {s} koin";
        }

        void Show(Screen s)
        {
            GraphicsSetup.SetSpeedFx(0f, 0f); nitroSmooth = 0f;
            if (s != Screen.Balap && cutscene != null) cutscene.Batalkan();
            Screen prevScreen = screen;
            screen = s;
            if (s == Screen.Garasi && prevScreen != Screen.Garasi) MRAudioPack.Garage();
            if (s == Screen.Mobil && prevScreen != Screen.Mobil && ArenaDipilih == MRArenaResmi.Cikampek)
                MRAudioPack.ArenaVoice(ArenaCikampek);
            if (s != Screen.Balap) SimpanDamage();
            if (traffic != null) traffic.Tampilkan(s == Screen.Balap);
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
            bool showroomVisible = s == Screen.Menu || s == Screen.Mobil || s == Screen.Garasi || s == Screen.Blacklist || s == Screen.Modif || s == Screen.Stiker || s == Screen.Toko || s == Screen.Pribadi || s == Screen.Pameran;
            if (showroom != null) showroom.SetActive(showroomVisible);
            // v0.2.1: framing showroom — garasi mobil kiri, menu/mobil mobil kanan
            if (stage != null) { stage.SetPameran(s == Screen.Pameran); stage.SetFraming(garage: s == Screen.Garasi || s == Screen.Mobil || s == Screen.Modif || s == Screen.Stiker || s == Screen.Toko || s == Screen.Pribadi, tengah: s == Screen.Garasi || s == Screen.Pameran); }
            if (trackRoot != null) trackRoot.SetActive(s == Screen.Balap || s == Screen.Hasil);
            // fog/ambient showroom != trek: terapkan ulang tiap pindah layar
            if (showroomVisible && stage != null) stage.ApplyRoomSettings();
            if ((s == Screen.Balap || s == Screen.Hasil) && trackRoot != null) DayLookFix.Refresh();
            if (carProbe != null) carProbe.gameObject.SetActive(false);
            RefreshCoins(); RefreshArenaLabels();
            ArenaSave.Selected = (ArenaId)ArenaAktif;
            if (s == Screen.Balap || s == Screen.Hasil)
            {
                DayLookFix.EnterRace(trackRoot, spline, ArenaAktif, roadHalf);
            }
            else DayLookFix.EnterShowroom();
            if (s == Screen.Mobil) { TampilkanHalamanMobil(SlotMobilAktif(MRMuseumMobil.MigrasiIndeks(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1))) / KartuPerHalaman); RefreshThumbnails(); RefreshCarLabels(); }
            if (s == Screen.Museum) RefreshMuseum();
            if (s == Screen.Blacklist) papan.Segarkan();
            if (s == Screen.Garasi) { SetPratinjau(-1); mobilTerakhirDaftar = -1; BangunUlangShowroom(); TabGarasi(false); RefreshGarageLabels(); }
            if (s == Screen.Modif) { BangunUlangShowroom(); BukaTab(TabModif.Turbo); }
            if (s != Screen.Pengaturan) BatalImpor();
            P9SetelahShow(s);
            P10SetelahShow(s);
            PameranSetelahShow(s, prevScreen);
            P11SetelahShow(s);
            KwSetelahShow(s);
        }

        void RefreshArenaLabels()
        {
            string n = ArenaNames[ArenaDipilih];
            string laps = ArenaDipilih == MRArenaResmi.Cikampek ? "Sprint 5,7 km" : "Sprint menanjak 8,9 km";
            if (menuArenaText != null) menuArenaText.text = n + " • Balap Cepat • " + laps;
            if (mobilArenaText != null) mobilArenaText.text = "Arena: " + n + " • Mode: Balap Cepat • " + laps;
            for (int i = 0; i < arenaStrips.Count; i++)
                if (arenaStrips[i] != null) arenaStrips[i].color = i < KartuArena.Length && KartuArena[i] == ArenaDipilih
                    ? new Color(0f, 0.82f, 0.96f, 0.92f) : new Color(0.02f, 0.05f, 0.10f, 0.88f);
        }
        void SelectArena(int idx)
        {
            GameSave.Data.arenaIndex = MRArenaResmi.PetakanPilihan(idx); GameSave.Store();
            ArenaSave.Selected = (ArenaId)GameSave.Data.arenaIndex;
            RefreshArenaLabels(); PlayBeep(990f); Show(Screen.Mobil);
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
            Txt(p.transform, "Memuat arena…", 32, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.16f), new Vector2(0.7f, 0.16f), new Vector2(0, -26), new Vector2(0, 26), italic: false);
            var barBg = Img(p.transform, "BarBg", new Vector2(0.32f, 0.11f), new Vector2(0.68f, 0.11f),
                new Vector2(0, -9), new Vector2(0, 9), new Color(1, 1, 1, 0.18f));
            splashBar = Img(barBg.transform, "Bar", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero,
                Palette.Cyan);
        }

        // Menu utama dibangun ulang mengikuti referensi Idin (1 Jan 2027):
        // logo kiri atas, menu miring kiri, koin kanan atas, profil kiri bawah,
        // SPRINT A-B/TIME TRIAL/BLACKLIST + bar arena kanan bawah, mobil 3D kanan.
        void BuildMenu()
        {
            var p = Panel(Screen.Menu);
            // gelap kiri + bawah supaya teks terbaca, mobil kanan tetap hidup
            var fade = Img(p.transform, "GelapKiri", Vector2.zero, new Vector2(0.58f, 1), Vector2.zero, Vector2.zero,
                new Color(0.004f, 0.015f, 0.045f, 0.94f));
            fade.sprite = UiKit.FadeRight;
            var fadeBawah = Img(p.transform, "GelapBawah", new Vector2(0, 0), new Vector2(1, 0.30f), Vector2.zero, Vector2.zero,
                new Color(0.004f, 0.015f, 0.045f, 0.55f));
            fadeBawah.sprite = UiKit.FadeRight;
            fadeBawah.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f);

            // ---- logo MIDNIGHT / RUSH + STREET RACING ----
            for (int i = 0; i < 3; i++)
            {
                var slash = Img(p.transform, "SlashLogo" + i, new Vector2(0.315f + i * 0.022f, 0.905f - i * 0.028f),
                    new Vector2(0.43f + i * 0.022f, 0.905f - i * 0.028f), new Vector2(0, -7), new Vector2(0, 7),
                    new Color(1f, 0.10f, 0.65f, 0.95f - i * 0.25f));
                UiKit.Skew(slash, 1.6f);
            }
            Txt(p.transform, "MIDNIGHT", 96, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.915f), new Vector2(0.55f, 0.915f), new Vector2(0, -56), new Vector2(0, 56));
            Txt(p.transform, "RUSH", 96, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.115f, 0.825f), new Vector2(0.55f, 0.825f), new Vector2(0, -56), new Vector2(0, 56));
            Txt(p.transform, "STREET RACING", 40, UiKit.Cyan, TextAnchor.MiddleLeft,
                new Vector2(0.125f, 0.752f), new Vector2(0.55f, 0.752f), new Vector2(0, -30), new Vector2(0, 30));

            // ---- menu miring kiri ----
            float y = 0.655f;
            MenuBtn(p.transform, "MULAI BALAP", 0, y, true, 54, () => Show(Screen.Mobil));
            y -= 0.102f;
            // JELAJAH = Jelajah Karawang (jelajah lama diganti, 1 Jan 2027).
            MenuBtn(p.transform, "JELAJAH", 1, y, false, 42, StartKarawang);
            y -= 0.095f;
            MenuBtn(p.transform, "GARASI", 2, y, false, 42, () => Show(Screen.Garasi));
            y -= 0.095f;
            MenuBtn(p.transform, "PILIH ARENA", 3, y, false, 42, () => Show(Screen.Arena));
            y -= 0.095f;
            MenuBtn(p.transform, "PENGATURAN", 4, y, false, 42, () => Show(Screen.Pengaturan));
            y -= 0.095f;
            MenuBtn(p.transform, "SHOWROOM", 2, y, false, 42, () => Show(Screen.Pameran));
            // Museum dikosongkan 1 Jan 2027: tombol MUSEUM MOBIL tidak ada.

            // ---- profil pembalap kiri bawah ----
            var av = Rect(p.transform, "Avatar", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UiKit.Pin(av, Vector2.zero, new Vector2(105, 92), new Vector2(118, 118));
            var avBg = av.gameObject.AddComponent<Image>();
            UiKit.Style(avBg, UiKit.Circle, UiKit.Glass);
            UiKit.Fill(av, UiKit.Ring, UiKit.Cyan, -6f);
            UiKit.Icon(av, UiKit.Circle, Color.white, 38, new Vector2(0, 16));
            UiKit.Icon(av, UiKit.Round(40), Color.white, 66, new Vector2(0, -28)).rectTransform.sizeDelta = new Vector2(66, 36);
            profileText = Txt(p.transform, "", 34, Color.white, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.zero, new Vector2(185, 58), new Vector2(760, 142));
            var lv = Img(p.transform, "LvBg", Vector2.zero, Vector2.zero, new Vector2(187, 42), new Vector2(505, 52),
                new Color(1, 1, 1, 0.16f));
            Img(lv.transform, "LvIsi", Vector2.zero, new Vector2(0.55f, 1), Vector2.zero, Vector2.zero, UiKit.Cyan);

            // ---- bar info arena kanan bawah (di bawah deret SPRINT/TT/BLACKLIST) ----
            var arenaBg = Img(p.transform, "ArenaBg", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-725, 26), new Vector2(-24, 94), UiKit.Glass);
            UiKit.Style(arenaBg, UiKit.Round(16), new Color(0.015f, 0.045f, 0.10f, 0.88f));
            UiKit.Skew(arenaBg, 0.35f);
            UiKit.Fill(arenaBg.transform, UiKit.RoundLine(16, 2f), new Color(0f, 0.85f, 1f, 0.6f), 0f, true);
            menuArenaText = Txt(arenaBg.transform, "", 29, new Color(0.85f, 0.96f, 1f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16, 0), new Vector2(-16, 0), italic: false);
            CoinPill(p.transform);
        }

        // tombol menu miring: ikon kiri, label, chevron kanan (kecuali tombol utama)
        void MenuBtn(Transform parent, string label, int ikon, float y, bool primary, int fontSize, System.Action onClick)
        {
            float x0 = 0.018f + (4 - ikon) * 0.004f;
            var rt = Rect(parent, "Btn_" + label, new Vector2(x0, y), new Vector2(0.375f, y),
                new Vector2(0, primary ? -54 : -46), new Vector2(0, primary ? 54 : 46));
            var im = rt.gameObject.AddComponent<Image>();
            UiKit.Style(im, UiKit.Round(10), primary ? new Color(0f, 0.72f, 1f, 0.96f) : new Color(0.012f, 0.04f, 0.10f, 0.88f));
            UiKit.Skew(im, 0.38f);
            var garis = UiKit.Fill(rt, UiKit.RoundLine(10, primary ? 3.5f : 2.5f),
                primary ? new Color(0.65f, 0.98f, 1f, 1f) : new Color(0f, 0.85f, 1f, 0.8f), 0f, true);
            UiKit.Skew(garis, 0.38f);
            if (primary)
            {
                var kilau = Img(rt, "Kilau", new Vector2(0, 0.55f), Vector2.one, Vector2.zero, Vector2.zero,
                    new Color(1, 1, 1, 0.20f));
                kilau.raycastTarget = false;
                UiKit.Skew(kilau, 0.38f);
            }
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = im;
            FixButtonColors(btn, primary);
            IkonMenu(rt, ikon, primary ? new Color(0.02f, 0.10f, 0.18f) : Color.white);
            Txt(rt, label, fontSize, primary ? new Color(0.01f, 0.05f, 0.10f) : Color.white,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(96, 0), new Vector2(-52, 0));
            if (!primary)
                Txt(rt, "›", 48, new Color(0.75f, 0.95f, 1f), TextAnchor.MiddleRight,
                    Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-26, 4), italic: false);
            btn.onClick.AddListener(() => { MRAudioPack.UiClick(); onClick(); });
        }

        void IkonMenu(RectTransform rt, int ikon, Color warna)
        {
            var kotak = Rect(rt, "IkonMenu", new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            UiKit.Pin(kotak, new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(56, 56));
            switch (ikon)
            {
                case 0:   // bendera finis
                    Img(kotak, "Tiang", new Vector2(0.30f, 0.08f), new Vector2(0.38f, 0.95f), Vector2.zero, Vector2.zero, warna).raycastTarget = false;
                    var bendera = Img(kotak, "Bendera", new Vector2(0.38f, 0.58f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero, warna);
                    bendera.raycastTarget = false; UiKit.Skew(bendera, 0.5f);
                    break;
                case 1:   // pin lokasi
                    UiKit.Icon(kotak, UiKit.Circle, warna, 34, new Vector2(0, 9));
                    var ujung = UiKit.Icon(kotak, UiKit.Arrow, warna, 30, new Vector2(0, -13));
                    ujung.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f);
                    UiKit.Icon(kotak, UiKit.Circle, new Color(0.012f, 0.04f, 0.10f, 1f), 14, new Vector2(0, 9));
                    break;
                case 2:   // mobil
                    var bodi = Img(kotak, "Bodi", new Vector2(0.02f, 0.30f), new Vector2(0.98f, 0.55f), Vector2.zero, Vector2.zero, warna);
                    bodi.raycastTarget = false; UiKit.Style(bodi, UiKit.Round(14), warna);
                    var kabin = Img(kotak, "Kabin", new Vector2(0.24f, 0.52f), new Vector2(0.72f, 0.78f), Vector2.zero, Vector2.zero, warna);
                    kabin.raycastTarget = false; UiKit.Style(kabin, UiKit.Round(14), warna); UiKit.Skew(kabin, 0.6f);
                    UiKit.Icon(kotak, UiKit.Circle, new Color(0.012f, 0.04f, 0.10f, 1f), 15, new Vector2(-15, -13));
                    UiKit.Icon(kotak, UiKit.Circle, new Color(0.012f, 0.04f, 0.10f, 1f), 15, new Vector2(15, -13));
                    break;
                case 3:   // arena: ring + bendera kecil
                    UiKit.Icon(kotak, UiKit.Ring, warna, 48, Vector2.zero);
                    UiKit.Icon(kotak, UiKit.Circle, warna, 12, Vector2.zero);
                    break;
                default:  // pengaturan: ring + titik tengah
                    UiKit.Icon(kotak, UiKit.Ring, warna, 46, Vector2.zero);
                    UiKit.Icon(kotak, UiKit.Circle, warna, 16, Vector2.zero);
                    for (int i = 0; i < 4; i++)
                    {
                        var gigi = Img(kotak, "Gigi" + i, new Vector2(0.44f, 0.86f), new Vector2(0.56f, 1f), Vector2.zero, Vector2.zero, warna);
                        gigi.raycastTarget = false;
                        gigi.rectTransform.pivot = new Vector2(0.5f, 0f);
                        gigi.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 90f);
                    }
                    break;
            }
        }

        void BuildArena()
        {
            var p = Panel(Screen.Arena);
            Img(p.transform, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.035f, 0.07f, 1f));
            Header(p.transform, "PILIH ARENA", () => Show(Screen.Menu));
            // Dua arena resmi: Cikampek-Purwakarta + Bukit Halimun.
            string[] names = { "CIKAMPEK – PURWAKARTA", "BUKIT HALIMUN" };
            string[] subs = { "Aspal • rute asli OSM • 5,7 km", "Tanah becek • menanjak • 8,9 km" };
            string[] imgs = { "arena_cikampek", "arena_bukit" };
            for (int i = 0; i < KartuArena.Length; i++)
            {
                int idx = KartuArena[i];
                float x0 = 0.035f + i * 0.475f;
                var card = Img(p.transform, "Kartu" + i, new Vector2(x0, 0.22f), new Vector2(x0 + 0.455f, 0.80f),
                    Vector2.zero, Vector2.zero, Color.white, Res.Ui(imgs[i]));
                var strip = Img(card.transform, "Strip", new Vector2(0, 0), new Vector2(1, 0.26f), Vector2.zero, Vector2.zero,
                    new Color(0.02f, 0.04f, 0.08f, 0.88f));
                arenaStrips.Add(strip);
                Txt(card.transform, names[i], 38, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.04f, 0.11f), new Vector2(0.98f, 0.25f), Vector2.zero, Vector2.zero);
                Txt(card.transform, subs[i], 26, Palette.Cyan, TextAnchor.MiddleLeft,
                    new Vector2(0.04f, 0.01f), new Vector2(0.98f, 0.11f), Vector2.zero, Vector2.zero, italic: false);
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                FixButtonColors(btn, primary: true);
                btn.onClick.AddListener(() => SelectArena(idx));
                Txt(card.transform, "▶ BALAP", 40, Palette.Cyan, TextAnchor.MiddleRight,
                    new Vector2(0.6f, 0.82f), new Vector2(0.96f, 0.98f), Vector2.zero, Vector2.zero);
            }
            Txt(p.transform, "Peta © OpenStreetMap contributors (ODbL)", 22, new Color(0.75f, 0.8f, 0.85f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.12f), new Vector2(0.8f, 0.18f), Vector2.zero, Vector2.zero, italic: false);
        }

        void BuildMobil()
        {
            var p = Panel(Screen.Mobil);
            // Fullscreen base: panel ini berdiri sendiri dan tidak memperlihatkan menu lama.
            Img(p.transform, "BgFull", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.012f, 0.022f, 0.045f, 0.34f));
            // Panel kanan transparan agar showroom 3D tetap terlihat di sisi kiri.
            SidePanel(p.transform, 0.242f);
            Img(p.transform, "GelapBawah", new Vector2(0, 0), new Vector2(1, 0.26f), Vector2.zero, Vector2.zero,
                new Color(0.01f, 0.02f, 0.05f, 0.62f));
            Header(p.transform, "PILIH MOBIL", KembaliDariMobil);

            carNameText = Txt(p.transform, "STREET TUNER", 58, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.635f, 0.76f), new Vector2(0.98f, 0.76f), new Vector2(0, -40), new Vector2(0, 40));
            var badgeBg = Img(p.transform, "KelasBadge", new Vector2(0.64f, 0.688f), new Vector2(0.74f, 0.728f),
                Vector2.zero, Vector2.zero, Palette.Cyan);
            carClassText = Txt(badgeBg.transform, "KELAS S", 22, new Color(0.02f, 0.06f, 0.09f),
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            carSubText = Txt(p.transform, "Seimbang • RWD • Turbo", 24, new Color(0.80f, 0.92f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.752f, 0.708f), new Vector2(0.965f, 0.708f), new Vector2(0, -20), new Vector2(0, 20), italic: false);
            carSubText.resizeTextForBestFit = true; carSubText.resizeTextMinSize = 16; carSubText.resizeTextMaxSize = 24;
            carSubText.horizontalOverflow = HorizontalWrapMode.Wrap; carSubText.verticalOverflow = VerticalWrapMode.Truncate;

            string[] statNames = { "KECEPATAN", "AKSELERASI", "HANDLING", "NITRO" };
            for (int i = 0; i < 4; i++)
            {
                float y = 0.634f - i * 0.074f;
                Txt(p.transform, statNames[i], 22, new Color(0.86f, 0.92f, 0.98f), TextAnchor.MiddleLeft,
                    new Vector2(0.64f, y + 0.026f), new Vector2(0.84f, y + 0.026f), new Vector2(0, -16), new Vector2(0, 16), italic: false);
                statTexts[i] = Txt(p.transform, "-", 24, Color.white, TextAnchor.MiddleRight,
                    new Vector2(0.82f, y + 0.026f), new Vector2(0.945f, y + 0.026f), new Vector2(0, -16), new Vector2(0, 16), italic: false);
                var bg = Img(p.transform, "StatBg" + i, new Vector2(0.64f, y - 0.008f), new Vector2(0.945f, y - 0.008f),
                    new Vector2(0, -8), new Vector2(0, 8), new Color(1, 1, 1, 0.14f));
                statFills[i] = Img(bg.transform, "StatFill" + i, Vector2.zero, new Vector2(0.75f, 1f),
                    Vector2.zero, Vector2.zero, Palette.Cyan);
            }
            var pakai = Btn(p.transform, "GUNAKAN MOBIL  ▶", new Vector2(0.64f, 0.335f), new Vector2(0.945f, 0.335f),
                new Vector2(0, -40), new Vector2(0, 40), TombolPakaiMobil, primary: true, fontSize: 42);
            tombolPakaiText = pakai.GetComponentInChildren<Text>();
            mobilArenaText = Txt(p.transform, "Arena: Cikampek-Purwakarta • Mode: Balap Cepat • Sprint 5,7 km", 28,
                new Color(0.8f, 0.9f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.62f, 0.262f), new Vector2(0.97f, 0.262f), new Vector2(0, -20), new Vector2(0, 20), italic: false);
            mobilArenaText.fontSize = 24;

            // kartu 9 mobil: yang terkunci tampil harga, ketuk untuk lihat lalu BELI
            string[] cls = { "VELOCE\nROSSO", "BAVARIA\nGT", "STUTTGART\nS", "ALBION\nAERO", "TORO\nWEDGE", "ALSACE\nROYALE", "STREET\nTUNER", "RALLY", "DRIFT", "KENCANA\nSAGA", "BANTENG\nV8", "ARJUNA\nHYPER", "RIMBA\nRALLY", "SENJA\nDRIFT", "VELOCE\nQUARANTA", "TORO\nSVJ", "ALBION\nSENNA", "SENJA\nSUPRA MK4", "SENJA\nRX-7 FD", "ALSACE\nCHIRON", "TORO\nSTO", "VELOCE\nSF90", "STUTTGART\nGT3 RS", "SENJA\nGT-R R35", "BAVARIA\nM4 CSL", "ALSACE\nDIVO", "TORO\nREVUELTO", "VELOCE\nLAFERRARI", "ALBION\nP1", "ALBION\nF1", "STUTTGART\nTAYCAN", "SENJA\nGR SUPRA", "SENJA\nNSX", "BAVARIA\nR8 V10", "STUTTGART\nAMG ONE", "STUTTGART\nAMG GT BS", "ALBION\nFORD GT", "BANTENG\nCORVETTE Z06", "BANTENG\nVIPER ACR", "ARJUNA\nJESKO", "VELOCE\nHUAYRA", "ALBION\nVALKYRIE", "DRAGON\nMARCH" };
            thumbs = gameObject.AddComponent<CarThumbnails>();
            // 9 mobil pertama diarsipkan ke Museum Mobil: kartu Pilih Mobil
            // hanya mobil aktif (33), posisi kartu dari slot aktifnya.
            foreach (int i in MRMuseumMobil.IndeksAktif)
            {
                int idx = i;
                float x0 = 0.018f + (SlotMobilAktif(i) % KartuPerHalaman) * 0.1085f;
                var card = Img(p.transform, "Kelas" + i, new Vector2(x0, 0.03f), new Vector2(x0 + 0.098f, 0.225f),
                    Vector2.zero, Vector2.zero, new Color(0.035f, 0.085f, 0.16f, 1f));
                var fotoRt = Rect(card.transform, "Foto", new Vector2(0f, 0.30f), new Vector2(1f, 0.965f), Vector2.zero, Vector2.zero);
                var foto = fotoRt.gameObject.AddComponent<RawImage>();
                foto.raycastTarget = false;
                thumbs.Register(i, foto);
                var cardOl = card.gameObject.AddComponent<Outline>();
                cardOl.effectColor = new Color(0f, 0.90f, 1f, 0.0f);
                cardOl.effectDistance = new Vector2(3f, -3f);
                carOutlines[i] = cardOl;
                kartuMobil[i] = card.gameObject;
                Img(card.transform, "Tepi", new Vector2(0, 0.965f), new Vector2(1, 1), Vector2.zero, Vector2.zero,
                    Palette.Cyan);
                Txt(card.transform, cls[i], 17, Color.white, TextAnchor.LowerCenter,
                    new Vector2(0, 0.03f), Vector2.one, Vector2.zero, Vector2.zero);
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card; FixButtonColors(btn, primary: true);
                btn.onClick.AddListener(() => PilihMobil(idx));
                var kunci = Img(card.transform, "Gembok", new Vector2(0, 0.3f), new Vector2(1, 0.965f), Vector2.zero, Vector2.zero,
                    new Color(0.01f, 0.02f, 0.05f, 0.72f));
                kunci.raycastTarget = false;
                gembok[i] = kunci.gameObject;
                gembokTeks[i] = Txt(kunci.transform, "", 22, Palette.Gold, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                gembokTeks[i].raycastTarget = false;
            }
            Btn(p.transform, "◀", new Vector2(0.245f, 0.29f), new Vector2(0.295f, 0.29f),
                new Vector2(0, -32), new Vector2(0, 32), () => GantiHalamanMobil(-1), false, 30);
            halamanText = Txt(p.transform, "", 26, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.29f), new Vector2(0.44f, 0.29f), new Vector2(0, -28), new Vector2(0, 28), italic: false);
            Btn(p.transform, "▶", new Vector2(0.445f, 0.29f), new Vector2(0.495f, 0.29f),
                new Vector2(0, -32), new Vector2(0, 32), () => GantiHalamanMobil(1), false, 30);
            TampilkanHalamanMobil(SlotMobilAktif(MRMuseumMobil.MigrasiIndeks(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1))) / KartuPerHalaman);
            // v0.4.1: kalau ada model yang hidungnya terbalik, tekan sekali; tersimpan per model.
            Btn(p.transform, "BALIK ARAH MOBIL", new Vector2(0.03f, 0.29f), new Vector2(0.22f, 0.29f),
                new Vector2(0, -32), new Vector2(0, 32), () =>
                {
                    if (showCar != null) showCar.ToggleFlip();
                    thumbs.Invalidate();
                    // mobil balap dibuat ulang dengan arah baru
                    if (playerRig != null) { Destroy(playerRig.gameObject); playerRig = null; carProbe = null; }
                }, false, 26);
            RefreshCarLabels();
        }
        readonly GameObject[] kartuMobil = new GameObject[CarNames.Length];
        // slot 0..32 di Pilih Mobil untuk mobil aktif; arsip 0..8 tidak punya slot
        static int SlotMobilAktif(int idx) => System.Array.IndexOf(MRMuseumMobil.IndeksAktif, idx);
        int JumlahHalamanMobil => (MRMuseumMobil.IndeksAktif.Length + KartuPerHalaman - 1) / KartuPerHalaman;

        void TampilkanHalamanMobil(int halaman)
        {
            halamanMobil = (halaman + JumlahHalamanMobil) % JumlahHalamanMobil;
            for (int i = 0; i < kartuMobil.Length; i++)
                if (kartuMobil[i] != null) kartuMobil[i].SetActive(SlotMobilAktif(i) / KartuPerHalaman == halamanMobil);
            if (halamanText != null) halamanText.text = $"HAL {halamanMobil + 1}/{JumlahHalamanMobil}";
        }

        void GantiHalamanMobil(int arah)
        {
            TampilkanHalamanMobil(halamanMobil + arah);
            RefreshThumbnails();
            PlayBeep(880f);
        }

        // kartu terpilih = cat & livery yang sama dengan mobil 3D; lainnya cat bawaan
        void RefreshThumbnails()
        {
            if (thumbs == null || screen != Screen.Mobil) return;
            var d = GameSave.Data;
            int sel = Mathf.Clamp(d.carIndex, 0, CarNames.Length - 1);
            int awal = halamanMobil * KartuPerHalaman;
            for (int slot = awal; slot < Mathf.Min(awal + KartuPerHalaman, MRMuseumMobil.IndeksAktif.Length); slot++)
            {
                int i = MRMuseumMobil.IndeksAktif[slot];
                thumbs.Request(i, i == sel ? d.paintIndex : d.paintPerCar[i], i == sel ? d.liveryIndex : d.liveryPerCar[i]);
            }
        }

        void RefreshCarLabels()
        {
            int i = MobilDilihat;
            if (carNameText != null) carNameText.text = CarNames[i];
            if (carSubText != null) carSubText.text = CarSubs[i];
            // angka yang tampil = angka yang dipakai di jalan (termasuk upgrade)
            var stat = new CarPhysics { MaxSpeed = CarStats[i, 0], Accel = CarStats[i, 1] };
            MRUpgradePerforma.Terapkan(stat, i);
            float spd = stat.MaxSpeed;
            float acc = stat.Accel;
            string kelas = "KELAS " + HurufKelas(spd);
            float kmh = spd * 3.6f;
            float z100 = Mathf.Clamp(27.78f / Mathf.Max(10f, acc), 1.2f, 4.5f);
            float hnd = Mathf.Clamp((CarKelincahan[i] - 1f) + (stat.GripMul - 1f) * 5f + (stat.SteerMul - 1f) * 5f, 6.5f, 9.8f);
            float nit = Mathf.Clamp(7.2f + (spd - 65f) * 0.045f + (stat.NitroKapasitas - 1f), 7.0f, 9.9f);
            var defKelas = MRKelasMobil.Cari(CarModelKeys[i]);
            if (defKelas != null)
            {
                var sk = MRKelasMobil.Hitung(defKelas, MRUpgradePerforma.PasangKelas(i, MRGarasiPribadi.Konfig(i)));
                kelas = "KELAS " + MRKelasMobil.Kelas(MRKelasMobil.Skor(sk));
                kmh = sk.kecepatan;
                z100 = MRKelasMobil.Detik0Ke100(spd, acc);
                hnd = sk.handling / 10f;
                nit = sk.nitro / 10f;
            }
            if (carClassText != null) carClassText.text = kelas;
            float[] norm = { Mathf.Clamp01(kmh / 390f), Mathf.Clamp01(1f - (z100 - 1.1f) / 3.4f), hnd / 10f, nit / 10f };
            string[] fmt = {
                $"{Mathf.RoundToInt(kmh)} km/j",
                $"{z100:0.0} dtk".Replace(".", ","),
                $"{hnd:0.0}".Replace(".", ","),
                $"{nit:0.0}".Replace(".", ",")
            };
            for (int k = 0; k < 4; k++)
            {
                if (statFills[k] != null) statFills[k].rectTransform.anchorMax = new Vector2(Mathf.Max(0.08f, norm[k]), 1f);
                if (statTexts[k] != null) statTexts[k].text = fmt[k];
            }
            for (int c = 0; c < carOutlines.Length; c++)
                if (carOutlines[c] != null) carOutlines[c].effectColor = c == i ? Palette.Cyan : new Color(1, 1, 1, 0f);
            RefreshKunci();
        }

        void SidePanel(Transform parent, float bottom)
        {
            var bg = Img(parent, "PanelKanan", new Vector2(0.615f, bottom), new Vector2(0.985f, 0.87f), Vector2.zero, Vector2.zero, UiKit.Glass);
            UiKit.Style(bg, UiKit.Round(24), new Color(0.015f, 0.045f, 0.10f, 0.84f));
            UiKit.Fill(bg.transform, UiKit.RoundLine(24, 2f), new Color(0f, 0.8f, 1f, 0.55f), 0f, true);
        }


        void SetPaint(int idx)
        {
            GameSave.Data.paintIndex = idx;
            GameSave.Data.paintPerCar[Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1)] = idx;
            GameSave.Store();
            var finis = MRPartVisual.Konfig(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1));
            if (showCar != null) { showCar.SetPaint(Palette.Paints[idx].col); MRPartRig.TerapkanJenisCat(showCar, finis); }
            if (playerRig != null) { playerRig.SetPaint(Palette.Paints[idx].col); MRPartRig.TerapkanJenisCat(playerRig, finis); }
            RefreshGarageLabels();
            PlayBeep(990f);
        }

        void SetLivery(int idx)
        {
            GameSave.Data.liveryIndex = idx;
            GameSave.Data.liveryPerCar[Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1)] = idx;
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
                liveryNameText.text = "LIVERY: " + Palette.LiveryNames[GameSave.Data.liveryIndex];
            for (int i = 0; i < paintSwatches.Count; i++)
            {
                var c = Palette.Paints[i].col;
                paintSwatches[i].color = c;   // warna asli; terpilih ditandai bingkai
                if (tandaCat[i] != null) tandaCat[i].SetActive(i == GameSave.Data.paintIndex);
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
            Txt(p.transform, "Progres (koin, mobil, upgrade, cat, kualitas, rekor) tersimpan otomatis + cadangan.",
                28, new Color(0.7f, 0.8f, 0.92f), TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.20f), new Vector2(0.85f, 0.20f), new Vector2(0, -30), new Vector2(0, 30), italic: false);
            var credit = Txt(p.transform, "Kredit model mobil (CC BY 4.0, diubah untuk Midnight Rush): Ferrari F40 by Black Snow; BMW M4 Competition by RES1N; Mercedes SLR McLaren by Car2022; McLaren F1 LM by No Limits; Lamborghini Huracán EVO by Galaxy Car Showroom; Lamborghini Veneno by Jonrss; Nissan Skyline R34 GT-R + Mazda RX-7 FD by Lexyc16; Mitsubishi Lancer Evo IX by Ilya; Nissan Silvia S13 by bagged_ls. Mobil sport: Ferrari F40 & Toyota Supra MK4 by Black Snow; Lamborghini Aventador by BlackCube; McLaren Senna by lukas.ohmer; Mazda RX-7 FD by Lexyc16; Lamborghini Huracán by Galaxy Car Showroom; McLaren F1 LM by No Limits; Mercedes-AMG GT by Yan Carvalho; BMW M4 by SRT Performance (semua CC BY 4.0, diubah). Sumber Sketchfab. " + ArenaCikampekPurwakarta.Attribution + " " + ArenaBukitHalimun.Attribution + " " + MRArenaRajaDaftar.Atribusi + " Tekstur & langit: Poly Haven, ambientCG (CC0).",
                20, new Color(0.55f, 0.65f, 0.78f), TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.10f), new Vector2(0.9f, 0.10f), new Vector2(0, -44), new Vector2(0, 44), italic: false);
            credit.horizontalOverflow = HorizontalWrapMode.Wrap;
            credit.resizeTextForBestFit = true; credit.resizeTextMinSize = 12; credit.resizeTextMaxSize = credit.fontSize;   // atribusi OSM harus terlihat di layar
            RefreshQualityLabels();
        }

        void SetQuality(int q)
        {
            q = Mathf.Clamp(q, 0, 2);
            GameSave.Data.quality = q;
            GameSave.Store();
            QualityApplier.Apply(q);
            // v0.2.1: probe realtime hanya tier Tinggi (Low/Mid cubemap neon).
            // Bila naik ke Tinggi setelah probe dibuat dalam keadaan mati, buat ulang.
            if (carProbe != null && q == 2 && !carProbe.enabled && playerRig != null)
            {
                Destroy(carProbe.gameObject);
                carProbe = CarReflectionProbe.Create(playerRig.transform, ShowroomStage.CarLayer);
                carProbe.gameObject.SetActive(false);
            }
            if (carProbe != null) carProbe.IntervalFrames = 3;
            RefreshQualityLabels();
        }

        void RefreshQualityLabels()
        {
            if (qualityNameText == null) return;
            int q = GameSave.Data.quality;
            qualityNameText.text = Palette.QualityNames[q].ToUpper();
            qualityDescText.text = q == 2
                ? "Render 90% + FSR • HDR bloom + ACES • pantulan mobil real-time • motion blur nitro"
                : q == 1
                ? "Render 80% + FSR • HDR bloom + ACES • pantulan neon • partikel sedang"
                : "Render 70% + FSR • bloom hemat • tanpa bayangan • 30 fps • partikel hemat";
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

        HoldButton GlassButton(Transform parent, string name, Sprite shape, Vector2 anchor, Vector2 center, Vector2 size,
            Color normal, Color pressed, Color line)
        {
            var rt = Rect(parent, "Hold_" + name, anchor, anchor, Vector2.zero, Vector2.zero);
            UiKit.Pin(rt, anchor, center, size);
            var im = rt.gameObject.AddComponent<Image>();
            UiKit.Style(im, shape, normal);
            im.raycastPadding = new Vector4(-18f, -18f, -18f, -18f);
            var hb = rt.gameObject.AddComponent<HoldButton>();
            hb.SetColors(normal, pressed);
            if (shape == UiKit.Circle) UiKit.Fill(rt, UiKit.Ring, line, -8f);
            else UiKit.Fill(rt, UiKit.RoundLine(28, 3.5f), line, 0f, true);
            return hb;
        }

        RectTransform GlassBox(Transform parent, string name, Vector2 anchor, Vector2 center, Vector2 size)
        {
            var rt = Rect(parent, name, anchor, anchor, Vector2.zero, Vector2.zero);
            UiKit.Pin(rt, anchor, center, size);
            var im = rt.gameObject.AddComponent<Image>();
            UiKit.Style(im, UiKit.Round(18), new Color(0.01f, 0.035f, 0.09f, 0.58f));
            im.raycastTarget = false;
            UiKit.Fill(rt, UiKit.RoundLine(18, 1.8f), new Color(0.55f, 0.82f, 1f, 0.40f), 0f, true);
            return rt;
        }

        void BuildHud()
        {
            var p = Panel(Screen.Balap);
            hudRoot = p;
            Vector2 tl = new Vector2(0, 1), tr = Vector2.one, bl = Vector2.zero, br = new Vector2(1, 0), bc = new Vector2(0.5f, 0);

            // posisi + lap kiri atas
            var pos = GlassBox(p.transform, "PosBg", tl, new Vector2(190, -92), new Vector2(300, 134));
            Txt(pos, "POSISI", 28, Color.white, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(26, 0), new Vector2(0, -12));
            hudPos = Txt(pos, "1", 84, UiKit.Cyan, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(28, 2), Vector2.zero);
            hudPosTotal = Txt(pos, "/4", 56, Color.white, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(94, 10), Vector2.zero);
            var lapBox = GlassBox(p.transform, "LapBg", tl, new Vector2(455, -58), new Vector2(200, 66));
            hudLap = Txt(lapBox, "LAP 1/2", 34, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // minimap
            minimapDots = GlassBox(p.transform, "MinimapBg", tl, new Vector2(190, -306), new Vector2(300, 264));
            mapDots = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var d = Img(minimapDots, "Dot" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    i == 0 ? new Vector2(-17, -17) : new Vector2(-8, -8), i == 0 ? new Vector2(17, 17) : new Vector2(8, 8),
                    i == 0 ? UiKit.Cyan : Color.white);
                d.sprite = i == 0 ? UiKit.Arrow : UiKit.Circle;
                d.raycastTarget = false;
                mapDots[i] = d;
            }

            // jeda + autoplay kanan atas (tombol kamera ada di paling kanan)
            var jeda = Btn(p.transform, "", tr, tr, new Vector2(-300, -154), new Vector2(-208, -62), PauseRace, false, 40);
            DestroyImmediate(jeda.transform.Find("Deco").gameObject);
            DestroyImmediate(jeda.GetComponent<UiSkew>());
            jeda.name = "Btn_❚❚";
            UiKit.Style((Image)jeda.targetGraphic, UiKit.Circle, new Color(0.01f, 0.04f, 0.10f, 0.70f));
            UiKit.Fill(jeda.transform, UiKit.Ring, new Color(0.7f, 0.9f, 1f, 0.6f), -4f);
            UiKit.Icon(jeda.transform, UiKit.Pause, Color.white, 70, Vector2.zero);
            var apBtn = Btn(p.transform, "AUTOPLAY: MATI", tr, tr,
                new Vector2(-610, -140), new Vector2(-340, -76), ToggleAutoplay, false, 24);
            autoplayText = apBtn.GetComponentInChildren<Text>();

            // panel kecepatan tengah bawah
            var spd = GlassBox(p.transform, "SpeedBg", bc, new Vector2(0, 105), new Vector2(340, 170));
            foreach (float x in new[] { -188f, 188f })
            {
                var g = Img(p.transform, "GarisSpeed", bc, bc, new Vector2(x - 3, 30), new Vector2(x + 3, 170), UiKit.Cyan);
                UiKit.Skew(g, x < 0 ? 0.3f : -0.3f);
            }
            hudSpeed = Txt(spd, "0", 92, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 40), Vector2.zero);
            hudSpeedUnit = Txt(spd, "KM/JAM", 26, new Color(0.75f, 0.88f, 1f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -104));
            var nitroBg = Img(spd, "NitroBg", new Vector2(0.08f, 0), new Vector2(0.92f, 0), new Vector2(0, 12), new Vector2(0, 20),
                new Color(1, 1, 1, 0.16f));
            nitroBarBg = nitroBg.rectTransform;
            nitroFill = Img(nitroBg.transform, "NitroFill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, UiKit.Cyan);

            hudDrift = Txt(p.transform, "", 46, Palette.Magenta, TextAnchor.MiddleCenter,
                bc, bc, new Vector2(-300, 215), new Vector2(300, 275));
            hudCount = Txt(p.transform, "", 200, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.70f), new Vector2(0.7f, 0.70f), new Vector2(0, -120), new Vector2(0, 120));
            hudMsg = Txt(p.transform, "", 54, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.74f), new Vector2(0.8f, 0.74f), new Vector2(0, -44), new Vector2(0, 44));

            // kontrol sentuh sesuai konsep "ide tombol kontrol mobile"
            var glass = new Color(0.01f, 0.05f, 0.12f, 0.55f);
            var press = new Color(0f, 0.75f, 0.95f, 0.80f);
            var neon = new Color(0.15f, 0.85f, 1f, 0.95f);
            btnLeft = GlassButton(p.transform, "‹", UiKit.Circle, bl, new Vector2(180, 180), new Vector2(218, 218), glass, press, neon);
            UiKit.Icon(btnLeft.transform, UiKit.Left, Color.white, 140, new Vector2(-4, 0));
            btnRight = GlassButton(p.transform, "›", UiKit.Circle, bl, new Vector2(440, 180), new Vector2(218, 218), glass, press, neon);
            UiKit.Icon(btnRight.transform, UiKit.Right, Color.white, 140, new Vector2(4, 0));

            btnBrake = GlassButton(p.transform, "REM", UiKit.Round(28), br, new Vector2(-405, 172), new Vector2(190, 254),
                glass, new Color(0.9f, 0.12f, 0.2f, 0.85f), new Color(0.8f, 0.88f, 1f, 0.65f));
            UiKit.Icon(btnBrake.transform, UiKit.Brake, Color.white, 110, new Vector2(0, 30));
            Txt(btnBrake.transform, "REM", 40, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -140));

            btnGas = GlassButton(p.transform, "GAS", UiKit.Round(28), br, new Vector2(-175, 200), new Vector2(214, 310),
                new Color(0f, 0.42f, 0.62f, 0.62f), press, neon);
            UiKit.Icon(btnGas.transform, UiKit.Gas, Color.white, 130, new Vector2(0, 40));
            Txt(btnGas.transform, "GAS", 46, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -160));

            btnNitro = GlassButton(p.transform, "⚡\nNITRO", UiKit.Circle, br, new Vector2(-175, 478), new Vector2(188, 188),
                new Color(0f, 0.16f, 0.36f, 0.68f), press, new Color(0.4f, 0.7f, 1f, 0.35f));
            nitroRing = UiKit.Fill(btnNitro.transform, UiKit.Ring, UiKit.Cyan, -8f);
            nitroRing.type = Image.Type.Filled; nitroRing.fillMethod = Image.FillMethod.Radial360;
            nitroRing.fillOrigin = (int)Image.Origin360.Top; nitroRing.fillClockwise = true;
            UiKit.Icon(btnNitro.transform, UiKit.Bolt, Color.white, 92, new Vector2(0, 22));
            Txt(btnNitro.transform, "NITRO", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -96));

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

            BuildHudJelajah();
            pausePanel.transform.SetAsLastSibling();

            // skala tinggi layar + safe area (penataan tombol sudah dilakukan di atas)
            HudLayoutFix.Apply(canvas, hudRoot.GetComponent<RectTransform>(),
                null, null, null, null, null, null, null, null);
            HudLayoutFix.AddCameraButton(hudRoot.transform, () => { if (camRig != null) camRig.Toggle(); });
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
            var utama = Btn(p.transform, "BALAP LAGI", new Vector2(0.27f, 0.16f), new Vector2(0.485f, 0.16f),
                new Vector2(0, -48), new Vector2(0, 48), HasilTombolUtama, primary: true, fontSize: 38);
            var kedua = Btn(p.transform, "KEMBALI KE MENU", new Vector2(0.515f, 0.16f), new Vector2(0.73f, 0.16f),
                new Vector2(0, -48), new Vector2(0, 48), HasilTombolKedua, false, 36);
            tombolHasilUtama = utama.GetComponentInChildren<Text>();
            tombolHasilKedua = kedua.GetComponentInChildren<Text>();
        }

        // ================= Showroom =================
        void BuildShowroom()
        {
            // v0.2.0: ruangan showroom 3D Lovable (lantai basah + pantulan mobil,
            // strip lampu, rim light cyan/magenta, probe ruangan). Kamera tetap
            // dikendalikan Bootstrap.Update (panel UI beda sisi per layar).
            // v0.3.1: showroom/garasi/pilih mobil menampilkan model ASLI kelas terpilih
            stage = ShowroomStage.Create(cam, "Models/CarPlayer",
                Palette.Paints[CatDilihat].col, LiveryDilihat,
                CarModelKeys[MobilDilihat]);
            showroom = stage.gameObject;
            showCar = stage.Rig;
            TerapkanPartShowroom();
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
            // v0.8.0: beep prosedural diganti sound pack user
            if (freq > 1000f) MRAudioPack.CountdownGo();
            else if (freq > 900f) MRAudioPack.UiSelect();
            else MRAudioPack.UiClick();
        }

        // ================= Balap =================
        bool startingRace;
        public void StartRace()
        {
            if (startingRace) return;
            if (TolakMobilDitahan()) return;
            if (diKarawang) { var modeTujuan = MRGerbangB.Mode; AkhiriKarawang(); MRGerbangB.Mode = modeTujuan; }
            startingRace = true;
            if (cutscene != null) cutscene.Batalkan();
            BersihkanKejaran();
            SetPratinjau(-1);
            tokenHadiah = MREkonomi.MulaiSesi();
            Debug.Log($"[MR_RACE] StartRace enter arena={GameSave.Data.arenaIndex} car={GameSave.Data.carIndex}");
            try
            {
            // v0.3.0: 4 arena day look. Kota Senja = trek lama; 3 arena baru
            // geometri Lovable ArenaBuilder, fisika/AI/lap tetap sistem lama.
            int arenaIdx = ArenaAktif;
            ArenaSave.Selected = (ArenaId)arenaIdx;
            int dunia = KunciDunia(arenaIdx);
            if (builtArena != dunia)
            {
                if (trackRoot != null) Destroy(trackRoot);
                trackRoot = null; spline = null; bengkel = null; builtArena = -1;
                ResetPetaKecil();
                BangunDunia(dunia, arenaIdx);
                builtArena = dunia;
            }
            if (spline == null || spline.Pts == null || spline.Pts.Length < 2)
                throw new System.InvalidOperationException("Spline arena kosong.");
            pointToPoint = MRArenaResmi.SekaliJalan(arenaIdx);
            finishS = arenaIdx == 4 ? ArenaCikampekPurwakarta.Load().finish
                : DiBukit ? JarakSpline(ArenaBukitHalimun.Load().finishS) : FinisArenaRaja(arenaIdx);
            BuildMinimapTexture();

            SiapkanMobilPemain(arenaIdx);

            // bersihkan AI lama
            foreach (var ai in aiCars) if (ai.Rig != null) Destroy(ai.Rig.gameObject);
            aiCars.Clear();
            // lawan tidak kembar dengan pemain: model, cat, dan livery semuanya berbeda
            var looks = OpponentStyle.Pick(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1), GameSave.Data.paintIndex);
            for (int i = 0; i < 3 && !MRGerbangB.SedangJelajah && !jelajahHalimun && !duelAktif && kelasAktif == null && tantangan != MRJenisTantangan.TimeTrial; i++)
            {
                int ci = looks[i].car;
                var rig = CarRig.Create("CarAI", Palette.Paints[looks[i].paint].col, 0, isPlayer: false, modelKey: CarModelKeys[ci]); rig.gameObject.name = "CarAI_" + CarNames[ci];
                rig.transform.localScale = new Vector3(CarScale[ci,0], CarScale[ci,1], CarScale[ci,2]);
                CarStripes.Apply(rig, looks[i].stripe, looks[i].stripeColor);
                aiCars.Add(new AICar { Rig = rig, CarIndex = ci,
                    Skill = Mathf.Clamp(CarStats[ci,0] / 105f, 0.62f, 1f) * (0.92f + i * 0.04f),
                    Lane = (i - 1) * (DiBukit ? 2.4f : 3.2f), LaneTarget = (i - 1) * (DiBukit ? 2.4f : 3.2f),
                    Profil = MRSpekMobil.Biasa(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1), i) });
                StyleMapDot(i + 1, OpponentStyle.MapColor(looks[i].paint));
                Debug.Log($"[MR_CAR] Lawan {i+1}: {CarNames[ci]} cat={Palette.Paints[looks[i].paint].name} top={CarStats[ci,0]*3.6f:0} km/j");
            }
            if (duelAktif) SpawnRaja();
            hudPosTotal.text = "/" + (aiCars.Count + 1);
            if (mapDots[0] != null) mapDots[0].transform.SetAsLastSibling();   // panah pemain paling atas
            try
            {
                // arena siang/sore (Pegunungan, Gurun) butuh bayangan lebih pekat
                float shadow = 0.82f;
                foreach (var ai in aiCars) if (ai.Rig != null) CarContactShadow.Attach(ai.Rig.gameObject, shadow);
            }
            catch (System.Exception e) { Debug.LogWarning("[MR_RACE] ContactShadow skip: " + e.Message); }
            try
            {
                int pbrReplaced = PbrLibrary.ApplyToScene();
                Debug.Log($"[MR_PBR] material flat diganti PBR: {pbrReplaced}");
            }
            catch (System.Exception e) { Debug.LogWarning("[MR_RACE] PbrLibrary skip: " + e.Message); }
            try { ShadowTiers.Apply(Mathf.Clamp(GameSave.Data.quality, 0, 2)); }
            catch (System.Exception e) { Debug.LogWarning("[MR_RACE] ShadowTiers skip: " + e.Message); }
            try { PbrAudit.Run(ArenaNames[arenaIdx]); }
            catch { }
            try { DiagLog.Census("balap:" + ArenaNames[arenaIdx]); }
            catch { }

            SiapkanTantangan(arenaIdx);

            // grid start: pemain paling belakang (tantangan), AI di depan
            AturStatMobil();
            float mulaiS = MRGerbangB.SedangJelajah || jelajahHalimun ? startOffset : startOffset - 26f;
            BersihkanLumpur();
            PlaceOnGrid(player, mulaiS, duelAktif ? -2.6f : 0f);   // duel: start sejajar
            player.NitroMeter = 0.65f; player.DriftScore = 0; player.DriftChain = 0;
            playerLap = 1; playerIdx = 0; driftBanked = 0;
            playerProgress = mulaiS; lastProgressS = spline.CumLen[playerIdx = spline.NearestIndex(player.Pos, 0, spline.Count)]; playerProgress = mulaiS;
            for (int i = 0; i < aiCars.Count; i++)
            {
                var ai = aiCars[i];
                ai.S = duelAktif ? mulaiS : startOffset - 8f - i * 7f;
                ai.Speed = 0; ai.Otak.Speed = 0; ai.Otak.Karet = 1f; ai.Lap = 1; ai.Finished = false; ai.Progress = ai.S;
                PositionAI(ai, 0f);
            }
            skidL.Clear(); skidR.Clear();
            raceTime = 0; lapTime = 0; bestLapRace = 0; finishTimer = 0;
            phase = MRGerbangB.SedangJelajah || jelajahHalimun ? RacePhase.Racing : RacePhase.Countdown;
            countdownT = 3.6f;
            paused = false;
            pausePanel.SetActive(false);
            Time.timeScale = 1f;
            hudMsg.text = "";
            engineSrc.Play(); driftSrc.Play();
            MRAudioPack.RaceStart();
            if (!MRGerbangB.SedangJelajah && !jelajahHalimun) MRAudioPack.CountdownStart();
            lastCountN = 99;
            Show(Screen.Balap);
            // v0.2.1 kamera Lovable: rig pemilik tunggal transform+FOV kamera balap.
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            SiapkanJelajah();
            AturHudMode();
            for (int i = 1; i < mapDots.Length && !MRGerbangB.SedangJelajah && !jelajahHalimun; i++) mapDots[i].gameObject.SetActive(i <= aiCars.Count);
            hudCount.text = "";
            var hudCg = hudRoot.GetComponent<CanvasGroup>();
            hudCg.alpha = 1f; hudCg.interactable = true; hudCg.blocksRaycasts = true;
            if (MRGerbangB.SedangJelajah || jelajahHalimun)
            {
                camRig = MRRaceCamera.Create(cam, playerRig);
                FeedCameraTelemetry();
                if (jelajahHalimun) UpdateCarVisuals(0f);
            }
            else
            {
                UpdateCarVisuals(0f);
                MulaiCutscene(arenaIdx);
            }
            SiapkanSesiP9(arenaIdx);
            SiapkanSesiP10();
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[MR_RACE] StartRace gagal: " + ex);
                if (mobilArenaText != null)
                {
                    mobilArenaText.color = new Color(1f, 0.45f, 0.35f);
                    mobilArenaText.text = "ERR: " + ex.Message;
                }
                if (engineSrc != null) engineSrc.Stop();
                if (driftSrc != null) driftSrc.Stop();
                MRAudioPack.RaceStop();
                if (screen == Screen.Balap) Show(Screen.Mobil);
            }
            finally { startingRace = false; }
        }

        // satu jalur pembuatan mobil pemain: dipakai StartRace() dan keluar bengkel
        void SiapkanMobilPemain(int arenaIdx)
        {
            string wantKey = CarModelKeys[Mathf.Clamp(GameSave.Data.carIndex,0,CarNames.Length - 1)];
            if (playerRig != null && (playerModelKey != wantKey || mobilKotor))
            {
                Destroy(playerRig.gameObject); playerRig = null;
                if (carProbe != null) Destroy(carProbe.gameObject);
                carProbe = null;
            }
            mobilKotor = false;
            bool baru = playerRig == null;
            if (baru)
            {
                playerModelKey = wantKey;
                playerRig = CarRig.Create("CarPlayer", Palette.Paints[GameSave.Data.paintIndex].col,
                    GameSave.Data.liveryIndex, isPlayer: true, modelKey: wantKey);
                skidL = new SkidTrail(null); skidR = new SkidTrail(null);
            }
            // v0.2.0: reflection probe mengikuti mobil pemain (cat metalik tidak hitam)
            if (carProbe == null)
                carProbe = CarReflectionProbe.Create(playerRig.transform, ShowroomStage.CarLayer);
            carProbe.Target = playerRig.transform;
            carProbe.gameObject.SetActive(false);
            playerRig.SetPaint(Palette.Paints[GameSave.Data.paintIndex].col);
            { int ci = Mathf.Clamp(GameSave.Data.carIndex,0,CarNames.Length - 1);
              playerRig.transform.localScale = new Vector3(CarScale[ci,0], CarScale[ci,1], CarScale[ci,2]); }
            playerRig.SetLivery(GameSave.Data.liveryIndex);
            SiapkanTampilanMobil();
            if (baru)
            try { CarContactShadow.Attach(playerRig.gameObject, 0.82f); }
            catch (System.Exception e) { Debug.LogWarning("[MR_RACE] ContactShadow skip: " + e.Message); }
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
            if (ai.Profil != null && ai.Profil.gaya == "drift" && ai.Speed > 17f)
            {
                spline.SampleAt(ai.S + 10f, out _, out var depan, out _);
                yaw += Mathf.Clamp(Vector3.SignedAngle(t, depan, Vector3.up) * 2f, -18f, 18f);
            }
            ai.Rig.transform.rotation = RotasiMobil(ai.S, yaw);
            ai.Rig.Animate(ai.Speed, 0f, false, false, dt, Time.time, t * ai.Speed);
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
            // point-to-point: peta hanya menampilkan rute start -> finis (bukan penutup loop)
            bool InMap(int i) => !MRArenaResmi.SekaliJalan(builtArena) || (spline.CumLen[i] >= startOffset - 30f && spline.CumLen[i] <= finishS);
            for (int i = 0; i < spline.Count; i++)
            {
                if (!InMap(i)) continue;
                var p = spline.Pts[i];
                mapMin = Vector2.Min(mapMin, new Vector2(p.x, p.z));
                mapMax = Vector2.Max(mapMax, new Vector2(p.x, p.z));
            }
            Vector2 pad = (mapMax - mapMin) * 0.08f;
            mapMin -= pad; mapMax += pad;
            for (int i = 0; i < spline.Count; i++)
            {
                if (!InMap(i)) continue;
                Vector2 uv = WorldToMap(spline.Pts[i]);
                int cx = (int)(uv.x * W), cy = (int)(uv.y * H);
                for (int dy = -5; dy <= 5; dy++)
                    for (int dx = -5; dx <= 5; dx++)
                    {
                        int x = cx + dx, y = cy + dy, d2 = dx * dx + dy * dy;
                        if (x < 0 || x >= W || y < 0 || y >= H || d2 > 25) continue;
                        if (d2 <= 6) px[y * W + x] = new Color(0f, 0.9f, 1f, 1f);
                        else if (px[y * W + x].a < 0.3f) px[y * W + x] = new Color(0f, 0.55f, 0.9f, 0.28f);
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

        public void ToggleAutoplay()
        {
            autoplay = !autoplay;
            if (autoplayText != null) autoplayText.text = autoplay ? "AUTOPLAY: HIDUP" : "AUTOPLAY: MATI";
            hudMsg.text = autoplay ? "AUTOPLAY HIDUP" : "AUTOPLAY MATI";
            Debug.Log("[MR_AUTOPLAY] " + (autoplay ? "HIDUP" : "MATI"));
        }
        public bool AutoplayOn => autoplay;
        void PauseRace()
        {
            if (screen != Screen.Balap || phase == RacePhase.Cutscene) return;
            if (bengkel != null && bengkel.State != MRBengkelState.Tertutup && MRGerbangB.SedangJelajah) return;
            paused = true; Time.timeScale = 0f;
            LepasSemuaTombol();
            pausePanel.SetActive(true);
            if (kontrak != null) kontrak.JedaSuara(true);
            engineSrc.volume = 0f; driftSrc.volume = 0f;
            MRAudioPack.SetRacePaused(true);
        }

        void ResumeRace()
        {
            paused = false; Time.timeScale = 1f;
            pausePanel.SetActive(false);
            if (kontrak != null) kontrak.JedaSuara(false);
            MRAudioPack.SetRacePaused(false);
        }

        void ExitRace()
        {
            MRTelemetriBalancing.BatalEvent();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            ResumeRace();
            engineSrc.Stop(); driftSrc.Stop();
            MRAudioPack.RaceStop();
            if (cutscene != null) cutscene.Batalkan();
            BersihkanKejaran();
            duelAktif = false;
            tantangan = MRJenisTantangan.Tidak;
            ResetModeP9();
            BersihkanGhost();
            BersihkanGerbang();
            hudTantangan.text = "";
            AkhiriKarawang();
            AkhiriJelajah();
            SimpanDamage();
            Show(Screen.Menu);
        }

        public static System.Func<Bootstrap, CarInput> QcInputHook;
        public bool QcRacing => screen == Screen.Balap && phase == RacePhase.Racing;
        public bool QcFinished => screen == Screen.Hasil || phase == RacePhase.Finished;
        public float QcProgress => playerProgress - startOffset;
        public float QcTrackLength => spline != null ? spline.Length : 0f;
        public int QcLap => playerLap;
        public float QcSpeedKmh => player.SpeedKmh;
        public CarInput QcBotInput()
        {
            // pure-pursuit spline yang sama dengan AI
            float look = 14f + player.Vel.magnitude * 0.55f;
            spline.SampleAt(playerProgress + look, out var tp, out _, out _);
            Vector3 to = tp - player.Pos; to.y = 0f;
            float ang = Vector3.SignedAngle(player.Forward, to.normalized, Vector3.up);
            spline.SampleAt(playerProgress + 34f, out _, out _, out float curv);
            float corner = curv > 0.0005f ? Mathf.Sqrt((DiBukit ? 8f : 18.5f) / curv) : 70f;
            float target = Mathf.Min(aiMaxSpeed, Mathf.Max(16f, corner));
            float vf = player.SpeedForward;
            return new CarInput {
                Throttle = vf < target ? 1f : 0f,
                Brake = vf > target + 6f ? 0.85f : 0f,
                Steer = Mathf.Clamp(ang / 28f, -1f, 1f),
                Nitro = Mathf.Abs(ang) < 4f && vf > 30f && player.NitroMeter > 0.4f };
        }
        CarInput ReadInput()
        {
            if (QcInputHook != null) return QcInputHook(this);
            bool touch = btnGas.Held || btnBrake.Held || btnLeft.Held || btnRight.Held || btnNitro.Held;
            if (autoplay && touch) ToggleAutoplay(); // sentuhan user mengambil alih
            if (autoplay) MRTelemetriBalancing.BatalEvent();   // balapan bot tidak masuk data balancing
            if (autoplay && Time.time < autoplayManualUntil) { /* manual sementara */ }
            else if (autoplay) { if (autoplayText != null && autoplayText.text != "AUTOPLAY: HIDUP") autoplayText.text = "AUTOPLAY: HIDUP";
                return QcBotInput(); }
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
            return TerapkanKenyamananInput(input);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (screen == Screen.Splash && splashBar != null)
            {
                var rt = splashBar.rectTransform;
                rt.anchorMax = new Vector2(Mathf.Clamp01(Time.time / 2.4f), 1f);
            }
            // v0.2.1: kamera showroom dikendalikan ShowroomStage.LateUpdate
            // (jarak 5.4, FOV 33, SetFraming menu/garasi) — Bootstrap tidak lagi menimpa.
            CekJedaTertunda();
            if (screen == Screen.Balap && !paused) { damage.Tick(dt); UpdateRace(dt); UpdateCuacaP9(dt); }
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
            if (diKarawang) { UpdateKarawang(dt); return; }
            if (MRGerbangB.SedangJelajah) { UpdateJelajah(dt); return; }
            if (phase == RacePhase.Cutscene)
            {
                UpdateCarVisuals(Mathf.Min(dt, 0.05f));
                engineSrc.volume = 0f; driftSrc.volume = 0f;
                MRAudioPack.UpdateVehicle(0f, 0f, 0f, 0f, false, false, false);
                return;
            }
            if (phase == RacePhase.Countdown)
            {
                countdownT -= dt;
                int n = Mathf.CeilToInt(countdownT - 0.6f);
                if (countdownT > 0.6f && n != lastCountN && n >= 1 && n <= 3)
                { lastCountN = n; MRAudioPack.CountdownBeep(); }
                if (countdownT <= 0.6f && lastCountN != 0)
                { lastCountN = 0; MRAudioPack.CountdownGo(); }
                hudCount.text = countdownT > 0.6f ? n.ToString() : "GO!";
                hudCount.color = countdownT > 0.6f ? Color.white : Palette.Cyan;
                if (countdownT <= 0f)
                {
                    phase = RacePhase.Racing;
                    hudCount.text = "";
                }
                MRAudioPack.UpdateVehicle(0f, 0f, 0f, 0f, false, false, false);
                UpdateCarVisuals(dt);
                UpdateCamera(dt);
                UpdateHud();
                return;
            }

            raceTime += dt;
            lapTime += dt;
            var input = ReadInput();
            lastBrake = input.Brake;
            bool wasNitro = player.NitroActive;

            FisikaPermukaan();
            // fisika substep tetap
            float step = 1f / 120f;
            float remain = dt;
            while (remain > 0f)
            {
                float h = Mathf.Min(step, remain);
                player.Step(input, h);
                remain -= h;
            }
            if (player.NitroActive && !wasNitro) { MRAudioPack.NitroIgnite(); MRGetar.Getar(25); }

            CollideWithTrack();
            CollideWithAI();
            UpdateProgress();
            UpdateTantangan(dt);
            UpdateSesiP9();
            UpdateAI(dt);
            UpdateLumpur(dt);
            UpdateCarVisuals(dt);
            UpdateCamera(dt);
            UpdateHud();
            UpdateAudio(input);
            // v0.2.0: vignette/chroma/motion blur nitro dari GraphicsSetup
            nitroSmooth = Mathf.Lerp(nitroSmooth, player.NitroActive ? 1f : 0f, dt * 5f);
            float gerak = MRRaceCamera.PengaliGerak;   // P10: opsi kurangi guncangan/blur
            GraphicsSetup.SetSpeedFx(nitroSmooth * gerak, Mathf.Clamp01(player.Vel.magnitude / 70f) * gerak);

            if (phase == RacePhase.Finished)
            {
                finishTimer += dt;
                if (finishTimer > 2.2f) ShowResults();
            }
        }

        // v0.5: dulu mobil yang tetap menghadap dinding kena penalti SETIAP frame sehingga laju
        // macet di beberapa km/j. Sekarang hidung diluruskan sejajar jalan, laju menyusur dinding
        // dipertahankan, dan penalti benturan hanya sekali per sentuhan.
        bool touchingWall;
        void CollideWithTrack()
        {
            playerIdx = spline.NearestIndex(player.Pos, playerIdx);
            float lat = spline.Lateral(player.Pos, playerIdx);
            float limit = roadLimit;
            if (Mathf.Abs(lat) <= limit)
            {
                if (Mathf.Abs(lat) < limit - 0.4f) touchingWall = false;
                return;
            }
            float side = Mathf.Sign(lat);
            Vector3 r = spline.Right(playerIdx) * side;          // arah ke dinding
            Vector3 tangent = spline.Tangents[playerIdx]; tangent.y = 0f; tangent.Normalize();
            player.Pos -= r * (Mathf.Abs(lat) - limit);

            float speed = player.Vel.magnitude;
            float impact = Vector3.Dot(player.Vel, r);
            if (!touchingWall) Benturan(r, impact);
            bool reversing = player.SpeedForward < -0.5f;
            Vector3 along = Vector3.Dot(player.Forward, tangent) >= 0f ? tangent : -tangent;

            if (Vector3.Dot(player.Forward, r) > -0.02f)         // hidung mengarah ke dinding
            {
                Vector3 want = (along - r * 0.06f).normalized;    // sedikit menjauhi dinding
                float yaw = Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg;
                player.HeadingDeg = Mathf.MoveTowardsAngle(player.HeadingDeg, yaw, 220f * Time.deltaTime);
            }
            if (impact > 0f)
            {
                player.Vel -= r * impact;
                if (!reversing && player.Vel.sqrMagnitude > 0.01f) player.Vel = player.Forward * player.Vel.magnitude;
            }
            if (!touchingWall && impact > 2.2f)
            {
                Vector3 hitPos = player.Pos + r * 1.0f + Vector3.up * 0.45f;
                if (playerRig.Fx != null) playerRig.Fx.Sparks(hitPos, -r, Mathf.Clamp01(impact / 14f));
                MRAudioPack.Crash(Mathf.Clamp01(impact / 14f));
                shake = Mathf.Min(0.5f, impact * 0.03f);
                player.Vel *= 1f - Mathf.Min(0.25f, impact * 0.01f);
                player.DriftChain = 0f;
            }
            else player.Vel *= 1f - 0.08f * Time.deltaTime;       // gesekan ringan
            touchingWall = true;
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
                    Benturan(-push, closing);
                    if (closing > 3f)
                    {
                        if (playerRig.Fx != null)
                            playerRig.Fx.Sparks(player.Pos + Vector3.up * 0.5f, push, 0.6f);
                        MRAudioPack.Crash(0.5f);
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
            if (!spline.Terbuka && delta < -spline.Length * 0.5f) delta += spline.Length;
            if (!spline.Terbuka && delta > spline.Length * 0.5f) delta -= spline.Length;
            playerProgress += delta;
            lastProgressS = s;
            if (MRGerbangB.SedangJelajah) return;   // tanpa lap / finish
            if (jelajahHalimun)
            {
                // bebas dua arah; hanya dijaga supaya tidak keluar ujung jalan
                if (playerProgress < startOffset - 70f || playerProgress > finishS + 150f)
                {
                    float aman = Mathf.Clamp(playerProgress, startOffset - 66f, finishS + 145f);
                    spline.SampleAt(aman, out var ujung, out _, out _);
                    player.Pos = ujung; player.Vel = Vector3.zero;
                }
                return;
            }

            if (pointToPoint)
            {
                if (playerProgress < startOffset - 70f)   // jangan mundur keluar jalan
                {
                    spline.SampleAt(startOffset - 68f, out var back, out _, out _);
                    player.Pos = back; player.Vel = Vector3.zero;
                }
                if (phase == RacePhase.Racing && playerProgress >= finishS)
                {
                    phase = RacePhase.Finished;
                    finishTimer = 0f;
                    waktuFinisPemain = raceTime;
                    hudMsg.text = tantangan != MRJenisTantangan.Tidak ? "FINIS!" : builtArena == 4 ? "FINIS PURWAKARTA!" : DiBukit ? "FINIS CIPTAGELAR!" : MRArenaRajaDaftar.CariArena(builtArena)?.teksFinis ?? "FINIS!";
                }
                return;
            }

            int lap = Mathf.Clamp(Mathf.FloorToInt((playerProgress - startOffset) / spline.Length) + 1, 1, 3);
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
                    waktuFinisPemain = raceTime;
                    hudMsg.text = "FINIS!";
                }
                Invoke(nameof(ClearMsg), 2.4f);
            }
        }

        void ClearMsg() { if (hudMsg != null && phase != RacePhase.Finished) hudMsg.text = ""; }

        System.Func<float, float> kelengkunganAI;   // di-cache: tanpa alokasi per frame
        float KelengkunganAI(float s) { spline.SampleAt(s, out _, out _, out float c); return c; }

        void UpdateAI(float dt)
        {
            foreach (var ai in aiCars)
            {
                float diff = playerProgress - ai.Progress;
                if (ai.BosIdin)
                {
                    // Raja #1 terkuat level dewa: Dragon March upgrade maksimum
                    // + rubber band profilnya (rasio menang pemain 1%).
                    spline.SampleAt(ai.S + 34f, out _, out _, out float curv);
                    float mauKaret = !ai.Finished && phase != RacePhase.Finished
                        ? MRRubberBand.Target(diff, ai.Profil.kejarMaks, ai.Profil.tungguMaks) : 1f;
                    ai.Otak.Karet = MRRubberBand.Langkah(ai.Otak.Karet, mauKaret, dt);
                    float target = MRRajaIdin.Target(curv, diff) * ai.Otak.Karet * LajuAICuaca;
                    float accel = target > ai.Speed ? MRRajaIdin.Akselerasi() : 30f;
                    ai.Otak.Rem = target < ai.Speed - 2f;
                    ai.Speed = Mathf.MoveTowards(ai.Speed, target, accel * dt);
                    ai.S += ai.Speed * dt;
                }
                else
                {
                    // Blacklist: kecepatan dari perhitungan mobil + keahlian
                    // per gaya + rubber band (ketinggalan jauh makin cepat,
                    // dekat pemain balik normal, unggul jauh menahan gas).
                    ai.Otak.S = ai.S; ai.Otak.Speed = ai.Speed;
                    MRPembalapAI.Langkah(ai.Otak, ai.Profil, dt, diff,
                        kelengkunganAI ?? (kelengkunganAI = KelengkunganAI), raceTime, LajuAICuaca,
                        !ai.Finished && phase != RacePhase.Finished, DiBukit,
                        DiBukit ? (System.Func<float, float>)(s => { spline.SampleAt(s, out _, out var arah, out _); return arah.y; }) : null);
                    ai.S = ai.Otak.S; ai.Speed = ai.Otak.Speed;
                }
                if (pointToPoint && ai.S > finishS + 160f) { ai.S = finishS + 160f; ai.Speed = 0f; }
                ai.Progress = ai.S;
                ai.Lap = Mathf.Clamp(Mathf.FloorToInt((ai.S - startOffset) / spline.Length) + 1, 1, 3);
                if (!ai.Finished && ai.S >= (pointToPoint ? finishS : startOffset + spline.Length * 2f))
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
                    // Raja agresif menutup jalur saat di depan; lainnya menghindar
                    if (ai.Agresif && ai.Progress - playerProgress > 6f)
                        ai.LaneTarget = Mathf.Clamp(playerLat, -2.8f, 2.8f);
                    else if (Mathf.Abs(ai.Lane - playerLat) < 2.4f)
                        ai.LaneTarget = Mathf.Clamp(playerLat + (ai.Lane >= playerLat ? 3.2f : -3.2f), -4.2f, 4.2f);
                }
                if (DiBukit || DiArenaRaja) ai.LaneTarget = Mathf.Clamp(ai.LaneTarget, -(roadHalf - 1.2f), roadHalf - 1.2f);
                ai.Lane = Mathf.MoveTowards(ai.Lane, ai.LaneTarget, dt * 1.6f);
                ai.Rig.Dust01 = 0f;
                ai.Rig.SetBrake(ai.Otak.Rem ? 1f : 0f);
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
            if (diKarawang) { KwVisualMobil(dt); return; }   // tidak ada spline di kota terbuka
            player.Pos.y = TinggiJalan();
            playerRig.transform.position = player.Pos;
            playerRig.transform.rotation = RotasiMobil(playerProgress, player.HeadingDeg);
            playerRig.Dust01 = 0f;
            playerRig.Animate(player.SpeedForward, player.SteerVisual, player.Drifting,
                player.NitroActive, dt, Time.time, player.Vel);
            playerRig.SetBrake(lastBrake);

            if (player.Drifting && player.SpeedForward > 12f)
            {
                Vector3 wl = playerRig.RearWheelWorld(true), wr = playerRig.RearWheelWorld(false);
                wl.y = wr.y = player.Pos.y - (DiBukit ? player.Kemiringan * 1.4f : 0f);   // ikut elevasi jalan
                skidL.AddPoint(wl, player.Right, 0.17f);
                skidR.AddPoint(wr, player.Right, 0.17f);
            }
            else { skidL.Break(); skidR.Break(); }
        }

        // v0.4.2: Bootstrap hanya mengirim keadaan mobil; gerak & FOV diatur MRRaceCamera.
        void FeedCameraTelemetry()
        {
            if (camRig != null) camRig.SetState(player.SpeedKmh, player.NitroActive);
        }

        void UpdateCamera(float dt)
        {
            shake = Mathf.Max(0f, shake - dt * 1.4f);
            if (camRig != null && shake > 0.01f) camRig.AddShake(shake);
            FeedCameraTelemetry();
        }

        void UpdateHud()
        {
            hudPos.text = PlayerPosition().ToString();
            if (nitroRing != null) nitroRing.fillAmount = player.NitroMeter;
            hudLap.text = pointToPoint
                ? jelajahHalimun ? $"JELAJAH{TeksKetinggian}" : $"SISA {Mathf.Max(0f, finishS - playerProgress) / 1000f:0.0} KM{TeksKetinggian}"
                : $"LAP {Mathf.Min(playerLap, 2)}/2";
            hudSpeed.text = Mathf.RoundToInt(player.SpeedKmh).ToString();
            nitroFill.rectTransform.anchorMax = new Vector2(player.NitroMeter, 1f);
            nitroFill.color = player.NitroActive ? Palette.Magenta : Palette.Cyan;
            hudDrift.text = player.Drifting && player.DriftChain > 30f
                ? $"DRIFT +{Mathf.RoundToInt(player.DriftChain)}" : "";
            // minimap dots
            SetMapDot(0, player.Pos);
            if (mapDots[0] != null) mapDots[0].rectTransform.localRotation = Quaternion.Euler(0, 0, -player.HeadingDeg);
            for (int i = 0; i < aiCars.Count; i++)
                SetMapDot(i + 1, aiCars[i].Rig.transform.position);
        }

        void StyleMapDot(int i, Color color)
        {
            if (mapDots == null || i >= mapDots.Length || mapDots[i] == null) return;
            var d = mapDots[i];
            d.color = color;
            d.rectTransform.offsetMin = new Vector2(-11, -11); d.rectTransform.offsetMax = new Vector2(11, 11);
            var ring = d.GetComponent<Outline>();
            if (ring == null) ring = d.gameObject.AddComponent<Outline>();
            ring.effectColor = new Color(0f, 0.01f, 0.03f, 0.95f);
            ring.effectDistance = new Vector2(2f, -2f);
            d.transform.SetAsLastSibling();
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
            // v0.8.0: mesin/drift prosedural dimatikan, diganti sound pack
            engineSrc.volume = 0f;
            driftSrc.volume = 0f;
            MRAudioPack.UpdateVehicle(rpm, input.Throttle, input.Brake,
                player.SpeedKmh, player.Drifting, player.NitroActive, touchingWall);
        }

        void ShowResults()
        {
            if (screen == Screen.Hasil) return;
            ShowResultsInti();
            if (screen == Screen.Hasil) SelesaikanSesiP9();
        }

        void ShowResultsInti()
        {
            if (rematchAktif) { HasilRematch(); return; }
            if (kelasAktif != null) { HasilKelas(); return; }
            if (duelAktif) { HasilDuel(); return; }   // duel: hadiah sendiri, bukan hadiah balap biasa
            if (tantangan != MRJenisTantangan.Tidak) { HasilTantangan(); return; }
            jenisHasil = JenisHasil.Balap;
            hasilBody.fontSize = 42;
            AturTombolHasil("BALAP LAGI", "KEMBALI KE MENU");
            int pos = PlayerPosition();
            if (!MREkonomi.KlaimHadiah(tokenHadiah, pos, player.DriftScore, ArenaAktif, bestLapRace, out var hadiah)) return;
            int baseReward = hadiah.dasar;
            int driftBonus = hadiah.bonusDrift;
            int total = hadiah.Total;
            driftBanked = driftBonus;

            hasilTitle.text = pos == 1 ? "JUARA 1! 🏆" : $"FINIS POSISI {pos}";
            hasilTitle.color = pos == 1 ? Palette.Gold : Color.white;
            string best = bestLapRace > 0f ? FormatTime(bestLapRace) : "-";
            hasilBody.text =
                $"Posisi finis: {pos} dari 4\n" +
                (pointToPoint ? $"Waktu {(builtArena == 4 ? "Cikampek - Purwakarta" : DiBukit ? "Cicadas - Ciptagelar" : MRArenaRajaDaftar.CariArena(builtArena)?.teksRute ?? "tempuh")}: {FormatTime(raceTime)}\n"
                    : $"Waktu total: {FormatTime(raceTime)}   •   Lap tercepat: {best}\n") +
                $"Hadiah posisi: +{baseReward:N0} koin\n" +
                $"Bonus drift: +{driftBonus:N0} koin  (skor {Mathf.RoundToInt(player.DriftScore):N0})\n" +
                (hadiah.bonusPertama > 0 ? $"Kemenangan pertama di arena ini: +{hadiah.bonusPertama:N0} koin\n" : "") +
                $"Total hadiah: +{total:N0} koin\n" +
                $"Saldo: {GameSave.Data.coins:N0} koin";
            engineSrc.Stop(); driftSrc.Stop();
            MRAudioPack.Finish(pos);
            if (camRig != null) { camRig.Dispose(); camRig = null; }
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
