using UnityEditor;
using UnityEngine;

// Build Linux QC Player: OpenGLCore paksa (llvmpipe), tanpa mengubah setting Android.
public static class QcBuild
{
    public static void BuildLinux()
    {
        BuildSetup.SetupProject();
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore });
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = System.IO.Path.GetFullPath(
                System.IO.Path.Combine(Application.dataPath, "../../qc-build/MidnightRushQc.x86_64")),
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"QC_BUILD result={report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize}");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
