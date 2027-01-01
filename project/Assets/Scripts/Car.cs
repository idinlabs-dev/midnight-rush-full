using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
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
            pos.y += 0.045f;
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
        public CarFx Fx; public float Dust01; // diisi Bootstrap per arena/permukaan              // v0.2.0: partikel Lovable (asap/semprot/percikan/api)
        GameObject[] liveryDecals = new GameObject[3];
        Light underglow;
        MeshRenderer glowQuad;
        float wheelSpin; float baseYaw;
        string yawKey = "-";

        // v0.4.1: roda diputar di PUSAT MESH-nya, bukan di pivot asal model (dulu ban "terbang").
        struct WheelRest { public Vector3 pos, center, axle, up; public Quaternion rot; }
        readonly Dictionary<Transform, WheelRest> wheelRest = new Dictionary<Transform, WheelRest>();

        // v0.4.1: koreksi arah hidung model per kelas (derajat). Hidung harus ke +Z.
        static float ModelYaw(string key)
        {
            switch (key)
            {
                case "toro_wedge": return 180f;   // GLB menghadap -Z: tampak depan saat maju
                case "rally": return 90f;
                default: return 0f;
            }
        }
        static string FlipPref(string key) => "MR_FLIP_" + key;

        // Tombol "BALIK ARAH MOBIL": disimpan per model, berlaku juga untuk mobil lawan.
        public void ToggleFlip()
        {
            PlayerPrefs.SetInt(FlipPref(yawKey), 1 - PlayerPrefs.GetInt(FlipPref(yawKey), 0));
            PlayerPrefs.Save();
            baseYaw = Mathf.Repeat(baseYaw + 180f, 360f);
            ModelRoot.localRotation = Quaternion.Euler(0, baseYaw, 0);
            var lp = ModelRoot.localPosition;
            ModelRoot.localPosition = new Vector3(-lp.x, lp.y, -lp.z);
        }

        // hero: Complex Lit clearcoat (pemain + showroom); AI cukup Lit biasa.
        public static CarRig Create(string prefabName, Color paint, int livery, bool isPlayer, bool hero = false, string modelKey = null)
        {
            var go = new GameObject(isPlayer ? "MobilPemain" : "MobilAI");
            var rig = go.AddComponent<CarRig>();
            rig.Build(prefabName, paint, livery, isPlayer, hero || isPlayer, modelKey);
            return rig;
        }

        void Build(string prefabName, Color paint, int livery, bool isPlayer, bool hero, string modelKey = null)
        {
            // colok GLB per kelas: Resources/Models/<modelKey>.glb bila ada,
            // selain itu GLB dasar. Ganti model = taruh file, tanpa ubah kode.
            // GLB mobil sport -> mobil baru -> model lama (operator ?? aman: Load mengembalikan null asli)
            var prefab = modelKey != null
                ? Resources.Load<GameObject>("MobilSport/" + modelKey)
                  ?? Resources.Load<GameObject>("MobilBaru/" + modelKey)
                  ?? Resources.Load<GameObject>("Models/" + modelKey)
                : null;
            Debug.Log($"[MR_CAR] model key={modelKey ?? "-"} sumber={(prefab != null ? modelKey : prefabName + " (dasar, GLB kelas belum ada)")}");
            if (prefab == null) prefab = Resources.Load<GameObject>("Models/" + prefabName);
            if (prefab == null)
            {
                Debug.LogError("Model mobil tidak ditemukan: " + prefabName);
                prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                prefab.transform.SetParent(transform, false);   // jangan tinggalkan kubus liar di scene
                ModelRoot = prefab.transform;
            }
            else ModelRoot = Instantiate(prefab, transform).transform;
            ModelRoot.localPosition = Vector3.zero;
            yawKey = modelKey ?? prefabName;
            baseYaw = ModelYaw(yawKey) + PlayerPrefs.GetInt(FlipPref(yawKey), 0) * 180f;
            ModelRoot.localRotation = Quaternion.Euler(0, baseYaw, 0);
            Debug.Log($"[MR_CAR_YAW] key={modelKey ?? "null"} baseYaw={baseYaw}");

            // bounds gabungan
            Bounds = new Bounds(transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (first) { Bounds = r.bounds; first = false; }
                else Bounds.Encapsulate(r.bounds);
            }
            // angkat model supaya roda menyentuh tanah y=0, sekaligus dipusatkan (x/z)
            var shift = new Vector3(-Bounds.center.x, -Bounds.min.y, -Bounds.center.z);
            ModelRoot.localPosition = shift;
            Bounds.center += shift;

            // roda
            foreach (var t in GetComponentsInChildren<Transform>())
            {
                if (!(t.name == "WheelFrontL" || t.name == "WheelFrontR" ||
                      t.name == "WheelRearL" || t.name == "WheelRearR")) continue;
                var rs = t.GetComponentsInChildren<MeshRenderer>();
                if (rs.Length == 0) continue;
                var wb = rs[0].bounds;
                foreach (var r in rs) wb.Encapsulate(r.bounds);
                // node yang isinya bukan satu roda (terlalu besar) dibiarkan diam
                if (Mathf.Max(wb.size.x, Mathf.Max(wb.size.y, wb.size.z)) > 1.4f) continue;
                var par = t.parent;
                wheelRest[t] = new WheelRest {
                    pos = t.localPosition, rot = t.localRotation,
                    center = par.InverseTransformPoint(wb.center),
                    axle = par.InverseTransformDirection(transform.right).normalized,
                    up = par.InverseTransformDirection(transform.up).normalized };
                // depan/belakang ditentukan dari posisi nyata, bukan nama node
                (wb.center.z > transform.position.z ? FrontWheels : RearWheels).Add(t);
            }

            // v0.2.0: material PBR dari CarMaterials (Lovable) — cat clearcoat+flake,
            // kaca premultiplied, ban, velg, krom, lampu HDR. Kind() sudah dicocokkan
            // dengan nama material asli model (Paint 1/2, Glass, Tireside, Rim1/2, ...).
            int idxMobil = modelKey != null ? System.Array.IndexOf(Bootstrap.CarModelKeys, modelKey) : -1;
            Color? warnaDasar = idxMobil >= 0
                ? Palette.Paints[Bootstrap.CarPaintDef[idxMobil]].col : (Color?)null;
            Look = CarMaterials.ApplyToCar(ModelRoot.gameObject, paint, hero, warnaDasar);
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // layer 8 = mobil: reflection probe pemain tidak memantulkan mobil sendiri
            foreach (var t in GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = ShowroomStage.CarLayer;

            BuildDecals();
            SetLivery(livery);
            BuildFx(isPlayer, hero);
        }

        void BuildDecals()
        {
            // tekstur livery hilang = quad PUTIH polos menempel di mobil -> jangan buat sama sekali
            for (int i = 0; i < 3; i++)
                if (Res.Tex($"livery{i}_side") == null || Res.Tex($"livery{i}_top") == null) return;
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
                    quad.transform.localRotation = Quaternion.Euler(0, s > 0 ? -90f : 90f, 0);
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

        void BuildFx(bool isPlayer, bool hero)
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

            // knalpot mengikuti panjang model, supaya api nitro keluar dari buntut (bukan di dalam bodi)
            if (Bounds.size.z > 1f)
            {
                float tail = -Bounds.size.z * 0.5f - 0.04f;
                Fx.ExhaustL = new Vector3(-0.40f, 0.40f, tail);
                Fx.ExhaustR = new Vector3(0.40f, 0.40f, tail);
                foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (ps.name == "ApiKiri") ps.transform.localPosition = Fx.ExhaustL;
                    else if (ps.name == "ApiKanan") ps.transform.localPosition = Fx.ExhaustR;
                }
            }

            // neon kolong: hanya pemain + showroom (lawan tidak), dan hanya kalau shader elips lembutnya ada.
            // (dulu jatuh ke quad bertekstur "halo" -> kotak putih bila tekstur hilang)
            var soft = isPlayer || hero ? CarMaterials.SoftGroundGlow(new Color(0f, 0.45f, 0.65f, 0.30f)) : null;
            if (soft != null)
            {
                var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(glow.GetComponent<Collider>());
                glow.name = "NeonKolong";
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = new Vector3(0, 0.06f, 0);
                glow.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                glow.transform.localScale = new Vector3(Bounds.size.x * 1.45f, Bounds.size.z * 1.12f, 1f);
                glowQuad = glow.GetComponent<MeshRenderer>();
                glowQuad.sharedMaterial = soft;
                glowQuad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                glow.layer = ShowroomStage.CarLayer;
            }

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
            wheelSpin = Mathf.Repeat(wheelSpin, 360f);
            foreach (var w in FrontWheels) SpinWheel(w, steer * 26f);
            foreach (var w in RearWheels) SpinWheel(w, 0f);

            // body roll & pitch halus
            float roll = -steer * Mathf.Clamp01(Mathf.Abs(speedForward) / 40f) * 2.4f;
            float pitch = nitro ? -1.1f : 0f;
            ModelRoot.localRotation = Quaternion.Slerp(ModelRoot.localRotation,
                Quaternion.Euler(pitch, baseYaw, roll), 1f - Mathf.Exp(-6f * dt));

            // v0.2.0: partikel CarFx — slip dari kecepatan lateral asli
            if (Fx != null)
            {
                float slip = velocity == default
                    ? (drifting ? 0.9f : 0f)
                    : CarFx.SlipFrom(velocity, transform);
                if (drifting) slip = Mathf.Max(slip, 0.75f);
                // asap ban tipis saat banting setir di tikungan pada kecepatan tinggi
                else if (velocity != default && Mathf.Abs(steer) > 0.6f && Mathf.Abs(speedForward) > 18f)
                    slip = Mathf.Max(slip, 0.52f);
                float dust = Dust01 * Mathf.Clamp01(Mathf.Abs(speedForward) * 3.6f / 160f) * 1.6f;
                Fx.Tick(slip, Mathf.Abs(speedForward) * 3.6f, nitro, false, Mathf.Clamp01(dust));
            }
            if (underglow != null)
                underglow.intensity = nitro ? 30f : 14f;
        }

        void SpinWheel(Transform w, float steerDeg)
        {
            if (!wheelRest.TryGetValue(w, out var rest)) return;
            var q = Quaternion.AngleAxis(steerDeg, rest.up) * Quaternion.AngleAxis(wheelSpin, rest.axle);
            var offset = Vector3.zero;
            if (stanceCamber > 0f || stanceNaik != 0f)
            {
                // camber: bagian atas roda miring ke dalam; roda tetap di tanah saat bodi turun/naik
                float sisi = transform.InverseTransformPoint(w.parent.TransformPoint(rest.center)).x >= 0f ? 1f : -1f;
                var sumbu = w.parent.InverseTransformDirection(transform.forward).normalized;
                q = Quaternion.AngleAxis(steerDeg, rest.up) * Quaternion.AngleAxis(sisi * stanceCamber, sumbu)
                    * Quaternion.AngleAxis(wheelSpin, rest.axle);
                offset = w.parent.InverseTransformVector(transform.up * (-stanceNaik * transform.lossyScale.y));
            }
            w.localRotation = q * rest.rot;
            w.localPosition = rest.center + q * (rest.pos - rest.center) + offset;
        }

        // Pengembangan 11 (H5): tinggi bodi (meter, + naik) dan camber (derajat)
        float stanceNaik, stanceCamber;
        float? modelYDasar;
        public void AturStance(float naik, float camberDeg)
        {
            if (ModelRoot == null) return;
            if (modelYDasar == null) modelYDasar = ModelRoot.localPosition.y;
            stanceNaik = naik; stanceCamber = camberDeg;
            var p = ModelRoot.localPosition; p.y = modelYDasar.Value + naik; ModelRoot.localPosition = p;
            // kembalikan dulu ke posisi istirahat, lalu pasang offset baru
            foreach (var w in wheelRest.Keys) { w.localPosition = wheelRest[w].pos; w.localRotation = wheelRest[w].rot; }
            foreach (var w in FrontWheels) SpinWheel(w, 0f);
            foreach (var w in RearWheels) SpinWheel(w, 0f);
        }

        // Pengembangan 11 (H6): warnai neon kolong bawaan + lampunya
        public void SetNeon(Color c)
        {
            if (underglow != null) underglow.color = c;
            if (glowQuad != null) glowQuad.material.SetColor("_Tint", new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, 0.45f));
        }

        Vector3 WheelCenter(Transform w) =>
            wheelRest.TryGetValue(w, out var rest) ? w.parent.TransformPoint(rest.center) : w.position;

        public Vector3 RearWheelWorld(bool left)
        {
            var list = RearWheels;
            if (list.Count == 0) return transform.position;
            Transform w = list[0];
            foreach (var t in list)
                if ((transform.InverseTransformPoint(WheelCenter(t)).x < 0f) == left) { w = t; break; }
            return new Vector3(WheelCenter(w).x, 0f, WheelCenter(w).z);
        }
    }
}
