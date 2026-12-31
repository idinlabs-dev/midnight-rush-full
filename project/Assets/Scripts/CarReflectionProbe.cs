// Midnight Rush - CarReflectionProbe.cs  v0.2.1
// Probe realtime yang mengikuti mobil pemain. Pakai: CarReflectionProbe.Create(playerCar.transform, carLayer: 8);
// v0.2.1: kenapa mobil balap tetap hitam:
//   probe memotret kota dengan background Solid Color hampir hitam, lalu MENIMPA cubemap lingkungan.
//   Hasilnya cat metalik memantulkan hitam. Sekarang:
//   - tier Low/Mid: probe dimatikan (cubemap neon GraphicsSetup.ApplyEnvironment yang dipakai: 0 biaya render).
//   - tier High: background = skybox (cubemap neon), jadi celah antar gedung tetap memantulkan langit neon,
//     intensitas 1.25, render tiap 3 frame per sisi.
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public class CarReflectionProbe : MonoBehaviour
    {
        public Transform Target;
        public int IntervalFrames = 3;
        ReflectionProbe probe;
        int renderId = -1, frame;

        public static CarReflectionProbe Create(Transform target, int carLayer = -1)
        {
            var go = new GameObject("CarReflectionProbe");
            var c = go.AddComponent<CarReflectionProbe>();
            c.Target = target;
            if (GraphicsSetup.Tier != GfxTier.High)
            {
                c.enabled = false;   // tidak ada probe: pakai cubemap lingkungan
                return c;
            }
            var p = c.probe = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            p.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            p.resolution = 128;
            p.hdr = true;
            p.size = new Vector3(2000f, 400f, 2000f);
            p.boxProjection = false;
            p.importance = 10;
            p.intensity = 1.25f;
            p.nearClipPlane = 0.6f;
            p.farClipPlane = 350f;
            p.shadowDistance = 0f;
            p.clearFlags = RenderSettings.skybox != null ? ReflectionProbeClearFlags.Skybox
                                                         : ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = new Color(0.08f, 0.07f, 0.15f);
            p.cullingMask = carLayer >= 0 ? ~(1 << carLayer) : ~0;
            if (target != null) go.transform.position = target.position + Vector3.up;
            return c;
        }

        void Start() { if (probe != null) RenderNow(); }

        void LateUpdate()
        {
            if (probe == null) return;
            if (Target != null) transform.position = Target.position + Vector3.up * 1.0f;
            if (IntervalFrames <= 0 || ++frame < IntervalFrames) return;
            if (renderId == -1 || probe.IsFinishedRendering(renderId)) { RenderNow(); frame = 0; }
        }

        public void RenderNow() { if (probe != null) renderId = probe.RenderProbe(); }
    }
}
