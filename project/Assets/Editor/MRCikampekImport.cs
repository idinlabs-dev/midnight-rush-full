// Pengaturan import otomatis tekstur arena Cikampek-Purwakarta (ASTC di Android).
using UnityEditor;
using UnityEngine;

public class MRCikampekImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/ArenaCikampek/Tex/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool cut = assetPath.EndsWith(".png");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !(n.EndsWith("_n") || n.EndsWith("_a"));   // normal & ARM = data linear
        t.mipmapEnabled = true;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = n.StartsWith("aspal") || n.StartsWith("jalan") ? 12 : 6;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = cut || n == "bayang" || n == "papan" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (cut)
        {
            t.alphaIsTransparency = true;
            t.mipMapsPreserveCoverage = true;          // daun tidak menipis di kejauhan
            t.alphaTestReferenceValue = 0.45f;
        }
        var android = t.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.maxTextureSize = 2048;   // v0.7: tekstur 2K + atlas livery
        t.SetPlatformTextureSettings(android);
    }
}
