// Midnight Rush - CarReflectionProbe.cs
// Cat metalik TANPA refleksi lingkungan akan tampak hitam/datar. Probe ini mengikuti mobil
// pemain dan merender kota neon ke cubemap (time-sliced, murah).
// Pakai: CarReflectionProbe.Create(playerCar.transform, carLayer: 8);
// Mobil pemain + AI taruh di layer 8 agar mobil tidak memantulkan dirinya sendiri.
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public class CarReflectionProbe : MonoBehaviour
    {
        public Transform Target;
        public int IntervalFrames = 4;   // 0 = render sekali saja (tier Low)
        ReflectionProbe probe;
        int renderId = -1, frame;

        public static CarReflectionProbe Create(Transform target, int carLayer = -1)
        {
            var go = new GameObject("CarReflectionProbe");
            var c = go.AddComponent<CarReflectionProbe>();
            c.Target = target;
            var p = c.probe = go.AddComponent<ReflectionProbe>();
            var tier = GraphicsSetup.Tier;
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            p.timeSlicingMode = tier == GfxTier.Low ? ReflectionProbeTimeSlicingMode.AllFacesAtOnce
                                                    : ReflectionProbeTimeSlicingMode.IndividualFaces;
            p.resolution = tier == GfxTier.High ? 128 : 64;
            p.hdr = true;
            p.size = new Vector3(2000f, 400f, 2000f);  // menaungi seluruh trek
            p.boxProjection = false;
            p.importance = 10;
            p.nearClipPlane = 0.6f;
            p.farClipPlane = 350f;
            p.shadowDistance = 0f;
            p.clearFlags = ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = new Color(0.03f, 0.045f, 0.09f);
            p.cullingMask = carLayer >= 0 ? ~(1 << carLayer) : ~0;
            c.IntervalFrames = tier == GfxTier.High ? 2 : tier == GfxTier.Mid ? 6 : 0;
            if (target != null) go.transform.position = target.position + Vector3.up;
            return c;
        }

        void Start() => RenderNow();

        void LateUpdate()
        {
            if (Target != null) transform.position = Target.position + Vector3.up * 1.0f;
            if (IntervalFrames <= 0 || ++frame < IntervalFrames) return;
            if (renderId == -1 || probe.IsFinishedRendering(renderId)) { RenderNow(); frame = 0; }
        }

        public void RenderNow() => renderId = probe.RenderProbe();
    }
}
