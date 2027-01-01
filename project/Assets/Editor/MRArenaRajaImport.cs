// Pengaturan import otomatis tekstur arena Raja (ASTC di Android).
using UnityEditor;
using UnityEngine;

public class MRArenaRajaImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/ArenaRaja/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = true;
        t.mipmapEnabled = true;
        t.filterMode = FilterMode.Trilinear;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = n == "atlas" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.anisoLevel = n == "jalan" ? 9 : 4;
        if (n == "atlas")
        {
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = true;
            t.mipMapsPreserveCoverage = true;
            t.alphaTestReferenceValue = 0.45f;
        }
        var android = t.GetPlatformTextureSettings("Android");
        android.overridden = true;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.maxTextureSize = 1024;
        t.SetPlatformTextureSettings(android);
    }
}
