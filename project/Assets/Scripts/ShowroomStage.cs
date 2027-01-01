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
        public float AutoSpinDegPerSec = 5.5f;
        public float ScreenShiftDeg = 11f;   // + = mobil ke kanan layar, - = ke kiri
        public float Distance = 4.95f;
        public float Fov = 34f;
        public float Pitch = 7.5f;
        public float TargetHeight = 0.58f;

        Camera cam;
        Transform turntable;
        float spin = -18f, orbitYaw, orbitVel, shiftNow;

        // snapshot RenderSettings sebelum showroom
        AmbientMode prevAmbMode; Color prevSky, prevEq, prevGround, prevAmb;
        bool prevFog; FogMode prevFogMode; Color prevFogColor; float prevFogDensity;

        public static ShowroomStage Create(Camera cam, string carPrefab, Color paint, int livery = 0, string modelKey = null)
        {
            var root = new GameObject("Showroom");
            root.transform.position = Origin;
            var s = root.AddComponent<ShowroomStage>();
            s.cam = cam;
            s.SnapshotRenderSettings();
            s.BuildRoom();
            s.SpawnCar(carPrefab, paint, livery, modelKey);
            s.BuildPanggung();
            s.shiftNow = s.ScreenShiftDeg;
            return s;
        }

        // v0.4.0: menu = mobil dilihat dari belakang 3/4 (lampu merah, sesuai konsep);
        // garasi/pilih mobil = 3/4 depan. Mobil berayun pelan, tidak berputar terus.
        float spinBase = -18f;
        float screenCenter = 0.34f;   // pusat mobil di layar: -1 kiri .. +1 kanan
        float fitDistance;
        // tengah = layar GARASI remake: mobil di tengah, panggung berputar terus
        bool tengah;
        float jedaPutar, pitchKini = 7.5f, targetKini = 0.58f;
        Transform panggung, panggungPutar;
        static float spinTersimpan = 148f;
        bool baruDibuat = true;
        public void SetFraming(bool garage, bool tengah = false)
        {
            this.tengah = tengah;
            screenCenter = tengah ? -0.11f : garage ? -0.385f : 0.34f;
            spinBase = garage ? 148f : -18f;
            // showroom dibangun ulang tiap ganti mobil: lanjutkan sudut panggung, jangan meloncat
            if (tengah && baruDibuat) spin = spinTersimpan;
            if (panggung != null) panggung.gameObject.SetActive(tengah);
            if (panggungPutar != null) panggungPutar.gameObject.SetActive(tengah);
        }
        public void PutarPanggung(float deltaPixels) { spin += deltaPixels * 0.35f; jedaPutar = 2.5f; }

        // integrasi: stage di-toggle SetActive oleh Bootstrap (bukan Destroy),
        // jadi suasana ruangan diterapkan ulang tiap masuk layar showroom.
        public void ApplyRoomSettings()
        {
            GraphicsSetup.SetSceneLook(SceneLook.Showroom);
            GraphicsSetup.ApplyEnvironment(studio: true, intensity: 1.35f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.30f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.19f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.08f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.07f, 0.13f);
            RenderSettings.fogDensity = 0.012f;
        }
        public void Orbit(float deltaPixels) => orbitVel += deltaPixels * 0.25f;

        // mode SHOWROOM: lampu sorot pameran, putaran penuh 20 detik
        bool pameran;
        GameObject lampuPameran;
        public void SetPameran(bool aktif)
        {
            pameran = aktif;
            if (aktif && lampuPameran == null) BangunLampuPameran();
            if (lampuPameran != null) lampuPameran.SetActive(aktif);
        }
        void BangunLampuPameran()
        {
            lampuPameran = new GameObject("LampuPameran");
            lampuPameran.transform.SetParent(transform, false);
            Sorot(new Vector3(0f, 4.4f, -0.6f), new Color(1f, 0.96f, 0.9f), 40f, 62f);
            if (GraphicsSetup.Tier == GfxTier.Low) return;
            Sorot(new Vector3(-3.4f, 3.2f, 2.2f), new Color(0.3f, 0.85f, 1f), 22f, 55f);
            Sorot(new Vector3(3.4f, 3.2f, 2.2f), new Color(1f, 0.35f, 0.75f), 20f, 55f);
        }
        void Sorot(Vector3 posisi, Color warna, float intensitas, float sudut)
        {
            var go = new GameObject("Sorot");
            go.transform.SetParent(lampuPameran.transform, false);
            go.transform.localPosition = posisi;
            go.transform.LookAt(transform.position + Vector3.up * 0.5f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot; l.color = warna; l.intensity = intensitas;
            l.range = 11f; l.spotAngle = sudut; l.shadows = LightShadows.None;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (tengah)
            {
                if (jedaPutar > 0f) jedaPutar -= dt; else spin = Mathf.Repeat(spin + 9f * dt, 360f);
            }
            else spin = Mathf.LerpAngle(spin, spinBase + Mathf.Sin(Time.unscaledTime * 0.35f) * 13f, 1f - Mathf.Exp(-3f * dt));
            orbitYaw += orbitVel * dt;
            orbitVel = Mathf.Lerp(orbitVel, 0f, 1f - Mathf.Exp(-4f * dt));
            // v0.4.2: jarak & geser dihitung dari ukuran model dan rasio layar,
            // supaya mobil selalu utuh di area kosong (dulu terpotong di layar Pilih Mobil).
            float tanH = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * (cam != null ? cam.aspect : 16f / 9f);
            float length = Rig != null ? Mathf.Max(Rig.Bounds.size.x, Rig.Bounds.size.z) : 4.5f;
            fitDistance = Mathf.Clamp(length * 1.12f / (2f * tanH * (tengah ? 0.47f : 0.56f)), Distance, 12f);
            ScreenShiftDeg = Mathf.Atan(screenCenter * tanH) * Mathf.Rad2Deg;
            if (baruDibuat && tengah) { shiftNow = ScreenShiftDeg; pitchKini = 11f; targetKini = 0.40f; }
            baruDibuat = false;
            if (tengah) spinTersimpan = spin;
            shiftNow = Mathf.Lerp(shiftNow, ScreenShiftDeg, 1f - Mathf.Exp(-6f * dt)); // transisi halus menu<->garasi
            if (turntable != null) turntable.localRotation = Quaternion.Euler(0f, spin, 0f);

            if (cam == null) return;
            float halus = 1f - Mathf.Exp(-6f * dt);
            pitchKini = Mathf.Lerp(pitchKini, tengah ? 11f : Pitch, halus);
            targetKini = Mathf.Lerp(targetKini, tengah ? 0.40f : TargetHeight, halus);
            Vector3 target = Origin + Vector3.up * targetKini;
            Quaternion q = Quaternion.Euler(pitchKini, 20f + orbitYaw, 0f);
            cam.transform.position = target + q * (Vector3.back * fitDistance);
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
            var wetShader = MidnightRush.Graphics.DayLookFix.Load("MRRoad");
            var floorMat = new Material(wetShader != null ? wetShader : lit) { name = "LantaiShowroom" };
            floorMat.SetColor("_BaseColor", new Color(0.016f, 0.022f, 0.038f, 0.80f));
            floorMat.SetFloat("_Metallic", 0f);
            floorMat.SetFloat("_Smoothness", 0.9f);
            CarMaterials.MakeTransparent(floorMat, preserveSpecular: false);
            Quad("Lantai", Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(40f, 40f, 1f), floorMat);

            // dinding belakang + skyline + haze cahaya kota
            var wallMat = new Material(lit) { name = "DindingShowroom" };
            wallMat.SetColor("_BaseColor", new Color(0.03f, 0.034f, 0.045f));
            wallMat.SetFloat("_Smoothness", 0.35f);
            Quad("Dinding", new Vector3(0f, 4f, 9f), Quaternion.identity, new Vector3(40f, 8f, 1f), wallMat);
            var cityShader = MidnightRush.Graphics.DayLookFix.Load("MRCityWindow");
            if (cityShader != null)
                Quad("JendelaKota", new Vector3(0f, 2.9f, 8.9f), Quaternion.identity, new Vector3(19f, 5.8f, 1f),
                     new Material(cityShader) { name = "JendelaKota" });

            // strip atap & neon (HDR > 1.2 kena bloom, tapi tidak menyilaukan)
            Color strip = new Color(0.55f, 0.85f, 1.1f);
            Bar("StripAtap0", new Vector3(0f, 4.6f, -1.6f), new Vector3(7f, 0.04f, 0.07f), strip);
            Bar("StripAtap1", new Vector3(0f, 4.6f, 0f), new Vector3(7f, 0.04f, 0.07f), strip);
            Bar("StripAtap2", new Vector3(0f, 4.6f, 1.6f), new Vector3(7f, 0.04f, 0.07f), strip);
            Color cyan = new Color(0f, 1.2f, 1.6f), magenta = new Color(1.5f, 0.1f, 0.8f);
            BarMirrored("NeonKiri", new Vector3(-7.2f, 2.2f, 8.6f), new Vector3(0.06f, 3.8f, 0.06f), cyan);
            BarMirrored("NeonKanan", new Vector3(7.2f, 2.2f, 8.6f), new Vector3(0.06f, 3.8f, 0.06f), magenta);
            Bar("NeonLantai", new Vector3(0f, 0.02f, 3.4f), new Vector3(9.5f, 0.02f, 0.07f), new Color(0f, 1.15f, 1.45f));
            // kusen pintu garasi terbuka
            var frame = CarMaterials.Emissive("Kusen", Color.black);
            foreach (float x in new[] { -9.6f, -3.2f, 3.2f, 9.6f })
                Quad("Kusen", new Vector3(x, 3f, 8.85f), Quaternion.identity, new Vector3(0.12f, 6f, 1f), frame);
            BarMirrored("GarisMagenta", new Vector3(9.9f, 1.4f, 7.5f), new Vector3(0.05f, 0.05f, 3f), magenta);

            // glow lembut di lantai bawah mobil (pengganti trapesium putih)
            var pool = Glow("KolamLantai", new Color(0.0f, 0.5f, 0.75f, 0.28f), shape: 1f, edge: 0.4f);
            if (pool != null)
                Quad("KolamLantai", new Vector3(0f, 0.012f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(7.5f, 4.5f, 1f), pool);

            bool hi = GraphicsSetup.Tier == GfxTier.High;
            Spot("KeyLight", new Vector3(0f, 6f, -3.5f), new Color(0.96f, 0.98f, 1f), 36f, 16f, 65f, hi);
            Spot("RimCyan", new Vector3(-5f, 3f, 5f), new Color(0.05f, 0.88f, 1f), 46f, 15f, 55f, false);
            Spot("RimHangat", new Vector3(5f, 3f, 5f), new Color(0.85f, 0.92f, 1f), 34f, 15f, 55f, false);
            if (!low) Spot("FillBawah", new Vector3(0f, 0.7f, -5.8f), new Color(0.58f, 0.74f, 1f), 14f, 12f, 75f, false);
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

        // ---------------- panggung putar neon (layar GARASI) ----------------
        void BuildPanggung()
        {
            float panjang = Rig != null ? Mathf.Max(Rig.Bounds.size.x, Rig.Bounds.size.z) : 4.5f;
            float r = panjang * 0.64f;
            panggung = new GameObject("Panggung").transform;
            panggung.SetParent(transform, false);
            panggungPutar = new GameObject("PanggungPutar").transform;
            panggungPutar.SetParent(turntable != null ? turntable : transform, false);
            Color cyan = new Color(0f, 1.3f, 1.8f), biru = new Color(0.05f, 0.35f, 1.6f);
            Cincin(panggung, "CincinLuar", r, r + 0.075f, 0.012f, cyan, 0f, 1, 1f);
            Cincin(panggung, "CincinDalam", r * 0.86f, r * 0.86f + 0.028f, 0.010f, biru, 0f, 1, 1f);
            Cincin(panggung, "CincinPantul", r + 0.11f, r + 0.23f, -0.03f, cyan * 0.45f, 0f, 1, 1f);
            // segmen di piringan ikut berputar bersama mobil
            Cincin(panggungPutar, "CincinSegmen", r * 0.91f, r * 0.96f, 0.014f, cyan * 0.8f, 0f, 24, 0.45f);
            panggung.gameObject.SetActive(false);
            panggungPutar.gameObject.SetActive(false);

            // bingkai garasi di depan jendela kota
            var tiang = new Color(0.02f, 0.9f, 1.4f);
            BarMirrored("TiangKiri", new Vector3(-5.6f, 1.9f, 8.4f), new Vector3(0.06f, 3.6f, 0.06f), tiang);
            BarMirrored("TiangKanan", new Vector3(5.6f, 1.9f, 8.4f), new Vector3(0.06f, 3.6f, 0.06f), new Color(1.4f, 0.1f, 0.9f));
            Bar("BalokAtas", new Vector3(0f, 3.75f, 8.4f), new Vector3(11.2f, 0.06f, 0.06f), tiang * 0.7f);
        }

        void Cincin(Transform induk, string nama, float dalam, float luar, float y, Color hdr, float mulai, int potong, float isi)
        {
            const int Ruas = 96;
            int perPotong = Mathf.Max(1, Ruas / potong);
            var v = new System.Collections.Generic.List<Vector3>();
            var n = new System.Collections.Generic.List<Vector3>();
            var tri = new System.Collections.Generic.List<int>();
            for (int s = 0; s < potong; s++)
            {
                float a0 = mulai + Mathf.PI * 2f * s / potong, lebar = Mathf.PI * 2f / potong * isi;
                for (int i = 0; i <= perPotong; i++)
                {
                    float a = a0 + lebar * i / perPotong;
                    var arah = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v.Add(arah * dalam); v.Add(arah * luar); n.Add(Vector3.up); n.Add(Vector3.up);
                    if (i == perPotong) continue;
                    int b = v.Count - 2;
                    tri.Add(b); tri.Add(b + 2); tri.Add(b + 1);
                    tri.Add(b + 1); tri.Add(b + 2); tri.Add(b + 3);
                }
            }
            var mesh = new Mesh { name = nama };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = CarMaterials.Emissive(nama, hdr);
            mr.shadowCastingMode = ShadowCastingMode.Off;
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
        void SpawnCar(string prefabPath, Color paint, int livery, string modelKey = null)
        {
            // integrasi: mobil showroom memakai CarRig yang sama dengan gameplay
            // agar decal livery garasi + ganti cat live tampil (prefab mentah
            // Lovable tidak punya decal). Cermin dibangun dari renderer rig,
            // quad tanah NeonKolong dibuang BuildMirror (anti trapesium ganda).
            string prefabName = prefabPath.Substring(prefabPath.LastIndexOf('/') + 1);
            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(transform, false);
            Rig = CarRig.Create(prefabName, paint, livery, isPlayer: false, hero: true, modelKey: modelKey);
            Rig.transform.SetParent(turntable, false);
            Rig.transform.localPosition = Vector3.zero;
            Look = Rig.Look;
            BuildMirror(Rig.gameObject, turntable);
            MidnightRush.Graphics.CarLights.Dress(Rig);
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
