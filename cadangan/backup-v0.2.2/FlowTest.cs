using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;
using UnityEngine.UI;
using MidnightRush;
using MidnightRush.CameraSystem;

// Uji alur UI persis yang gagal di HP Idin (v0.1.0):
// Menu -> MULAI BALAP -> PILIH MOBIL -> GUNAKAN MOBIL -> balap mulai,
// Garasi -> BALAP SEKARANG -> balap mulai, satu panel aktif, tombol terhubung.
// Editor-only, tidak ikut ke APK.
public static class FlowTest
{
    static bool ok = true;
    static void Check(bool cond, string label)
    {
        Debug.Log($"FLOW {(cond ? "PASS" : "FAIL")} {label}");
        ok &= cond;
    }

    static object Get(object o, string field) =>
        o.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    static List<string> ActivePanels()
    {
        var names = new List<string>();
        foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            if (t.name.StartsWith("Panel_") && t.gameObject.activeSelf) names.Add(t.name);
        return names;
    }

    static Button FindButton(string labelPart)
    {
        foreach (var b in UnityEngine.Object.FindObjectsOfType<Button>(true))
        {
            var txt = b.GetComponentInChildren<Text>(true);
            if (txt != null && txt.text.Contains(labelPart)) return b;
        }
        return null;
    }

    static void Click(string labelPart)
    {
        var b = FindButton(labelPart);
        Check(b != null, $"tombol '{labelPart}' ada");
        if (b == null) return;
        Check(b.gameObject.activeInHierarchy, $"tombol '{labelPart}' aktif/terlihat saat diklik");
        b.onClick.Invoke();
    }

