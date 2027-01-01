using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MidnightRush;

public static class BuildSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    // Versi di satu tempat. VersionCode WAJIB naik setiap rilis agar APK baru
    // bisa menimpa versi lama tanpa uninstall (0.1.0=1, 0.1.1=2, 0.2.0=3, 0.2.1=4, 0.2.2=5).
    const string AppVersion = "0.9.5";
    const int AppVersionCode = 38;
    const string PackageId = "com.idin.midnightrush";

    public static void SetupProject()
    {
        PlayerSettings.companyName = "Idin Iskandar";
        PlayerSettings.productName = "Midnight Rush";
        PlayerSettings.bundleVersion = AppVersion;
        PlayerSettings.Android.bundleVersionCode = AppVersionCode;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        // landscape terkunci: hanya Landscape Left/Right (putar 180° boleh, portrait tidak)
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.minifyRelease = false;
        // v0.3.1: Android GLES3 SAJA. Di HP user (v0.3.0, Vulkan+GLES3) dunia
        // kosong: tanah/skybox/HUD tampil, mobil/gedung/banner hilang, hanya
        // objek transparan (chevron) lolos = jalur depth/framebuffer Vulkan
        // + FSR + native render pass rusak di driver HP itu. GLES3 jalur
        // paling kompatibel; QC Linux OpenGLCore tidak menangkap ini.
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.stripEngineCode = true;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        EditorUserBuildSettings.buildAppBundle = false;            // output .apk, bukan .aab
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        // Signing TIDAK diubah: keystore/alias tetap dari Project Settings.
        // Hanya mengisi password dari env var bila custom keystore dipakai,
        // karena password tidak tersimpan di ProjectSettings dan build batchmode
        // akan gagal sign tanpa itu.
        ApplySigningPasswordsFromEnv();

        // link.xml: cegah IL2CPP managed stripping membuang kode game
        // yang hanya dipanggil lewat refleksi/serialisasi (UI callback, save JSON).
        EnsureLinkXml();

        LogInputHandling();
        EnsureRuntimeShaders();
        // v0.2.0 (audit Lovable poin 1): material penjaga varian shader +
        // tekstur flake cat + fog variants, sebelum scene disimpan.
        ShaderKeeper.Run();
        EnsureFsrUpscaler();
        EnsureUrpLights();   // v0.2.1: lampu Per Pixel + limit >= 3
        EnsureAndroidRenderPath(); // v0.3.1: native render pass OFF + FSR OFF

        // ikon aplikasi Midnight Rush orisinal (adaptive bg+fg+mono,
        // legacy/round diturunkan Android dari adaptive) + splash sendiri
        IconSetup.ApplyIcons();
        IconSetup.ApplySplash();

        // scene tunggal: Bootstrap membangun semuanya saat runtime
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f);
        var boot = new GameObject("Bootstrap");
        boot.AddComponent<Bootstrap>();
        // fog malam sejak scene dimuat (varian fog dijaga ShaderKeeper)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.045f, 0.07f, 0.14f);
        RenderSettings.fogDensity = 0.0028f;
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log($"MR_SETUP_OK version={PlayerSettings.bundleVersion} code={PlayerSettings.Android.bundleVersionCode} " +
                  $"id={PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android)} " +
                  $"backend={PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android)} " +
                  $"arch={PlayerSettings.Android.targetArchitectures} tex={EditorUserBuildSettings.androidBuildSubtarget} " +
                  $"orient={PlayerSettings.defaultInterfaceOrientation}");
    }

    static void ApplySigningPasswordsFromEnv()
    {
        // v0.1.0 ditandatangani debug keystore ephemeral yang hilang (sertifikat
        // antar-build terbukti selalu beda), jadi update menimpa v0.1.0 mustahil.
        // Mulai v0.1.1 pakai keystore permanen di ../signing/ agar semua versi
        // berikutnya bisa menimpa tanpa uninstall. Password dari env atau file
        // signing/password.txt (chmod 600, di luar proyek).
        string signingDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../signing"));
        string keystorePath = Path.Combine(signingDir, "midnight-rush.keystore");
        if (File.Exists(keystorePath))
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keyaliasName = "midnightrush";
        }
        if (!PlayerSettings.Android.useCustomKeystore)
        {
            Debug.LogWarning("MR_SIGNING debug keystore (keystore permanen tidak ditemukan)");
            return;
        }
        string ksPass = System.Environment.GetEnvironmentVariable("MR_KEYSTORE_PASS");
        string aliasPass = System.Environment.GetEnvironmentVariable("MR_KEYALIAS_PASS");
        string passFile = Path.Combine(signingDir, "password.txt");
        if (string.IsNullOrEmpty(ksPass) && File.Exists(passFile))
            ksPass = aliasPass = File.ReadAllText(passFile).Trim();
        if (!string.IsNullOrEmpty(ksPass)) PlayerSettings.Android.keystorePass = ksPass;
        if (!string.IsNullOrEmpty(aliasPass)) PlayerSettings.Android.keyaliasPass = aliasPass;
        bool ready = !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) &&
                     !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass);
        Debug.Log($"MR_SIGNING custom keystore={PlayerSettings.Android.keystoreName} " +
                  $"alias={PlayerSettings.Android.keyaliasName} passwordsSet={ready}");
        if (!ready)
            Debug.LogWarning("MR_SIGNING password keystore kosong: set env MR_KEYSTORE_PASS & MR_KEYALIAS_PASS");
    }

    static void EnsureLinkXml()
    {
        const string path = "Assets/link.xml";
        if (File.Exists(path)) return; // jangan timpa link.xml buatan tangan
        File.WriteAllText(path,
            "<linker>\n" +
            "  <assembly fullname=\"Assembly-CSharp\" preserve=\"all\" ignoreIfMissing=\"1\"/>\n" +
            "  <assembly fullname=\"MidnightRush\" preserve=\"all\" ignoreIfMissing=\"1\"/>\n" +
            "</linker>\n");
        AssetDatabase.ImportAsset(path);
        Debug.Log("MR_LINKXML_CREATED");
    }

    // AKAR BUG v0.1.0 (terbukti dari isi APK): semua material game dibuat runtime
    // via Shader.Find("Universal Render Pipeline/Lit"|"Unlit"), tapi tidak ada
    // material/scene yang mereferensikan shader itu, jadi Unity membuangnya dari
    // build. Di HP Shader.Find mengembalikan null -> new Material(null) throw ->
    // Bootstrap.Awake berhenti sebelum Show(Splash) (panel bertumpuk, showroom
    // kosong) dan StartRace throw sebelum Show(Balap) (balap tidak pernah mulai).
    // Perbaikan integrasi: paksa kedua shader masuk Always Included Shaders.
    static void EnsureRuntimeShaders()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (assets == null || assets.Length == 0) return;
        var so = new SerializedObject(assets[0]);
        var arr = so.FindProperty("m_AlwaysIncludedShaders");
        if (arr == null) return;
        foreach (string shaderName in new[]
                 { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit",
                   "Universal Render Pipeline/Complex Lit",
                   "MidnightRush/NeonFx", "MidnightRush/NeonPuddleReflection",
                   "Skybox/Cubemap", "Skybox/Procedural" })   // v0.2.1: langit neon untuk probe High
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogWarning("MR_SHADER_NOT_FOUND " + shaderName); continue; }
            bool present = false;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) present = true;
            if (!present)
            {
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
                Debug.Log("MR_SHADER_KEPT " + shaderName);
            }
        }
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    // v0.2.0: FSR 1 untuk render scale < 1 (GraphicsSetup). Di Unity 6000.7
    // upscalingFilter/upscalerName obsolete tanpa setter publik; yang berlaku
    // adalah daftar prioritas upscaler di aset URP, jadi disetel di sini.
    static void EnsureFsrUpscaler()
    {
        var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Mobile_RPAsset.asset");
        if (asset == null) { Debug.LogWarning("MR_FSR aset URP Mobile tidak ditemukan"); return; }
        var so = new SerializedObject(asset);
        var list = so.FindProperty("m_UpscalerPriority");
        if (list == null) { Debug.LogWarning("MR_FSR m_UpscalerPriority tidak ada"); return; }
        if (list.arraySize == 0) list.InsertArrayElementAtIndex(0);
        var first = list.GetArrayElementAtIndex(0);
        first.FindPropertyRelative("upscalerId").stringValue = "amd.fsr1";
        first.FindPropertyRelative("upscalerName").stringValue = "FidelityFX Super Resolution 1.0";
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("MR_FSR amd.fsr1 prioritas pertama di Mobile_RPAsset");
    }

    // v0.2.1 (koreksi Lovable): spot showroom tidak menerangi apa pun bila
    // Additional Lights = Disabled. Setter runtime internal, jadi disetel di
    // aset URP lewat SerializedObject: Main/Additional = Per Pixel (1),
    // Per Object Limit >= 3 (showroom 3-4 spot).
    static void EnsureUrpLights()
    {
        var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Mobile_RPAsset.asset");
        if (asset == null) { Debug.LogWarning("MR_LIGHTS aset URP Mobile tidak ditemukan"); return; }
        var so = new SerializedObject(asset);
        var main = so.FindProperty("m_MainLightRenderingMode");
        var add = so.FindProperty("m_AdditionalLightsRenderingMode");
        var limit = so.FindProperty("m_AdditionalLightsPerObjectLimit");
        if (main != null) main.intValue = 1;    // PerPixel
        if (add != null) add.intValue = 1;      // PerPixel
        if (limit != null && limit.intValue < 3) limit.intValue = 3;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log($"MR_LIGHTS main={(main != null ? main.intValue : -1)} add={(add != null ? add.intValue : -1)} limit={(limit != null ? limit.intValue : -1)}");
    }

    // Diagnostik: bila Active Input Handling = Input System (New) saja, panggilan
    // UnityEngine.Input lama (touch/tombol) melempar InvalidOperationException tiap frame.
    static void LogInputHandling()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return;
        var prop = new SerializedObject(assets[0]).FindProperty("activeInputHandler");
        if (prop == null) return;
        string mode = prop.intValue == 0 ? "Old" : prop.intValue == 1 ? "New" : "Both";
        Debug.Log($"MR_INPUT_HANDLER {mode}");
    }


    // v0.3.1: matikan Native Render Pass (Vulkan) di Mobile_Renderer dan
    // FSR di Mobile_RPAsset. Kombinasi native render pass + FSR upscale +
    // renderScale di driver Android tertentu membuat depth attachment salah
    // (objek opaque tertutup tanah/skybox, transparan tetap tampil).
    static void EnsureAndroidRenderPath()
    {
        var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Mobile_Renderer.asset");
        if (renderer != null)
        {
            var so = new SerializedObject(renderer);
            var nrp = so.FindProperty("m_UseNativeRenderPass");
            if (nrp != null) nrp.intValue = 0;
            var copyDepth = so.FindProperty("m_CopyDepthMode");
            if (copyDepth != null) copyDepth.intValue = 0;
            so.ApplyModifiedProperties();
        }
        var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Mobile_RPAsset.asset");
        if (asset != null)
        {
            var so = new SerializedObject(asset);
            var up = so.FindProperty("m_UpscalingFilter");
            if (up != null) up.intValue = 0; // Linear, bukan FSR
            var list = so.FindProperty("m_UpscalerPriority");
            if (list != null) list.ClearArray();
            so.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("MR_RENDERPATH nativeRenderPass=OFF upscaler=Linear APIs=GLES3");
    }

    public static void BuildApk()
    {
        SetupProject();
        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build"));
        Directory.CreateDirectory(outDir);
        string outPath = Path.Combine(outDir, $"midnight-rush-v{AppVersion}.apk");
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
        var spline = new Spline(MidnightRush.Arenas.ArenaDefs.Get(MidnightRush.Arenas.ArenaId.CikampekPurwakarta).controlPoints(), 48);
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
