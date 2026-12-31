// Midnight Rush - GraphicsSetup.cs (Unity 6 URP, mobile)
// Panggil sekali dari Bootstrap setelah kamera ada:  GraphicsSetup.Apply(Camera.main);
// Saat nitro/kecepatan berubah:                      GraphicsSetup.SetSpeedFx(nitro01, speed01);
// CATATAN: di Editor, mengubah URP Asset lewat script ikut tersimpan ke asset-nya.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MidnightRush
{
    public enum GfxTier { Low, Mid, High }

    public static class GraphicsSetup
    {
        public static GfxTier Tier { get; private set; } = GfxTier.Mid;

        static Volume volume;
        static Bloom bloom;
        static Vignette vignette;
        static ChromaticAberration chroma;
        static MotionBlur motionBlur;
        const float BaseVignette = 0.26f;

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
            QualitySettings.realtimeReflectionProbes = true; // integrasi: probe mobil realtime

            // ---------- URP asset ----------
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.supportsHDR = true;                               // WAJIB untuk bloom neon
                urp.colorGradingMode = Tier == GfxTier.Low ? ColorGradingMode.LowDynamicRange
                                                           : ColorGradingMode.HighDynamicRange;
                urp.renderScale = Tier == GfxTier.High ? 0.9f : Tier == GfxTier.Mid ? 0.8f : 0.7f;
                urp.upscalingFilter = UpscalingFilterSelection.FSR;   // FSR 1 menajamkan hasil render scale
                urp.msaaSampleCount = Tier == GfxTier.High ? 2 : 1;
                urp.shadowDistance = Tier == GfxTier.Low ? 0f : 45f;  // bayangan hanya dekat mobil
                urp.shadowCascadeCount = 1;
                urp.maxAdditionalLightsCount = Tier == GfxTier.High ? 4 : 2;
            }

            // ---------- kamera ----------
            if (cam != null)
            {
                cam.allowHDR = true;
                cam.farClipPlane = 900f;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = Tier == GfxTier.High ? AntialiasingMode.None            // sudah MSAA 2x
                                                         : AntialiasingMode.FastApproximateAntialiasing;
                data.dithering = true;  // hilangkan banding gradasi gelap malam hari
            }

            BuildVolume();
            UpdateTierFx();
        }

        // Integrasi v0.2.0: Apply() dipanggil lagi setiap pemain mengganti
        // kualitas di Pengaturan, jadi nilai per-tier harus ikut diperbarui
        // (BuildVolume hanya membuat Volume sekali).
        static void UpdateTierFx()
        {
            if (bloom != null)
            {
                bloom.active = true;
                bloom.intensity.value = Tier == GfxTier.Low ? 0.8f : 1.15f;
                bloom.downscale.value = Tier == GfxTier.Low ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half;
                bloom.maxIterations.value = Tier == GfxTier.High ? 6 : 4;
            }
            if (motionBlur != null)
            {
                motionBlur.active = Tier == GfxTier.High;
                if (Tier != GfxTier.High) motionBlur.intensity.value = 0f;
            }
            if (chroma != null && Tier == GfxTier.Low) chroma.intensity.value = 0f;
        }

        // untuk uji otomatis (FlowTest): bloom benar-benar aktif di tier ini
        public static bool BloomActive => bloom != null && bloom.active && volume != null && volume.isGlobal;

        static void BuildVolume()
        {
            if (volume != null) return;
            var go = new GameObject("PostFX");
            // integrasi: DontDestroyOnLoad melempar exception di edit mode (FlowTest)
            if (Application.isPlaying) Object.DontDestroyOnLoad(go);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = p;

            // Bloom: inilah yang membuat neon "menyala". Butuh warna emisi > 1 (HDR).
            bloom = p.Add<Bloom>(true);
            bloom.threshold.value = 0.95f;
            bloom.intensity.value = Tier == GfxTier.Low ? 0.8f : 1.15f;
            bloom.scatter.value = 0.68f;
            bloom.highQualityFiltering.value = false;
            bloom.downscale.value = Tier == GfxTier.Low ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half;
            bloom.maxIterations.value = Tier == GfxTier.High ? 6 : 4;

            var tm = p.Add<Tonemapping>(true);
            tm.mode.value = TonemappingMode.ACES;     // roll-off filmis, highlight tidak "gosong"

            var ca = p.Add<ColorAdjustments>(true);
            ca.postExposure.value = 0.3f;             // ACES menggelapkan, kompensasi
            ca.contrast.value = 14f;
            ca.saturation.value = 10f;

            var wb = p.Add<WhiteBalance>(true);
            wb.temperature.value = -10f;              // malam sedikit dingin
            wb.tint.value = 4f;

            var st = p.Add<SplitToning>(true);        // bayangan biru, highlight hangat = look NFS malam
            st.shadows.value = new Color(0.18f, 0.32f, 0.62f);
            st.highlights.value = new Color(0.92f, 0.62f, 0.42f);
            st.balance.value = -15f;

            vignette = p.Add<Vignette>(true);
            vignette.intensity.value = BaseVignette;
            vignette.smoothness.value = 0.45f;
            vignette.color.value = new Color(0.01f, 0.015f, 0.04f);

            chroma = p.Add<ChromaticAberration>(true);
            chroma.intensity.value = 0f;              // hanya saat nitro

            // Motion blur kamera hanya tier High (mahal di mobile).
            motionBlur = p.Add<MotionBlur>(true);
            motionBlur.mode.value = MotionBlurMode.CameraOnly;
            motionBlur.quality.value = MotionBlurQuality.Low;
            motionBlur.intensity.value = Tier == GfxTier.High ? 0.25f : 0f;
            motionBlur.active = Tier == GfxTier.High;
        }

        // nitro01: 0..1 nitro aktif (di-smooth di pemanggil), speed01: kecepatan / top speed
        public static void SetSpeedFx(float nitro01, float speed01)
        {
            if (volume == null) return;
            vignette.intensity.value = BaseVignette + 0.10f * nitro01 + 0.04f * speed01;
            chroma.intensity.value = 0.28f * nitro01;
            if (Tier == GfxTier.High) motionBlur.intensity.value = 0.15f + 0.3f * speed01;
        }
    }
}
