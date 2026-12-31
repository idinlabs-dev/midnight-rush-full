using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

// Ikon Midnight Rush orisinal (tanpa logo Unity) untuk semua jenis ikon Android
// + splash screen sendiri. Dipanggil manual/batchmode, bukan saat build.
public static class IconSetup
{
    static Texture2D Tex(string name) =>
        AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/UI/{name}.png");

    public static void Apply()
    {
        ApplyIcons();
        ApplySplash();
        Verify();
    }

    public static void ApplyIcons()
    {
        AssetDatabase.Refresh();
        var icon = Tex("icon");
        var bg = Tex("icon_adaptive_bg");
        var fg = Tex("icon_adaptive_fg");
        var mono = Tex("icon_monochrome");
        Debug.Log($"MR_ICON_TEX icon={icon != null} bg={bg != null} fg={fg != null} mono={mono != null}");
        if (icon == null) return;

        // Unity 6.7: Legacy/Round obsolete (error CS0619) — Android
        // menurunkan ikon legacy+round dari Adaptive. Jadi Adaptive
        // background+foreground+monochrome wajib lengkap semua densitas.
        var adaptive = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Adaptive);
        foreach (var ic in adaptive) ic.SetTextures(bg, fg, mono);
        PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, AndroidPlatformIconKind.Adaptive, adaptive);
        Debug.Log($"MR_ICON_KIND Adaptive count={adaptive.Length}");

    }

    public static void ApplySplash()
    {
        // Splash: logo Midnight Rush sendiri, logo Unity dimatikan bila lisensi mengizinkan
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.016f, 0.023f, 0.086f, 1f);
        var splashTex = Tex("splash_logo");
        if (splashTex != null)
        {
            var imp = AssetImporter.GetAtPath("Assets/Resources/UI/splash_logo.png") as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/splash_logo.png");
            if (sprite != null)
                PlayerSettings.SplashScreen.logos = new[]
                {
                    PlayerSettings.SplashScreenLogo.Create(2.2f, sprite)
                };
            Debug.Log($"MR_SPLASH_SPRITE {sprite != null}");
        }
        PlayerSettings.SplashScreen.showUnityLogo = false;
        AssetDatabase.SaveAssets();
        Debug.Log($"MR_SPLASH show={PlayerSettings.SplashScreen.show} " +
                  $"showUnityLogo={PlayerSettings.SplashScreen.showUnityLogo} " +
                  $"logos={PlayerSettings.SplashScreen.logos.Length} " +
                  $"licensePro={Application.HasProLicense()}");
    }

    public static void Verify()
    {
        foreach (var kind in new[] { AndroidPlatformIconKind.Adaptive })
        {
            var icons = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, kind);
            foreach (var ic in icons)
            {
                var texs = ic.GetTextures();
                var names = new System.Collections.Generic.List<string>();
                foreach (var t in texs) names.Add(t != null ? t.name : "NULL");
                Debug.Log($"MR_ICON_VERIFY {kind} {ic.width}x{ic.height} [{string.Join(",", names)}]");
            }
        }
        Debug.Log($"MR_SPLASH_VERIFY showUnityLogo={PlayerSettings.SplashScreen.showUnityLogo} " +
                  $"logos={PlayerSettings.SplashScreen.logos.Length}");
    }
}
