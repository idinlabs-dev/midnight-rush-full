// Midnight Rush - ShowroomStage.cs  v0.2.1 : garasi/showroom 3D.
// Pakai dari menu:
//   var stage = ShowroomStage.Create(Camera.main, "Models/CarPlayer", warnaCat);
//   menu utama: stage.SetFraming(garage: false)  -> mobil di kanan (panel menu di kiri)
//   garasi:     stage.SetFraming(garage: true)   -> mobil di kiri  (panel cat/livery di kanan)
//   swatch garasi:  stage.Look.SetPaint(warna);      geser jari:  stage.Orbit(deltaX);
//   saat balap mulai: Object.Destroy(stage.gameObject);   (RenderSettings balap dipulihkan otomatis)
//
// Perubahan v0.2.1:
//  - Lingkungan pantulan = cubemap neon studio (GraphicsSetup.ApplyEnvironment). Probe realtime ruangan
//    DIHAPUS: ia memotret ruangan yang hampir hitam lalu MENIMPA lingkungan -> cat hitam.
//  - Cermin mobil: semua komponen non-render (Rigidbody, script, partikel, lampu) dan quad tanah dibuang dari
//    salinan. Dulu quad di bawah mobil ikut tercermin -> trapesium putih ganda.
//  - Strip atap 5.0 -> 2.2 HDR (dulu batang putih di tepi atas layar), neon dinding 3.5-4.5 -> 2.4-2.8.
//  - Latar: gradasi cahaya kota (haze) + skyline 0.9 -> 1.35, dua panel softbox vertikal (garis pantul
//    panjang di bodi), neon dinding & panel juga dicerminkan di bawah lantai basah (murah: 4 kubus).
//  - Lampu: key 60 -> 26, rim 45 -> 38, + fill dari bawah-depan (mati di Low). Ambient Trilight.
//  - Kamera: jarak 6.4 -> 5.4, FOV 36 -> 33, target 0.55 m, pitch 8 deg, framing menu/garasi.
//  - OnDestroy memulihkan ambient/fog/pantulan sebelumnya (dulu suasana showroom terbawa ke balap).
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public class ShowroomStage : MonoBehaviour
    {
        public static readonly Vector3 Origin = new Vector3(0f, 0f, -2000f);
        public const int CarLayer = 8;

        public CarLook Look { get; private set; }
        public CarRig Rig { get; private set; }   // integrasi: Bootstrap memakai Rig untuk cat/livery live
        public float AutoSpinDegPerSec = 7f;
        public float ScreenShiftDeg = 11f;   // + = mobil ke kanan layar, - = ke kiri
        public float Distance = 5.4f;
        public float Fov = 33f;
        public float Pitch = 8f;
        public float TargetHeight = 0.55f;

        Camera cam;
        Transform turntable;
        float spin = 35f, orbitYaw, orbitVel, shiftNow;

        // snapshot RenderSettings sebelum showroom
        AmbientMode prevAmbMode; Color prevSky, prevEq, prevGround, prevAmb;
        bool prevFog; FogMode prevFogMode; Color prevFogColor; float prevFogDensity;

        public static ShowroomStage Create(Camera cam, string carPrefab, Color paint, int livery = 0)
        {
            var root = new GameObject("Showroom");
            root.transform.position = Origin;
            var s = root.AddComponent<ShowroomStage>();
            s.cam = cam;
            s.SnapshotRenderSettings();
            s.BuildRoom();
            s.SpawnCar(carPrefab, paint, livery);
            s.shiftNow = s.ScreenShiftDeg;
            return s;
        }

        public void SetFraming(bool garage) => ScreenShiftDeg = garage ? -12f : 11f;

        // integrasi: stage di-toggle SetActive oleh Bootstrap (bukan Destroy),
        // jadi suasana ruangan diterapkan ulang tiap masuk layar showroom.
        public void ApplyRoomSettings()
        {
            GraphicsSetup.SetSceneLook(SceneLook.Showroom);
            GraphicsSetup.ApplyEnvironment(studio: true, intensity: 1.15f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.12f, 0.20f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.06f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.035f, 0.035f, 0.075f);
            RenderSettings.fogDensity = 0.018f;
        }
        public void Orbit(float deltaPixels) => orbitVel += deltaPixels * 0.25f;

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            spin += AutoSpinDegPerSec * dt;
            orbitYaw += orbitVel * dt;
            orbitVel = Mathf.Lerp(orbitVel, 0f, 1f - Mathf.Exp(-4f * dt));
            shiftNow = Mathf.Lerp(shiftNow, ScreenShiftDeg, 1f - Mathf.Exp(-6f * dt)); // transisi halus menu<->garasi
            if (turntable != null) turntable.localRotation = Quaternion.Euler(0f, spin, 0f);

            if (cam == null) return;
            Vector3 target = Origin + Vector3.up * TargetHeight;
            Quaternion q = Quaternion.Euler(Pitch, 20f + orbitYaw, 0f);
            cam.transform.position = target + q * (Vector3.back * Distance);
            cam.transform.LookAt(target);
            cam.transform.Rotate(0f, -shiftNow, 0f, Space.World);
            cam.fieldOfView = Fov;
        }

        void SnapshotRenderSettings()
        {
            prevAmbMode = RenderSettings.ambientMode; prevAmb = RenderSettings.ambientLight;
            prevSky = RenderSettings.ambientSkyColor; prevEq = RenderSettings.ambientEquatorColor;
            prevGround = RenderSettings.ambientGroundColor;
            prevFog = RenderSettings.fog; prevFogMode = RenderSettings.fogMode;
            prevFogColor = RenderSettings.fogColor; prevFogDensity = RenderSettings.fogDensity;
        }

        void OnDestroy()
        {
            RenderSettings.ambientMode = prevAmbMode; RenderSettings.ambientLight = prevAmb;
            RenderSettings.ambientSkyColor = prevSky; RenderSettings.ambientEquatorColor = prevEq;
            RenderSettings.ambientGroundColor = prevGround;
            RenderSettings.fog = prevFog; RenderSettings.fogMode = prevFogMode;
            RenderSettings.fogColor = prevFogColor; RenderSettings.fogDensity = prevFogDensity;
            // pantulan & langit: kembali ke lingkungan jalan kota (bukan studio)
            GraphicsSetup.ApplyEnvironment(studio: false, intensity: 1f);
            GraphicsSetup.SetSceneLook(SceneLook.Race);
        }

        // ---------------- ruangan ----------------
        void BuildRoom()
        {
            bool low = GraphicsSetup.Tier == GfxTier.Low;
            GraphicsSetup.SetSceneLook(SceneLook.Showroom);
            GraphicsSetup.ApplyEnvironment(studio: true, intensity: 1.15f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.12f, 0.20f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.06f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.035f, 0.035f, 0.075f);
            RenderSettings.fogDensity = 0.018f;

            var lit = Shader.Find("Universal Render Pipeline/Lit");

            // lantai epoxy basah: semi-transparan agar mobil cermin & neon cermin di bawahnya terlihat
            var floorMat = new Material(lit) { name = "LantaiShowroom" };
            floorMat.SetColor("_BaseColor", new Color(0.022f, 0.026f, 0.036f, 0.80f));
            floorMat.SetFloat("_Metallic", 0f);
            floorMat.SetFloat("_Smoothness", 0.9f);
            CarMaterials.MakeTransparent(floorMat, preserveSpecular: true);
            Quad("Lantai", Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(40f, 40f, 1f), floorMat);

            // dinding belakang + skyline + haze cahaya kota
            var wallMat = new Material(lit) { name = "DindingShowroom" };
            wallMat.SetColor("_BaseColor", new Color(0.03f, 0.034f, 0.045f));
            wallMat.SetFloat("_Smoothness", 0.35f);
            Quad("Dinding", new Vector3(0f, 4f, 9f), Quaternion.identity, new Vector3(40f, 8f, 1f), wallMat);
            Quad("JendelaKota", new Vector3(0f, 3.4f, 8.9f), Quaternion.identity, new Vector3(18f, 5.5f, 1f),
                 Res.FxMat("SkylineShowroom", new Color(1.35f, 1.35f, 1.45f, 1f), "skyline", additive: false));
            var haze = Glow("HazeKota", new Color(0.55f, 0.28f, 0.9f, 0.55f), shape: 0f, edge: 0.5f);
            if (haze != null)
                Quad("HazeKota", new Vector3(0f, 1.6f, 8.8f), Quaternion.identity, new Vector3(20f, 3.2f, 1f), haze);

            // strip atap & neon (HDR > 1.2 kena bloom, tapi tidak menyilaukan)
            Color strip = new Color(2.2f, 2.2f, 2.4f);
            Bar("StripAtap0", new Vector3(0f, 4.6f, -1.6f), new Vector3(7f, 0.06f, 0.25f), strip);
            Bar("StripAtap1", new Vector3(0f, 4.6f, 0f), new Vector3(7f, 0.06f, 0.25f), strip);
            Bar("StripAtap2", new Vector3(0f, 4.6f, 1.6f), new Vector3(7f, 0.06f, 0.25f), strip);
            Color cyan = new Color(0f, 2.0f, 2.8f), magenta = new Color(2.8f, 0.25f, 2.0f);
            BarMirrored("NeonKiri", new Vector3(-7.5f, 2.2f, 8.8f), new Vector3(0.12f, 3.8f, 0.12f), cyan);
            BarMirrored("NeonKanan", new Vector3(7.5f, 2.2f, 8.8f), new Vector3(0.12f, 3.8f, 0.12f), magenta);
            Bar("NeonLantai", new Vector3(0f, 0.02f, 3.4f), new Vector3(9f, 0.02f, 0.06f), new Color(0f, 1.4f, 2.0f));
            // softbox vertikal di belakang-samping mobil: garis pantul panjang di pintu & spatbor
            Color soft = new Color(1.5f, 1.55f, 1.7f);
            BarMirrored("SoftboxKiri", new Vector3(-4.2f, 1.6f, 5.2f), new Vector3(0.5f, 2.8f, 0.05f), soft);
            BarMirrored("SoftboxKanan", new Vector3(4.2f, 1.6f, 5.2f), new Vector3(0.5f, 2.8f, 0.05f), soft);

            // glow lembut di lantai bawah mobil (pengganti trapesium putih)
            var pool = Glow("KolamLantai", new Color(0.0f, 0.5f, 0.75f, 0.28f), shape: 1f, edge: 0.4f);
            if (pool != null)
                Quad("KolamLantai", new Vector3(0f, 0.012f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(7.5f, 4.5f, 1f), pool);

            bool hi = GraphicsSetup.Tier == GfxTier.High;
            Spot("KeyLight", new Vector3(0f, 6f, -3.5f), new Color(1f, 0.97f, 0.92f), 26f, 14f, 60f, hi);
            Spot("RimCyan", new Vector3(-5f, 3f, 5f), new Color(0.1f, 0.85f, 1f), 38f, 14f, 50f, false);
            Spot("RimMagenta", new Vector3(5f, 3f, 5f), new Color(1f, 0.2f, 0.75f), 38f, 14f, 50f, false);
            if (!low) Spot("FillBawah", new Vector3(0f, 0.6f, -6f), new Color(0.55f, 0.65f, 1f), 7f, 10f, 70f, false);
        }

        Material Glow(string name, Color tint, float shape, float edge)
        {
            var m = CarMaterials.SoftGroundGlow(tint);
            if (m == null) return null;
            m.name = name;
            m.SetFloat("_Shape", shape);
            m.SetFloat("_EdgeSoft", edge);
            return m;
        }

        GameObject Quad(string name, Vector3 localPos, Quaternion rot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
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

        // batang neon + salinannya di bawah lantai (terlihat lewat lantai semi-transparan = pantulan basah)
        void BarMirrored(string name, Vector3 localPos, Vector3 size, Color hdr)
        {
            Bar(name, localPos, size, hdr);
            Bar(name + "_Pantulan", new Vector3(localPos.x, -localPos.y, localPos.z), size, hdr * 0.6f);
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
            l.renderMode = LightRenderMode.ForcePixel;
        }

        // ---------------- mobil + cermin ----------------
        void SpawnCar(string prefabPath, Color paint, int livery)
        {
            // integrasi: mobil showroom memakai CarRig yang sama dengan gameplay
            // agar decal livery garasi + ganti cat live tampil (prefab mentah
            // Lovable tidak punya decal). Cermin dibangun dari renderer rig,
            // quad tanah NeonKolong dibuang BuildMirror (anti trapesium ganda).
            string prefabName = prefabPath.Substring(prefabPath.LastIndexOf('/') + 1);
            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(transform, false);
            Rig = CarRig.Create(prefabName, paint, livery, isPlayer: false, hero: true);
            Rig.transform.SetParent(turntable, false);
            Rig.transform.localPosition = Vector3.zero;
            Look = Rig.Look;
            BuildMirror(Rig.gameObject, turntable);
        }

        // Salinan cermin dibangun ulang HANYA dari MeshFilter+MeshRenderer bodi mobil: tanpa Rigidbody,
        // collider, script, partikel, lampu, dan tanpa quad tanah/efek transparan (sumber trapesium ganda).
        static GameObject BuildMirror(GameObject car, Transform parent)
        {
            var root = new GameObject("PantulanMobil");
            root.transform.SetParent(parent, false);
            root.transform.localScale = new Vector3(1f, -1f, 1f);
            Matrix4x4 toCar = parent.worldToLocalMatrix;   // ruang turntable (termasuk transform lokal prefab)
            foreach (var r in car.GetComponentsInChildren<MeshRenderer>(false))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !r.enabled) continue;
                var mat0 = r.sharedMaterial;
                if (mat0 == null || mat0.name.StartsWith("GlowBawahMobil")) continue;
                if (CarMaterials.IsGroundQuad(r, car.transform)) continue;
                if (mat0.renderQueue >= (int)RenderQueue.Transparent - 10 && mat0.name != "Kaca") continue;

                Matrix4x4 m = toCar * r.transform.localToWorldMatrix;
                var go = new GameObject(r.name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = m.GetColumn(3);
                go.transform.localRotation = m.rotation;
                go.transform.localScale = m.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = r.sharedMaterials;   // shared: SetPaint ikut mengubah pantulan
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.layer = CarLayer;
            }
            return root;
        }

        static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }
}
