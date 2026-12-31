using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.CameraSystem
{
    /// <summary>
    /// Builds the cockpit under the player car. Resources.Load is attempted first;
    /// a missing/unimported GLB deliberately falls back to procedural meshes.
    /// </summary>
    public sealed class CockpitBuilder : IDisposable
    {
        public GameObject Root { get; private set; }
        public Transform SteeringWheel { get; private set; }
        public Transform GripL { get; private set; }
        public Transform GripR { get; private set; }
        public Transform EyeAnchor { get; private set; }
        public Transform ClusterAnchor { get; private set; }
        public Transform ShiftLightParent { get; private set; }
        public CockpitGauges Gauges { get; private set; }
        public Vector3 SteeringCenterLocal = new Vector3(-0.36f, 0.88f, 0.10f);
        public Vector3 EyeLocal = new Vector3(-0.36f, 1.05f, -0.02f);

        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Renderer> lightRenderers = new List<Renderer>();
        private readonly List<Color> lightBaseColors = new List<Color>();
        private readonly MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();
        private Transform car;
        private Camera mainCamera;
        private CockpitTextures textures;
        private object carLook;
        private CameraRig.QualityTier tier;
        private Material paintMaterial;
        private Renderer hoodRenderer;
        private Light cabinLight;
        private Camera mirrorCamera;
        private RenderTexture mirrorTexture;
        private Renderer mirrorRenderer;
        private float nextMirrorTime;
        private float lightSweep = 0.5f;
        private bool disposed;
        private bool importedInterior;

        public static CockpitBuilder Create(
            Transform car,
            Camera camera,
            CockpitTextures textures,
            object carLook,
            CameraRig.QualityTier tier)
        {
            CockpitBuilder builder = new CockpitBuilder
            {
                car = car,
                mainCamera = camera,
                textures = textures,
                carLook = carLook,
                tier = tier
            };
            builder.Build();
            return builder;
        }

        private void Build()
        {
            Root = new GameObject("MR_Cockpit_Procedural");
            Root.transform.SetParent(car, false);
            Root.layer = 8;

            GameObject imported = Resources.Load<GameObject>("Models/Cockpit/Interior_Coupe");
            if (imported != null)
            {
                GameObject instance = UnityEngine.Object.Instantiate(imported, Root.transform);
                instance.name = "Interior_Coupe";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                importedInterior = true;
                SetLayerRecursively(instance, 8);
                SteeringWheel = FindDeep(instance.transform, "SteeringWheel");
                GripL = FindDeep(instance.transform, "Grip_L");
                GripR = FindDeep(instance.transform, "Grip_R");
                EyeAnchor = FindDeep(instance.transform, "Eye");
                ClusterAnchor = FindDeep(instance.transform, "Cluster");
                ShiftLightParent = FindDeep(instance.transform, "ShiftLights");
            }

            if (!importedInterior) BuildProceduralInterior();
            EnsureAnchors();
            CreateCabinLight();
            CreateMirror();
            RefreshLightRenderers();
            Gauges = CockpitGauges.Create(ClusterAnchor, ShiftLightParent, textures);
            RefreshLightRenderers();
        }

        private void BuildProceduralInterior()
        {
            Material leather = textures.CreateLit(textures.LeatherAlbedo, textures.LeatherNormal, Color.white, 0f, 0.45f, Color.black);
            Material carbon = textures.CreateLit(textures.CarbonAlbedo, textures.CarbonNormal, Color.white, 0.15f, 0.7f, Color.black);
            Material alcantara = textures.CreateLit(textures.GloveAlbedo, textures.GloveNormal, new Color(0.35f, 0.38f, 0.42f), 0f, 0.25f, Color.black);
            Material chrome = textures.CreateLit(null, null, new Color(0.32f, 0.38f, 0.43f), 0.85f, 0.8f, Color.black);
            Material cyan = textures.CreateUnlit(new Color(0.0f, 0.42f, 0.52f, 1f));
            Material magenta = textures.CreateUnlit(new Color(0.48f, 0.015f, 0.25f, 1f));
            Material logo = textures.CreateUnlit(Color.white, textures.LogoAtlas, true);
            paintMaterial = FindPaintMaterial(carLook);
            if (paintMaterial == null)
                paintMaterial = textures.CreateLit(null, null, new Color(0.12f, 0.18f, 0.25f), 0.5f, 0.58f, Color.black);

            hoodRenderer = CockpitMesh.CreateObject("Hood_Paint", CockpitMesh.CreateBox(new Vector3(1.25f, 0.12f, 0.95f)), paintMaterial, Root.transform);
            hoodRenderer.transform.localPosition = new Vector3(0f, 0.52f, 1.02f);
            RegisterMesh(hoodRenderer);

            Renderer dashboard = CockpitMesh.CreateObject("Dashboard_Leather", CockpitMesh.CreateDashboardLoft(1.4f, 0.36f, 0.23f), leather, Root.transform);
            dashboard.transform.localPosition = new Vector3(0f, 0.72f, 0.43f);
            RegisterMesh(dashboard);

            Renderer centerPanel = CockpitMesh.CreateObject("Dashboard_Carbon", CockpitMesh.CreateBox(new Vector3(0.68f, 0.025f, 0.25f)), carbon, Root.transform);
            centerPanel.transform.localPosition = new Vector3(0f, 0.83f, 0.36f);
            RegisterMesh(centerPanel);

            Renderer binnacle = CockpitMesh.CreateObject("Instrument_Binnacle", CockpitMesh.CreateBox(new Vector3(0.58f, 0.22f, 0.16f)), carbon, Root.transform);
            binnacle.transform.localPosition = new Vector3(-0.36f, 0.96f, 0.33f);
            RegisterMesh(binnacle);

            CreateVent("Vent_L", new Vector3(-0.63f, 0.84f, 0.29f), chrome);
            CreateVent("Vent_R", new Vector3(0.63f, 0.84f, 0.29f), chrome);

            CreatePillar("A_Pillar_L", new Vector3(-0.73f, 1.08f, 0.49f), new Vector3(0.075f, 0.78f, 0.09f), -13f, carbon);
            CreatePillar("A_Pillar_R", new Vector3(0.73f, 1.08f, 0.49f), new Vector3(0.075f, 0.78f, 0.09f), 13f, carbon);
            Renderer header = CockpitMesh.CreateObject("Roof_Header", CockpitMesh.CreateBox(new Vector3(1.45f, 0.08f, 0.11f)), carbon, Root.transform);
            header.transform.localPosition = new Vector3(0f, 1.46f, 0.49f);
            RegisterMesh(header);

            SteeringWheel = new GameObject("SteeringWheel").transform;
            SteeringWheel.SetParent(Root.transform, false);
            SteeringWheel.localPosition = SteeringCenterLocal;
            SteeringWheel.localRotation = Quaternion.identity;

            Renderer rim = CockpitMesh.CreateObject("Steering_Rim_DShape", CockpitMesh.CreateTorus(0.17f, 0.017f, 40, 12, true), alcantara, SteeringWheel);
            RegisterMesh(rim);
            Renderer strip = CockpitMesh.CreateObject("Steering_12_Cyan", CockpitMesh.CreateBox(new Vector3(0.035f, 0.025f, 0.014f)), cyan, SteeringWheel);
            strip.transform.localPosition = new Vector3(0f, 0.17f, -0.018f);
            RegisterMesh(strip);

            float[] spokeAngles = { 90f, 210f, 330f };
            for (int i = 0; i < spokeAngles.Length; i++)
            {
                float angle = spokeAngles[i];
                float radians = angle * Mathf.Deg2Rad;
                Renderer spoke = CockpitMesh.CreateObject("Steering_Spoke_" + i, CockpitMesh.CreateBox(new Vector3(0.032f, 0.15f, 0.024f)), carbon, SteeringWheel);
                spoke.transform.localPosition = new Vector3(Mathf.Cos(radians) * 0.075f, Mathf.Sin(radians) * 0.075f, 0f);
                spoke.transform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
                RegisterMesh(spoke);
            }

            Renderer hub = CockpitMesh.CreateObject("Steering_Hub", CockpitMesh.CreateCylinder(0.06f, 0.04f, 24), carbon, SteeringWheel);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            RegisterMesh(hub);
            Renderer hubLogo = CockpitMesh.CreateObject("Steering_OriginalLogo", CockpitMesh.CreateQuad(0.075f, 0.075f), logo, SteeringWheel);
            hubLogo.transform.localPosition = new Vector3(0f, 0f, -0.026f);
            RegisterMesh(hubLogo);

            Renderer paddleL = CockpitMesh.CreateObject("Paddle_L", CockpitMesh.CreateBox(new Vector3(0.035f, 0.15f, 0.018f)), chrome, SteeringWheel);
            paddleL.transform.localPosition = new Vector3(-0.105f, 0f, 0.025f);
            RegisterMesh(paddleL);
            Renderer paddleR = CockpitMesh.CreateObject("Paddle_R", CockpitMesh.CreateBox(new Vector3(0.035f, 0.15f, 0.018f)), chrome, SteeringWheel);
            paddleR.transform.localPosition = new Vector3(0.105f, 0f, 0.025f);
            RegisterMesh(paddleR);

            GripL = new GameObject("GripL").transform;
            GripL.SetParent(Root.transform, false);
            GripR = new GameObject("GripR").transform;
            GripR.SetParent(Root.transform, false);

            ShiftLightParent = new GameObject("ShiftLights").transform;
            ShiftLightParent.SetParent(SteeringWheel, false);
            ShiftLightParent.localPosition = new Vector3(0f, 0.235f, -0.012f);

            Renderer dust = CockpitMesh.CreateObject("Windshield_Dust", CockpitMesh.CreateQuad(1.32f, 0.64f), textures.CreateUnlit(new Color(1f, 1f, 1f, 0.06f), textures.Dust, true), Root.transform);
            dust.transform.localPosition = new Vector3(0f, 1.08f, 0.66f);
            dust.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            RegisterMesh(dust);
        }

        private void CreateVent(string name, Vector3 position, Material chrome)
        {
            Renderer vent = CockpitMesh.CreateObject(name, CockpitMesh.CreateTorus(0.052f, 0.006f, 20, 6, false), chrome, Root.transform);
            vent.transform.localPosition = position;
            RegisterMesh(vent);
            Renderer slat = CockpitMesh.CreateObject(name + "_Slat", CockpitMesh.CreateBox(new Vector3(0.07f, 0.008f, 0.008f)), chrome, Root.transform);
            slat.transform.localPosition = position + new Vector3(0f, 0f, -0.008f);
            RegisterMesh(slat);
        }

        private void CreatePillar(string name, Vector3 position, Vector3 size, float roll, Material material)
        {
            Renderer pillar = CockpitMesh.CreateObject(name, CockpitMesh.CreateBox(size), material, Root.transform);
            pillar.transform.localPosition = position;
            pillar.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            RegisterMesh(pillar);
        }

        private void EnsureAnchors()
        {
            if (SteeringWheel == null)
            {
                SteeringWheel = new GameObject("SteeringWheel").transform;
                SteeringWheel.SetParent(Root.transform, false);
                SteeringWheel.localPosition = SteeringCenterLocal;
            }
            if (EyeAnchor == null)
            {
                EyeAnchor = new GameObject("Eye").transform;
                EyeAnchor.SetParent(Root.transform, false);
                EyeAnchor.localPosition = EyeLocal;
            }
            if (ClusterAnchor == null)
            {
                ClusterAnchor = new GameObject("Cluster").transform;
                ClusterAnchor.SetParent(Root.transform, false);
                ClusterAnchor.localPosition = new Vector3(-0.36f, 1.05f, 0.30f);
                ClusterAnchor.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            if (ShiftLightParent == null)
            {
                ShiftLightParent = new GameObject("ShiftLights").transform;
                ShiftLightParent.SetParent(SteeringWheel, false);
                ShiftLightParent.localPosition = new Vector3(0f, 0.235f, -0.012f);
            }
            if (GripL == null)
            {
                GripL = new GameObject("GripL").transform;
                GripL.SetParent(Root.transform, false);
            }
            if (GripR == null)
            {
                GripR = new GameObject("GripR").transform;
                GripR.SetParent(Root.transform, false);
            }
            SetLayerRecursively(Root, 8);
        }

        private void CreateCabinLight()
        {
            if (tier == CameraRig.QualityTier.Low) return;
            GameObject lightObject = new GameObject("Cockpit_Point_NoShadow");
            lightObject.transform.SetParent(Root.transform, false);
            lightObject.transform.localPosition = new Vector3(-0.36f, 1.12f, 0.05f);
            cabinLight = lightObject.AddComponent<Light>();
            cabinLight.type = LightType.Point;
            cabinLight.range = 1.2f;
            cabinLight.shadows = LightShadows.None;
            cabinLight.color = new Color(0.35f, 0.7f, 0.85f);
            cabinLight.cullingMask = 1 << 8;
            cabinLight.intensity = 0.5f;
        }

        private void CreateMirror()
        {
            Material mirrorMaterial = textures.CreateUnlit(new Color(0.025f, 0.035f, 0.05f, 1f));
            mirrorRenderer = CockpitMesh.CreateObject("Rearview_Mirror", CockpitMesh.CreateQuad(0.28f, 0.085f), mirrorMaterial, Root.transform);
            mirrorRenderer.transform.localPosition = new Vector3(0f, 1.32f, 0.31f);
            mirrorRenderer.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            RegisterMesh(mirrorRenderer);

            // High tier is the deliberate exception to the no-second-camera rule.
            // It is a tiny, 15 Hz rearview render; Low/Mid never allocate it.
            if (tier != CameraRig.QualityTier.High) return;
            mirrorTexture = new RenderTexture(256, 96, 16, RenderTextureFormat.ARGB32);
            mirrorTexture.name = "MR_Rearview_256x96";
            mirrorTexture.Create();
            mirrorMaterial.SetTexture("_BaseMap", mirrorTexture);
            mirrorMaterial.SetTexture("_MainTex", mirrorTexture);

            GameObject cameraObject = new GameObject("Rearview_MirrorCamera_HighOnly");
            cameraObject.transform.SetParent(Root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.32f, 0.31f);
            cameraObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            mirrorCamera = cameraObject.AddComponent<Camera>();
            mirrorCamera.targetTexture = mirrorTexture;
            mirrorCamera.enabled = false;
            mirrorCamera.fieldOfView = 32f;
            mirrorCamera.nearClipPlane = 0.05f;
            mirrorCamera.farClipPlane = 120f;
            mirrorCamera.cullingMask = ~(1 << 8);
            mirrorCamera.allowHDR = false;
            mirrorCamera.allowMSAA = false;
            mirrorCamera.useOcclusionCulling = false;
        }

        public void SetSteering(float degrees, float slipAngle, bool drifting)
        {
            if (SteeringWheel != null) SteeringWheel.localRotation = Quaternion.AngleAxis(degrees, Vector3.forward);
            float slide = Mathf.Clamp(degrees + (drifting ? -slipAngle * 0.7f : 0f), -100f, 100f);
            float leftSlide = drifting ? Mathf.Clamp(slide - 18f, -100f, 100f) : slide;
            float rightSlide = drifting ? Mathf.Clamp(slide + 22f, -100f, 100f) : slide;
            SetGrip(GripL, 180f + leftSlide);
            SetGrip(GripR, rightSlide);
        }

        private void SetGrip(Transform grip, float angle)
        {
            if (grip == null) return;
            float radians = angle * Mathf.Deg2Rad;
            Vector3 local = SteeringCenterLocal + new Vector3(Mathf.Cos(radians) * 0.17f, Mathf.Sin(radians) * 0.17f, -0.035f);
            grip.position = Root.transform.TransformPoint(local);
            grip.rotation = Root.transform.rotation * Quaternion.Euler(0f, 0f, angle);
        }

        public void SetLightSweep(float sweep)
        {
            lightSweep = Mathf.Clamp01(sweep);
            float multiplier = Mathf.Lerp(0.72f, 1f, lightSweep);
            for (int i = 0; i < lightRenderers.Count; i++)
            {
                Renderer renderer = lightRenderers[i];
                if (renderer == null) continue;
                if (Gauges != null && Gauges.OwnsRenderer(renderer)) continue;
                Color color = lightBaseColors[i] * multiplier;
                color.a = lightBaseColors[i].a;
                propertyBlock.Clear();
                propertyBlock.SetColor("_BaseColor", color);
                propertyBlock.SetColor("_Color", color);
                renderer.SetPropertyBlock(propertyBlock);
            }
            if (cabinLight != null) cabinLight.intensity = Mathf.Lerp(0.15f, 0.65f, lightSweep);
        }

        public void Tick(float dt)
        {
            if (mirrorCamera == null || !Root.activeSelf || Time.unscaledTime < nextMirrorTime) return;
            nextMirrorTime = Time.unscaledTime + 1f / 15f;
            mirrorCamera.Render();
        }

        public void SetVisible(bool visible)
        {
            if (Root != null && Root.activeSelf != visible) Root.SetActive(visible);
        }

        public void SetPaint(Color color)
        {
            if (paintMaterial == null) return;
            paintMaterial.SetColor("_BaseColor", color);
            paintMaterial.SetColor("_Color", color);
            for (int i = 0; i < lightRenderers.Count; i++)
                if (lightRenderers[i] == hoodRenderer) lightBaseColors[i] = color;
        }

        private void RefreshLightRenderers()
        {
            lightRenderers.Clear();
            lightBaseColors.Clear();
            Renderer[] renderers = Root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                Material material = renderer.sharedMaterial;
                Color color = Color.white;
                if (material != null && material.HasProperty("_BaseColor")) color = material.GetColor("_BaseColor");
                else if (material != null && material.HasProperty("_Color")) color = material.GetColor("_Color");
                lightRenderers.Add(renderer);
                lightBaseColors.Add(color);
            }
        }

        private void RegisterMesh(Renderer renderer)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null && !meshes.Contains(filter.sharedMesh)) meshes.Add(filter.sharedMesh);
        }

        private static Material FindPaintMaterial(object look)
        {
            if (look == null) return null;
            Type type = look.GetType();
            string[] names = { "PaintMaterial", "BodyMaterial", "CarPaint", "Paint", "Material" };
            for (int i = 0; i < names.Length; i++)
            {
                MemberInfo member = (MemberInfo)type.GetField(names[i], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                    ?? type.GetProperty(names[i], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object value = null;
                if (member is FieldInfo field) value = field.GetValue(look);
                else if (member is PropertyInfo property && property.CanRead) value = property.GetValue(look, null);
                if (value is Material material) return material;
            }
            return null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void SetLayerRecursively(GameObject objectToSet, int layer)
        {
            objectToSet.layer = layer;
            for (int i = 0; i < objectToSet.transform.childCount; i++)
                SetLayerRecursively(objectToSet.transform.GetChild(i).gameObject, layer);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (Gauges != null)
            {
                Gauges.Dispose();
                Gauges = null;
            }
            if (mirrorTexture != null)
            {
                mirrorTexture.Release();
                DestroyObject(mirrorTexture);
                mirrorTexture = null;
            }
            if (Root != null) DestroyObject(Root);
            for (int i = 0; i < meshes.Count; i++) if (meshes[i] != null) DestroyObject(meshes[i]);
            meshes.Clear();
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }

    /// <summary>Small mesh primitives shared by the procedural cockpit and gauges.</summary>
    internal static class CockpitMesh
    {
        public static Mesh CreateBox(Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3[] vertices =
            {
                new Vector3(-h.x,-h.y,-h.z), new Vector3(h.x,-h.y,-h.z), new Vector3(h.x,h.y,-h.z), new Vector3(-h.x,h.y,-h.z),
                new Vector3(h.x,-h.y,h.z), new Vector3(-h.x,-h.y,h.z), new Vector3(-h.x,h.y,h.z), new Vector3(h.x,h.y,h.z),
                new Vector3(-h.x,-h.y,h.z), new Vector3(-h.x,-h.y,-h.z), new Vector3(-h.x,h.y,-h.z), new Vector3(-h.x,h.y,h.z),
                new Vector3(h.x,-h.y,-h.z), new Vector3(h.x,-h.y,h.z), new Vector3(h.x,h.y,h.z), new Vector3(h.x,h.y,-h.z),
                new Vector3(-h.x,h.y,-h.z), new Vector3(h.x,h.y,-h.z), new Vector3(h.x,h.y,h.z), new Vector3(-h.x,h.y,h.z),
                new Vector3(-h.x,-h.y,h.z), new Vector3(h.x,-h.y,h.z), new Vector3(h.x,-h.y,-h.z), new Vector3(-h.x,-h.y,-h.z)
            };
            Vector3[] normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            List<Vector3> expandedNormals = new List<Vector3>();
            for (int i = 0; i < 6; i++) for (int j = 0; j < 4; j++) expandedNormals.Add(normals[i]);
            List<Vector2> uv = new List<Vector2>();
            for (int i = 0; i < 6; i++)
            {
                uv.Add(new Vector2(0,0)); uv.Add(new Vector2(1,0)); uv.Add(new Vector2(1,1)); uv.Add(new Vector2(0,1));
            }
            List<int> triangles = new List<int>();
            for (int face = 0; face < 6; face++)
            {
                int start = face * 4;
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }
            Mesh mesh = new Mesh();
            mesh.vertices = vertices;
            mesh.normals = expandedNormals.ToArray();
            mesh.uv = uv.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateQuad(float width, float height)
        {
            Mesh mesh = new Mesh();
            mesh.vertices = new[]
            {
                new Vector3(-width * 0.5f, -height * 0.5f, 0f),
                new Vector3(width * 0.5f, -height * 0.5f, 0f),
                new Vector3(width * 0.5f, height * 0.5f, 0f),
                new Vector3(-width * 0.5f, height * 0.5f, 0f)
            };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.uv = new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCylinder(float radius, float depth, int segments)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int y = 0; y <= 1; y++)
            for (int i = 0; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                Vector3 n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(new Vector3(n.x * radius, (y - 0.5f) * depth, n.z * radius));
                normals.Add(n);
                uv.Add(new Vector2((float)i / segments, y));
            }
            for (int i = 0; i < segments; i++)
            {
                triangles.Add(i); triangles.Add(i + segments + 1); triangles.Add(i + 1);
                triangles.Add(i + 1); triangles.Add(i + segments + 1); triangles.Add(i + segments + 2);
            }
            int bottom = vertices.Count;
            vertices.Add(new Vector3(0f, -depth * 0.5f, 0f)); normals.Add(Vector3.down); uv.Add(new Vector2(0.5f,0.5f));
            int top = vertices.Count;
            vertices.Add(new Vector3(0f, depth * 0.5f, 0f)); normals.Add(Vector3.up); uv.Add(new Vector2(0.5f,0.5f));
            for (int i = 0; i < segments; i++)
            {
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                int b0 = vertices.Count; vertices.Add(new Vector3(Mathf.Cos(a0) * radius, -depth * 0.5f, Mathf.Sin(a0) * radius)); normals.Add(Vector3.down); uv.Add(Vector2.zero);
                int b1 = vertices.Count; vertices.Add(new Vector3(Mathf.Cos(a1) * radius, -depth * 0.5f, Mathf.Sin(a1) * radius)); normals.Add(Vector3.down); uv.Add(Vector2.one);
                triangles.Add(bottom); triangles.Add(b1); triangles.Add(b0);
                int t0 = vertices.Count; vertices.Add(new Vector3(Mathf.Cos(a0) * radius, depth * 0.5f, Mathf.Sin(a0) * radius)); normals.Add(Vector3.up); uv.Add(Vector2.zero);
                int t1 = vertices.Count; vertices.Add(new Vector3(Mathf.Cos(a1) * radius, depth * 0.5f, Mathf.Sin(a1) * radius)); normals.Add(Vector3.up); uv.Add(Vector2.one);
                triangles.Add(top); triangles.Add(t0); triangles.Add(t1);
            }
            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateTorus(float majorRadius, float minorRadius, int majorSegments, int minorSegments, bool flatBottom)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int i = 0; i <= majorSegments; i++)
            {
                float a = (float)i / majorSegments * Mathf.PI * 2f;
                Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 center = radial * majorRadius;
                if (flatBottom && center.y < -0.06f) center.y = -0.06f + (center.y + 0.06f) * 0.35f;
                for (int j = 0; j <= minorSegments; j++)
                {
                    float b = (float)j / minorSegments * Mathf.PI * 2f;
                    Vector3 n = new Vector3(radial.x * Mathf.Cos(b), radial.y * Mathf.Cos(b), Mathf.Sin(b));
                    vertices.Add(center + n * minorRadius);
                    normals.Add(n);
                    uv.Add(new Vector2((float)i / majorSegments, (float)j / minorSegments));
                }
            }
            for (int i = 0; i < majorSegments; i++)
            for (int j = 0; j < minorSegments; j++)
            {
                int a = i * (minorSegments + 1) + j;
                int b = a + minorSegments + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            }
            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateDashboardLoft(float width, float depth, float height)
        {
            Vector2[] profile =
            {
                new Vector2(-width * 0.5f, 0f), new Vector2(-width * 0.5f + 0.04f, height * 0.72f),
                new Vector2(-width * 0.5f + 0.13f, height), new Vector2(width * 0.5f - 0.13f, height),
                new Vector2(width * 0.5f - 0.04f, height * 0.72f), new Vector2(width * 0.5f, 0f),
                new Vector2(width * 0.5f, -0.025f), new Vector2(-width * 0.5f, -0.025f)
            };
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int z = 0; z < 2; z++)
            for (int i = 0; i < profile.Length; i++)
            {
                vertices.Add(new Vector3(profile[i].x, profile[i].y, (z - 0.5f) * depth));
                uv.Add(new Vector2((float)i / profile.Length, z));
            }
            for (int i = 0; i < profile.Length; i++)
            {
                int next = (i + 1) % profile.Length;
                triangles.Add(i); triangles.Add(next); triangles.Add(profile.Length + i);
                triangles.Add(next); triangles.Add(profile.Length + next); triangles.Add(profile.Length + i);
            }
            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        public static Renderer CreateObject(string name, Mesh mesh, Material material, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            MeshFilter filter = obj.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
