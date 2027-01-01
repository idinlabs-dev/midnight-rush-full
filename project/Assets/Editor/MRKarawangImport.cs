// Midnight Rush - impor tekstur Karawang: ASTC di Android, mipmap, wrap sesuai jenis.
using UnityEditor;
using UnityEngine;

public class MRKarawangImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/Karawang/")) return;
        var t = (TextureImporter)assetImporter;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool detail = n == "bangun" || n == "prop";
        bool atlas = detail || n == "kilau" || n == "kota" || n == "papan" || n == "pohon" || n == "peta";
        t.textureType = TextureImporterType.Default;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = false;        // alpha = masker lampu, RGB jangan diubah
        t.wrapMode = atlas ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = n != "peta";
        t.filterMode = FilterMode.Bilinear;
        t.anisoLevel = n.StartsWith("aspal") || n == "bangun" ? 4 : 1;
        var a = t.GetPlatformTextureSettings("Android");
        a.overridden = true;
        a.maxTextureSize = n == "peta" || detail ? 2048 : 1024;
        a.format = TextureImporterFormat.ASTC_6x6;
        t.SetPlatformTextureSettings(a);
    }
}
