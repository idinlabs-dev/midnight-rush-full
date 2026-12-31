// Midnight Rush - ShowroomStage.cs : garasi/showroom 3D sungguhan pengganti gambar latar statis.
// Mobil 3D di turntable, lantai basah mengilap dengan pantulan mobil (trik mirror-copy, murah),
// lampu strip emisif, rim light cyan/magenta, jendela skyline kota.
// Pakai dari menu:
//   var stage = ShowroomStage.Create(Camera.main, "Models/CarPlayer", warnaCat);
//   swatch garasi:  stage.Look.SetPaint(warna);      geser jari:  stage.Orbit(deltaX);
//   saat balap mulai: Object.Destroy(stage.gameObject);
// UI menu harus menyisakan ~55% kanan layar terbuka (panel kiri semi-transparan) agar mobil terlihat.
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public class ShowroomStage : MonoBehaviour
    {
        public static readonly Vector3 Origin = new Vector3(0f, 0f, -2000f); // jauh dari trek
        public const int CarLayer = 8;

        public CarLook Look { get; private set; }
        public CarRig Rig { get; private set; }
        // Integrasi v0.2.0: Bootstrap yang mengendalikan kamera (posisi panel UI
        // beda per layar: menu kiri, mobil/garasi kanan), stage hanya ruangan+mobil.
        public bool DriveCamera = false;
        public float AutoSpinDegPerSec = 7f;
        public float ScreenShiftDeg = 11f;   // geser mobil ke kanan layar (panel menu di kiri)
        public float Distance = 6.4f;

        Camera cam;
        Transform turntable;
        float spin = 35f, orbitYaw, orbitVel;

        public static ShowroomStage Create(Camera cam, string carPrefab, Color paint, int livery = 0)
        {
            var root = new GameObject("Showroom");
            root.transform.position = Origin;
            var s = root.AddComponent<ShowroomStage>();
            s.cam = cam;
            s.BuildRoom();
            s.SpawnCar(carPrefab, paint, livery);
            s.BakeReflections();
            return s;
        }

        // RenderSettings global: ruangan showroom vs trek malam beda fog/ambient.
        // Dipanggil Bootstrap setiap pindah layar agar fog showroom (0.02) tidak
        // bocor ke balap (0.0028) dan sebaliknya.
        public void ApplyRoomSettings()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.07f, 0.09f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.08f);
            RenderSettings.fogDensity = 0.02f;
        }

        public void Orbit(float deltaPixels) => orbitVel += deltaPixels * 0.25f;

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            spin += AutoSpinDegPerSec * dt;
            orbitYaw += orbitVel * dt;
            orbitVel = Mathf.Lerp(orbitVel, 0f, 1f - Mathf.Exp(-4f * dt));
            if (turntable != null) turntable.localRotation = Quaternion.Euler(0f, spin, 0f);

            if (!DriveCamera || cam == null) return;
            Vector3 target = Origin + Vector3.up * 0.65f;
            Quaternion q = Quaternion.Euler(7f, 20f + orbitYaw, 0f); // kamera di sisi -Z, dinding di +Z
            cam.transform.position = target + q * (Vector3.back * Distance);
            cam.transform.LookAt(target);
            cam.transform.Rotate(0f, -ScreenShiftDeg, 0f, Space.World);
            cam.fieldOfView = 36f;
        }

        // ---------------- ruangan ----------------
        void BuildRoom()
        {
            ApplyRoomSettings();

            // lantai beton epoxy basah: gelap, sangat glossy, sedikit transparan agar mobil cermin terlihat
            var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "LantaiShowroom" };
            floorMat.SetColor("_BaseColor", new Color(0.018f, 0.02f, 0.028f, 0.82f));
            floorMat.SetFloat("_Metallic", 0.2f);
            floorMat.SetFloat("_Smoothness", 0.93f);
            CarMaterials.MakeTransparent(floorMat, preserveSpecular: true);
            Quad("Lantai", new Vector3(0f, 0f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(40f, 40f, 1f), floorMat);

            // dinding belakang gelap + jendela kota
            var wallMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "DindingShowroom" };
            wallMat.SetColor("_BaseColor", new Color(0.03f, 0.033f, 0.04f));
            wallMat.SetFloat("_Smoothness", 0.35f);
            Quad("Dinding", new Vector3(0f, 4f, 9f), Quaternion.identity, new Vector3(40f, 8f, 1f), wallMat);
            Quad("JendelaKota", new Vector3(0f, 3.4f, 8.9f), Quaternion.identity, new Vector3(18f, 5.5f, 1f),
                 Res.FxMat("SkylineShowroom", new Color(0.9f, 0.9f, 0.95f, 1f), "skyline", additive: false));

            // strip lampu emisif di atap (kena bloom) + aksen neon dinding
            Bar("StripAtap0", new Vector3(0f, 4.6f, -1.6f), new Vector3(7f, 0.06f, 0.25f), new Color(5f, 5f, 5.4f));
            Bar("StripAtap1", new Vector3(0f, 4.6f, 0f), new Vector3(7f, 0.06f, 0.25f), new Color(5f, 5f, 5.4f));
            Bar("StripAtap2", new Vector3(0f, 4.6f, 1.6f), new Vector3(7f, 0.06f, 0.25f), new Color(5f, 5f, 5.4f));
            Bar("NeonKiri", new Vector3(-7.5f, 2.2f, 8.8f), new Vector3(0.12f, 3.8f, 0.12f), new Color(0f, 3.5f, 4.5f));
            Bar("NeonKanan", new Vector3(7.5f, 2.2f, 8.8f), new Vector3(0.12f, 3.8f, 0.12f), new Color(4.5f, 0.4f, 3.2f));
            Bar("NeonLantai", new Vector3(0f, 0.02f, 3.4f), new Vector3(9f, 0.02f, 0.08f), new Color(0f, 2.5f, 3.5f));

            bool hi = GraphicsSetup.Tier == GfxTier.High;
            Spot("KeyLight", new Vector3(0f, 6f, -3.5f), new Color(1f, 0.97f, 0.92f), 60f, 14f, 60f, hi);
            Spot("RimCyan", new Vector3(-5f, 3f, 5f), new Color(0.1f, 0.85f, 1f), 45f, 14f, 50f, false);
            Spot("RimMagenta", new Vector3(5f, 3f, 5f), new Color(1f, 0.2f, 0.75f), 45f, 14f, 50f, false);
        }

        void Quad(string name, Vector3 localPos, Quaternion rot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        void Bar(string name, Vector3 localPos, Vector3 size, Color hdr)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = CarMaterials.Emissive(name, hdr);
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        void Spot(string name, Vector3 localPos, Color c, float intensity, float range, float angle, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.LookAt(Origin + Vector3.up * 0.5f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.6f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        // ---------------- mobil + cermin ----------------
        void SpawnCar(string prefabPath, Color paint, int livery)
        {
            // Integrasi v0.2.0: mobil showroom memakai CarRig yang sama dengan
            // gameplay agar roda, decal livery garasi, dan ganti cat live ikut
            // tampil (prefab mentah Lovable tidak punya decal livery).
            string prefabName = prefabPath.Substring(prefabPath.LastIndexOf('/') + 1);
            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(transform, false);

            Rig = CarRig.Create(prefabName, paint, livery, isPlayer: false, hero: true);
            Rig.transform.SetParent(turntable, false);
            Rig.transform.localPosition = Vector3.zero;
            Look = Rig.Look;

            // salinan terbalik di bawah lantai = pantulan mobil di lantai basah
            // (lantai semi-transparan; material sama -> SetPaint mengubah keduanya)
            var mirror = Instantiate(Rig.gameObject, turntable, false);
            mirror.name = "PantulanMobil";
            mirror.transform.localPosition = Vector3.zero;
            mirror.transform.localScale = new Vector3(1f, -1f, 1f);
            var mirrorRig = mirror.GetComponent<CarRig>();
            if (mirrorRig != null) Destroy(mirrorRig);
            var mirrorFx = mirror.GetComponent<CarFx>();
            if (mirrorFx != null) Destroy(mirrorFx);
            foreach (var ps in mirror.GetComponentsInChildren<ParticleSystem>(true))
                Destroy(ps.gameObject);
            foreach (var l in mirror.GetComponentsInChildren<Light>(true))
                Destroy(l.gameObject);
            foreach (var r in mirror.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        // satu kali render cubemap ruangan (tanpa mobil) untuk pantulan cat
        void BakeReflections()
        {
            var go = new GameObject("ProbeShowroom");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 1.0f;
            var p = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Realtime;
            p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            p.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            p.resolution = GraphicsSetup.Tier == GfxTier.Low ? 64 : 128;
            p.hdr = true;
            p.size = new Vector3(30f, 12f, 30f);
            p.boxProjection = true;
            p.importance = 20;
            p.cullingMask = ~(1 << CarLayer);
            p.clearFlags = ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor = new Color(0.02f, 0.025f, 0.05f);
            p.RenderProbe();
        }
    }
}
