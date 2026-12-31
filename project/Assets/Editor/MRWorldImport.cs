// Pengaturan import otomatis untuk tekstur MRWorld.
using UnityEditor;

public class MRWorldImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/MRWorld/Tex/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !n.EndsWith("_n");            // normal map = data linear
        t.mipmapEnabled = true;
        t.anisoLevel = 4;
        t.maxTextureSize = 2048;
        t.npotScale = TextureImporterNPOTScale.ToNearest;
        if (assetPath.EndsWith(".png")) t.alphaIsTransparency = true;
        if (n == "crowdA" || n == "crowdB" || n == "leaf" || n == "palm" || n == "pine")
        {
            t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            t.mipMapsPreserveCoverage = true;          // daun tidak menipis di kejauhan
            t.alphaTestReferenceValue = 0.45f;
        }
    }
}
