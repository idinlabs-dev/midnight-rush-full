// =============================================================================
//  Midnight Rush - Gerbang B (B2 + B3): mode JELAJAH Kota Neon dan alur
//  drive-in bengkel (masuk pelan -> Garasi -> keluar ke jalan).
//  Memakai jalur StartRace() yang sama; tanpa AI lawan, lap, posisi, finish.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        // ================= Jelajah =================
        GameObject hudJelajah;
        Text jelajahPetunjuk;
        Image titikBengkel;

        void StartJelajah()
        {
            ResetModeP9();
            duelAktif = false;
            tantangan = MRJenisTantangan.Tidak;
            MRGerbangB.Mode = MRGameMode.Jelajah;
            MRDistrik.TryId(GameSave.Data.distrikTerakhir, out var distrik);
            MRDistrik.SetAktif(distrik);
            streaming.Batalkan();
            StartRace();
            if (screen != Screen.Balap) MRGerbangB.Mode = MRGameMode.Balap;
        }

        void BuildHudJelajah()
        {
            var rt = Rect(hudRoot.transform, "HudJelajah", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hudJelajah = rt.gameObject;
            var tl = new Vector2(0, 1);
            Btn(rt, "‹ KELUAR", tl, tl, new Vector2(40, -116), new Vector2(250, -48), ExitRace, false, 32);
            judulJelajah = Txt(rt, "JELAJAH • KOTA NEON", 30, Palette.Cyan, TextAnchor.MiddleLeft,
                tl, tl, new Vector2(280, -104), new Vector2(760, -60));
            jelajahPetunjuk = Txt(rt, "", 34, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.83f), new Vector2(0.8f, 0.83f), new Vector2(0, -30), new Vector2(0, 30));
            hudJelajah.SetActive(false);
        }

        void AturHudMode()
        {
            bool j = MRGerbangB.SedangJelajah;
            hudPos.transform.parent.gameObject.SetActive(!j);
            hudLap.transform.parent.gameObject.SetActive(!j);
            autoplayText.transform.parent.gameObject.SetActive(!j);
            var ulang = pausePanel.transform.Find("Btn_ULANG BALAP");
            if (ulang != null) ulang.gameObject.SetActive(!j);
            hudJelajah.SetActive(j);
            for (int i = 1; i < mapDots.Length; i++) mapDots[i].gameObject.SetActive(!j);
            if (titikBengkel == null)
            {
                titikBengkel = Img(minimapDots, "DotBengkel", Vector2.zero, Vector2.zero,
                    new Vector2(-10, -10), new Vector2(10, 10), Palette.Cyan);
                titikBengkel.sprite = UiKit.Circle;
                titikBengkel.raycastTarget = false;
                titikBengkel.gameObject.AddComponent<Outline>().effectColor = Color.white;
            }
            titikBengkel.gameObject.SetActive(j);
        }

        // dipanggil StartRace() sesudah grid: pasang atau bersihkan isi Jelajah
        void SiapkanJelajah()
        {
            if (bengkel != null) { bengkel.gameObject.SetActive(MRGerbangB.SedangJelajah); }
            if (traffic != null) traffic.Bersihkan();
            if (!MRGerbangB.SedangJelajah) { BersihkanIsiDistrik(); return; }

            autoplay = false;
            if (bengkel == null) bengkel = MRBengkel.Bangun(trackRoot.transform, spline, font);
            bengkel.gameObject.SetActive(true);
            bengkel.State = MRBengkelState.Tertutup;
            bengkel.Logika.Reset();
            bengkel.BukaPintu(false);

            if (traffic == null) traffic = gameObject.AddComponent<MRTraffic>();
            SpawnTrafficDistrik();
            bengkel.gameObject.SetActive(AdaBengkel);
            SiapkanIsiDistrik();
            driftLalu = player.DriftScore;
        }

        void AkhiriJelajah()
        {
            CatatFrameTraffic();
            streaming.Batalkan();
            if (tiraiStreaming != null) tiraiStreaming.gameObject.SetActive(false);
            BersihkanIsiDistrik();
            SimpanDamage();
            if (traffic != null) traffic.Bersihkan();
            if (bengkel != null)
            {
                bengkel.State = MRBengkelState.Tertutup;
                bengkel.gameObject.SetActive(false);
            }
            MRGerbangB.Mode = MRGameMode.Balap;
        }

        void UpdateJelajah(float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            if (streaming.Sibuk) { UpdateStreaming(dt); return; }
            UpdateStreaming(dt);   // hitung mundur jeda setelah tiba
            if (bengkel.State == MRBengkelState.Masuk) { UpdateMasuk(dt); return; }
            if (bengkel.State == MRBengkelState.Keluar) { UpdateKeluar(dt); return; }

            var input = ReadInput();
            lastBrake = input.Brake;
            bool wasNitro = player.NitroActive;
            for (float sisa = dt; sisa > 0f; sisa -= 1f / 120f)
                player.Step(input, Mathf.Min(1f / 120f, sisa));
            if (player.NitroActive && !wasNitro) MRAudioPack.NitroIgnite();

            BatasiJelajah(input, dt);
            TabrakTraffic();
            UpdateProgress();
            TickTraffic(dt);
            UpdateKejaran(dt);
            UpdatePolisiP9(dt);
            if (screen != Screen.Balap) return;   // hasil kejaran sudah tampil
            UpdateIsiDistrik(dt);
            if (!MRGerbangB.SedangJelajah || screen != Screen.Balap) return;
            UpdateCarVisuals(dt);
            UpdateCamera(dt);
            UpdateHud();
            UpdateAudio(input);
            nitroSmooth = Mathf.Lerp(nitroSmooth, player.NitroActive ? 1f : 0f, dt * 5f);
            GraphicsSetup.SetSpeedFx(nitroSmooth, Mathf.Clamp01(player.Vel.magnitude / 70f));

            bengkel.Lokal(player.Pos, out float ds, out float lat);
            bool dekat = AdaBengkel && Mathf.Abs(ds) < 16f && lat > 0f && lat < 20f;
            bengkel.BukaPintu(dekat);
            float laju = player.Vel.magnitude;
            if (AdaBengkel && bengkel.Logika.Tick(ds, lat, laju, dt, bengkel.BolehMasuk() && safeHouse.Boleh(MRGerbangC.SedangDikejar)))
            {
                bengkel.State = MRBengkelState.Masuk;
                SimpanDamage();
                waktuBengkel = 0f;
                PlayBeep(1180f);
            }
            UpdatePetunjuk(ds, lat, laju);
        }

        void BatasiJelajah(CarInput input, float dt)
        {
            bengkel.Lokal(player.Pos, out float ds, out float lat);
            float ds0 = ds, lat0 = lat;
            if (AdaBengkel && lat < 20f && bengkel.Logika.Batasi(ref ds, ref lat, roadLimit))
            {
                if (ds != ds0 || lat != lat0)
                {
                    var baru = bengkel.Titik(ds, lat);
                    baru.y = player.Pos.y;
                    var n = baru - player.Pos; n.y = 0f;
                    if (n.sqrMagnitude > 1e-6f)
                    {
                        n.Normalize();
                        float masuk = Vector3.Dot(player.Vel, -n);
                        if (masuk > 0f) player.Vel += n * masuk;
                    }
                    player.Pos = baru;
                }
                playerIdx = spline.NearestIndex(player.Pos, playerIdx);
                // di dalam bay mobil melambat sendiri bila pedal dilepas
                if (bengkel.Logika.DiDalam && input.Throttle < 0.1f && input.Brake < 0.1f)
                    player.Vel *= Mathf.Exp(-2.5f * dt);
            }
            else CollideWithTrack();

            // bantuan setir drive-in: mobil pelan yang sudah mengarah ke bengkel diluruskan ke pintu
            if (AdaBengkel && Mathf.Abs(ds) < 7f && lat > 3.5f && lat < MRBengkelLogika.LatTrigger && Mathf.Abs(input.Steer) < 0.5f
                && player.SpeedForward > 0.3f && player.SpeedForward < 8f && Vector3.Dot(player.Forward, bengkel.Samping) > 0.25f)
            {
                var arah = bengkel.Titik(0f, 11.5f) - player.Pos;
                float yaw = Mathf.Atan2(arah.x, arah.z) * Mathf.Rad2Deg;
                player.HeadingDeg = Mathf.MoveTowardsAngle(player.HeadingDeg, yaw, 60f * dt);
            }
        }

        void TabrakTraffic()
        {
            for (int i = 0; i < traffic.JumlahAktif; i++)
            {
                Vector3 d = player.Pos - traffic.Rig(i).transform.position;
                d.y = 0f;
                float jarak = d.magnitude;
                if (jarak >= 3.0f || jarak < 0.01f) continue;
                Vector3 dorong = d / jarak;
                player.Pos += dorong * (3.0f - jarak) * 0.7f;
                float tabrak = Vector3.Dot(player.Vel, -dorong);
                Benturan(-dorong, tabrak);
                if (tabrak > 3f) { fxSrc.PlayOneShot(clipCrash, 0.35f); shake = 0.2f; traffic.Senggol(i); }
                player.Vel += dorong * Mathf.Max(0f, tabrak) * 0.6f;
            }
        }

        void UpdatePetunjuk(float ds, float lat, float laju)
        {
            titikBengkel.gameObject.SetActive(AdaBengkel);
            if (!AdaBengkel) { jelajahPetunjuk.text = ""; return; }
            float jarak = Mathf.Repeat(bengkel.S - spline.CumLen[playerIdx], spline.Length);
            bool diZona = Mathf.Abs(ds) < 14f && lat > 4f && lat < 20f;
            if (!bengkel.BolehMasuk())
                jelajahPetunjuk.text = diZona ? "BENGKEL TERTUTUP • lolos dulu dari polisi" : "";
            else if (diZona && !safeHouse.Boleh(MRGerbangC.SedangDikejar))
                jelajahPetunjuk.text = $"Safe house siap dalam {safeHouse.Sisa:0} dtk";
            else if (MRBengkelLogika.DiTrigger(ds, lat))
                jelajahPetunjuk.text = laju > bengkel.Logika.KecepatanMaksMasuk ? "Pelankan untuk masuk bengkel" : "Tahan sebentar…";
            else if (diZona) jelajahPetunjuk.text = laju > 8f ? "Pelankan untuk masuk bengkel" : "Masuk lewat pintu bercahaya cyan";
            else if (jarak < 90f || jarak > spline.Length - 15f)
                jelajahPetunjuk.text = $"BENGKEL di {(bengkel.Data.sisi == "kiri" ? "KIRI" : "KANAN")} jalan • pelankan";
            else jelajahPetunjuk.text = $"BENGKEL {jarak:0} m";

            var uv = WorldToMap(bengkel.Pusat);
            titikBengkel.rectTransform.anchorMin = titikBengkel.rectTransform.anchorMax = uv;
            titikBengkel.transform.SetAsLastSibling();
        }

        // pintu menutup di belakang mobil, lalu layar Garasi
        void UpdateMasuk(float dt)
        {
            waktuBengkel += dt;
            player.Vel *= Mathf.Exp(-6f * dt);
            player.Pos += player.Vel * dt;
            lastBrake = 1f;
            bengkel.BukaPintu(false);
            traffic.Tick(dt, spline.CumLen[playerIdx], 100f);
            UpdateCarVisuals(dt);
            UpdateCamera(dt);
            UpdateHud();
            jelajahPetunjuk.text = "Masuk " + bengkel.Data.namaBengkel + "…";
            if (waktuBengkel < 0.9f) return;

            bengkel.State = MRBengkelState.Terbuka;
            player.Vel = Vector3.zero;
            engineSrc.Stop(); driftSrc.Stop();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            SetPratinjau(-1);
            Show(Screen.Garasi);
        }

        // keluar garasi: mobil (mungkin baru dibeli) meluncur dari bay ke jalan
        void KeluarBengkel()
        {
            if (!DiBengkel) return;
            SetPratinjau(-1);
            SiapkanMobilPemain(ArenaAktif);
            AturStatMobil();
            keluarA = bengkel.Titik(0f, 11f);
            keluarB = bengkel.Titik(0f, 3f);
            keluarC = bengkel.Titik(10f, 2.5f);
            player.Pos = keluarA;
            player.Vel = Vector3.zero;
            player.Drifting = false;
            var keluar = -bengkel.Samping;
            player.HeadingDeg = Mathf.Atan2(keluar.x, keluar.z) * Mathf.Rad2Deg;
            waktuBengkel = 0f;
            bengkel.State = MRBengkelState.Keluar;
            skidL.Clear(); skidR.Clear();
            Show(Screen.Balap);
            bengkel.BukaPintu(true);
            UpdateCarVisuals(0f);
            engineSrc.Play(); driftSrc.Play();
        }

        void UpdateKeluar(float dt)
        {
            waktuBengkel += dt;
            float u = Mathf.Clamp01((waktuBengkel - 0.7f) / 2.2f);   // tunggu pintu terbuka
            float k = u * u * (3f - 2f * u);
            var p = Vector3.Lerp(Vector3.Lerp(keluarA, keluarB, k), Vector3.Lerp(keluarB, keluarC, k), k);
            var arah = Vector3.Lerp(keluarB - keluarA, keluarC - keluarB, k); arah.y = 0f;
            p.y = player.Pos.y;
            player.Pos = p;
            player.HeadingDeg = Mathf.Atan2(arah.x, arah.z) * Mathf.Rad2Deg;
            player.Vel = player.Forward * (u > 0f ? 4f : 0f);
            lastBrake = 0f;
            playerIdx = spline.NearestIndex(player.Pos, playerIdx);
            UpdateProgress();
            traffic.Tick(dt, spline.CumLen[playerIdx], spline.Lateral(player.Pos, playerIdx));
            UpdateCarVisuals(dt);
            UpdateHud();
            jelajahPetunjuk.text = "Keluar ke jalan…";

            // kamera luar di seberang jalan (kamera kejar akan terhalang dinding belakang)
            var mata = bengkel.Titik(9f, -3.5f) + Vector3.up * 3f;
            cam.transform.position = mata;
            cam.transform.rotation = Quaternion.LookRotation(player.Pos + Vector3.up * 0.7f - mata, Vector3.up);
            cam.fieldOfView = 58f;

            if (u < 1f) return;
            bengkel.State = MRBengkelState.Tertutup;
            bengkel.Logika.Reset();
            camRig = MRRaceCamera.Create(cam, playerRig);
        }
    }
}
