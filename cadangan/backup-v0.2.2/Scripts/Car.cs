using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public struct CarInput
    {
        public float Throttle, Brake, Steer;
        public bool Nitro;
    }

    // Fisika arcade murni (tanpa MonoBehaviour) — dipakai gameplay + sim test.
    public class CarPhysics
    {
        public Vector3 Pos;
        public Vector3 Vel;
        public float HeadingDeg;
        public float NitroMeter = 0.65f;
        public bool Drifting;
        public bool NitroActive;
        public float DriftScore;
        public float DriftChain;      // skor drift beruntun belum banked
        public float SteerVisual;     // -1..1 untuk roda depan

        public float MaxSpeed = 63f;      // m/s ≈ 227 km/jam
        public float Accel = 17f;
        public float BrakeDecel = 30f;

        public Vector3 Forward => Quaternion.Euler(0, HeadingDeg, 0) * Vector3.forward;
        public Vector3 Right => Quaternion.Euler(0, HeadingDeg, 0) * Vector3.right;
        public float SpeedForward => Vector3.Dot(Vel, Forward);
        public float SpeedLateral => Vector3.Dot(Vel, Right);
        public float SpeedKmh => Vel.magnitude * 3.6f;

        public void Step(CarInput input, float dt)
        {
            Vector3 fwd = Forward, right = Right;
            float vf = Vector3.Dot(Vel, fwd);
            float vr = Vector3.Dot(Vel, right);

            // --- drift state ---
            bool wantDrift = input.Brake > 0.45f && Mathf.Abs(input.Steer) > 0.45f && vf > 17f;
            if (wantDrift) Drifting = true;
            if (vf < 9f || (Mathf.Abs(input.Steer) < 0.15f && input.Brake < 0.2f)) Drifting = false;

            // --- kemudi ---
            float authority = Mathf.Clamp01(Mathf.Abs(vf) / 7f);
            float maxYaw = Mathf.Min(1.45f, 25f / Mathf.Max(9f, Mathf.Abs(vf)));
            if (Drifting) maxYaw *= 1.55f;
            float yawRate = input.Steer * maxYaw * authority * (vf < -0.5f ? -1f : 1f);
            HeadingDeg += yawRate * Mathf.Rad2Deg * dt;
            SteerVisual = Mathf.Lerp(SteerVisual, input.Steer, 1f - Mathf.Exp(-10f * dt));

            fwd = Forward; right = Right;

            // --- nitro ---
            NitroActive = input.Nitro && NitroMeter > 0.01f && vf > 4f;
            float topSpeed = MaxSpeed + (NitroActive ? 11f : 0f);
            if (NitroActive) NitroMeter = Mathf.Max(0f, NitroMeter - 0.30f * dt);

            // --- longitudinal ---
            if (input.Throttle > 0.01f)
            {
                float curve = Mathf.Clamp01(1f - vf / topSpeed);
                vf += input.Throttle * Accel * (0.25f + 0.75f * curve) * dt;
            }
            if (NitroActive) vf += 11f * dt;
            if (input.Brake > 0.01f)
            {
                if (vf > 0.6f) vf -= BrakeDecel * (Drifting ? 0.32f : 1f) * input.Brake * dt;
                else vf = Mathf.Max(-9f, vf - 9f * input.Brake * dt); // mundur
            }
            vf -= vf * 0.10f * dt;                       // drag + rolling
            if (Drifting) vf -= vf * 0.16f * dt;         // scrub saat drift
            vf = Mathf.Min(vf, topSpeed + 4f);

            // --- lateral grip ---
            float grip = Drifting ? 2.1f : 9.5f;
            vr *= Mathf.Exp(-grip * dt);
            if (Drifting && vf > 12f)
            {
                float pts = Mathf.Abs(vr) * dt * 20f + dt * 34f;
                DriftScore += pts;
                DriftChain += pts;
                NitroMeter = Mathf.Min(1f, NitroMeter + 0.055f * dt); // drift isi nitro
            }
            else DriftChain = 0f;

            Vel = fwd * vf + right * vr;
            Pos += Vel * dt;
            Pos.y = 0f;
        }
    }

    // Jejak ban (skid mark) pita dinamis.
    public class SkidTrail
    {
        const int MaxSeg = 260;
        readonly List<Vector3> left = new List<Vector3>();
        readonly List<Vector3> right = new List<Vector3>();
        readonly Mesh mesh = new Mesh();
        readonly GameObject go;
        Vector3 lastPos;
        bool hasLast;

        public SkidTrail(Transform parent)
        {
            go = new GameObject("SkidTrail");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Res.FxMat("Skid", new Color(0.01f, 0.01f, 0.012f, 0.62f), null, additive: false);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        public void AddPoint(Vector3 pos, Vector3 rightDir, float halfWidth)
        {
            pos.y = 0.045f;
            if (hasLast && Vector3.Distance(pos, lastPos) < 0.55f) return;
            hasLast = true; lastPos = pos;
            left.Add(pos - rightDir * halfWidth);
            right.Add(pos + rightDir * halfWidth);
            if (left.Count > MaxSeg) { left.RemoveAt(0); right.RemoveAt(0); }
            Rebuild();
        }

        public void Break() { hasLast = false; }
        public void Clear() { left.Clear(); right.Clear(); hasLast = false; Rebuild(); }

        void Rebuild()
        {
            int n = left.Count;
            if (n < 2) { mesh.Clear(); return; }
            var v = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            var tris = new List<int>((n - 1) * 6);
            for (int i = 0; i < n; i++)
            {
                v[i * 2] = left[i]; v[i * 2 + 1] = right[i];
                uv[i * 2] = new Vector2(0, i); uv[i * 2 + 1] = new Vector2(1, i);
                if (i < n - 1)
                {
                    int a = i * 2;
                    tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }
            mesh.Clear();
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
        }
    }

    // Visual mobil: model GLB + roda berputar/belok + FX.
    public class CarRig : MonoBehaviour
    {
        public Transform ModelRoot;
        public readonly List<Transform> FrontWheels = new List<Transform>();
        public readonly List<Transform> RearWheels = new List<Transform>();
        public Bounds Bounds;
        public CarLook Look;          // v0.2.0: material PBR Lovable (clearcoat+flake)
        public CarFx Fx;              // v0.2.0: partikel Lovable (asap/semprot/percikan/api)
        GameObject[] liveryDecals = new GameObject[3];
        Light underglow;
        MeshRenderer glowQuad;
        float wheelSpin;

        // hero: Complex Lit clearcoat (pemain + showroom); AI cukup Lit biasa.
        public static CarRig Create(string prefabName, Color paint, int livery, bool isPlayer, bool hero = false)
        {
            var go = new GameObject(isPlayer ? "MobilPemain" : "MobilAI");
            var rig = go.AddComponent<CarRig>();
            rig.Build(prefabName, paint, livery, isPlayer, hero || isPlayer);
            return rig;
        }

        void Build(string prefabName, Color paint, int livery, bool isPlayer, bool hero)
        {
            var prefab = Resources.Load<GameObject>("Models/" + prefabName);
            if (prefab == null)
            {
                Debug.LogError("Model mobil tidak ditemukan: " + prefabName);
                prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            }
            ModelRoot = Instantiate(prefab, transform).transform;
            ModelRoot.localPosition = Vector3.zero;
            ModelRoot.localRotation = Quaternion.identity;

            // bounds gabungan
            Bounds = new Bounds(transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (first) { Bounds = r.bounds; first = false; }
                else Bounds.Encapsulate(r.bounds);
            }
            // angkat model supaya roda menyentuh tanah y=0
            ModelRoot.localPosition = new Vector3(0, -Bounds.min.y, 0);
            Bounds.center += new Vector3(0, -Bounds.min.y, 0);

            // roda
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (t.name == "WheelFrontL" || t.name == "WheelFrontR") FrontWheels.Add(t);
                else if (t.name == "WheelRearL" || t.name == "WheelRearR") RearWheels.Add(t);
            }

            // v0.2.0: material PBR dari CarMaterials (Lovable) — cat clearcoat+flake,
            // kaca premultiplied, ban, velg, krom, lampu HDR. Kind() sudah dicocokkan
            // dengan nama material asli model (Paint 1/2, Glass, Tireside, Rim1/2, ...).
            Look = CarMaterials.ApplyToCar(ModelRoot.gameObject, paint, hero);
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // layer 8 = mobil: reflection probe pemain tidak memantulkan mobil sendiri
            foreach (var t in GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = ShowroomStage.CarLayer;

            BuildDecals();
            SetLivery(livery);
            BuildFx(isPlayer);
        }

        void BuildDecals()
        {
            float w = Mathf.Min(Bounds.size.x, 2.13f), h = Bounds.size.y, len = Bounds.size.z;
            for (int i = 0; i < 3; i++)
            {
                var holder = new GameObject("Livery" + i);
                holder.transform.SetParent(transform, false);
                var sideMat = Res.FxMat("LiverySide" + i, Color.white, $"livery{i}_side", additive: false);
                sideMat.renderQueue = 2050;
                foreach (float s in new[] { -1f, 1f })
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(quad.GetComponent<Collider>());
                    quad.name = "DecalSisi";
                    quad.transform.SetParent(holder.transform, false);
                    quad.transform.localPosition = new Vector3(s * (w / 2f + 0.015f), h * 0.42f, Bounds.center.z - 0.10f);
                    quad.transform.localRotation = Quaternion.Euler(0, s > 0 ? 90f : -90f, 0);
                    quad.transform.localScale = new Vector3(len * 0.46f, h * 0.44f, 1f);
                    var mr = quad.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = sideMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var topMat = Res.FxMat("LiveryTop" + i, Color.white, $"livery{i}_top", additive: false);
                topMat.renderQueue = 2050;
                var top = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(top.GetComponent<Collider>());
                top.name = "DecalAtas";
                top.transform.SetParent(holder.transform, false);
                // garis di kap mesin (depan = +Z model)
                top.transform.localPosition = new Vector3(0, h * 0.665f, Bounds.center.z + len * 0.30f);
                top.transform.localRotation = Quaternion.Euler(78f, 0, 0);
                top.transform.localScale = new Vector3(w * 0.42f, len * 0.34f, 1f);
                var tmr = top.GetComponent<MeshRenderer>();
                tmr.sharedMaterial = topMat;
                tmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                liveryDecals[i] = holder;
            }
        }

        void BuildFx(bool isPlayer)
        {
            // v0.2.0: asap ban + semprotan air + percikan + api nitro dari CarFx (Lovable)
            Fx = CarFx.Attach(gameObject, isPlayer);
            float rearZ = -Bounds.size.z * 0.36f;
            Fx.WheelRL = new Vector3(-0.82f, 0.25f, rearZ);
            Fx.WheelRR = new Vector3(0.82f, 0.25f, rearZ);
            // posisi sistem partikel mengikuti offset roda/knalpot model ini
            foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.name == "AsapKiri" || ps.name == "SemprotKiri") ps.transform.localPosition = Fx.WheelRL;
                else if (ps.name == "AsapKanan" || ps.name == "SemprotKanan") ps.transform.localPosition = Fx.WheelRR;
            }

            // neon kolong
            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(glow.GetComponent<Collider>());
            glow.name = "NeonKolong";
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0, 0.06f, 0);
            glow.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            glow.transform.localScale = new Vector3(Bounds.size.x * 1.45f, Bounds.size.z * 1.12f, 1f);
            glowQuad = glow.GetComponent<MeshRenderer>();
            // v0.2.1: glow elips lembut Lovable (dulu quad halo = trapesium menyilaukan)
            glowQuad.sharedMaterial = CarMaterials.SoftGroundGlow(new Color(0f, 0.45f, 0.65f, 0.35f))
                ?? Res.FxMat("NeonKolong", new Color(0f, 0.85f, 1f, 0.34f), "halo");
            glowQuad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.layer = ShowroomStage.CarLayer;

            if (isPlayer)
            {
                var lg = new GameObject("UnderglowLight");
                lg.transform.SetParent(transform, false);
                lg.transform.localPosition = new Vector3(0, 0.35f, 0);
                underglow = lg.AddComponent<Light>();
                underglow.type = LightType.Point;
                underglow.color = Palette.Cyan;
                underglow.intensity = 14f;
                underglow.range = 5.5f;

                var hg = new GameObject("HeadlightSpot");
                hg.transform.SetParent(transform, false);
                hg.transform.localPosition = new Vector3(0, 0.75f, Bounds.size.z / 2f);
                hg.transform.localRotation = Quaternion.Euler(7f, 0, 0);
                var spot = hg.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(0.82f, 0.90f, 1f);
                spot.intensity = 260f;
                spot.range = 55f;
                spot.spotAngle = 52f;
            }
        }

        public void SetPaint(Color c) { if (Look != null) Look.SetPaint(c); }
        public void SetBrake(float brake01) { if (Look != null) Look.SetBrake(brake01); }

        public void SetLivery(int idx)
        {
            for (int i = 0; i < 3; i++)
                if (liveryDecals[i] != null) liveryDecals[i].SetActive(idx == i + 1);
        }

        // dipanggil tiap frame visual
        public void Animate(float speedForward, float steer, bool drifting, bool nitro, float dt, float time, Vector3 velocity = default)
        {
            wheelSpin += speedForward / 0.34f * Mathf.Rad2Deg * dt;
            foreach (var w in FrontWheels)
                w.localRotation = Quaternion.Euler(wheelSpin, steer * 26f, 0);
            foreach (var w in RearWheels)
                w.localRotation = Quaternion.Euler(wheelSpin, 0, 0);

            // body roll & pitch halus
            float roll = -steer * Mathf.Clamp01(Mathf.Abs(speedForward) / 40f) * 2.4f;
            float pitch = nitro ? -1.1f : 0f;
            ModelRoot.localRotation = Quaternion.Slerp(ModelRoot.localRotation,
                Quaternion.Euler(pitch, 0, roll), 1f - Mathf.Exp(-6f * dt));

            // v0.2.0: partikel CarFx — slip dari kecepatan lateral asli
            if (Fx != null)
            {
                float slip = velocity == default
                    ? (drifting ? 0.9f : 0f)
                    : CarFx.SlipFrom(velocity, transform);
                if (drifting) slip = Mathf.Max(slip, 0.75f);
                Fx.Tick(slip, Mathf.Abs(speedForward) * 3.6f, nitro);
            }
            if (underglow != null)
                underglow.intensity = nitro ? 30f : 14f;
        }

        public Vector3 RearWheelWorld(bool left)
        {
            var list = RearWheels;
            if (list.Count == 0) return transform.position;
            Transform w = list[0];
            foreach (var t in list)
                if ((t.position.x < transform.position.x) == left) { w = t; break; }
            return new Vector3(w.position.x, 0f, w.position.z);
        }
    }
}
