using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.CameraSystem
{
    /// <summary>Live world-space instrument cluster and steering-wheel shift lights.</summary>
    public sealed class CockpitGauges : System.IDisposable
    {
        public GameObject Root { get; private set; }

        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Renderer> shiftRenderers = new List<Renderer>();
        private readonly List<Mesh> shiftMeshes = new List<Mesh>();
        private readonly MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();
        private TextMesh speedText;
        private TextMesh gearText;
        private Mesh rpmMesh;
        private Color[] rpmColors;
        private bool disposed;

        public static CockpitGauges Create(Transform clusterAnchor, Transform shiftLightParent, CockpitTextures textures)
        {
            CockpitGauges gauges = new CockpitGauges();
            gauges.Root = new GameObject("CockpitGauges");
            gauges.Root.transform.SetParent(clusterAnchor, false);
            gauges.speedText = CreateText("Speed_KMH", gauges.Root.transform, new Vector3(-0.075f, 0.005f, -0.012f), 72, 0.0013f, new Color(0.2f, 0.9f, 1f));
            gauges.gearText = CreateText("Gear", gauges.Root.transform, new Vector3(0.19f, -0.005f, -0.012f), 64, 0.0012f, new Color(1f, 0.3f, 0.72f));
            gauges.BuildRpmBar(textures);
            gauges.BuildShiftLights(shiftLightParent, textures);
            return gauges;
        }

        private static TextMesh CreateText(string name, Transform parent, Vector3 position, int fontSize, float characterSize, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            TextMesh text = obj.AddComponent<TextMesh>();
            text.text = "0";
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = fontSize;
            text.characterSize = characterSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            try
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (font != null) text.font = font;
            }
            catch (System.Exception) { /* TextMesh can use the project default font. */ }
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return text;
        }

        private void BuildRpmBar(CockpitTextures textures)
        {
            const int segments = 20;
            const float width = 0.32f;
            const float height = 0.018f;
            const float gap = 0.003f;
            float segmentWidth = (width - gap * (segments - 1)) / segments;
            List<Vector3> vertices = new List<Vector3>(segments * 4);
            List<Vector2> uv = new List<Vector2>(segments * 4);
            List<int> triangles = new List<int>(segments * 6);
            rpmColors = new Color[segments * 4];
            for (int i = 0; i < segments; i++)
            {
                float x = -width * 0.5f + i * (segmentWidth + gap);
                int start = vertices.Count;
                vertices.Add(new Vector3(x, 0f, 0f));
                vertices.Add(new Vector3(x + segmentWidth, 0f, 0f));
                vertices.Add(new Vector3(x + segmentWidth, height, 0f));
                vertices.Add(new Vector3(x, height, 0f));
                uv.Add(new Vector2(0,0)); uv.Add(new Vector2(1,0)); uv.Add(new Vector2(1,1)); uv.Add(new Vector2(0,1));
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
                for (int j = 0; j < 4; j++) rpmColors[start + j] = new Color(0.02f, 0.035f, 0.045f, 1f);
            }
            rpmMesh = new Mesh { name = "MR_RPM_20_Quad" };
            rpmMesh.SetVertices(vertices);
            rpmMesh.SetUVs(0, uv);
            rpmMesh.SetTriangles(triangles, 0);
            rpmMesh.colors = rpmColors;
            rpmMesh.RecalculateBounds();
            meshes.Add(rpmMesh);

            GameObject obj = new GameObject("RPM_Bar_20_VertexColorQuads");
            obj.transform.SetParent(Root.transform, false);
            obj.transform.localPosition = new Vector3(-0.025f, -0.105f, -0.012f);
            MeshFilter filter = obj.AddComponent<MeshFilter>();
            filter.sharedMesh = rpmMesh;
            MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = textures.CreateVertexColorMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildShiftLights(Transform parent, CockpitTextures textures)
        {
            Material material = textures.CreateUnlit(Color.white);
            for (int i = 0; i < 10; i++)
            {
                Mesh mesh = CockpitMesh.CreateQuad(0.018f, 0.012f);
                shiftMeshes.Add(mesh);
                Renderer renderer = CockpitMesh.CreateObject("Shift_LED_" + i, mesh, material, parent);
                renderer.transform.localPosition = new Vector3((i - 4.5f) * 0.024f, 0f, -0.012f);
                renderer.transform.localRotation = Quaternion.identity;
                shiftRenderers.Add(renderer);
            }
        }

        public void Tick(float speedKmh, int gear, float rpm01, bool nitroActive, float dt)
        {
            if (disposed) return;
            speedText.text = Mathf.RoundToInt(Mathf.Max(0f, speedKmh)).ToString("000");
            gearText.text = gear < 0 ? "R" : gear == 0 ? "N" : gear.ToString();
            float rpm = Mathf.Clamp01(rpm01);
            for (int i = 0; i < 20; i++)
            {
                bool active = (i + 1) / 20f <= rpm;
                float t = i / 19f;
                Color color = active
                    ? Color.Lerp(new Color(0.02f, 0.75f, 0.9f), new Color(0.9f, 0.03f, 0.35f), t)
                    : new Color(0.015f, 0.025f, 0.035f);
                if (active && rpm > 0.88f && i >= 16) color = new Color(1f, 0.12f, 0.04f);
                for (int j = 0; j < 4; j++) rpmColors[i * 4 + j] = color;
            }
            rpmMesh.colors = rpmColors;

            for (int i = 0; i < shiftRenderers.Count; i++)
            {
                float threshold = 0.62f + i * 0.035f;
                bool active = rpm >= threshold;
                Color color = i < 6 ? new Color(0.02f, 0.8f, 0.9f) : i < 8 ? new Color(0.95f, 0.55f, 0.03f) : new Color(1f, 0.04f, 0.12f);
                if (!active) color *= 0.08f;
                // Emission is intentionally below the 1.1 racing bloom threshold.
                propertyBlock.Clear();
                propertyBlock.SetColor("_BaseColor", color);
                propertyBlock.SetColor("_Color", color);
                propertyBlock.SetColor("_EmissionColor", color * 0.6f);
                shiftRenderers[i].SetPropertyBlock(propertyBlock);
            }
        }

        public bool OwnsRenderer(Renderer renderer)
        {
            if (renderer == null) return false;
            if (Root != null && renderer.transform.IsChildOf(Root.transform)) return true;
            return shiftRenderers.Contains(renderer);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            for (int i = 0; i < shiftRenderers.Count; i++)
                if (shiftRenderers[i] != null) DestroyObject(shiftRenderers[i].gameObject);
            for (int i = 0; i < shiftMeshes.Count; i++) if (shiftMeshes[i] != null) DestroyObject(shiftMeshes[i]);
            for (int i = 0; i < meshes.Count; i++) if (meshes[i] != null) DestroyObject(meshes[i]);
            if (Root != null) DestroyObject(Root);
            shiftRenderers.Clear();
            shiftMeshes.Clear();
            meshes.Clear();
        }

        private static void DestroyObject(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
