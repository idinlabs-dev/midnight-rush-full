// Pengaturan import otomatis tekstur Resources/MRReal/Tex.
using UnityEditor;
using UnityEngine;

public class MRRealImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/MRReal/Tex/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool png = assetPath.EndsWith(".png");
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !n.EndsWith("_n");              // normal map = data linear
        t.mipmapEnabled = true;
        t.anisoLevel = 8;                                // aspal tetap tajam di kejauhan
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.ToNearest;
        t.wrapMode = png ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (png)
        {
            t.alphaIsTransparency = true;
            t.mipMapsPreserveCoverage = true;            // daun tidak menipis di kejauhan
            t.alphaTestReferenceValue = 0.45f;
        }
    }
}
