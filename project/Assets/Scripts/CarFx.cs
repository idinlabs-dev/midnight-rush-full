// Midnight Rush - CarFx.cs : asap ban, semprotan air aspal basah, percikan tabrakan, api nitro.
// Semua ParticleSystem dibuat lewat kode (cocok dengan Bootstrap yang membangun scene saat runtime).
// Pakai (setelah mobil dibuat):
//   var fx = CarFx.Attach(carGO, isPlayer: true);            // posisi roda/knalpot bisa diatur
//   tiap frame: fx.Tick(CarFx.SlipFrom(vel, carTransform), speedKmh, nitroAktif);
//   saat tabrak pembatas: fx.Sparks(titikKontak, normalDinding, kekuatan01);
// Asumsi: depan mobil = +Z lokal. Ganti offset bila model berbeda.
using UnityEngine;

namespace MidnightRush
{
    public class CarFx : MonoBehaviour
    {
        public Vector3 WheelRL = new Vector3(-0.82f, 0.25f, -1.30f);
        public Vector3 WheelRR = new Vector3(0.82f, 0.25f, -1.30f);
        public Vector3 ExhaustL = new Vector3(-0.42f, 0.38f, -2.20f);
        public Vector3 ExhaustR = new Vector3(0.42f, 0.38f, -2.20f);

        ParticleSystem smokeL, smokeR, sprayL, sprayR, sparks, flameL, flameR, dustL, dustR; public float DustRateNow;
        Light nitroLight;
        float smokeRate, sprayRate;

        static Material smokeMat, sprayMat, sparkMat, flameMat;
        static Texture2D softTex;

        public static float SlipFrom(Vector3 velocity, Transform car)
        {
            float lateral = Mathf.Abs(Vector3.Dot(velocity, car.right));
            return Mathf.Clamp01(lateral / 6f);
        }

        public static CarFx Attach(GameObject car, bool isPlayer)
        {
            var fx = car.AddComponent<CarFx>();
            fx.Build(isPlayer);
            return fx;
        }

        void Build(bool isPlayer)
        {
            EnsureMaterials();
            var tier = GraphicsSetup.Tier;
            int smokeMax = tier == GfxTier.Low ? 40 : tier == GfxTier.Mid ? 80 : 140;
            if (!isPlayer) smokeMax /= 2;
            smokeRate = tier == GfxTier.Low ? 25f : 55f;
            sprayRate = tier == GfxTier.Low ? 0f : 45f;   // semprotan air dimatikan di Low

            smokeL = Smoke("AsapKiri", WheelRL, smokeMax);
            smokeR = Smoke("AsapKanan", WheelRR, smokeMax);
            dustL = Dust("DebuKiri", WheelRL); dustR = Dust("DebuKanan", WheelRR);
            if (sprayRate > 0f)
            {
                sprayL = Spray("SemprotKiri", WheelRL);
                sprayR = Spray("SemprotKanan", WheelRR);
            }
            sparks = Sparks();
            flameL = Flame("ApiKiri", ExhaustL);
            flameR = Flame("ApiKanan", ExhaustR);

            if (isPlayer && tier == GfxTier.High)
            {
                var lgo = new GameObject("CahayaNitro");
                lgo.transform.SetParent(transform, false);
                lgo.transform.localPosition = (ExhaustL + ExhaustR) * 0.5f + Vector3.back * 0.4f;
                nitroLight = lgo.AddComponent<Light>();
                nitroLight.type = LightType.Point;
                nitroLight.range = 5f;
                nitroLight.color = new Color(0.45f, 0.65f, 1f);
                nitroLight.intensity = 0f;
                nitroLight.shadows = LightShadows.None;
            }
        }

        public void Tick(float slip01, float speedKmh, bool nitro, bool wetRoad = true, float dust01 = 0f)
        {
            // integrasi v0.2.0: ikuti pilihan kualitas pemain (Pengaturan),
            // bukan hanya tier deteksi saat mobil dibuat
            float q = QualityApplier.ParticleScale;
            float smoke = Mathf.Clamp01((slip01 - 0.15f) / 0.6f) * Mathf.Clamp01(speedKmh / 40f) * q;
            Rate(smokeL, smoke * smokeRate);
            Rate(smokeR, smoke * smokeRate);
            float spray = wetRoad ? Mathf.Clamp01((speedKmh - 30f) / 150f) * q : 0f;
            Rate(sprayL, spray * sprayRate);
            Rate(sprayR, spray * sprayRate);
            DustRateNow = dust01 * 90f * q;
            Rate(dustL, DustRateNow); Rate(dustR, DustRateNow);
            Rate(flameL, nitro ? 230f : 0f);
            Rate(flameR, nitro ? 230f : 0f);
            if (nitroLight != null)
                nitroLight.intensity = nitro ? Random.Range(4f, 7.5f)
                                             : Mathf.MoveTowards(nitroLight.intensity, 0f, Time.deltaTime * 40f);
        }

