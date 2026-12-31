// v0.3.1 gerbang diagnosis Android (catatan diskusi Lovable Chat):
// log [MR_DIAG]/[MR_SHADER]/[MR_CENSUS] supaya defek render HP berikutnya
// langsung terbaca dari logcat, bukan ditebak dari screenshot.
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public static class DiagLog
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Debug.Log($"[MR_DIAG] build={Application.version} api={SystemInfo.graphicsDeviceType} " +
                $"ver={SystemInfo.graphicsDeviceVersion} gpu={SystemInfo.graphicsDeviceName} " +
                $"compute={SystemInfo.supportsComputeShaders} asyncRB={SystemInfo.supportsAsyncGPUReadback} " +
                $"astc6x6={SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_6x6)} " +
                $"quality={QualitySettings.GetQualityLevel()} urp={(GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "NULL")} " +
                $"streamingAssets={Application.streamingAssetsPath}");
            foreach (var n in new[] {
                "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Complex Lit", "Skybox/Procedural",
                "Shader Graphs/glTF-pbrMetallicRoughness" })
            {
                var sh = Shader.Find(n);
                Debug.Log($"[MR_SHADER] name=\"{n}\" found={(sh != null ? 1 : 0)} supported={(sh != null && sh.isSupported ? 1 : 0)}");
            }
        }

        public static void Census(string label)
        {
            int renderers = 0, enabled = 0, visible = 0, cars = 0, banner = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                renderers++;
                if (r.enabled && r.gameObject.activeInHierarchy) enabled++;
                if (r.isVisible) visible++;
                string n = r.transform.root.name;
                if (n.StartsWith("MobilPemain") || n.StartsWith("MobilAI")) cars++;
                if (r.name.Contains("Banner")) banner++;
            }
            Debug.Log($"[MR_CENSUS] {label} renderers={renderers} enabled={enabled} visible={visible} carRenderers={cars} bannerRenderers={banner}");
        }
    }
}
