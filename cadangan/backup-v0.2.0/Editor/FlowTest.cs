using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MidnightRush;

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

        Debug.Log(ok ? "FLOW_ALL_OK" : "FLOW_FAILED");
        if (!ok) EditorApplication.Exit(1);
    }
}
