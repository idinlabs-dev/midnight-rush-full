using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

// Gerbang QC Player v0.3.0: aktif hanya dengan arg -qcBot. Bot memainkan
// menu -> garasi -> pilih arena -> balap 4 arena (pure-pursuit) -> kamera
// medium/kokpit -> pause -> finish, screenshot tiap tahap.
namespace MidnightRush
{
    public class QcBot : MonoBehaviour
    {
        string outDir; Bootstrap boot; int fails;
        readonly System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-qcBot") < 0) return;
            var go = new GameObject("MR_QcBot"); DontDestroyOnLoad(go); go.AddComponent<QcBot>();
        }

        void Log(string s) { lines.Add(s); Debug.Log("[QC] " + s); }
        void Check(bool c, string label) { Log((c ? "PASS " : "FAIL ") + label); if (!c) fails++; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
            yield return new WaitForSecondsRealtime(0.6f);
            Log("SHOT " + name);
        }

        Button FindBtn(string part)
        {
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                var t = b.GetComponentInChildren<Text>(true);
                if (t != null && t.text.Contains(part) && b.gameObject.activeInHierarchy) return b;
            }
            return null;
        }
        IEnumerator Click(string part)
        {
            var b = FindBtn(part);
            Check(b != null, "tombol " + part);
            if (b != null) b.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.8f);
        }

        IEnumerator Start()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-qcOut");
            outDir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(outDir);
            QualitySettings.SetQualityLevel(0); // Mobile_RPAsset = konfigurasi HP
            // llvmpipe + FSR/renderScale = framebuffer tidak clear (ghosting UI,
            // dunia hitam). QC paksa skala 1 + linear; look warna tetap dinilai.
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
                as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            // v0.3.1: QC memakai konfigurasi render Android v0.3.1 persis
            // (renderScale 0.85 + Linear upscale + MSAA off), bukan skala 1,
            // supaya gerbang QC tidak lagi menyembunyikan defek jalur render HP.
            if (urp != null) { urp.renderScale = 0.85f; urp.msaaSampleCount = 1;
                urp.upscalingFilter = UnityEngine.Rendering.Universal.UpscalingFilterSelection.Linear; }
            Screen.SetResolution(1600, 720, false);
            float t0 = Time.realtimeSinceStartup;
            while (boot == null && Time.realtimeSinceStartup - t0 < 30f)
            { boot = FindObjectOfType<Bootstrap>(); yield return null; }
            Check(boot != null, "Bootstrap ada");
            yield return new WaitForSecondsRealtime(4f); // splash -> menu + shader siap
            yield return Shot("01-menu");
            yield return Click("GARASI");
            yield return Shot("02-garasi");
            yield return Click("KEMBALI");
            yield return Click("PILIH ARENA");
            yield return Shot("03-pilih-arena");
            yield return Click("KEMBALI");
            yield return Click("MULAI BALAP");
            yield return Shot("04-pilih-mobil");
            yield return Click("TORO");
            Check(MREkonomi.SudahTerbuka(4) == (GameSave.Data.carIndex == 4), "TORO WEDGE hanya terpakai bila sudah dibeli");
            yield return Shot("05-mobil-hypercar");
            string[] names = { "kota", "tol", "gunung", "gurun", "cikampek" };
            for (int a = 0; a < 5; a++)
            {
                GameSave.Data.arenaIndex = a; GameSave.Store();
                MRGerbangB.Mode = MRGameMode.Balap;
                boot.StartRace();
                if (!boot.AutoplayOn) yield return Click("AUTOPLAY");
                Check(boot.AutoplayOn, $"arena {names[a]} autoplay HIDUP");
                Time.timeScale = 3f;
                yield return new WaitForSecondsRealtime(2.5f); // countdown (3.6/3) + render siap
                yield return Shot($"arena{a}-{names[a]}-start");
                float start = Time.realtimeSinceStartup, lastProg = boot.QcProgress, lastMove = start;
                bool cockpitShot = false, pauseShot = false;
                while (!boot.QcFinished && Time.realtimeSinceStartup - start < 420f)
                {
                    yield return new WaitForSecondsRealtime(1f);
                    if (boot.QcProgress > lastProg + 5f) { lastProg = boot.QcProgress; lastMove = Time.realtimeSinceStartup; }
                    if (!cockpitShot && boot.QcProgress > boot.QcTrackLength * 0.25f)
                    {
                        yield return Shot($"arena{a}-{names[a]}-medium");
                        var rig = FindObjectOfType<MidnightRush.CameraSystem.CameraRig>();
                        if (rig != null && !rig.IsCockpit) rig.Toggle();
                        yield return new WaitForSecondsRealtime(1.2f);
                        yield return Shot($"arena{a}-{names[a]}-kokpit");
                        if (rig != null && rig.IsCockpit) rig.Toggle();
                        cockpitShot = true;
                    }
                    if (!pauseShot && boot.QcProgress > boot.QcTrackLength * 0.6f)
                    {
                        var pb = FindBtn("❚❚"); if (pb != null) pb.onClick.Invoke();
                        yield return new WaitForSecondsRealtime(0.8f);
                        yield return Shot($"arena{a}-{names[a]}-pause");
                        yield return Click("LANJUTKAN");
                        Time.timeScale = 3f;
                        pauseShot = true;
                    }
                }
                bool stuck = Time.realtimeSinceStartup - lastMove > 60f && !boot.QcFinished;
                Check(!stuck, $"arena {names[a]} tidak stuck (progress {boot.QcProgress:0}/{boot.QcTrackLength * 2:0} m)");
                Check(boot.QcFinished, $"arena {names[a]} finish balapan (lap {boot.QcLap})");
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot($"arena{a}-{names[a]}-hasil");
                Time.timeScale = 1f;
            }
            Log(fails == 0 ? "QC_LOLOS" : $"QC_GAGAL fails={fails}");
            File.WriteAllLines(Path.Combine(outDir, "qc-result.txt"), lines);
            Application.Quit(fails == 0 ? 0 : 1);
        }
    }
}
