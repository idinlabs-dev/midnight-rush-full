using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MidnightRush;

public static class BuildSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    public static void SetupProject()
    {
        PlayerSettings.companyName = "Idin Iskandar";
        PlayerSettings.productName = "Midnight Rush";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.idin.midnightrush");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.minifyRelease = false;
        PlayerSettings.stripEngineCode = true;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

        // ikon aplikasi dari turunan konsep
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/icon.png");
        if (icon != null)
        {
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android,
                new[] { icon, icon, icon, icon, icon, icon });
            Debug.Log("MR_ICON_SET");
        }
        else Debug.LogWarning("MR_ICON_MISSING");

        // scene tunggal: Bootstrap membangun semuanya saat runtime
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f);
        var boot = new GameObject("Bootstrap");
        boot.AddComponent<Bootstrap>();
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("MR_SETUP_OK");
    }

    public static void BuildApk()
    {
        SetupProject();
        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build"));
        Directory.CreateDirectory(outDir);
        string outPath = Path.Combine(outDir, "midnight-rush-v0.1.0.apk");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        var s = report.summary;
        Debug.Log($"MR_BUILD result={s.result} errors={s.totalErrors} warnings={s.totalWarnings} " +
                  $"size={s.totalSize} time={s.totalTime} path={outPath}");
        if (s.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    // Simulasi headless: fisika, drift, nitro, AI lap, posisi, finis, save.
    public static void SimTest()
    {
        var spline = TrackBuilder.MakeSpline();
        Debug.Log($"SIM trackLength={spline.Length:F1}m samples={spline.Count}");
        bool ok = true;

        // 1) akselerasi + kecepatan puncak
        var car = new CarPhysics { Pos = Vector3.zero, HeadingDeg = 0 };
        var gas = new CarInput { Throttle = 1f };
        for (int i = 0; i < 120 * 12; i++) car.Step(gas, 1f / 120f);
        Debug.Log($"SIM accel12s speedKmh={car.SpeedKmh:F1} dist={car.Pos.z:F1}m");
        ok &= car.SpeedKmh > 190f;

        // 2) belok
        float h0 = car.HeadingDeg;
        var turn = new CarInput { Throttle = 0.6f, Steer = 1f };
        for (int i = 0; i < 120 * 2; i++) car.Step(turn, 1f / 120f);
        Debug.Log($"SIM turn headingDelta={car.HeadingDeg - h0:F1}deg speedKmh={car.SpeedKmh:F1}");
        ok &= car.HeadingDeg - h0 > 25f;

        // 3) drift terdeteksi + skor + nitro terisi
        var dcar = new CarPhysics { Pos = Vector3.zero, HeadingDeg = 0, NitroMeter = 0.2f };
        for (int i = 0; i < 120 * 6; i++) dcar.Step(gas, 1f / 120f);
        var driftIn = new CarInput { Throttle = 0.7f, Brake = 1f, Steer = 1f };
        bool sawDrift = false;
        for (int i = 0; i < 120 * 2; i++) { dcar.Step(driftIn, 1f / 120f); sawDrift |= dcar.Drifting; }
        Debug.Log($"SIM drift saw={sawDrift} score={dcar.DriftScore:F0} nitro={dcar.NitroMeter:F2} speedKmh={dcar.SpeedKmh:F1}");
        ok &= sawDrift && dcar.DriftScore > 50f;

        // 4) nitro menambah kecepatan & menguras meter
        var ncar = new CarPhysics { Pos = Vector3.zero, HeadingDeg = 0, NitroMeter = 1f };
        for (int i = 0; i < 120 * 8; i++) ncar.Step(gas, 1f / 120f);
        float vBefore = ncar.SpeedKmh;
        var nitroIn = new CarInput { Throttle = 1f, Nitro = true };
        for (int i = 0; i < 120 * 3; i++) ncar.Step(nitroIn, 1f / 120f);
        Debug.Log($"SIM nitro vBefore={vBefore:F1} vAfter={ncar.SpeedKmh:F1} meter={ncar.NitroMeter:F2}");
        ok &= ncar.SpeedKmh > vBefore + 15f && ncar.NitroMeter < 0.2f;

        // 5) rem berhenti + mundur
        var bcar = new CarPhysics { Pos = Vector3.zero, HeadingDeg = 0 };
        for (int i = 0; i < 120 * 5; i++) bcar.Step(gas, 1f / 120f);
        var brake = new CarInput { Brake = 1f };
        for (int i = 0; i < 120 * 6; i++) bcar.Step(brake, 1f / 120f);
        Debug.Log($"SIM brake speedKmh={bcar.SpeedKmh:F1} forward={bcar.SpeedForward:F2}");
        ok &= bcar.SpeedForward < -1f; // sudah mundur

        // 6) AI menyelesaikan 2 lap mengikuti spline (logika sama dgn game)
        float aiS = -8f, aiSpeed = 0f, aiSkill = 0.95f, t = 0f;
        while (aiS < spline.Length * 2f && t < 600f)
        {
            float dt = 1f / 30f;
            spline.SampleAt(aiS + 34f, out _, out _, out float curv);
            float corner = curv > 0.0005f ? Mathf.Sqrt(18.5f / curv) : 70f;
            float target = Mathf.Min(52f * aiSkill, Mathf.Max(15f, corner));
            aiSpeed = Mathf.MoveTowards(aiSpeed, target, (target > aiSpeed ? 11f : 24f) * dt);
            aiS += aiSpeed * dt;
            t += dt;
        }
        Debug.Log($"SIM ai2laps time={t:F1}s avgKmh={spline.Length * 2f / t * 3.6f:F1}");
        ok &= t < 300f;

        // 7) pemain autopilot sederhana menyelesaikan 1 lap di trek (steer ke titik depan)
        var p = new CarPhysics();
        spline.SampleAt(-26f, out var sp0, out var st0, out _);
        p.Pos = sp0; p.HeadingDeg = Mathf.Atan2(st0.x, st0.z) * Mathf.Rad2Deg;
        int idx = 0; float progress = -26f, lastS = -26f, pt = 0f;
        int wallHits = 0;
        while (progress < spline.Length && pt < 400f)
        {
            float dt = 1f / 60f;
            idx = spline.NearestIndex(p.Pos, idx);
            spline.SampleAt(spline.CumLen[idx] + 30f + p.Vel.magnitude * 0.55f, out var aim, out _, out float curv);
            Vector3 toAim = aim - p.Pos; toAim.y = 0;
            float desired = Mathf.Atan2(toAim.x, toAim.z) * Mathf.Rad2Deg;
            float diff = Mathf.DeltaAngle(p.HeadingDeg, desired);
            float corner = curv > 0.0005f ? Mathf.Sqrt(23f / curv) : 70f;
            var input = new CarInput
            {
                Steer = Mathf.Clamp(diff / 28f, -1f, 1f),
                Throttle = p.Vel.magnitude < corner ? 1f : 0f,
                Brake = p.Vel.magnitude > corner + 6f ? 0.8f : 0f,
                Nitro = curv < 0.004f && Mathf.Abs(diff) < 6f,
            };
            p.Step(input, dt);
            // tabrakan pembatas sama seperti game
            float lat = spline.Lateral(p.Pos, idx);
            float limit = Spline.RoadHalfWidth - 1.05f;
            if (Mathf.Abs(lat) > limit)
            {
                Vector3 r = spline.Right(idx);
                p.Pos -= r * Mathf.Sign(lat) * (Mathf.Abs(lat) - limit);
                float vr = Vector3.Dot(p.Vel, r);
                if (Mathf.Abs(vr) > 2.2f) wallHits++;
                p.Vel -= r * vr * 1.55f;
                p.Vel *= 0.92f;
            }
            float sNow = spline.CumLen[idx];
            float delta = sNow - lastS;
            if (delta < -spline.Length * 0.5f) delta += spline.Length;
            if (delta > spline.Length * 0.5f) delta -= spline.Length;
            progress += delta; lastS = sNow;
            pt += dt;
        }
        Debug.Log($"SIM playerAutopilot1lap time={pt:F1}s progress={progress:F0}m wallHits={wallHits} driftScore={p.DriftScore:F0}");
        ok &= progress >= spline.Length && pt < 240f;

        // 8) posisi berubah: progres AI vs pemain
        int pos = 1; if (aiS > progress) pos++;
        Debug.Log($"SIM positionCheck playerProgress={progress:F0} aiProgress={aiS:F0} posVsAi={pos}");

        // 9) save round-trip
        bool saveOk = GameSave.RoundTripTest(out string detail);
        Debug.Log($"SIM saveRoundTrip ok={saveOk} {detail}");
        ok &= saveOk;

        Debug.Log(ok ? "SIM_ALL_OK" : "SIM_FAILED");
        if (!ok) EditorApplication.Exit(1);
    }
}

public static class CheckCar
{
    public static void Run()
    {
        foreach (string name in new[] { "CarPlayer", "CarAI" })
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            Debug.Log($"CHECK {name} prefab={(prefab != null)}");
            if (prefab == null) continue;
            var inst = Object.Instantiate(prefab);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true; int tris = 0;
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
            {
                if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
            }
            Debug.Log($"CHECK {name} boundsSize={bounds.size} center={bounds.center} tris={tris}");
            foreach (var t in inst.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith("Wheel") && !t.name.Contains("Rim") && !t.name.Contains("Brake"))
                    Debug.Log($"CHECK {name} {t.name} pos={t.position}");
            var mats = new System.Collections.Generic.HashSet<string>();
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
                foreach (var m in r.sharedMaterials) if (m != null) mats.Add(m.name);
            Debug.Log($"CHECK {name} materials={string.Join(",", mats)}");
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
                if (r.bounds.max.y > 1.45f || r.bounds.min.y < -0.3f)
                    Debug.Log($"CHECK {name} OUTLIER {r.name} size={r.bounds.size} center={r.bounds.center}");
            Object.DestroyImmediate(inst);
        }
    }
}
