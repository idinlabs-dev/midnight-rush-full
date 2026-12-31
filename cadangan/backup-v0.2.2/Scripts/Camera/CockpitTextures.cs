using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace MidnightRush.CameraSystem
{
    /// <summary>
    /// Runtime texture/material cache. Textures are generated once per process and
    /// reference counted so repeated race starts do not keep allocating them.
    /// All artwork is original procedural placeholder art, not a downloaded asset.
    /// </summary>
    public sealed class CockpitTextures
    {
        private static CockpitTextures shared;
        private static int references;

        private readonly List<Texture2D> ownedTextures = new List<Texture2D>();
        private readonly List<Material> ownedMaterials = new List<Material>();
        private bool released;

        private Texture2D carbonAlbedo;
        private Texture2D carbonNormal;
        private Texture2D leatherAlbedo;
        private Texture2D leatherNormal;
        private Texture2D jacketAlbedo;
        private Texture2D jacketNormal;
        private Texture2D gloveAlbedo;
        private Texture2D gloveNormal;
        private Texture2D logoAtlas;
        private Texture2D dust;

        public Texture2D CarbonAlbedo { get { return Lazy(ref carbonAlbedo, CreateCarbonAlbedo); } }
        public Texture2D CarbonNormal { get { return Lazy(ref carbonNormal, () => CreateNormal(512, CarbonHeight, 3.2f)); } }
        public Texture2D LeatherAlbedo { get { return Lazy(ref leatherAlbedo, CreateLeatherAlbedo); } }
        public Texture2D LeatherNormal { get { return Lazy(ref leatherNormal, () => CreateNormal(512, LeatherHeight, 2.4f)); } }
        public Texture2D JacketAlbedo { get { return Lazy(ref jacketAlbedo, CreateJacketAlbedo); } }
        public Texture2D JacketNormal { get { return Lazy(ref jacketNormal, () => CreateNormal(512, JacketHeight, 2.0f)); } }
        public Texture2D GloveAlbedo { get { return Lazy(ref gloveAlbedo, CreateGloveAlbedo); } }
        public Texture2D GloveNormal { get { return Lazy(ref gloveNormal, () => CreateNormal(512, GloveHeight, 2.5f)); } }
        public Texture2D LogoAtlas { get { return Lazy(ref logoAtlas, CreateLogoAtlas); } }
        public Texture2D Dust { get { return Lazy(ref dust, CreateDust); } }

        private CockpitTextures() { }

        public static CockpitTextures Acquire()
        {
            if (shared == null) shared = new CockpitTextures();
            references++;
            return shared;
        }

        public void Release()
        {
            references = Mathf.Max(0, references - 1);
            if (references != 0 || released) return;
            released = true;
            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i] != null) DestroyObject(ownedMaterials[i]);
            for (int i = 0; i < ownedTextures.Count; i++)
                if (ownedTextures[i] != null) DestroyObject(ownedTextures[i]);
            ownedMaterials.Clear();
            ownedTextures.Clear();
            shared = null;
        }

        private T Lazy<T>(ref T field, Func<T> factory) where T : class
        {
            if (field == null) field = factory();
            return field;
        }

        public Material CreateLit(
            Texture2D baseMap,
            Texture2D normalMap,
            Color baseColor,
            float metallic,
            float smoothness,
            Color emission,
            float emissionStrength = 0f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.name = "MR_Cockpit_Lit";
            material.enableInstancing = true;
            if (baseMap != null)
            {
                material.SetTexture("_BaseMap", baseMap);
                material.SetTexture("_MainTex", baseMap);
            }
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_Color", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Glossiness", smoothness);
            if (normalMap != null)
            {
                material.SetTexture("_BumpMap", normalMap);
                material.EnableKeyword("_NORMALMAP");
            }
            if (emissionStrength > 0f)
            {
                material.SetColor("_EmissionColor", emission * emissionStrength);
                material.EnableKeyword("_EMISSION");
            }
            ownedMaterials.Add(material);
            return material;
        }

        public Material CreateUnlit(Color color, Texture2D map = null, bool transparent = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material material = new Material(shader);
            material.name = "MR_Cockpit_Unlit";
            material.enableInstancing = true;
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            if (map != null)
            {
                material.SetTexture("_BaseMap", map);
                material.SetTexture("_MainTex", map);
            }
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3000;
            }
            ownedMaterials.Add(material);
            return material;
        }

        public Material CreateVertexColorMaterial()
        {
            // Particles/Unlit and Sprites/Default both consume mesh vertex colors
            // in common URP configurations. The final fallback is still usable
            // for geometry, but should be replaced by a project vertex-color shader
            // if a customized URP renderer strips vertex-color support.
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            Material material = new Material(shader);
            material.name = "MR_Cockpit_VertexColor";
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            material.enableInstancing = true;
            ownedMaterials.Add(material);
            return material;
        }

        private Texture2D NewTexture(int width, int height, string name, bool mipmaps = true)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, mipmaps, false);
            texture.name = name;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 2;
            ownedTextures.Add(texture);
            return texture;
        }

        private Texture2D CreateAlbedo(int size, string name, Func<float, float, Color> shade)
        {
            Texture2D texture = NewTexture(size, size, name);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = shade((float)x / size, (float)y / size);
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private Texture2D CreateNormal(int size, Func<float, float, float> height, float strength)
        {
            Texture2D texture = NewTexture(size, size, "MR_Normal");
            Color[] pixels = new Color[size * size];
            float step = 1f / size;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float v = (float)y / size;
                float dx = height(u + step, v) - height(u - step, v);
                float dy = height(u, v + step) - height(u, v - step);
                Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static float Hash(float x, float y)
        {
            return Mathf.Abs(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f) % 1f;
        }

        private static float Noise(float x, float y)
        {
            return Mathf.PerlinNoise(x, y);
        }

        private static float CarbonHeight(float u, float v)
        {
            float diagonal = Mathf.Sin((u + v) * Mathf.PI * 64f);
            float twill = Mathf.Sin((u - v) * Mathf.PI * 16f);
            return diagonal * 0.35f + twill * 0.2f + Noise(u * 48f, v * 48f) * 0.25f;
        }

        private Texture2D CreateCarbonAlbedo()
        {
            return CreateAlbedo(512, "MR_CarbonTwill", (u, v) =>
            {
                float weave = Mathf.Abs(Mathf.Sin((u + v) * Mathf.PI * 32f));
                float twill = Mathf.Repeat((u - v) * 16f, 1f);
                float light = Mathf.Lerp(0.018f, 0.075f, weave * 0.65f + twill * 0.2f);
                return new Color(light * 0.75f, light * 0.88f, light, 1f);
            });
        }

        private static float LeatherHeight(float u, float v)
        {
            float grain = Noise(u * 170f, v * 170f) * 0.6f + Noise(u * 42f, v * 42f) * 0.4f;
            float seam = (Mathf.Abs(u - 0.5f) < 0.008f || Mathf.Abs(v - 0.5f) < 0.008f) ? 0.3f : 0f;
            return grain + seam;
        }

        private Texture2D CreateLeatherAlbedo()
        {
            return CreateAlbedo(512, "MR_LeatherStitched", (u, v) =>
            {
                float grain = Noise(u * 120f, v * 120f);
                Color color = Color.Lerp(new Color(0.025f, 0.028f, 0.035f), new Color(0.09f, 0.075f, 0.085f), grain);
                bool seam = Mathf.Abs(u - 0.5f) < 0.009f || Mathf.Abs(v - 0.5f) < 0.009f;
                bool dash = Mathf.Repeat((u + v) * 90f, 1f) < 0.52f;
                if (seam && dash) color = new Color(0.38f, 0.42f, 0.44f, 1f);
                return color;
            });
        }

        private static float JacketHeight(float u, float v)
        {
            float ripstop = (Mathf.Sin(u * Mathf.PI * 128f) * Mathf.Sin(v * Mathf.PI * 128f)) * 0.25f;
            float seam = Mathf.Abs(u - 0.28f) < 0.006f || Mathf.Abs(u - 0.72f) < 0.006f ? 0.4f : 0f;
            return ripstop + Noise(u * 95f, v * 95f) * 0.35f + seam;
        }

        private Texture2D CreateJacketAlbedo()
        {
            return CreateAlbedo(512, "MR_RacingJacket", (u, v) =>
            {
                Color graphite = Color.Lerp(new Color(0.018f, 0.022f, 0.03f), new Color(0.055f, 0.065f, 0.08f), Noise(u * 70f, v * 70f));
                bool cyanPanel = (u < 0.28f || u > 0.72f) && v > 0.48f;
                if (cyanPanel) graphite = Color.Lerp(graphite, new Color(0.015f, 0.22f, 0.29f), 0.8f);
                bool piping = Mathf.Abs(u - 0.28f) < 0.009f || Mathf.Abs(u - 0.72f) < 0.009f;
                if (piping) graphite = new Color(0.42f, 0.025f, 0.25f, 1f);
                bool stitch = (Mathf.Abs(u - 0.28f) < 0.004f || Mathf.Abs(u - 0.72f) < 0.004f) && Mathf.Repeat(v * 70f, 1f) < 0.5f;
                if (stitch) graphite = new Color(0.38f, 0.48f, 0.5f, 1f);
                return graphite;
            });
        }

        private static float GloveHeight(float u, float v)
        {
            float suede = Noise(u * 130f, v * 130f) * 0.4f;
            float knuckle = Mathf.Abs(u - 0.5f) < 0.2f && v > 0.55f && v < 0.8f ? 0.25f : 0f;
            return suede + knuckle;
        }

        private Texture2D CreateGloveAlbedo()
        {
            return CreateAlbedo(512, "MR_GloveSuedeCarbon", (u, v) =>
            {
                Color color = Color.Lerp(new Color(0.025f, 0.03f, 0.035f), new Color(0.12f, 0.13f, 0.14f), Noise(u * 110f, v * 110f));
                if (v > 0.55f && v < 0.8f && Mathf.Abs(u - 0.5f) < 0.22f)
                    color = new Color(0.025f, 0.055f, 0.065f, 1f);
                if (Mathf.Abs(u - 0.5f) < 0.008f && Mathf.Repeat(v * 70f, 1f) < 0.55f)
                    color = new Color(0.32f, 0.4f, 0.42f, 1f);
                return color;
            });
        }

        private Texture2D CreateDust()
        {
            Texture2D texture = NewTexture(256, 256, "MR_WindshieldDust", false);
            Color32[] pixels = new Color32[256 * 256];
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float n = Hash(x * 0.17f, y * 0.23f);
                byte alpha = (byte)(n > 0.985f ? 24 : n > 0.94f ? 7 : 0);
                pixels[y * 256 + x] = new Color32(170, 190, 205, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private Texture2D CreateLogoAtlas()
        {
            const int size = 512;
            Texture2D texture = NewTexture(size, size, "MR_OriginalSponsorAtlas", false);
            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 0);

            DrawWord(pixels, size, "VOLTEX", 34, 292, 7, new Color32(35, 220, 235, 255));
            DrawWord(pixels, size, "NOCTA FUEL", 34, 190, 5, new Color32(235, 45, 175, 255));
            DrawChevron(pixels, size, 36, 84, 180, 32, new Color32(35, 220, 235, 255));
            DrawChevron(pixels, size, 260, 84, 180, 32, new Color32(235, 45, 175, 255));
            DrawCircle(pixels, size, 408, 390, 48, new Color32(35, 220, 235, 255), false);
            DrawCircle(pixels, size, 408, 390, 34, new Color32(235, 45, 175, 255), false);

            Texture2D tmpText = TryRenderSponsorText(512, 96);
            if (tmpText != null)
            {
                Color[] source = tmpText.GetPixels();
                for (int y = 0; y < 96; y++)
                for (int x = 0; x < 512; x++)
                {
                    Color s = source[y * 512 + x];
                    if (s.a < 0.01f) continue;
                    int index = (y + 390) * 512 + x;
                    if (index < 0 || index >= pixels.Length) continue;
                    Color old = pixels[index];
                    Color blended = Color.Lerp(old, s, s.a);
                    pixels[index] = blended;
                }
                DestroyObject(tmpText);
            }
            else
            {
                DrawWord(pixels, size, "MIDNIGHT RUSH RACING", 24, 420, 3, new Color32(220, 235, 240, 255));
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static void DrawWord(Color32[] pixels, int size, string word, int x, int y, int scale, Color32 color)
        {
            int cursor = x;
            for (int i = 0; i < word.Length; i++)
            {
                if (word[i] == ' ') { cursor += scale * 4; continue; }
                string[] glyph = Glyph(word[i]);
                for (int gy = 0; gy < glyph.Length; gy++)
                for (int gx = 0; gx < glyph[gy].Length; gx++)
                    if (glyph[gy][gx] == '#')
                        DrawRect(pixels, size, cursor + gx * scale, y + (6 - gy) * scale, scale, scale, color);
                cursor += scale * 6;
            }
        }

        private static string[] Glyph(char c)
        {
            switch (c)
            {
                case 'A': return new[] { "01110", "11011", "11011", "11111", "11011", "11011", "11011" };
                case 'C': return new[] { "01111", "11000", "11000", "11000", "11000", "11000", "01111" };
                case 'D': return new[] { "11110", "11011", "11011", "11011", "11011", "11011", "11110" };
                case 'E': return new[] { "11111", "11000", "11000", "11110", "11000", "11000", "11111" };
                case 'F': return new[] { "11111", "11000", "11000", "11110", "11000", "11000", "11000" };
                case 'G': return new[] { "01111", "11000", "11000", "11011", "11011", "11011", "01111" };
                case 'H': return new[] { "11011", "11011", "11011", "11111", "11011", "11011", "11011" };
                case 'I': return new[] { "111", "010", "010", "010", "010", "010", "111" };
                case 'L': return new[] { "11000", "11000", "11000", "11000", "11000", "11000", "11111" };
                case 'M': return new[] { "11011", "11111", "11111", "11011", "11011", "11011", "11011" };
                case 'N': return new[] { "11011", "11111", "11111", "11111", "11011", "11011", "11011" };
                case 'O': return new[] { "01110", "11011", "11011", "11011", "11011", "11011", "01110" };
                case 'R': return new[] { "11110", "11011", "11011", "11110", "11100", "11010", "11011" };
                case 'S': return new[] { "01111", "11000", "11000", "01110", "00011", "00011", "11110" };
                case 'T': return new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" };
                case 'U': return new[] { "11011", "11011", "11011", "11011", "11011", "11011", "01110" };
                case 'V': return new[] { "11011", "11011", "11011", "11011", "11011", "01110", "00100" };
                case 'X': return new[] { "11011", "11011", "01110", "00100", "01110", "11011", "11011" };
                default: return new[] { "000", "000", "000", "000", "000", "000", "000" };
            }
        }

        private static void DrawRect(Color32[] pixels, int size, int x, int y, int width, int height, Color32 color)
        {
            for (int yy = y; yy < y + height; yy++)
            for (int xx = x; xx < x + width; xx++)
                if (xx >= 0 && xx < size && yy >= 0 && yy < size) pixels[yy * size + xx] = color;
        }

        private static void DrawChevron(Color32[] pixels, int size, int x, int y, int width, int height, Color32 color)
        {
            for (int i = 0; i < width; i++)
            {
                int yy = y + Mathf.RoundToInt((float)i / width * height);
                DrawRect(pixels, size, x + i, yy, 5, 5, color);
                DrawRect(pixels, size, x + i, y + height - (yy - y), 5, 5, color);
            }
        }

        private static void DrawCircle(Color32[] pixels, int size, int cx, int cy, int radius, Color32 color, bool filled)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if ((filled && d <= radius) || (!filled && Mathf.Abs(d - radius) < 3f))
                    if (cx + x >= 0 && cx + x < size && cy + y >= 0 && cy + y < size)
                        pixels[(cy + y) * size + cx + x] = color;
            }
        }

        /// <summary>
        /// Optional TMP render-to-texture path. Reflection keeps this source
        /// compilable in projects that do not install TextMeshPro.
        /// </summary>
        private Texture2D TryRenderSponsorText(int width, int height)
        {
            Type tmpType = FindType("TMPro.TextMeshPro");
            if (tmpType == null) return null;
            GameObject textObject = null;
            GameObject cameraObject = null;
            RenderTexture renderTexture = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                textObject = new GameObject("MR_TMP_SponsorText");
                textObject.layer = 30;
                Component text = textObject.AddComponent(tmpType);
                SetProperty(text, "text", "MIDNIGHT RUSH RACING");
                SetProperty(text, "fontSize", 42f);
                SetProperty(text, "color", new Color(0.75f, 0.95f, 1f, 1f));
                SetProperty(text, "enableWordWrapping", false);
                RectTransform rect = textObject.GetComponent<RectTransform>();
                if (rect != null) rect.sizeDelta = new Vector2(8f, 1.5f);

                renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                renderTexture.Create();
                cameraObject = new GameObject("MR_TMP_LogoCamera");
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 0.75f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.cullingMask = 1 << 30;
                camera.targetTexture = renderTexture;
                camera.transform.position = new Vector3(0f, 0f, -10f);
                camera.transform.rotation = Quaternion.identity;
                camera.Render();

                RenderTexture.active = renderTexture;
                Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
                result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                result.Apply(false, false);
                return result;
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                if (renderTexture != null)
                {
                    renderTexture.Release();
                    DestroyObject(renderTexture);
                }
                if (cameraObject != null) DestroyObject(cameraObject);
                if (textObject != null) DestroyObject(textObject);
            }
        }

        private static void SetProperty(object target, string name, object value)
        {
            PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (property == null || !property.CanWrite) return;
            try { property.SetValue(target, value, null); } catch (Exception) { }
        }

        private static Type FindType(string fullName)
        {
            Type direct = Type.GetType(fullName + ", Unity.TextMeshPro");
            if (direct != null) return direct;
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                try
                {
                    Type type = assemblies[i].GetType(fullName);
                    if (type != null) return type;
                }
                catch (Exception) { }
            }
            return null;
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
