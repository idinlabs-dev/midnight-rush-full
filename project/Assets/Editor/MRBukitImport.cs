// Pengaturan import otomatis tekstur arena Bukit Halimun (ASTC di Android).
using UnityEditor;
using UnityEngine;

public class MRBukitImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/ArenaBukit/Tex/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool daun = n == "daun_a";
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !n.EndsWith("_n");
        t.mipmapEnabled = true;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = n.StartsWith("jalan") ? 8 : 4;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = daun || n == "plang" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        // alpha jalan_d = kebasahan (data), jangan diperlakukan sebagai transparansi
        t.alphaIsTransparency = daun;
        if (daun)
        {
            t.mipMapsPreserveCoverage = true;
            t.alphaTestReferenceValue = 0.42f;
        }
        var android = t.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.maxTextureSize = 2048;
        t.SetPlatformTextureSettings(android);
    }
}
