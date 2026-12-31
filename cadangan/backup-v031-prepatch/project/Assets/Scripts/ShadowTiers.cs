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
                urp.shadowCascadeCount = tier == 0 ? 1 : tier == 1 ? 2 : 4;
                urp.shadowDistance = tier == 0 ? 45f : tier == 1 ? 70f : 110f;
                urp.shadowDepthBias = tier == 0 ? 1.2f : tier == 1 ? 1.0f : 0.8f;
                urp.shadowNormalBias = tier == 0 ? 0.9f : tier == 1 ? 0.6f : 0.5f;
            }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.shadows = LightShadows.Soft; l.shadowStrength = 0.82f; l.shadowNearPlane = 0.2f; }
            Debug.Log($"[MR_SHADOW] tier={tier} dist={(urp!=null?urp.shadowDistance:0)} cascade={(urp!=null?urp.shadowCascadeCount:0)} res={(urp!=null?urp.mainLightShadowmapResolution:0)}");
        }
    }
    public static class CarContactShadow
    {
        static Material mat;
        public static void Attach(GameObject car)
        {
            if (car.transform.Find("ContactShadow") != null) return;
            if (mat == null)
            {
                const int S = 128; var tex = new Texture2D(S, S);
                var px = new Color32[S*S];
                for (int y=0;y<S;y++) for (int x=0;x<S;x++)
                { float dx=(x-S/2f)/(S/2f), dy=(y-S/2f)/(S/2f); float d=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));
                  px[y*S+x]=new Color(0,0,0,0.38f*d*d*d); }
                tex.SetPixels32(px); tex.Apply();
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name="MR_ContactShadow" };
                mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType","Transparent"); mat.renderQueue = 3010;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha); mat.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite",0);
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "ContactShadow"; Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(car.transform, false);
            go.transform.localPosition = new Vector3(0.1f, 0.03f, 0);
            go.transform.localRotation = Quaternion.Euler(90,0,0);
            go.transform.localScale = new Vector3(2.0f, 4.6f, 1f);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }
}
