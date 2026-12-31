// Pengembangan 10 (G6): menu audit rilis. Hanya membaca & melapor ke Console,
// tidak mengubah setting/aset dan tidak membangun APK.
using System.Text;
using UnityEditor;
using UnityEngine;

public static class MRAuditBuild
{
    static readonly string[] ShaderRuntime =
    {
        "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit",
        "Universal Render Pipeline/Particles/Unlit", "MidnightRush/NeonFx", "Sprites/Default"
    };

    [MenuItem("Midnight Rush/Audit Rilis (P10)")]
    public static void Jalankan()
    {
        var s = new StringBuilder("[MR_AUDIT]\n");
        s.AppendLine("Produk: " + PlayerSettings.productName + "  versi " + PlayerSettings.bundleVersion);
        s.AppendLine("Paket: " + PlayerSettings.applicationIdentifier);
        foreach (var n in ShaderRuntime)
            s.AppendLine((Shader.Find(n) != null ? "ada     " : "HILANG  ") + n + "  (tetap uji di build IL2CPP)");
        s.AppendLine("Gambar iklan/papan toko untuk diperiksa manual (merek nyata):");
        foreach (var guid in AssetDatabase.FindAssets("iklan t:Texture2D"))
            s.AppendLine("  " + AssetDatabase.GUIDToAssetPath(guid));
        s.AppendLine(MidnightRush.MRAuditRilis.Laporan(MidnightRush.MRAuditRilis.Muat()));
        Debug.Log(s.ToString());
    }
}
