using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MidnightRush
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins = 24500;
        public int level = 12;
        public int paintIndex = 0;
        public int liveryIndex = 0;      // 0 = polos, 1..3 decal
        public int quality = 2;          // 0 Rendah 1 Sedang 2 Tinggi
        public float bestLap = 0f;
        public int races = 0;
        public int wins = 0;
    }

    public static class GameSave
    {
        public static SaveData Data = new SaveData();
        static string PathFile => Path.Combine(Application.persistentDataPath, "midnight-rush-save.json");

        public static void Load()
        {
            try
            {
                if (File.Exists(PathFile))
                {
                    var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFile));
                    if (d != null) Data = d;
                    Normalize();
                }
            }
            catch (Exception e) { Debug.LogWarning("Save load: " + e.Message); }
        }

        static void Normalize()
        {
            if (Data == null) Data = new SaveData();
            Data.paintIndex = Mathf.Clamp(Data.paintIndex, 0, Palette.Paints.Length - 1);
            Data.liveryIndex = Mathf.Clamp(Data.liveryIndex, 0, Palette.LiveryNames.Length - 1);
            Data.quality = Mathf.Clamp(Data.quality, 0, Palette.QualityNames.Length - 1);
            Data.coins = Mathf.Max(0, Data.coins);
            Data.level = Mathf.Max(1, Data.level);
        }

        public static void Store()
        {
            Normalize();
            try
            {
                string tmp = PathFile + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(PathFile)) File.Delete(PathFile);
                File.Move(tmp, PathFile);
            }
            catch (Exception e) { Debug.LogWarning("Save store: " + e.Message); }
        }

        // round-trip murni untuk sim test
        public static bool RoundTripTest(out string detail)
        {
            var a = new SaveData { coins = 31337, paintIndex = 4, liveryIndex = 2, quality = 1, bestLap = 87.5f, races = 9, wins = 3 };
            string json = JsonUtility.ToJson(a);
            var b = JsonUtility.FromJson<SaveData>(json);
            bool ok = b.coins == 31337 && b.paintIndex == 4 && b.liveryIndex == 2 && b.quality == 1
                      && Mathf.Abs(b.bestLap - 87.5f) < 0.001f && b.races == 9 && b.wins == 3;
            detail = json.Replace("\n", " ");
            return ok;
        }
    }

    public static class Palette
    {
        public static readonly Color Cyan = new Color(0f, 0.9f, 1f);
        public static readonly Color Magenta = new Color(1f, 0.18f, 0.72f);
        public static readonly Color Graphite = new Color(0.05f, 0.06f, 0.09f);
        public static readonly Color Panel = new Color(0.04f, 0.06f, 0.10f, 0.88f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.25f);

        // cat metalik garasi: nama + warna
        public static readonly (string name, Color col)[] Paints =
        {
            ("Grafit Metalik", new Color(0.16f, 0.17f, 0.20f)),
            ("Merah Carmine",  new Color(0.62f, 0.03f, 0.06f)),
            ("Biru Elektrik",  new Color(0.02f, 0.22f, 0.85f)),
            ("Cyan Neon",      new Color(0f, 0.65f, 0.80f)),
            ("Magenta Rush",   new Color(0.85f, 0.05f, 0.55f)),
            ("Emas Sunset",    new Color(0.95f, 0.55f, 0.08f)),
            ("Putih Mutiara",  new Color(0.92f, 0.93f, 0.96f)),
            ("Hijau Zamrud",   new Color(0.02f, 0.55f, 0.32f)),
        };
        public static readonly string[] LiveryNames = { "Polos", "Rushworks Slash", "Volta Blocks", "Neon GP Checker" };
        public static readonly string[] QualityNames = { "Rendah", "Sedang", "Tinggi" };
    }

    public static class Res
    {
        static readonly Dictionary<string, Texture2D> TexCache = new Dictionary<string, Texture2D>();
        public static Texture2D Tex(string name)
        {
            if (TexCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Tex/" + name);
            if (t == null) Debug.LogWarning("Tex missing: " + name);
            TexCache[name] = t;
            return t;
        }
        public static Texture2D Ui(string name)
        {
            if (TexCache.TryGetValue("ui/" + name, out var t)) return t;
            t = Resources.Load<Texture2D>("UI/" + name);
            TexCache["ui/" + name] = t;
            return t;
        }

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");
        static Shader Unlit => Shader.Find("Universal Render Pipeline/Unlit");

        public static Material LitMat(string name, Color color, string albedo = null, string normal = null,
            string mask = null, string emissiveTex = null, Color? emissive = null,
            float metallic = 0f, float smoothness = 0.35f, Vector2? tiling = null)
        {
            var m = new Material(Lit) { name = name, color = color };
            if (albedo != null) m.mainTexture = Tex(albedo);
            if (tiling.HasValue) m.mainTextureScale = tiling.Value;
            if (normal != null)
            {
                m.SetTexture("_BumpMap", Tex(normal));
                m.EnableKeyword("_NORMALMAP");
                if (tiling.HasValue) m.SetTextureScale("_BumpMap", tiling.Value);
            }
            if (mask != null)
            {
                m.SetTexture("_MetallicGlossMap", Tex(mask));
                m.EnableKeyword("_METALLICGLOSSMAP");
                m.SetFloat("_Metallic", 1f);
                m.SetFloat("_Smoothness", 1f);
                if (tiling.HasValue) m.SetTextureScale("_MetallicGlossMap", tiling.Value);
            }
            else
            {
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", smoothness);
            }
            if (emissiveTex != null || emissive.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                if (emissiveTex != null)
                {
                    m.SetTexture("_EmissionMap", Tex(emissiveTex));
                    if (tiling.HasValue) m.SetTextureScale("_EmissionMap", tiling.Value);
                }
                m.SetColor("_EmissionColor", emissive ?? Color.white);
            }
            return m;
        }

        // material aditif/transparan untuk halo, streak, api, decal
        public static Material FxMat(string name, Color color, string tex = null, bool additive = true, bool depthWrite = false)
        {
            var m = new Material(Unlit) { name = name, color = color };
            if (tex != null) m.mainTexture = Tex(tex);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", additive ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", depthWrite ? 1 : 0);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.renderQueue = 3100;
            return m;
        }
    }

    public static class QualityApplier
    {
        public static VolumeProfile Profile;
        public static Bloom BloomFx;
        public static ChromaticAberration ChromaFx;
        public static MotionBlur MotionFx;
        public static int Level = 2;

        public static void BuildPost()
        {
            var go = new GameObject("PostVolume");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            Profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.profile = Profile;

            BloomFx = Profile.Add<Bloom>(true);
            BloomFx.intensity.value = 0.85f;
            BloomFx.threshold.value = 0.72f;
            BloomFx.scatter.value = 0.62f;

            var tone = Profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;

            var col = Profile.Add<ColorAdjustments>(true);
            col.postExposure.value = 0.32f;
            col.contrast.value = 14f;
            col.saturation.value = 16f;

            var vig = Profile.Add<Vignette>(true);
            vig.intensity.value = 0.34f;
            vig.smoothness.value = 0.55f;

            ChromaFx = Profile.Add<ChromaticAberration>(true);
            ChromaFx.intensity.value = 0f;

            MotionFx = Profile.Add<MotionBlur>(true);
            MotionFx.intensity.value = 0f;
            MotionFx.quality.value = MotionBlurQuality.Medium;
        }

        public static void Apply(int level)
        {
            Level = Mathf.Clamp(level, 0, 2);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = Level == 2 ? 1.0f : Level == 1 ? 0.85f : 0.68f;
                urp.shadowDistance = Level == 2 ? 90f : Level == 1 ? 60f : 0f;
                urp.msaaSampleCount = Level == 2 ? 4 : Level == 1 ? 2 : 1;
            }
            QualitySettings.shadowDistance = Level == 2 ? 90f : Level == 1 ? 60f : 0f;
            QualitySettings.particleRaycastBudget = Level == 2 ? 256 : 64;
            Application.targetFrameRate = 60;
            if (BloomFx != null) BloomFx.active = Level >= 1;
            if (MotionFx != null && Level < 2) MotionFx.intensity.value = 0f;
            if (ChromaFx != null && Level < 2) ChromaFx.intensity.value = 0f;
        }

        public static float ParticleScale => Level == 2 ? 1f : Level == 1 ? 0.6f : 0.3f;
    }

    // audio prosedural: mesin, nitro, tabrak, beep, drift — tanpa aset berlisensi
    public static class AudioGen
    {
        public static AudioClip Engine()
        {
            int rate = 22050, len = rate; // 1 detik loop, nada dasar 55Hz
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float ph = 2f * Mathf.PI * 55f * t;
                float v = 0.55f * Mathf.Sin(ph) + 0.30f * Mathf.Sin(ph * 2f)
                        + 0.18f * Mathf.Sin(ph * 3f) + 0.10f * Mathf.Sin(ph * 4.02f)
                        + 0.06f * Mathf.Sin(ph * 6.1f);
                // denyut pembakaran
                v *= 0.82f + 0.18f * Mathf.Sin(ph * 2f);
                data[i] = v * 0.5f;
            }
            return Make("engine", data, rate);
        }

        public static AudioClip Noise(string name, float seconds, float decay, float lowpass)
        {
            int rate = 22050, len = (int)(rate * seconds);
            var data = new float[len];
            var rng = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = (float)(rng.NextDouble() * 2 - 1);
                lp += (white - lp) * lowpass;
                float env = Mathf.Exp(-decay * i / (float)len);
                data[i] = lp * env * 0.8f;
            }
            return Make(name, data, rate);
        }

        public static AudioClip Beep(float freq, float seconds)
        {
            int rate = 22050, len = (int)(rate * seconds);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Min(1f, i / (rate * 0.01f)) * Mathf.Exp(-2.2f * i / (float)len);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
            }
            return Make("beep" + freq, data, rate);
        }

        static AudioClip Make(string name, float[] data, int rate)
        {
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
