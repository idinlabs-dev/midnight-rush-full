// Midnight Rush - GraphicsSetup.cs (Unity 6 URP, mobile)  v0.2.1 - koreksi exposure/bloom/lingkungan
// Panggil sekali dari Bootstrap setelah kamera ada:  GraphicsSetup.Apply(Camera.main);
// Saat nitro/kecepatan berubah:                      GraphicsSetup.SetSpeedFx(nitro01, speed01);
// Ganti suasana:                                     GraphicsSetup.SetSceneLook(SceneLook.Showroom / Race);
//   (ShowroomStage dan TrackBuilder sudah memanggilnya sendiri.)
// Lingkungan pantulan:                               GraphicsSetup.ApplyEnvironment(studio: true/false);
//
// Perubahan v0.2.1 (lihat laporan koreksi):
//  - postExposure +0.3 -> 0 (balap) / +0.25 (showroom), contrast 14 -> 6: jendela tidak meledak, hitam tidak "remuk".
//  - Bloom threshold 0.95 -> 1.1, intensity 1.15 -> 0.45..0.6, scatter 0.68 -> 0.55, clamp 16: cahaya terang tidak membanjiri layar.
//  - Split toning highlight hangat dilemahkan (jendela tidak berubah krem/putih), LiftGammaGain mengangkat hitam sedikit.
//  - BARU: cubemap lingkungan neon prosedural (64 px, dibuat sekali). Tanpa ini cat metalik memantulkan
//    langit hitam = siluet hitam. Dipasang sebagai pantulan default + probe global ber-importance 0.
//  - maxAdditionalLightsCount Mid 2 -> 3 (showroom memakai 3 spot light).
// CATATAN: di Editor, mengubah URP Asset lewat script ikut tersimpan ke asset-nya.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MidnightRush
{
    public enum GfxTier { Low, Mid, High }
    public enum SceneLook { Showroom, Race }

    public static class GraphicsSetup
    {
        public static GfxTier Tier { get; private set; } = GfxTier.Mid;
        public static SceneLook Look { get; private set; } = SceneLook.Race;
        // integrasi: dipakai assert FlowTest
        public static bool BloomActive => bloom != null && bloom.active && volume != null && volume.isGlobal;
        // nilai koreksi untuk assert: exposure balap 0, threshold bloom balap 1.1
        public static float PostExposure => colorAdj != null ? colorAdj.postExposure.value : -99f;
        public static float BloomThreshold => bloom != null ? bloom.threshold.value : -99f;

        static Volume volume;
        static Bloom bloom;
        static ColorAdjustments colorAdj;
        static Vignette vignette;
        static ChromaticAberration chroma;
        static MotionBlur motionBlur;
        const float BaseVignette = 0.24f;

        // Deteksi kasar kelas HP. Sediakan juga pilihan manual di menu Pengaturan.
        public static GfxTier DetectTier()
        {
            int ramMb = SystemInfo.systemMemorySize;
            bool vulkan = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan;
            if (ramMb >= 7000 && SystemInfo.processorCount >= 8 && vulkan) return GfxTier.High;
            if (ramMb >= 3500) return GfxTier.Mid;
            return GfxTier.Low;
        }

        public static void Apply(Camera cam, GfxTier? forced = null)
        {
            Tier = forced ?? DetectTier();
            Application.targetFrameRate = Tier == GfxTier.Low ? 30 : 60;
            QualitySettings.vSyncCount = 0;

            // ---------- URP asset ----------
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                bool isAndroid = Application.platform == RuntimePlatform.Android;
                urp.supportsHDR = !isAndroid;
                urp.colorGradingMode = (isAndroid || Tier == GfxTier.Low) ? ColorGradingMode.LowDynamicRange
                                                                          : ColorGradingMode.HighDynamicRange;
                urp.renderScale = 1.0f;
                urp.upscalingFilter = UpscalingFilterSelection.Linear; // v0.3.1: FSR dimatikan (depth/framebuffer Android)
                urp.msaaSampleCount = 1; // v0.3.1: MSAA off, hindari resolve depth driver
                urp.shadowDistance = Tier == GfxTier.Low ? 0f : 45f;
                urp.shadowCascadeCount = 1;
                urp.maxAdditionalLightsCount = Tier == GfxTier.High ? 4 : Tier == GfxTier.Mid ? 3 : 2;

                // Dua setelan ini tidak bisa diubah dari script (setter internal). Kalau Disabled,
                // spot light showroom tidak menerangi mobil sama sekali -> cek di URP Asset > Lighting.
                if (urp.additionalLightsRenderingMode == LightRenderingMode.Disabled)
                    Debug.LogWarning("MR_GFX: URP Asset > Lighting > Additional Lights = Disabled. Set ke Per Pixel.");
                if (urp.mainLightRenderingMode == LightRenderingMode.Disabled)
                    Debug.LogWarning("MR_GFX: URP Asset > Lighting > Main Light = Disabled. Set ke Per Pixel.");
                Debug.Log($"MR_GFX tier={Tier} scale={urp.renderScale} addLights={urp.additionalLightsRenderingMode}");
            }

            // ---------- kamera ----------
            QualitySettings.globalTextureMipmapLimit = Tier == GfxTier.Low ? 1 : 0;
            if (cam != null)
            {
                bool isAndroidCam = Application.platform == RuntimePlatform.Android;
                cam.allowHDR = !isAndroidCam;
                cam.farClipPlane = 900f;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = !isAndroidCam;
                data.antialiasing = Tier == GfxTier.High ? AntialiasingMode.None
                                                         : AntialiasingMode.FastApproximateAntialiasing;
                data.dithering = true;
            }

            BuildVolume();
            // integrasi: Volume dibangun sekali; ganti tier di Pengaturan harus
            // mengubah bloom/motion blur saat itu juga (pola v0.2.0 UpdateTierFx)
            if (bloom != null)
            {
                bloom.intensity.value = Tier == GfxTier.Low ? 0.45f : Tier == GfxTier.Mid ? 0.55f : 0.6f;
                bloom.downscale.value = Tier == GfxTier.Low ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half;
                bloom.maxIterations.value = Tier == GfxTier.High ? 6 : 4;
            }
            if (motionBlur != null)
            {
                motionBlur.active = Tier == GfxTier.High;
                motionBlur.intensity.value = Tier == GfxTier.High ? 0.25f : 0f;
            }
            SetSceneLook(Look);
        }

        static void BuildVolume()
        {
            if (volume != null) return;
            var go = new GameObject("PostFX");
            if (Application.isPlaying) Object.DontDestroyOnLoad(go); // edit mode: DontDestroyOnLoad throw
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = p;

            // Bloom: hanya piksel > 1.1 (neon, lampu) yang bersinar. clamp memotong piksel super terang
            // supaya satu papan/lampu tidak membanjiri setengah layar.
            bloom = p.Add<Bloom>(true);
            bloom.threshold.value = 1.1f;
            bloom.intensity.value = Tier == GfxTier.Low ? 0.45f : Tier == GfxTier.Mid ? 0.55f : 0.6f;
            bloom.scatter.value = 0.55f;
            bloom.clamp.value = 16f;
            bloom.highQualityFiltering.value = false;
            bloom.downscale.value = Tier == GfxTier.Low ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half;
            bloom.maxIterations.value = Tier == GfxTier.High ? 6 : 4;

            var tm = p.Add<Tonemapping>(true);
            tm.mode.value = TonemappingMode.ACES;

            colorAdj = p.Add<ColorAdjustments>(true);
            colorAdj.postExposure.value = 0f;         // diatur SetSceneLook
            colorAdj.contrast.value = 6f;             // 14 meremukkan aspal & bodi gelap jadi hitam
            colorAdj.saturation.value = 8f;

            var wb = p.Add<WhiteBalance>(true);
            wb.temperature.value = -8f;
            wb.tint.value = 3f;

            var st = p.Add<SplitToning>(true);        // bayangan biru, highlight hanya sedikit hangat
            st.shadows.value = new Color(0.30f, 0.42f, 0.68f);
            st.highlights.value = new Color(0.62f, 0.56f, 0.52f);
            st.balance.value = 0f;

            // angkat titik hitam sedikit: aspal & sisi mobil terbaca, tetap terasa malam
            var lgg = p.Add<LiftGammaGain>(true);
            lgg.lift.value = new Vector4(0.95f, 1.0f, 1.12f, 0.02f);
            lgg.gain.value = new Vector4(1f, 1f, 1f, -0.03f);

            vignette = p.Add<Vignette>(true);
            vignette.intensity.value = BaseVignette;
            vignette.smoothness.value = 0.45f;
            vignette.color.value = new Color(0.01f, 0.015f, 0.04f);

            chroma = p.Add<ChromaticAberration>(true);
            chroma.intensity.value = 0f;

            motionBlur = p.Add<MotionBlur>(true);
            motionBlur.mode.value = MotionBlurMode.CameraOnly;
            motionBlur.quality.value = MotionBlurQuality.Low;
            motionBlur.intensity.value = Tier == GfxTier.High ? 0.25f : 0f;
            motionBlur.active = Tier == GfxTier.High;
        }

        // Showroom lebih gelap (ruang tertutup) -> exposure sedikit naik. Balap penuh emisi -> netral.
        public static void SetSceneLook(SceneLook look)
        {
            Look = look;
            if (colorAdj == null) return;
            colorAdj.postExposure.value = look == SceneLook.Showroom ? 0.25f : 0f;
            bloom.threshold.value = look == SceneLook.Showroom ? 1.2f : 1.1f;
        }

        public static void SetSpeedFx(float nitro01, float speed01)
        {
            if (volume == null) return;
            vignette.intensity.value = BaseVignette + 0.10f * nitro01 + 0.04f * speed01;
            chroma.intensity.value = 0.25f * nitro01;
            if (Tier == GfxTier.High) motionBlur.intensity.value = 0.15f + 0.3f * speed01;
        }

        // ================= lingkungan pantulan neon prosedural =================
        // Cat metalik & kaca HANYA terlihat dari apa yang dipantulkannya. Langit/kamera Solid Color hitam
        // = tidak ada yang dipantulkan = siluet hitam. Cubemap kecil ini meniru "HDRI studio neon":
        // gradasi biru-ungu, garis softbox putih di atas (kilau atap/kap), pita cyan kiri & magenta kanan
        // di cakrawala (rim reflection), dan titik-titik jendela kota. 64 px x 6 sisi, ±200 KB, dibuat sekali.
        static Cubemap studioCube, streetCube;
        static ReflectionProbe envProbe;

        public static Cubemap EnvCube(bool studio)
        {
            Cubemap cached = studio ? studioCube : streetCube;
            if (cached != null) return cached;
            const int size = 64;
            var cube = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = studio ? "EnvNeonStudio" : "EnvNeonJalan" };
            cube.wrapMode = TextureWrapMode.Clamp;
            cube.filterMode = FilterMode.Trilinear;
            var px = new Color[size * size];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                        Vector3 d = FaceDir((CubemapFace)f, u, -v).normalized;
                        px[y * size + x] = EnvColor(d, studio);
                    }
                cube.SetPixels(px, (CubemapFace)f);
            }
            cube.Apply(true, false); // mip = versi buram untuk material kurang mengilap
            if (studio) studioCube = cube; else streetCube = cube;
            return cube;
        }

        static Vector3 FaceDir(CubemapFace f, float u, float v)
        {
            switch (f)
            {
                case CubemapFace.PositiveX: return new Vector3(1f, v, -u);
                case CubemapFace.NegativeX: return new Vector3(-1f, v, u);
                case CubemapFace.PositiveY: return new Vector3(u, 1f, -v);
                case CubemapFace.NegativeY: return new Vector3(u, -1f, v);
                case CubemapFace.PositiveZ: return new Vector3(u, v, 1f);
                default:                    return new Vector3(-u, v, -1f);
            }
        }

        static Color EnvColor(Vector3 d, bool studio)
        {
            float y = d.y;
            // gradasi dasar: lantai gelap, cakrawala ungu-biru (polusi cahaya kota), langit biru tua
            Color down = new Color(0.010f, 0.012f, 0.020f);
            Color horizon = studio ? new Color(0.10f, 0.08f, 0.17f) : new Color(0.14f, 0.10f, 0.20f);
            Color up = new Color(0.025f, 0.04f, 0.09f);
            Color c = y < 0f ? Color.Lerp(horizon, down, Mathf.Pow(-y, 0.5f))
                             : Color.Lerp(horizon, up, Mathf.Pow(y, 0.6f));

            // softbox panjang di atas (studio: terang; jalan: lampu jalan redup)
            float box = Mathf.Clamp01((y - 0.80f) * 12f) * Mathf.Clamp01((0.28f - Mathf.Abs(d.x)) * 14f);
            c += (studio ? new Color(2.4f, 2.4f, 2.6f) : new Color(0.9f, 0.8f, 0.65f)) * box;

            // pita neon di cakrawala: cyan di kiri, magenta di kanan
            float band = Mathf.Clamp01(1f - Mathf.Abs(y - 0.10f) / 0.09f);
            c += new Color(0.15f, 1.3f, 1.8f) * band * Mathf.Clamp01((-d.x - 0.25f) * 3f);
            c += new Color(1.6f, 0.25f, 1.1f) * band * Mathf.Clamp01((d.x - 0.25f) * 3f);

            // panel vertikal studio di belakang (memberi garis pantul panjang di sisi bodi)
            if (studio)
            {
                float panel = Mathf.Clamp01((Mathf.Abs(d.z) - 0.75f) * 10f) * Mathf.Clamp01((0.18f - Mathf.Abs(d.x)) * 12f)
                            * Mathf.Clamp01((y + 0.05f) * 6f) * Mathf.Clamp01((0.6f - y) * 6f);
                c += new Color(1.1f, 1.15f, 1.3f) * panel;
            }

            // titik jendela kota di sekitar cakrawala = kilau kecil yang bergerak di cat saat mobil berputar
            if (y > -0.02f && y < 0.35f)
            {
                float h = Hash(Mathf.Floor(Mathf.Atan2(d.z, d.x) * 90f), Mathf.Floor(y * 70f));
                if (h > 0.93f)
                    c += (h > 0.975f ? new Color(1.6f, 0.9f, 0.45f) : new Color(0.35f, 0.6f, 1.4f)) * (1f - y * 2.2f);
            }
            c.a = 1f;
            return c;
        }

        static float Hash(float a, float b)
        {
            float h = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        // studio = showroom/garasi, false = jalan kota. Memasang cubemap sebagai pantulan default DAN sebagai
        // probe global importance 0 (sebagian versi Unity tidak menyegarkan pantulan default saat runtime).
        public static void ApplyEnvironment(bool studio, float intensity = 1f)
        {
            var cube = EnvCube(studio);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = intensity;

            if (envProbe == null)
            {
                var go = new GameObject("NeonEnvProbe");
                if (Application.isPlaying) Object.DontDestroyOnLoad(go); // edit mode: DontDestroyOnLoad throw
                envProbe = go.AddComponent<ReflectionProbe>();
                envProbe.mode = ReflectionProbeMode.Custom;
                envProbe.size = new Vector3(20000f, 4000f, 20000f);
                envProbe.boxProjection = false;
                envProbe.importance = 0;          // probe lain (showroom/mobil) selalu menang
                envProbe.blendDistance = 0f;
            }
            envProbe.customBakedTexture = cube;
            envProbe.intensity = intensity;

            // skybox cubemap: probe realtime (tier High) ikut menangkap langit neon ini, bukan hitam
            var skySh = Shader.Find("Skybox/Cubemap");
            if (skySh != null && (RenderSettings.skybox == null || RenderSettings.skybox.name != "MR_Sky"))
            {
                var sky = new Material(skySh) { name = "LangitNeon" };
                sky.SetTexture("_Tex", cube);
                sky.SetFloat("_Exposure", 1f);
                RenderSettings.skybox = sky;
            }
        }
    }
}
