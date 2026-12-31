// ShadowTiers + CarContactShadow (catatan v031 §2).
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace MidnightRush
{
    public static class ShadowTiers
    {
        public static void Apply(int tier) // 0 Low 1 Mid 2 High
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.mainLightShadowmapResolution = tier == 0 ? 1024 : 2048;
                urp.shadowCascadeCount = 1; // v0.4.0: asset dibangun 1 cascade, varian cascade ter-strip di Android
                urp.shadowDistance = tier == 0 ? 45f : tier == 1 ? 70f : 110f;
                urp.shadowDepthBias = tier == 0 ? 1.2f : tier == 1 ? 1.0f : 0.8f;
                urp.shadowNormalBias = tier == 0 ? 0.9f : tier == 1 ? 0.6f : 0.5f;
            }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.shadows = LightShadows.Soft; l.shadowStrength = 0.55f; l.shadowNearPlane = 0.2f; }
            Debug.Log($"[MR_SHADOW] tier={tier} dist={(urp!=null?urp.shadowDistance:0)} cascade={(urp!=null?urp.shadowCascadeCount:0)} res={(urp!=null?urp.mainLightShadowmapResolution:0)}");
        }
    }
    public static class CarContactShadow
    {
        // Day 2: bayangan kolong prosedural (shader di Resources, tidak ter-strip), ukuran ikut model.
        public static void Attach(GameObject car, float strength = 0.82f)
        {
            var rig = car.GetComponent<CarRig>();
            var size = rig != null && rig.Bounds.size.x > 0.5f ? rig.Bounds.size : new Vector3(2f, 1.3f, 4.4f);
            var existing = car.transform.Find("ContactShadow");
            if (existing != null)
            {
                existing.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Strength", strength);
                return;
            }
            var sh = Resources.Load<Shader>("MRShaders/MRBlobShadow");
            if (sh == null) { Debug.LogWarning("[MR_SHADOW] MRBlobShadow tidak ada"); return; }

            Vector3 sc = car.transform.localScale;
            float wx = size.x * sc.x, wz = size.z * sc.z;
            var mat = new Material(sh) { name = "MR_ContactShadow" };
            mat.SetFloat("_Strength", strength);
            mat.SetVector("_Size", new Vector4(wx * 1.40f, wz * 1.20f, 0f, 0f));
            mat.SetVector("_Car", new Vector4(wx * 0.5f, wz * 0.5f, 0f, 0f));

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "ContactShadow"; Object.Destroy(go.GetComponent<Collider>());
            go.layer = car.layer;
            go.transform.SetParent(car.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            go.transform.localScale = new Vector3(size.x * 1.40f, size.z * 1.20f, 1f);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }
}
