// Midnight Rush - Editor/ShaderKeeper.cs
// MASALAH UMUM game yang membangun material lewat kode saat runtime (seperti Res.LitMat/FxMat):
// saat build, Unity hanya menyimpan varian shader yang dipakai material ASSET di build.
// Varian _NORMALMAP / _EMISSION / _METALLICSPECGLOSSMAP / _CLEARCOAT / fog bisa terbuang,
// hasilnya di HP: normal map hilang, neon tidak menyala, kabut hilang -> grafik datar,
// padahal di Editor terlihat bagus. Script ini menyimpan material "penjaga" di Resources
// supaya semua varian ikut ter-build, dan membuat tekstur flake cat mobil.
//
// Pasang: panggil ShaderKeeper.Run(); di BuildSetup.SetupProject() SEBELUM menyimpan scene,
// dan tambahkan juga di sana (supaya varian fog tidak di-strip):
//   RenderSettings.fog = true;
//   RenderSettings.fogMode = FogMode.ExponentialSquared;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using MidnightRush;

public static class ShaderKeeper
{
    const string KeepDir = "Assets/Resources/ShaderKeep";
    const string FlakePath = "Assets/Resources/Textures/car_flake_n.png";

    public static void Run()
    {
        Directory.CreateDirectory(KeepDir);
        AssetDatabase.Refresh(); // integrasi: folder baru harus dikenal AssetDatabase sebelum CreateAsset
        EnsureFlakeNormal();
        KeepFogVariants();

        var flake = AssetDatabase.LoadAssetAtPath<Texture2D>(FlakePath);
        var lit = Shader.Find("Universal Render Pipeline/Lit");

        // semua kombinasi yang dipakai Res.LitMat (normal / emisi / mask) - tekstur diisi agar
        // validasi material URP tidak menghapus keyword-nya
        for (int combo = 0; combo < 8; combo++)
        {
            var m = new Material(lit);
            if ((combo & 1) != 0) { m.SetTexture("_BumpMap", flake); m.EnableKeyword("_NORMALMAP"); }
            if ((combo & 2) != 0)
            {
                m.SetTexture("_EmissionMap", flake);
                m.SetColor("_EmissionColor", Color.white);
                m.EnableKeyword("_EMISSION");
            }
            if ((combo & 4) != 0) { m.SetTexture("_MetallicGlossMap", flake); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            Save(m, "lit_" + combo);
        }

        Save(CarMaterials.Paint(Color.gray, hero: true), "car_paint_hero");
        Save(CarMaterials.Paint(Color.gray, hero: false), "car_paint_ai");
        Save(CarMaterials.Glass(), "car_glass");
        Save(CarMaterials.Tire(), "car_tire");
        Save(CarMaterials.Rim(Color.gray), "car_rim");
        Save(CarMaterials.Emissive("keep_emissive", Color.white * 2f), "car_emissive");

        var floor = new Material(lit);
        CarMaterials.MakeTransparent(floor, preserveSpecular: true);
        Save(floor, "transparent_premul");

        var fx = Shader.Find("MidnightRush/NeonFx");
        if (fx != null) Save(new Material(fx), "neonfx");
        var puddle = Shader.Find("MidnightRush/NeonPuddleReflection");
        if (puddle != null) Save(new Material(puddle), "neon_puddle");


        // v0.3.1: kombinasi keyword runtime v0.3.0 yang belum terjaga:
        // Lit normal+metallic+emisi+detail, ComplexLit clearcoat+detail,
        // Unlit transparan, dan shader glTF mobil.
        var detail = new Material(lit);
        detail.SetTexture("_BumpMap", flake); detail.EnableKeyword("_NORMALMAP");
        detail.SetTexture("_MetallicGlossMap", flake); detail.EnableKeyword("_METALLICSPECGLOSSMAP");
        detail.SetTexture("_EmissionMap", flake); detail.SetColor("_EmissionColor", Color.white);
        detail.EnableKeyword("_EMISSION");
        detail.SetTexture("_DetailNormalMap", flake); detail.EnableKeyword("_DETAIL_MULX2");
        Save(detail, "lit_full");

        var complex = Shader.Find("Universal Render Pipeline/Complex Lit");
        if (complex != null)
        {
            var cm = new Material(complex);
            cm.SetFloat("_ClearCoat", 1f); cm.SetFloat("_ClearCoatMask", 1f);
            cm.EnableKeyword("_CLEARCOAT");
            cm.SetTexture("_DetailNormalMap", flake); cm.EnableKeyword("_DETAIL_MULX2");
            Save(cm, "complex_clearcoat_detail");
        }
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit != null)
        {
            var um = new Material(unlit);
            um.SetFloat("_Surface", 1f); um.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            um.SetOverrideTag("RenderType", "Transparent"); um.renderQueue = 3100;
            Save(um, "unlit_transparent");
        }
        foreach (var gn in new[] { "Shader Graphs/glTF-pbrMetallicRoughness", "Shader Graphs/glTF-pbrSpecularGlossiness", "Shader Graphs/glTF-unlit" })
        {
            var g = Shader.Find(gn);
            if (g != null) Save(new Material(g), "keep_" + gn.Substring(gn.LastIndexOf('/') + 1));
            else Debug.LogWarning("MR_SHADERKEEP glTF shader tidak ketemu: " + gn);
        }

        var spr = Shader.Find("Sprites/Default");
        if (spr != null) Save(new Material(spr), "sprites_default");

        AssetDatabase.SaveAssets();
        Debug.Log("MR_SHADERKEEP_OK");
    }

    static void Save(Material m, string name)
    {
        string path = $"{KeepDir}/{name}.mat";
        var old = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (old != null) { EditorUtility.CopySerialized(m, old); old.shaderKeywords = m.shaderKeywords; }
        else AssetDatabase.CreateAsset(m, path);
    }

    // Graphics Settings > Fog Modes = Custom + Exponential Squared
    static void KeepFogVariants()
    {
        var gs = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
        var strip = gs.FindProperty("m_FogStripping");
        var exp2 = gs.FindProperty("m_FogKeepExp2");
        if (strip != null) strip.intValue = 1;   // 1 = Custom
        if (exp2 != null) exp2.boolValue = true;
        gs.ApplyModifiedPropertiesWithoutUndo();
    }

    // normal map butiran metal flake 256x256, sel 2px, kemiringan acak kecil
    static void EnsureFlakeNormal()
    {
        if (File.Exists(FlakePath)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(FlakePath));
        const int size = 256, cell = 2;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        var rng = new System.Random(7);
        for (int cy = 0; cy < size; cy += cell)
            for (int cx = 0; cx < size; cx += cell)
            {
                float nx = (float)(rng.NextDouble() * 2 - 1) * 0.45f;
                float ny = (float)(rng.NextDouble() * 2 - 1) * 0.45f;
                var n = new Vector3(nx, ny, 1f).normalized;
                var c = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                for (int y = 0; y < cell; y++)
                    for (int x = 0; x < cell; x++)
                        tex.SetPixel(cx + x, cy + y, c);
            }
        File.WriteAllBytes(FlakePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(FlakePath);

        var imp = (TextureImporter)AssetImporter.GetAtPath(FlakePath);
        imp.textureType = TextureImporterType.NormalMap;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 2;
        imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "Android", overridden = true, maxTextureSize = 256,
            format = TextureImporterFormat.ASTC_4x4,
        });
        imp.SaveAndReimport();
    }
}
