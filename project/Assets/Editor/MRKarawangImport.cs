// Midnight Rush - impor tekstur Karawang: ASTC di Android, mipmap, wrap sesuai jenis.
// v2: tekstur foto. Atlas bangun/prop 4096, jalan & langit 2048.
using UnityEditor;
using UnityEngine;

public class MRKarawangImport : AssetPostprocessor
{
    public override uint GetVersion() => 2;   // paksa impor ulang setelah pengaturan berubah

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/Karawang/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool detail = n == "bangun" || n == "prop";
        bool atlas = detail || n == "kilau" || n == "kota" || n == "papan" || n == "pohon" || n == "peta";
        bool besar = n == "peta" || n == "langit" || n.StartsWith("aspal");
        int maks = detail ? 4096 : besar ? 2048 : 1024;
        t.textureType = TextureImporterType.Default;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = false;        // alpha = masker lampu, RGB jangan diubah
        t.wrapMode = atlas || n == "langit" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = n != "peta";
        t.mipMapsPreserveCoverage = n == "prop";   // daun/pagar tidak menipis di kejauhan
        t.alphaTestReferenceValue = 0.5f;
        t.filterMode = atlas ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.anisoLevel = n == "peta" ? 1 : 8;
        t.maxTextureSize = maks;
        var a = t.GetPlatformTextureSettings("Android");
        a.overridden = true;
        a.maxTextureSize = maks;
        a.format = TextureImporterFormat.ASTC_6x6;
        t.SetPlatformTextureSettings(a);
    }
}