    public static void Run()
    {
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        var bootGo = new GameObject("Bootstrap");
        var boot = bootGo.AddComponent<Bootstrap>();
        // Awake tidak dipanggil otomatis di edit mode (bukan ExecuteAlways): panggil manual,
        // persis yang terjadi saat runtime di HP.
        boot.GetType().GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(boot, null);

        var active = ActivePanels();
        Check(active.Count == 1 && active[0] == "Panel_Splash",
            $"awal: 1 panel aktif = Splash (dapat: {string.Join(",", active)})");

        // audit tombol: semua Button punya listener runtime (onClick tidak kosong)
        int totalBtn = 0, wiredBtn = 0;
        foreach (var b in UnityEngine.Object.FindObjectsOfType<Button>(true))
        {
            totalBtn++;
            // listener runtime tidak bisa dihitung publik; bukti wiring = klik alur di bawah.
            // Di sini cukup pastikan komponen Button + targetGraphic ada (bisa di-raycast).
            if (b.targetGraphic != null && b.interactable) wiredBtn++;
        }
        Debug.Log($"FLOW buttons total={totalBtn} interactable+targetGraphic={wiredBtn}");
        Check(totalBtn >= 20 && wiredBtn == totalBtn, "semua tombol interactable + punya targetGraphic");

        // splash -> menu (Invoke tidak jalan di edit mode, panggil langsung)
        boot.GetType().GetMethod("ToMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(boot, null);
        active = ActivePanels();
        Check(active.Count == 1 && active[0] == "Panel_Menu",
            $"menu: 1 panel aktif = Menu (dapat: {string.Join(",", active)})");

        // ALUR 1 yang gagal di HP
        Click("MULAI BALAP");
        active = ActivePanels();
        Check(active.Count == 1 && active[0] == "Panel_Mobil",
            $"pilih mobil: 1 panel aktif, menu TIDAK tumpang tindih (dapat: {string.Join(",", active)})");

        Click("GUNAKAN MOBIL");
        active = ActivePanels();
        Check(active.Count == 1 && active[0] == "Panel_Balap",
            $"GUNAKAN MOBIL -> balap mulai, Panel_Balap aktif (dapat: {string.Join(",", active)})");
        float countdown = (float)Get(boot, "countdownT");
        string phase = Get(boot, "phase").ToString();
        var hudCount = (Text)Get(boot, "hudCount");
        Check(phase == "Countdown" && countdown > 3f,
            $"fase Countdown aktif countdownT={countdown:F1} phase={phase}");
        Check(Get(boot, "playerRig") != null && Get(boot, "trackRoot") != null,
            "playerRig + trackRoot terbuat");
        var trackRoot = (GameObject)Get(boot, "trackRoot");
        Check(trackRoot != null && trackRoot.activeSelf, "trackRoot aktif saat balap");

        // gas: paksa fase Racing lalu jalankan UpdateRace manual dgn tombol GAS ditahan
        var phaseField = boot.GetType().GetField("phase", BindingFlags.NonPublic | BindingFlags.Instance);
        phaseField.SetValue(boot, Enum.Parse(phaseField.FieldType, "Racing"));
        var btnGas = (HoldButton)Get(boot, "btnGas");
        Check(btnGas != null, "tombol GAS ada di HUD");
        btnGas.Held = true;
        var updateRace = boot.GetType().GetMethod("UpdateRace", BindingFlags.NonPublic | BindingFlags.Instance);
        // Update() membaca HoldButton -> input; di edit mode panggil UpdateRace setelah
        // menyetel input lewat Update manual tidak bisa (deltaTime=0), jadi uji fisika
        // pemain langsung: throttle penuh harus menggerakkan mobil dari grid.
        var player = (CarPhysics)Get(boot, "player");
        float speed0 = player.SpeedKmh;
        for (int i = 0; i < 240; i++)
            player.Step(new CarInput { Throttle = 1f }, 1f / 60f);
        Check(player.SpeedKmh > speed0 + 30f,
            $"gas: kecepatan pemain naik {speed0:F0} -> {player.SpeedKmh:F0} km/jam");
        btnGas.Held = false;

        // ALUR 2: kembali ke menu -> garasi -> ganti cat -> BALAP SEKARANG
        boot.GetType().GetMethod("ToMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(boot, null);
        Click("GARASI");
        active = ActivePanels();
        Check(active.Count == 1 && active[0] == "Panel_Garasi",
            $"garasi: 1 panel aktif, menu TIDAK tumpang tindih (dapat: {string.Join(",", active)})");

        int paintBefore = GameSave.Data.paintIndex;
        var setPaint = boot.GetType().GetMethod("SetPaint", BindingFlags.NonPublic | BindingFlags.Instance);
        setPaint.Invoke(boot, new object[] { (paintBefore + 1) % Palette.Paints.Length });
        Check(GameSave.Data.paintIndex != paintBefore,
            $"ganti cat garasi: paintIndex {paintBefore} -> {GameSave.Data.paintIndex}");
        var showCar = Get(boot, "showCar");
        Check(showCar != null, "showCar showroom ada (mobil 3D garasi/pilih mobil)");
        var showroom = (GameObject)Get(boot, "showroom");
        Check(showroom != null && showroom.activeSelf, "showroom aktif di garasi");

        Click("BALAP SEKARANG");
        active = ActivePanels();
        Check(active.Count == 1 && active[0] == "Panel_Balap",
            $"BALAP SEKARANG -> balap mulai lagi (dapat: {string.Join(",", active)})");
        Check(Get(boot, "phase").ToString() == "Countdown", "fase Countdown aktif lagi");

        // ---- v0.2.0 upgrade grafik Lovable ----
        foreach (string sh in new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit",
                                      "Universal Render Pipeline/Complex Lit",
                                      "MidnightRush/NeonFx", "MidnightRush/NeonPuddleReflection" })
            Check(Shader.Find(sh) != null, $"shader ada: {sh}");

        var setQuality = boot.GetType().GetMethod("SetQuality", BindingFlags.NonPublic | BindingFlags.Instance);
        setQuality.Invoke(boot, new object[] { 2 });
        Check(GraphicsSetup.Tier == GfxTier.High && GraphicsSetup.BloomActive,
            $"tier Tinggi: GraphicsSetup High + bloom/volume aktif (tier={GraphicsSetup.Tier} bloom={GraphicsSetup.BloomActive})");

        var playerRig = (CarRig)Get(boot, "playerRig");
        Check(playerRig != null && playerRig.Look != null && playerRig.Look.Paint != null &&
              playerRig.Look.Paint.shader.name.Contains("Complex Lit"),
            $"cat pemain Complex Lit clearcoat (shader={playerRig?.Look?.Paint?.shader.name})");
        Check(playerRig != null && playerRig.Fx != null, "CarFx terpasang di mobil pemain");
        Check(Get(boot, "carProbe") != null, "CarReflectionProbe mengikuti mobil pemain");
        Check(Get(boot, "stage") != null, "ShowroomStage 3D ada");

        int chunkMeshes = 0, totalMeshes = 0;
        foreach (var mf in trackRoot.GetComponentsInChildren<MeshFilter>(true))
        {
            totalMeshes++;
            if (mf.name.Contains("_")) chunkMeshes++;
        }
        Debug.Log($"FLOW trackMeshes total={totalMeshes} chunked={chunkMeshes}");
        Check(chunkMeshes >= 40, $"trek terpotong per chunk 120m (chunked={chunkMeshes} total={totalMeshes})");

        // ---- v0.2.1 koreksi grafik Lovable ----
        GraphicsSetup.SetSceneLook(SceneLook.Race);
        Check(Mathf.Abs(GraphicsSetup.PostExposure) < 0.001f && Mathf.Abs(GraphicsSetup.BloomThreshold - 1.1f) < 0.001f,
            $"koreksi exposure balap 0 + bloom threshold 1.1 (exp={GraphicsSetup.PostExposure} thr={GraphicsSetup.BloomThreshold})");
        Check(playerRig != null && playerRig.Look != null &&
              (Mathf.Abs(playerRig.Look.Paint.GetFloat("_Metallic") - 0.5f) < 0.01f ||
               Mathf.Abs(playerRig.Look.Paint.GetFloat("_Metallic") - 0.25f) < 0.01f),
            $"metallic cat 0.5 gelap/0.25 terang (dapat {playerRig?.Look?.Paint?.GetFloat("_Metallic")})");
        Check(Shader.Find("Skybox/Cubemap") != null, "shader Skybox/Cubemap ada (langit neon probe High)");

        // emisi fasad 0.55 + kolam cahaya elips 4.2x9 dari material/mesh trek nyata
        Material facadeMat = null; Bounds poolBounds = new Bounds(); bool poolFound = false;
        foreach (var r in trackRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (facadeMat == null && r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Fasad"))
                facadeMat = r.sharedMaterial;
            if (r.name.StartsWith("KolamCahaya")) { poolBounds = r.bounds; poolFound = true; }
        }
        Check(facadeMat != null && Mathf.Abs(facadeMat.GetColor("_EmissionColor").r - 0.55f) < 0.01f,
            $"emisi fasad 0.55 (dapat {facadeMat?.GetColor("_EmissionColor")})");
        // mesh chunk berisi banyak kolam sekaligus, jadi bounds chunk besar;
        // yang di-assert: material elips lembut + terang dibatasi (quad 4.2x9 di Track.cs)
        Material poolMat = null;
        foreach (var r in trackRoot.GetComponentsInChildren<MeshRenderer>(true))
            if (r.name.StartsWith("KolamCahaya")) { poolMat = r.sharedMaterial; break; }
        Check(poolFound && poolMat != null && poolMat.shader.name.Contains("NeonPuddleReflection") &&
              Mathf.Abs(poolMat.GetFloat("_Shape") - 1f) < 0.01f &&
              Mathf.Abs(poolMat.GetFloat("_MaxBright") - 1.8f) < 0.01f,
            $"kolam cahaya elips lembut terang<=1.8 (shape={poolMat?.GetFloat("_Shape")} max={poolMat?.GetFloat("_MaxBright")})");

        // UV kartu neon tidak terbalik: u=1 di -X (kiri penonton), chevron legacy u=0 di -X
        var mb = new MeshBuilder();
        mb.Card(Vector3.zero, 2f, 1f, Quaternion.identity);
        Check(mb.U.Count == 4 && mb.U[0].x == 1f && mb.U[1].x == 0f,
            $"UV Card dibalik (u0={mb.U[0].x} u1={mb.U[1].x})");
        var mb2 = new MeshBuilder();
        mb2.Card(Vector3.zero, 2f, 1f, Quaternion.identity, legacyUV: true);
        Check(mb2.U[0].x == 0f, "UV chevron legacy tetap");

        // banner poster Idin di zona start: ada, tekstur terpasang, di luar jalur
        var bannerIdin = trackRoot.transform.Find("BannerIdin");
        var bannerTex = bannerIdin != null
            ? bannerIdin.GetComponent<MeshRenderer>().sharedMaterial.mainTexture : null;
        Check(bannerIdin != null && bannerTex != null && bannerTex.name == "banner_idin",
            $"banner poster Idin di start (tex={bannerTex?.name})");
        Check(trackRoot.transform.Find("BannerIdinFrame") != null &&
              trackRoot.transform.Find("BannerStart") != null,
            "rangka banner Idin + banner gerbang MIDNIGHT RUSH tetap ada");

        // HUD: speedometer di dalam safe area + tombol GAS/NITRO bulat
        var hudSpeed = (Text)Get(boot, "hudSpeed");
        var srt = hudSpeed.rectTransform;
        Check(srt.anchorMin.y == 0f && srt.pivot.y == 0f && srt.anchoredPosition.y >= 26f,
            $"speedometer jangkar bawah di dalam safe area (y={srt.anchoredPosition.y})");
        foreach (string f in new[] { "btnGas", "btnNitro", "btnBrake" })
        {
            var hb = (HoldButton)Get(boot, f);
            var img = hb.GetComponent<Image>();
            var rt = hb.GetComponent<RectTransform>();
            Check(img != null && img.sprite != null && Mathf.Abs(rt.sizeDelta.x - rt.sizeDelta.y) < 0.1f,
                $"tombol {f} bulat sprite lingkaran {rt.sizeDelta.x}x{rt.sizeDelta.y}");
        }

        // ---- v0.2.1 kamera Medium/Kokpit (Lovable) ----
        var camRig = (CameraRig)Get(boot, "camRig");
        Check(camRig != null, "CameraRig terbuat saat balap (Medium/Kokpit)");
        if (camRig != null)
        {
            var mode0 = camRig.CurrentMode;
            Check((int)mode0 == GameSave.Data.cameraMode,
                $"mode kamera awal = pilihan tersimpan ({mode0} save={GameSave.Data.cameraMode})");
            Check(camRig.Cockpit != null && camRig.Cockpit.Root != null &&
                  camRig.Cockpit.Root.activeSelf == (mode0 == CameraRig.Mode.Cockpit),
                $"kokpit aktif hanya di mode kokpit (mode={mode0} rootAktif={camRig.Cockpit?.Root?.activeSelf})");
            camRig.Toggle();
            Check(camRig.CurrentMode != mode0 && GameSave.Data.cameraMode == (int)camRig.CurrentMode &&
                  PlayerPrefs.GetInt(CameraRig.PlayerPrefsKey, -1) == (int)camRig.CurrentMode,
                $"toggle kamera {mode0}->{camRig.CurrentMode} + pilihan tersimpan (save={GameSave.Data.cameraMode})");
            // selesaikan transisi manual (edit mode deltaTime ~0) lalu LateUpdate rig
            camRig.GetType().GetField("transition", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(camRig, 1f);
            camRig.GetType().GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(camRig, null);
            Check(camRig.Cockpit.Root.activeSelf == camRig.IsCockpit,
                $"setelah toggle kokpit root aktif={camRig.Cockpit.Root.activeSelf} IsCockpit={camRig.IsCockpit}");
            camRig.Toggle();
            Check(camRig.CurrentMode == mode0 && GameSave.Data.cameraMode == (int)mode0,
                $"toggle balik ke {mode0} + save kembali");
        }

        // ---- v0.2.2 NightLookFix Lovable (koreksi terang) ----
        // RuntimeInitializeOnLoad tidak jalan di edit mode: buat komponen manual
        // lalu terapkan persis seperti runtime saat balap.
        var nightGo = new GameObject("MR_NightLookFix");
        var night = nightGo.AddComponent<MidnightRush.Graphics.NightLookFix>();
        night.ApplyNowForTest();
        Check(!MidnightRush.Graphics.NightLookFix.IsGarageMode,
            "NightLook mode BALAP saat Panel_Balap (stage showroom nonaktif)");
        Check(MidnightRush.Graphics.NightLookFix.ProbeActive,
            "NightLook probe custom neon aktif (MR_NeonCube)");
        Check(MidnightRush.Graphics.NightLookFix.HeroActive,
            "NightLook hero light kamera aktif saat balap");
        Check(Mathf.Abs(MidnightRush.Graphics.NightLookFix.CurrentExposure - 0.45f) < 0.001f,
            $"NightLook exposure balap +0.45 (dapat {MidnightRush.Graphics.NightLookFix.CurrentExposure})");
        Check(GameObject.Find("MR_Headlight") != null,
            "NightLook lampu depan menempel mobil pemain (MobilPemain ketemu)");
        Material barrierMat = null, asphaltMat = null;
        foreach (var r in trackRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (barrierMat == null && r.name.StartsWith("Pembatas")) barrierMat = r.sharedMaterial;
            if (asphaltMat == null && r.name.StartsWith("Aspal")) asphaltMat = r.sharedMaterial;
        }
        Check(barrierMat != null && barrierMat.mainTexture != null &&
              barrierMat.mainTexture.name == "MR_Grain" &&
              Mathf.Abs(barrierMat.GetColor("_BaseColor").r - 0.32f) < 0.01f,
            $"barrier beton jersey + grain, balok warna flat hilang (tex={barrierMat?.mainTexture?.name} base={barrierMat?.GetColor("_BaseColor")})");
        Check(asphaltMat != null && asphaltMat.GetColor("_BaseColor").r > 0.5f,
            $"aspal bertekstur tidak dikalikan albedo gelap (base={asphaltMat?.GetColor("_BaseColor")})");
        var bannerAfter = trackRoot.transform.Find("BannerIdin")
            .GetComponent<MeshRenderer>().sharedMaterial;
        Check(bannerAfter.mainTexture != null && bannerAfter.mainTexture.name == "banner_idin" &&
              Mathf.Abs(bannerAfter.GetColor("_EmissionColor").r - 0.55f) < 0.01f,
            $"banner poster Idin utuh sesudah NightLook (tex={bannerAfter.mainTexture?.name} emisi={bannerAfter.GetColor("_EmissionColor")})");
        Check(playerRig.Look.Paint.GetFloat("_Metallic") > 0.4f &&
              playerRig.Look.Paint.GetFloat("_Metallic") < 0.55f,
            $"cat pemain sesudah NightLook metallic ~0.45 (dapat {playerRig.Look.Paint.GetFloat("_Metallic")})");
        // ganti cat tetap live sesudah NightLook (material mobil tidak di-clone)
        playerRig.SetPaint(new Color(0.8f, 0.1f, 0.1f));
        Check(playerRig.Look.Paint.GetColor("_BaseColor").r > 0.5f,
            "SetPaint tetap live sesudah NightLook");

        // ---- ikon karya Idin + splash tanpa logo Unity ----
        var adaptiveIcons = PlayerSettings.GetPlatformIcons(
            BuildTargetGroup.Android, AndroidPlatformIconKind.Adaptive);
        int iconsOk = 0;
        foreach (var ic in adaptiveIcons)
        {
            var texs = ic.GetTextures();
            if (texs.Length == 3 && texs[0] != null && texs[1] != null && texs[2] != null &&
                texs[0].name == "icon_adaptive_bg" && texs[1].name == "icon_adaptive_fg" &&
                texs[2].name == "icon_monochrome") iconsOk++;
        }
        Check(adaptiveIcons.Length == 6 && iconsOk == 6,
            $"ikon adaptive karya Idin 6/6 densitas bg+fg+mono (ok={iconsOk}/{adaptiveIcons.Length})");
        Check(!PlayerSettings.SplashScreen.showUnityLogo &&
              PlayerSettings.SplashScreen.logos.Length >= 1,
            $"splash tanpa logo Unity, logo sendiri ada (showUnityLogo={PlayerSettings.SplashScreen.showUnityLogo})");

        Debug.Log(ok ? "FLOW_ALL_OK" : "FLOW_FAILED");
        if (!ok) EditorApplication.Exit(1);
    }
}
