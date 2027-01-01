// Pengaturan import otomatis tekstur arena Raja (ASTC di Android).
using UnityEditor;
using UnityEngine;

public class MRArenaRajaImport : AssetPostprocessor
{
    public override uint GetVersion() => 3;   // paksa impor ulang tekstur foto

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/ArenaRaja/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        t.textureType = TextureImporterType.Default;
        // normal map & peta kekasaran dibaca mentah oleh MRCkPbr: linear, tipe Default
        t.sRGBTexture = !(n.EndsWith("_n") || n.EndsWith("_arm"));
        t.mipmapEnabled = true;
        t.filterMode = FilterMode.Trilinear;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = n == "atlas" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.anisoLevel = n.StartsWith("jalan") ? 9 : 4;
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
        android.maxTextureSize = 2048;     // atlas & jalan foto 2048
        t.maxTextureSize = 2048;
        t.SetPlatformTextureSettings(android);
    }
}