        public void Sparks(Vector3 worldPos, Vector3 wallNormal, float impact01)
        {
            int n = Mathf.RoundToInt(Mathf.Lerp(6f, 28f, Mathf.Clamp01(impact01)));
            float k = Mathf.Lerp(1.5f, 3f, impact01);
            for (int i = 0; i < n; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos,
                    velocity = (wallNormal * Random.Range(1f, 4f) + Random.insideUnitSphere * 4f
                                + Vector3.up * Random.Range(1f, 5f)) * k,
                    applyShapeToPosition = false,
                };
                sparks.Emit(ep, 1);
            }
        }

        // ---------------- pembuat sistem partikel ----------------
        static void Rate(ParticleSystem ps, float r)
        {
            if (ps == null) return;
            var e = ps.emission;
            e.rateOverTime = r;
        }

        ParticleSystem Make(string name, Vector3 localPos, Quaternion localRot, Material mat, bool world, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = max;
            var em = ps.emission; em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static Gradient Fade(Color c, float peak = 0.1f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, peak), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        ParticleSystem Smoke(string name, Vector3 pos, int max)
        {
            var ps = Make(name, pos, Quaternion.identity, smokeMat, true, max);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.62f, 0.66f, 0.76f, 0.3f);
            m.gravityModifier = -0.02f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(Color.white, 0.12f);
            var rol = ps.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            ps.Play();
            return ps;
        }

        ParticleSystem Dust(string name, Vector3 pos)
        {
            var ps = Make(name, pos, Quaternion.identity, smokeMat, true, 300);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor = new Color(0.84f, 0.64f, 0.43f, 0.55f); // #D7A46E debu gurun
            m.gravityModifier = -0.05f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 3.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                      new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,0.1f),new GradientAlphaKey(0f,1f)});
            col.color = g;
            ps.Play(); return ps;
        }
        ParticleSystem Spray(string name, Vector3 pos)
        {
            var ps = Make(name, pos, Quaternion.Euler(-18f, 180f, 0f), sprayMat, true, 60);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            m.startColor = new Color(0.72f, 0.78f, 0.9f, 0.14f);
            m.gravityModifier = 0.5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25f; sh.radius = 0.15f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.8f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(Color.white, 0.05f);
            ps.Play();
            return ps;
        }

        ParticleSystem Sparks()
        {
            var ps = Make("Percikan", Vector3.zero, Quaternion.identity, sparkMat, true, 120);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            m.startColor = Color.white;
            m.gravityModifier = 1.4f;
            var sh = ps.shape; sh.enabled = false;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.03f;
            r.lengthScale = 1.5f;
            ps.Play();
            return ps;
        }

        ParticleSystem Flame(string name, Vector3 pos)
        {
            var ps = Make(name, pos, Quaternion.Euler(0f, 180f, 0f), flameMat, false, 80);
            var m = ps.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(7f, 10f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.34f, 0.52f);
            m.startColor = Color.white;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 5f; sh.radius = 0.04f;
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();   // inti putih kebiruan -> ujung biru pekat
            g.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 0.95f, 1f), 0f), new GradientColorKey(new Color(0.15f, 0.45f, 1f), 0.45f), new GradientColorKey(new Color(0.08f, 0.15f, 1f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Play();
            return ps;
        }

        // ---------------- material & tekstur ----------------
        static void EnsureMaterials()
        {
            if (smokeMat != null) return;
            var sh = Shader.Find("MidnightRush/NeonFx");
            // integrasi: jangan ulangi pola bug v0.1.0 (new Material(null) throw)
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            softTex = SoftDot(64);
            smokeMat = Fx(sh, "Asap", softTex, new Color(1f, 1f, 1f, 1f), additive: false);
            sprayMat = Fx(sh, "Semprot", softTex, new Color(1.1f, 1.15f, 1.3f, 1f), additive: false);
            sparkMat = Fx(sh, "Percikan", softTex, new Color(9f, 3.6f, 1.2f, 1f), additive: true);
            flameMat = Fx(sh, "ApiNitro", softTex, new Color(1.4f, 3f, 9f, 1f), additive: true);
        }

        static Material Fx(Shader sh, string name, Texture tex, Color hdr, bool additive)
        {
            var m = new Material(sh) { name = name };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_Tint", hdr);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One
                                             : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_FogToBlack", additive ? 1f : 0f);
            return m;
        }

        // titik lembut radial; ganti dengan flipbook asap asli (Resources) untuk hasil terbaik
        static Texture2D SoftDot(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "SoftDot" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
