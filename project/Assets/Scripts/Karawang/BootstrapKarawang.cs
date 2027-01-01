// =============================================================================
//  Midnight Rush - mode JELAJAH KARAWANG (tambahan; arena balap tidak diubah).
//  Partial Bootstrap: memakai mobil, fisika, kamera, dan garasi yang sudah ada.
//  Jelajah bebas: tidak ada dinding tepi jalan; yang menahan hanya benda terlihat.
//  Tanpa polisi/bounty/Heat/safe house (dibuang total lokal, MRGerbangC.Aktif=false).
//  Data peta: (c) OpenStreetMap contributors, ODbL.
// =============================================================================
using System;
using System.Collections.Generic;
using MidnightRush.Karawang;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        [Serializable] class KwStart { public float x, z, tx, tz, lebar; public string jalan; }
        [Serializable] class KwTempat { public string label, jenis, jalan; public float x, z, tx, tz, sx, sz, lebar; }
        [Serializable] class KwBatas { public float minX, maxX, minZ, maxZ; }
        // titik safe house patch tidak dipakai
        [Serializable] class KwTitik { public KwStart start; public KwBatas batas; public KwTempat[] bengkel, misi, tempat; }

        const float KwPetaPad = 300f, KwJendelaPeta = 1400f, KwAspekMini = 248f / 284f;

        bool diKarawang;
        MRKarawangGraf kwGraf;
        KwTitik kwTitik;
        MRKarawangDunia kwDunia;
        Transform kwRoot;
        Vector3 kwAsal;                      // global = lokal + kwAsal (floating origin)
        int kwSegPemain = -1, kwBengkelIdx = -1;
        float kwHitung, kwPetunjukSisa;
        bool kwPetaBesar, kwSentuhDinding;
        MRKarawangRinci kwRinci;
        MRKwMedan kwMedan;
        string kwJalanKecil;
        MRPermukaan kwPermukaan;
        bool kwFisikaDisimpan;
        float kwGripAsli, kwTraksiAsli, kwRemAsli, kwLajuAsli, kwHambatAsli;

        readonly List<MRKarawangMobil> kwTraffic = new List<MRKarawangMobil>();
        readonly List<CarRig> kwTrafficRig = new List<CarRig>();

        // misi beacon
        int kwMisiAsal = -1, kwMisiTuju = -1;
        float kwMisiSisa, kwMisiJarak;
        Transform kwBeacon;

        // HUD
        GameObject kwHud, kwPetaPanel;
        RawImage kwPetaMini, kwPetaPenuh;
        Text kwJudul, kwPetunjuk;
        readonly List<Image> kwDotMini = new List<Image>();
        readonly List<Image> kwDotBesar = new List<Image>();

        Vector3 KwGlobal(Vector3 lokal) => lokal + kwAsal;
        Vector3 KwLokal(float x, float z, float y = 0f) => new Vector3(x - kwAsal.x, y, z - kwAsal.z);

        // ================= Siapkan (dipanggil sekali dari Awake) =================
        void SiapkanKarawang()
        {
            // Masuk Jelajah Karawang lewat tombol JELAJAH di menu utama
            // (jelajah lama diganti Karawang), tidak ada tombol melayang.
            var rt = Rect(hudRoot.transform, "HudKarawang", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            kwHud = rt.gameObject;
            var tl = new Vector2(0, 1); var tr = Vector2.one;
            Btn(rt, "‹ KELUAR", tl, tl, new Vector2(40, -116), new Vector2(250, -48), ExitRace, false, 32);
            kwJudul = Txt(rt, "", 28, Palette.Cyan, TextAnchor.MiddleLeft, tl, tl, new Vector2(360, -104), new Vector2(1000, -60));
            kwPetunjuk = Txt(rt, "", 34, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.83f), new Vector2(0.82f, 0.83f), new Vector2(0, -30), new Vector2(0, 30));
            Btn(rt, "PETA", tr, tr, new Vector2(-230, -262), new Vector2(-40, -182), () => KwPetaBesar(true), false, 30);
            Txt(rt, "© OpenStreetMap contributors (ODbL)", 16, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleLeft,
                tl, tl, new Vector2(40, -470), new Vector2(420, -444), italic: false);

            // peta penuh
            var pp = Rect(hudRoot.transform, "PetaKarawang", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            kwPetaPanel = pp.gameObject;
            Img(pp, "Gelap", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0.96f));
            var bingkai = Rect(pp, "Gambar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            kwPetaPenuh = bingkai.gameObject.AddComponent<RawImage>();
            Btn(pp, "‹ TUTUP", tl, tl, new Vector2(40, -116), new Vector2(250, -48), () => KwPetaBesar(false), false, 32);
            Txt(pp, "KARAWANG — CIKAMPEK\nbiru: bengkel\nemas: beacon misi\nputih: kamu\n\n© OpenStreetMap\ncontributors (ODbL)", 24,
                Color.white, TextAnchor.UpperLeft, tl, tl, new Vector2(40, -520), new Vector2(330, -150), italic: false);
            kwPetaPanel.SetActive(false);

            kwHud.SetActive(false);
            pausePanel.transform.SetAsLastSibling();
        }

        // ================= Mulai / selesai =================
        bool KwMuatData()
        {
            if (kwGraf != null) return true;
            try
            {
                var tg = Resources.Load<TextAsset>("Karawang/graf");
                var tt = Resources.Load<TextAsset>("Karawang/titik");
                kwTitik = JsonUtility.FromJson<KwTitik>(tt.text);
                kwGraf = MRKarawangGraf.Baca(tg.bytes);
                Resources.UnloadAsset(tg);
                return true;
            }
            catch (Exception e) { Debug.LogError("[MR_KARAWANG] gagal memuat data: " + e); kwGraf = null; return false; }
        }

        void StartKarawang()
        {
            if (startingRace || diKarawang) return;
            if (TolakMobilDitahan()) return;
            if (!KwMuatData()) return;
            if (cutscene != null) cutscene.Batalkan();
            BersihkanKejaran();
            ResetModeP9();
            duelAktif = false;
            jelajahHalimun = false;
            tantangan = MRJenisTantangan.Tidak;
            SetPratinjau(-1);
            streaming.Batalkan();
            if (traffic != null) traffic.Bersihkan();
            BersihkanIsiDistrik();
            foreach (var ai in aiCars) if (ai.Rig != null) Destroy(ai.Rig.gameObject);
            aiCars.Clear();
            if (trackRoot != null) Destroy(trackRoot);   // dunia arena dilepas, dibangun ulang saat balap
            trackRoot = null; spline = null; bengkel = null; builtArena = -1;
            ResetPetaKecil();

            MRGerbangB.Mode = MRGameMode.Jelajah;
            diKarawang = true;
            var s = kwTitik.start;
            kwAsal = new Vector3(Mathf.Round(s.x / 1000f) * 1000f, 0f, Mathf.Round(s.z / 1000f) * 1000f);
            kwRoot = new GameObject("MR_Karawang").transform;
            kwDunia = kwRoot.gameObject.AddComponent<MRKarawangDunia>();
            try { kwDunia.Siapkan(); }
            catch (Exception e) { Debug.LogError("[MR_KARAWANG] " + e); AkhiriKarawang(); return; }
            kwDunia.Asal = kwAsal;

            SiapkanMobilPemain(0);
            AturStatMobil();
            autoplay = false;
            try { KwSiapkanBebas(); }
            catch (Exception e) { Debug.LogError("[MR_KARAWANG] " + e); AkhiriKarawang(); return; }
            KwTaruhPemain(new Vector3(s.x, 0f, s.z), Mathf.Atan2(s.tx, s.tz) * Mathf.Rad2Deg);
            player.NitroMeter = 0.65f; player.DriftScore = 0; player.DriftChain = 0;
            raceTime = 0; phase = RacePhase.Racing; paused = false; Time.timeScale = 1f;
            pausePanel.SetActive(false);
            hudMsg.text = ""; hudCount.text = "";
            kwMisiAsal = kwMisiTuju = -1; kwBengkelIdx = -1;

            KwPasangBanner();
            KwBangunPeta();
            KwSpawnTraffic();
            engineSrc.Play(); driftSrc.Play();
            MRAudioPack.RaceStart();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            Show(Screen.Balap);
            KwAturHud(true);
            KwPasangKamera();
        }

        void KwPasangKamera()
        {
            if (camRig != null) camRig.Dispose();
            camRig = MRRaceCamera.Create(cam, playerRig);
            cam.farClipPlane = 1100f;
            FeedCameraTelemetry();
        }

        void KwTaruhPemain(Vector3 global, float heading)
        {
            player.Pos = global - kwAsal;
            player.Vel = Vector3.zero;
            player.Drifting = false;
            player.HeadingDeg = heading;
            kwDunia.Asal = kwAsal;
            kwDunia.Perbarui(global, 16);   // muat penuh sekali agar tidak jatuh ke ruang kosong
            if (kwRinci != null) { kwRinci.Asal = kwAsal; kwRinci.Perbarui(global, true); }
            playerRig.transform.position = player.Pos;
            playerRig.transform.rotation = Quaternion.Euler(0, heading, 0);
            skidL.Clear(); skidR.Clear();
        }

        void AkhiriKarawang()
        {
            if (!diKarawang) return;
            diKarawang = false;
            if (kwPetaBesar) KwPetaBesar(false);
            foreach (var r in kwTrafficRig) if (r != null) Destroy(r.gameObject);
            kwTrafficRig.Clear(); kwTraffic.Clear();
            if (kwDunia != null) kwDunia.Bersihkan();
            KwAkhiriBebas();
            if (kwRoot != null) Destroy(kwRoot.gameObject);
            kwRoot = null; kwDunia = null; bengkel = null; kwBeacon = null; kwBengkelIdx = -1;
            if (kwPetaMini != null) Destroy(kwPetaMini.gameObject);
            kwPetaMini = null; kwPetaPenuh.texture = null;
            foreach (var d in kwDotMini) if (d != null) Destroy(d.gameObject);
            foreach (var d in kwDotBesar) if (d != null) Destroy(d.gameObject);
            kwDotMini.Clear(); kwDotBesar.Clear();
            KwAturHud(false);
            cam.farClipPlane = 900f;
            MRGerbangB.Mode = MRGameMode.Balap;
            Resources.UnloadUnusedAssets();
        }

        void KwAturHud(bool kw)
        {
            hudPos.transform.parent.gameObject.SetActive(!kw);
            hudLap.transform.parent.gameObject.SetActive(!kw);
            autoplayText.transform.parent.gameObject.SetActive(!kw);
            var ulang = pausePanel.transform.Find("Btn_ULANG BALAP");
            if (ulang != null) ulang.gameObject.SetActive(!kw);
            hudJelajah.SetActive(false);
            kwHud.SetActive(kw);
            if (titikBengkel != null) titikBengkel.gameObject.SetActive(false);
            for (int i = 1; i < mapDots.Length; i++) mapDots[i].gameObject.SetActive(false);
        }

        // dipanggil Show(): kota hanya terlihat di layar balap, pencahayaan diterapkan ulang
        void KwSetelahShow(Screen s)
        {
            if (!diKarawang) return;
            if (kwRoot != null) kwRoot.gameObject.SetActive(s == Screen.Balap);
            // suasana malam kota hidup (lampu toko, jendela, jalan basah)
            if (s == Screen.Balap) { MidnightRush.Graphics.DayLookFix.EnterKarawangMalam(); cam.farClipPlane = 1100f; }
        }

        void KwPasangBanner()
        {
            var s = kwTitik.start;
            var maju = new Vector3(s.tx, 0f, s.tz);
            var b = Arenas.StartBanner.Place(kwRoot, KwLokal(s.x, s.z), maju, Vector3.Cross(Vector3.up, maju), s.lebar * 0.5f, 0f, 25f, -1f, "_Karawang");
            b.transform.SetParent(kwRoot, true);
        }

        // ================= Loop =================
        void UpdateKarawang(float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            if (bengkel != null && bengkel.State == MRBengkelState.Masuk) { KwUpdateMasuk(dt); return; }
            if (bengkel != null && bengkel.State == MRBengkelState.Keluar) { KwUpdateKeluar(dt); return; }

            var input = ReadInput();
            lastBrake = input.Brake;
            bool wasNitro = player.NitroActive;
            for (float sisa = dt; sisa > 0f; sisa -= 1f / 120f)
            {
                float langkah = Mathf.Min(1f / 120f, sisa);
                float tinggi = player.Pos.y;
                player.Step(input, langkah);
                player.Pos.y = tinggi;   // CarPhysics memaksa y = 0; tinggi flyover ditentukan jalan
                KwGerakBebas(input, langkah);
            }
            if (player.NitroActive && !wasNitro) MRAudioPack.NitroIgnite();
            raceTime += dt;

            KwGeserAsal();
            Vector3 g = KwGlobal(player.Pos);
            kwDunia.Perbarui(g, 1);
            kwRinci.Perbarui(g);
            KwTickTraffic(dt);
            if (!diKarawang) return;
            KwTickMisi(dt);               // pesan bengkel menimpa pesan misi
            KwTickBengkel(dt, input);

            KwVisualMobil(dt);
            UpdateCamera(dt);
            KwHud(dt);
            UpdateAudio(input);
            nitroSmooth = Mathf.Lerp(nitroSmooth, player.NitroActive ? 1f : 0f, dt * 5f);
            GraphicsSetup.SetSpeedFx(nitroSmooth, Mathf.Clamp01(player.Vel.magnitude / 70f));
        }

        // floating origin: float 32-bit mulai bergetar pada belasan km dari titik nol
        void KwGeserAsal()
        {
            if (Mathf.Abs(player.Pos.x) < 1500f && Mathf.Abs(player.Pos.z) < 1500f) return;
            if (bengkel != null && bengkel.State != MRBengkelState.Tertutup) return;
            var d = new Vector3(Mathf.Round(player.Pos.x / 1000f) * 1000f, 0f, Mathf.Round(player.Pos.z / 1000f) * 1000f);
            kwAsal += d;
            kwDunia.Asal = kwAsal;
            if (kwRinci != null) kwRinci.Asal = kwAsal;
            player.Pos -= d;
            foreach (Transform t in kwRoot) t.position -= d;
            if (bengkel != null) { Destroy(bengkel.gameObject); bengkel = null; kwBengkelIdx = -1; kwMedan.tambahan.Clear(); }
            skidL.Clear(); skidR.Clear();
        }

        // ================= Jelajah bebas =================
        void KwSiapkanBebas()
        {
            var s = kwTitik.start;
            var lingkar = new List<Vector3>();   // (x, radius, z): area tanpa bangunan
            foreach (var b in kwTitik.bengkel) lingkar.Add(new Vector3(b.x + b.sx * 13f, 17f, b.z + b.sz * 13f));
            lingkar.Add(new Vector3(s.x - s.tz * (s.lebar / 2f + 7f), 8f, s.z + s.tx * (s.lebar / 2f + 7f)));
            var khas = new MRKwLandmark[kwTitik.tempat.Length];
            for (int i = 0; i < khas.Length; i++) khas[i] = new MRKwLandmark { label = kwTitik.tempat[i].label, x = kwTitik.tempat[i].x, z = kwTitik.tempat[i].z };

            kwRinci = kwRoot.gameObject.AddComponent<MRKarawangRinci>();
            kwRinci.Siapkan(kwGraf, new MRKwPengecualian { lingkar = lingkar.ToArray() }, khas);
            kwRinci.Asal = kwAsal;
            var bt = kwTitik.batas;   // satu-satunya batas: tepi peta kota
            kwMedan = new MRKwMedan { graf = kwGraf, tata = kwRinci.Tata, minX = bt.minX - 200f, maxX = bt.maxX + 200f, minZ = bt.minZ - 200f, maxZ = bt.maxZ + 200f };

            kwGripAsli = player.PermukaanGrip; kwTraksiAsli = player.TraksiMul; kwRemAsli = player.RemMul;
            kwLajuAsli = player.LajuMul; kwHambatAsli = player.Hambatan;
            kwFisikaDisimpan = true;
            kwPermukaan = MRPermukaan.Aspal; kwJalanKecil = null; kwSegPemain = -1;
            Shader.SetGlobalFloat("_MRKwMalam", 1f);
        }

        void KwAkhiriBebas()
        {
            if (kwRinci != null) kwRinci.Bersihkan();
            kwRinci = null; kwMedan = null;
            Shader.SetGlobalFloat("_MRKwMalam", 0f);
            if (!kwFisikaDisimpan) return;
            kwFisikaDisimpan = false;
            player.PermukaanGrip = kwGripAsli; player.TraksiMul = kwTraksiAsli; player.RemMul = kwRemAsli;
            player.LajuMul = kwLajuAsli; player.Hambatan = kwHambatAsli;
        }

        // dinding bengkel drive-in mengikuti bentuk visualnya (MRBengkel.BangunVisual), bukan garis tak terlihat
        void KwDindingBengkel()
        {
            kwMedan.tambahan.Clear();
            var t = kwTitik.bengkel[kwBengkelIdx];
            void Dinding(float ds, float lat, float hw, float hd)
            {
                var p = KwGlobal(bengkel.Titik(ds, lat));
                kwMedan.tambahan.Add(new MRKwKotak(p.x, p.z, t.sx, t.sz, hw, hd, 5f));
            }
            Dinding(0f, 15.5f, 3.6f, 0.2f);
            foreach (float sisi in new[] { -1f, 1f }) { Dinding(sisi * 3.4f, 12.25f, 0.2f, 3.25f); Dinding(sisi * 5.6f, 10.6f, 2f, 1.6f); }
        }

        void KwGerakBebas(CarInput input, float dt)
        {
            Vector3 g = KwGlobal(player.Pos), v = player.Vel;
            var h = kwMedan.Gerak(ref g, ref v, player.Forward, dt);
            player.Pos = g - kwAsal;
            player.Vel = v;
            kwSegPemain = h.segUtama;
            kwPermukaan = h.permukaan;
            if (h.segUtama < 0) kwJalanKecil = h.jalanKecil;

            // tanah / rumput / air lebih licin dari aspal; transisi dibuat halus
            MRKwMedan.Koefisien(h.permukaan, out float grip, out float traksi, out float rem, out float laju, out float hambat);
            float k = 1f - Mathf.Exp(-8f * dt);
            player.PermukaanGrip = Mathf.Lerp(player.PermukaanGrip, kwGripAsli * grip, k);
            player.TraksiMul = Mathf.Lerp(player.TraksiMul, kwTraksiAsli * traksi, k);
            player.RemMul = Mathf.Lerp(player.RemMul, kwRemAsli * rem, k);
            player.LajuMul = Mathf.Lerp(player.LajuMul, kwLajuAsli * laju, k);
            player.Hambatan = Mathf.Lerp(player.Hambatan, kwHambatAsli + hambat, k);

            if (bengkel != null)
            {
                bengkel.Lokal(player.Pos, out float ds, out float lat);
                if (Mathf.Abs(ds) < 3.2f && lat > 9f && lat < 15.5f && input.Throttle < 0.1f && input.Brake < 0.1f)
                    player.Vel *= Mathf.Exp(-2.5f * dt);
            }
            if (h.tepiPeta) KwPesan("Tepi peta kota Karawang", 1.5f);

            if (h.benturan <= 0f) { kwSentuhDinding = false; return; }
            if (!kwSentuhDinding && h.benturan > 2.2f)
            {
                // tanpa kerusakan mobil: hanya suara, percikan, dan guncangan
                if (playerRig.Fx != null) playerRig.Fx.Sparks(player.Pos - h.normal + Vector3.up * 0.45f, h.normal, Mathf.Clamp01(h.benturan / 14f));
                MRAudioPack.Crash(Mathf.Clamp01(h.benturan / 14f));
                shake = Mathf.Min(0.5f, h.benturan * 0.03f);
                player.Vel *= 1f - Mathf.Min(0.25f, h.benturan * 0.01f);
                player.DriftChain = 0f;
            }
            kwSentuhDinding = true;
        }

        void KwVisualMobil(float dt)
        {
            playerRig.transform.position = player.Pos;
            playerRig.transform.rotation = Quaternion.Euler(0, player.HeadingDeg, 0);
            playerRig.Dust01 = kwPermukaan == MRPermukaan.Aspal ? 0f : Mathf.Clamp01(player.Vel.magnitude / 20f);
            playerRig.Animate(player.SpeedForward, player.SteerVisual, player.Drifting, player.NitroActive, dt, Time.time, player.Vel);
            playerRig.SetBrake(lastBrake);
            if (player.Drifting && player.SpeedForward > 12f)
            {
                Vector3 wl = playerRig.RearWheelWorld(true), wr = playerRig.RearWheelWorld(false);
                wl.y = wr.y = player.Pos.y;
                skidL.AddPoint(wl, player.Right, 0.17f);
                skidR.AddPoint(wr, player.Right, 0.17f);
            }
            else { skidL.Break(); skidR.Break(); }
        }

        // ================= Traffic =================
        // Hanya GLB mobile ringan AKTIF lokal (MobilBaru 9-13 + MobilSport aktif,
        // ~48 ribu segitiga); Dragon March (42) dikecualikan (eksklusif Raja),
        // model museum/lama patch (27-38) tidak dipakai.
        static readonly int[] KwMobilRingan = { 9, 10, 11, 12, 13, 16, 19, 20, 21, 22, 26, 34, 39, 40, 41 };

        void KwSpawnTraffic()
        {
            var ta = Resources.Load<TextAsset>("GerbangB/traffic-kota-neon");
            var data = ta != null ? JsonUtility.FromJson<MRTrafficData>(ta.text) : new MRTrafficData();
            int jumlah = data.jumlahPerKualitas != null && data.jumlahPerKualitas.Length > 0
                ? Mathf.Clamp(data.jumlahPerKualitas[Mathf.Clamp(QualityApplier.Level, 0, data.jumlahPerKualitas.Length - 1)], 0, 7) : 3;   // 3/5/7
            int pilih = 0, cat = 0, n = KwMobilRingan.Length;
            for (int i = 0; i < jumlah; i++)
            {
                int car = KwMobilRingan[pilih++ % n];
                if (car == GameSave.Data.carIndex) car = KwMobilRingan[pilih++ % n];
                cat = (cat + 3) % Palette.Paints.Length;
                if (cat == GameSave.Data.paintIndex) cat = (cat + 1) % Palette.Paints.Length;
                var rig = CarRig.Create("CarAI", Palette.Paints[cat].col, 0, isPlayer: false, modelKey: CarModelKeys[car]);
                rig.gameObject.name = "TrafficKw_" + i;
                rig.transform.localScale = new Vector3(CarScale[car, 0], CarScale[car, 1], CarScale[car, 2]);
                rig.transform.SetParent(kwRoot, true);
                kwTrafficRig.Add(rig);
                kwTraffic.Add(new MRKarawangMobil());
                rig.gameObject.SetActive(false);
            }
        }

        // taruh mobil di jalan 110..300 m dari pemain
        bool KwDaurTraffic(MRKarawangMobil m, Vector3 pemain)
        {
            float sudut = UnityEngine.Random.value * Mathf.PI * 2f, r = UnityEngine.Random.Range(110f, 300f);
            var p = pemain + new Vector3(Mathf.Cos(sudut) * r, 0f, Mathf.Sin(sudut) * r);
            if (!kwGraf.Terdekat(p, 30f, out var q) || q.jarak > 60f || kwGraf.Panjang(q.seg) < 2f) return false;
            if (MRKarawangGraf.Datar(q.titik, pemain) < 100f) return false;
            foreach (var o in kwTraffic) if (o != m && o.aktif && MRKarawangGraf.Datar(o.pos, q.titik) < 25f) return false;
            m.Taruh(kwGraf, q.seg, UnityEngine.Random.value);
            return true;
        }

        void KwTickTraffic(float dt)
        {
            Vector3 g = KwGlobal(player.Pos);
            for (int i = 0; i < kwTraffic.Count; i++)
            {
                var m = kwTraffic[i]; var rig = kwTrafficRig[i];
                if (!m.aktif || MRKarawangGraf.Datar(m.pos, g) > 380f) { m.aktif = false; KwDaurTraffic(m, g); }
                if (rig.gameObject.activeSelf != m.aktif) rig.gameObject.SetActive(m.aktif);
                if (!m.aktif) continue;
                m.Tick(kwGraf, dt, g, UnityEngine.Random.value);
                rig.transform.position = m.pos - kwAsal;
                rig.transform.rotation = Quaternion.LookRotation(m.maju, Vector3.up);
                rig.SetBrake(m.laju < m.mau - 1.5f ? 1f : 0f);
                rig.Animate(m.laju, 0f, false, false, dt, Time.time, m.maju * m.laju);
                if (KwDorong(rig.transform.position, 3f, 0.7f)) m.laju *= 0.85f;
            }
        }

        bool KwDorong(Vector3 lain, float radius, float kuat)
        {
            Vector3 d = player.Pos - lain;
            if (Mathf.Abs(d.y) > 2f) return false;
            d.y = 0f;
            float jarak = d.magnitude;
            if (jarak >= radius || jarak < 0.05f) return false;
            Vector3 n = d / jarak;
            player.Pos += n * (radius - jarak) * kuat;
            float tabrak = Vector3.Dot(player.Vel, -n);
            if (tabrak > 0f) player.Vel += n * tabrak * 0.6f;
            if (tabrak > 3f) { fxSrc.PlayOneShot(clipCrash, 0.35f); shake = 0.2f; }
            return true;
        }

        // ================= Bengkel drive-in =================
        void KwTickBengkel(float dt, CarInput input)
        {
            Vector3 g = KwGlobal(player.Pos);
            if (bengkel != null && Vector2.Distance(new Vector2(g.x, g.z), new Vector2(kwTitik.bengkel[kwBengkelIdx].x, kwTitik.bengkel[kwBengkelIdx].z)) > 450f)
            { Destroy(bengkel.gameObject); bengkel = null; kwBengkelIdx = -1; kwMedan.tambahan.Clear(); }
            if (bengkel == null)
            {
                for (int i = 0; i < kwTitik.bengkel.Length; i++)
                {
                    var b = kwTitik.bengkel[i];
                    if ((b.x - g.x) * (b.x - g.x) + (b.z - g.z) * (b.z - g.z) > 350f * 350f) continue;
                    bengkel = MRBengkel.BangunDi(kwRoot, KwLokal(b.x, b.z), new Vector3(b.tx, 0f, b.tz), new Vector3(b.sx, 0f, b.sz), font);
                    kwBengkelIdx = i;
                    KwDindingBengkel();
                    break;
                }
                if (bengkel == null) return;
            }
            bengkel.Lokal(player.Pos, out float ds, out float lat);
            bool sejajar = Mathf.Abs(player.Pos.y) < 2f;
            bengkel.BukaPintu(sejajar && Mathf.Abs(ds) < 16f && lat > 0f && lat < 20f && bengkel.BolehMasuk());
            float laju = player.Vel.magnitude;
            if (sejajar && bengkel.Logika.Tick(ds, lat, laju, dt, bengkel.BolehMasuk()))   // selalu terbuka: tanpa cek dikejar/cooldown
            {
                bengkel.State = MRBengkelState.Masuk;
                waktuBengkel = 0f;
                PlayBeep(1180f);
            }
            if (sejajar && Mathf.Abs(ds) < 14f && lat > 4f && lat < 20f)
                KwPesan(laju > 8f ? "Pelankan untuk masuk bengkel" : "Masuk lewat pintu bercahaya cyan", 0.2f);
        }

        void KwUpdateMasuk(float dt)
        {
            waktuBengkel += dt;
            player.Vel *= Mathf.Exp(-6f * dt);
            player.Pos += player.Vel * dt;
            lastBrake = 1f;
            bengkel.BukaPintu(false);
            KwVisualMobil(dt);
            UpdateCamera(dt);
            kwPetunjuk.text = "Masuk bengkel…";
            if (waktuBengkel < 0.9f) return;
            bengkel.State = MRBengkelState.Terbuka;
            player.Vel = Vector3.zero;
            engineSrc.Stop(); driftSrc.Stop();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            SetPratinjau(-1);
            Show(Screen.Garasi);
        }

        // posisi awal keluar diatur KeluarBengkel() (dipakai bersama mode Jelajah lama)
        void KwUpdateKeluar(float dt)
        {
            waktuBengkel += dt;
            float u = Mathf.Clamp01((waktuBengkel - 0.7f) / 2.2f);
            float k = u * u * (3f - 2f * u);
            var p = Vector3.Lerp(Vector3.Lerp(keluarA, keluarB, k), Vector3.Lerp(keluarB, keluarC, k), k);
            var arah = Vector3.Lerp(keluarB - keluarA, keluarC - keluarB, k); arah.y = 0f;
            player.Pos = p;
            player.HeadingDeg = Mathf.Atan2(arah.x, arah.z) * Mathf.Rad2Deg;
            player.Vel = player.Forward * (u > 0f ? 4f : 0f);
            lastBrake = 0f;
            KwVisualMobil(dt);
            KwHud(dt);
            kwPetunjuk.text = "Keluar ke jalan…";
            var mata = bengkel.Titik(9f, -3.5f) + Vector3.up * 3f;
            cam.transform.position = mata;
            cam.transform.rotation = Quaternion.LookRotation(player.Pos + Vector3.up * 0.7f - mata, Vector3.up);
            cam.fieldOfView = 58f;
            if (u < 1f) return;
            bengkel.State = MRBengkelState.Tertutup;
            bengkel.Logika.Reset();
            KwPasangKamera();
        }

        // ================= Misi beacon =================
        void KwTickMisi(float dt)
        {
            Vector3 g = KwGlobal(player.Pos);
            if (kwMisiTuju >= 0)
            {
                kwMisiSisa -= dt;
                var t = kwTitik.misi[kwMisiTuju];
                KwTaruhBeacon(t);
                float sisa = Vector2.Distance(new Vector2(g.x, g.z), new Vector2(t.x, t.z));
                KwPesan($"ANTAR ke {t.label} • {sisa:0} m • {kwMisiSisa:0} dtk", 0.2f);
                if (sisa < 12f && Mathf.Abs(g.y) < 2f)
                {
                    int hadiah = 60 + Mathf.RoundToInt(kwMisiJarak / 1000f * 50f);
                    int sebelum = GameSave.Data.coins;
                    GameSave.Data.coins += hadiah;
                    if (!GameSave.Store()) GameSave.Data.coins = sebelum; else RefreshCoins();
                    KwPesan(GameSave.Data.coins > sebelum ? $"SAMPAI! +{hadiah} koin" : "Gagal menyimpan hadiah", 3f);
                    kwMisiAsal = kwMisiTuju; kwMisiTuju = -1;
                    PlayBeep(1320f);
                }
                else if (kwMisiSisa <= 0f) { kwMisiAsal = kwMisiTuju; kwMisiTuju = -1; KwPesan("Waktu habis", 3f); PlayBeep(330f); }
                return;
            }
            // beacon tersedia: yang terdekat
            int dekat = -1; float jarak = 600f;
            for (int i = 0; i < kwTitik.misi.Length; i++)
            {
                if (i == kwMisiAsal) continue;
                float d = Vector2.Distance(new Vector2(g.x, g.z), new Vector2(kwTitik.misi[i].x, kwTitik.misi[i].z));
                if (d < jarak) { jarak = d; dekat = i; }
            }
            if (dekat < 0) { if (kwBeacon != null) kwBeacon.gameObject.SetActive(false); return; }
            KwTaruhBeacon(kwTitik.misi[dekat]);
            if (jarak < 10f && Mathf.Abs(g.y) < 2f) KwMulaiMisi(dekat);
        }

        void KwMulaiMisi(int asal)
        {
            var a = kwTitik.misi[asal];
            var calon = new List<int>();
            for (int i = 0; i < kwTitik.misi.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(kwTitik.misi[i].x, kwTitik.misi[i].z));
                if (d > 800f && d < 5000f) calon.Add(i);
            }
            if (calon.Count == 0) return;
            int tuju = calon[UnityEngine.Random.Range(0, calon.Count)];
            var t = kwTitik.misi[tuju];
            if (!kwGraf.Terdekat(new Vector3(a.x, 0f, a.z), 5f, out var qa) || !kwGraf.Terdekat(new Vector3(t.x, 0f, t.z), 5f, out var qt)) return;
            var jalur = kwGraf.Jalur(kwGraf.A[qa.seg], kwGraf.A[qt.seg], 30000);
            if (jalur == null) return;
            kwMisiAsal = asal; kwMisiTuju = tuju;
            kwMisiJarak = kwGraf.PanjangJalur(jalur);
            kwMisiSisa = kwMisiJarak / 14f + 25f;
            PlayBeep(990f);
        }

        void KwTaruhBeacon(KwTempat t)
        {
            if (kwBeacon == null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.name = "BeaconMisi";
                g.transform.SetParent(kwRoot, false);
                g.transform.localScale = new Vector3(1.4f, 30f, 1.4f);
                g.GetComponent<MeshRenderer>().sharedMaterial = Res.FxMat("MR_KwBeacon", new Color(1f, 0.8f, 0.2f, 0.35f));
                kwBeacon = g.transform;
            }
            kwBeacon.gameObject.SetActive(true);
            kwBeacon.position = KwLokal(t.x, t.z, 15f);
        }

        // ================= HUD & peta =================
        void KwPesan(string s, float detik) { kwPetunjuk.text = s; kwPetunjukSisa = detik; }

        Vector2 KwUv(float x, float z)
        {
            var b = kwTitik.batas;
            return new Vector2((x - b.minX + KwPetaPad) / (b.maxX - b.minX + KwPetaPad * 2f), (z - b.minZ + KwPetaPad) / (b.maxZ - b.minZ + KwPetaPad * 2f));
        }

        Image KwDot(Transform induk, Color warna, float r)
        {
            var d = Img(induk, "DotKw", Vector2.zero, Vector2.zero, new Vector2(-r, -r), new Vector2(r, r), warna);
            d.sprite = UiKit.Circle;
            d.raycastTarget = false;
            return d;
        }

        void KwBangunPeta()
        {
            var tex = Resources.Load<Texture2D>("Karawang/tex/peta");
            var rt = Rect(minimapDots, "PetaKw", Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            rt.SetAsFirstSibling();
            kwPetaMini = rt.gameObject.AddComponent<RawImage>();
            kwPetaMini.texture = tex;
            kwPetaMini.raycastTarget = false;

            var b = kwTitik.batas;
            float aspek = (b.maxX - b.minX + KwPetaPad * 2f) / (b.maxZ - b.minZ + KwPetaPad * 2f);
            var besar = kwPetaPenuh.rectTransform;
            besar.sizeDelta = new Vector2(820f * aspek, 820f);
            kwPetaPenuh.texture = tex;

            // mini: bengkel + beacon tujuan
            int nb = kwTitik.bengkel.Length;
            for (int i = 0; i < nb + 1; i++)
                kwDotMini.Add(KwDot(minimapDots, i < nb ? Palette.Cyan : Palette.Gold, 7f));
            // besar: bengkel, misi, pemain
            foreach (var t in kwTitik.bengkel) KwDotPeta(t, Palette.Cyan, 7f);
            foreach (var t in kwTitik.misi) KwDotPeta(t, Palette.Gold, 4f);
            kwDotBesar.Add(KwDot(besar, Color.white, 9f));
            if (mapDots[0] != null) mapDots[0].transform.SetAsLastSibling();
        }

        void KwDotPeta(KwTempat t, Color warna, float r)
        {
            var d = KwDot(kwPetaPenuh.rectTransform, warna, r);
            d.rectTransform.anchorMin = d.rectTransform.anchorMax = KwUv(t.x, t.z);
            kwDotBesar.Add(d);
        }

        void KwPetaBesar(bool buka)
        {
            kwPetaBesar = buka;
            kwPetaPanel.SetActive(buka);
            paused = buka || pausePanel.activeSelf;   // jangan membuka jeda yang dipasang sistem
            Time.timeScale = paused ? 0f : 1f;
            if (!buka) return;
            LepasSemuaTombol();
            Vector3 g = KwGlobal(player.Pos);
            var me = kwDotBesar[kwDotBesar.Count - 1];
            me.rectTransform.anchorMin = me.rectTransform.anchorMax = KwUv(g.x, g.z);
            kwPetaPanel.transform.SetAsLastSibling();
        }

        void KwDotDekat(Image d, Vector3 g, float x, float z, bool tampil)
        {
            float u = 0.5f + (x - g.x) / KwJendelaPeta, v = 0.5f + (z - g.z) / (KwJendelaPeta * KwAspekMini);
            bool ada = tampil && u > 0.03f && u < 0.97f && v > 0.03f && v < 0.97f;
            d.gameObject.SetActive(ada);
            if (ada) d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(u, v);
        }

        void KwHud(float dt)
        {
            hudSpeed.text = Mathf.RoundToInt(player.SpeedKmh).ToString();
            if (nitroRing != null) nitroRing.fillAmount = player.NitroMeter;
            nitroFill.rectTransform.anchorMax = new Vector2(player.NitroMeter, 1f);
            nitroFill.color = player.NitroActive ? Palette.Magenta : Palette.Cyan;
            hudDrift.text = player.Drifting && player.DriftChain > 30f ? $"DRIFT +{Mathf.RoundToInt(player.DriftChain)}" : "";

            if (kwPetunjukSisa > 0f) { kwPetunjukSisa -= dt; if (kwPetunjukSisa <= 0f) kwPetunjuk.text = ""; }
            Vector3 g = KwGlobal(player.Pos);
            kwHitung -= dt;
            if (kwHitung <= 0f)
            {
                kwHitung = 0.4f;
                string jalan = kwSegPemain >= 0 ? kwGraf.Nama[kwGraf.NamaIdx[kwSegPemain]] : kwJalanKecil;
                if (string.IsNullOrEmpty(jalan))
                    jalan = kwPermukaan == MRPermukaan.Aspal ? "Jalan lingkungan" : kwPermukaan == MRPermukaan.Tanah ? "Halaman / tanah"
                        : kwPermukaan == MRPermukaan.Rumput ? "Lapangan / sawah" : "Air";
                kwJudul.text = "JELAJAH KARAWANG • " + jalan;
            }

            // minimap bergeser: jendela KwJendelaPeta meter berpusat di pemain (utara di atas)
            var b = kwTitik.batas;
            var c = KwUv(g.x, g.z);
            float w = KwJendelaPeta / (b.maxX - b.minX + KwPetaPad * 2f), h = KwJendelaPeta * KwAspekMini / (b.maxZ - b.minZ + KwPetaPad * 2f);
            kwPetaMini.uvRect = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            if (mapDots[0] != null)
            {
                mapDots[0].rectTransform.anchorMin = mapDots[0].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                mapDots[0].rectTransform.localRotation = Quaternion.Euler(0, 0, -player.HeadingDeg);
            }
            int nb = kwTitik.bengkel.Length;
            for (int i = 0; i < nb; i++) KwDotDekat(kwDotMini[i], g, kwTitik.bengkel[i].x, kwTitik.bengkel[i].z, true);
            var tuju = kwMisiTuju >= 0 ? kwTitik.misi[kwMisiTuju] : null;
            KwDotDekat(kwDotMini[nb], g, tuju?.x ?? 0f, tuju?.z ?? 0f, tuju != null);
        }
    }
}
