// =============================================================================
//  Gerbang E: sambungan ke Bootstrap — katalog, distrik + streaming (E1/E2),
//  traffic per distrik (E3). Aktivitas: BootstrapGerbangEAktivitas.cs,
//  garasi modif/save: BootstrapGerbangEModif.cs, damage: ...Damage.cs.
//  Tetap satu jalur StartRace()/StartJelajah().
// =============================================================================
using UnityEngine;
using UnityEngine.UI;
using MidnightRush.Arenas;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        readonly MRStreamingDistrik streaming = new MRStreamingDistrik();
        Image tiraiStreaming;
        Text teksStreaming;

        bool AdaBengkel => MRAktivitasJelajah.AdaBengkel(MRDistrik.Aktif);
        int KunciDunia(int arenaIdx) => MRArenaResmi.Petakan(arenaIdx);

        void SiapkanGerbangE()
        {
            MRDistrik.MuatKatalog();
            MRTrafficDistrik.MuatKatalog();
            MRAktivitasJelajah.MuatKatalog();
            MRTuning.MuatKatalog();
            damageData = MRDamageBodi.MuatData();

            BuildHudAktivitas();
            BuildModif();
            BuildSaveUi();

            tiraiStreaming = Img(canvas.transform, "TiraiStreaming", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.black);
            teksStreaming = Txt(tiraiStreaming.transform, "", 46, Palette.Cyan, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tiraiStreaming.gameObject.SetActive(false);
        }

        // ================= Dunia =================
        // Membangun dunia balap/jelajah. Objek lama TIDAK dihancurkan di sini.
        void BangunDunia(int kunci, int arenaIdx)
        {
            if (arenaIdx == MRArenaResmi.Bukit)
            {
                BangunDuniaBukit();
                MidnightRush.World.MRBukitWorld.Build(trackRoot, spline);
                Debug.Log($"[MR_ARENA] dunia Bukit Halimun panjang {spline.Length:0} m startOffset {startOffset:0}");
                return;
            }
            // Arena khusus Raja (duel): data di Resources/ArenaRaja.
            var raja = MRArenaRajaDaftar.CariArena(arenaIdx);
            if (raja != null) { BangunDuniaRaja(raja); return; }
            // Cikampek-Purwakarta: dunia sendiri (MRCikampekWorld), point-to-point.
            var def = ArenaDefs.Get(ArenaId.CikampekPurwakarta);
            var route = ArenaCikampekPurwakarta.Load();
            trackRoot = new GameObject("MR_Arena_" + def.key);
            spline = new Spline(def.controlPoints(), 48);
            startOffset = route.start;
            roadLimit = def.halfWidth + def.shoulder * 0.55f; roadHalf = def.halfWidth;
            aiMaxSpeed = def.aiMaxSpeed;
            spline.SampleAt(startOffset - 13f, out var gp, out var gt, out _);
            Vector3 gr = Vector3.Cross(Vector3.up, gt).normalized;
            StartBanner.Place(trackRoot.transform, gp, gt, gr, def.halfWidth + def.shoulder, gp.y, ahead: 27f, side: 1f, suffix: "_" + def.key);
            MidnightRush.World.MRCikampekWorld.Build(trackRoot, spline);
            Debug.Log($"[MR_ARENA] dunia Cikampek panjang {spline.Length:0} m startOffset {startOffset:0}");
        }

        void ResetPetaKecil()
        {
            if (minimapTex != null) Destroy(minimapTex);
            minimapTex = null;
            var oldMap = minimapDots.Find("TrekMap");
            if (oldMap != null) { oldMap.name = "Buang"; Destroy(oldMap.gameObject); }
        }

        // ================= Streaming =================
        class Dunia
        {
            public GameObject akar; public Spline spline;
            public float start, limit, half, ai;
        }
        Dunia duniaBaru;

        Dunia DuniaSekarang() => new Dunia { akar = trackRoot, spline = spline, start = startOffset, limit = roadLimit, half = roadHalf, ai = aiMaxSpeed };
        void PakaiDunia(Dunia d)
        {
            trackRoot = d.akar; spline = d.spline; startOffset = d.start; roadLimit = d.limit; roadHalf = d.half; aiMaxSpeed = d.ai;
        }

        bool MuatDistrik(MRDistrikId tujuan)
        {
            var lama = DuniaSekarang();
            var asal = MRDistrik.Aktif;
            MRDistrik.SetAktif(tujuan);
            trackRoot = null; spline = null;
            try
            {
                int arena = MRDistrik.ArenaBasis(tujuan);
                BangunDunia(KunciDunia(arena), arena);
                if (trackRoot == null || spline == null || spline.Count < 2) throw new System.InvalidOperationException("dunia kosong");
                duniaBaru = DuniaSekarang();
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MR_STREAM] gagal memuat " + tujuan + ": " + e);
                if (trackRoot != null) Destroy(trackRoot);
                return false;
            }
            finally { MRDistrik.SetAktif(asal); PakaiDunia(lama); }
        }

        void TukarDistrik(MRDistrikId tujuan)
        {
            var asal = MRDistrik.Aktif;
            CatatFrameTraffic();
            BersihkanIsiDistrik();
            HapusRoadblock();
            if (traffic != null) traffic.Bersihkan();
            if (trackRoot != null) { trackRoot.SetActive(false); Destroy(trackRoot); }
            bengkel = null;
            float laju = Mathf.Min(player.Vel.magnitude, 18f);
            MRDistrik.SetAktif(tujuan);
            PakaiDunia(duniaBaru);
            duniaBaru = null;
            builtArena = KunciDunia(MRDistrik.ArenaBasis(tujuan));
            ResetPetaKecil();
            BuildMinimapTexture();

            float sTiba = PosisiTiba(asal, tujuan);
            PlaceOnGrid(player, sTiba, 0f);
            player.Vel = player.Forward * laju;
            playerIdx = spline.NearestIndex(player.Pos, 0, spline.Count);
            playerProgress = lastProgressS = spline.CumLen[playerIdx];
            arahPemain = 1;
            skidL.Clear(); skidR.Clear();

            SiapkanJelajah();
            AturHudMode();
            Show(Screen.Balap);
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            UpdateCarVisuals(0f);
            camRig = MRRaceCamera.Create(cam, playerRig);
            FeedCameraTelemetry();
            GameSave.Data.distrikTerakhir = MRDistrik.IdTeks(tujuan);
            GameSave.Store();
            Resources.UnloadUnusedAssets();
            Pesan("MEMASUKI " + MRDistrik.Nama(tujuan).ToUpper());
        }

        void UpdateStreaming(float dt)
        {
            streaming.Tick(dt, MuatDistrik, TukarDistrik);
            bool tampak = streaming.Sibuk;
            tiraiStreaming.gameObject.SetActive(tampak);
            if (!tampak) return;
            tiraiStreaming.transform.SetAsLastSibling();
            tiraiStreaming.color = new Color(0.005f, 0.01f, 0.025f, streaming.Gelap);
            teksStreaming.color = new Color(0f, 0.9f, 1f, streaming.Gelap);
            teksStreaming.text = streaming.Gagal ? "Gagal memuat distrik • tetap di sini"
                : "MENUJU " + MRDistrik.Nama(streaming.Tujuan).ToUpper() + "…";
        }

        void Pesan(string teks)
        {
            CancelInvoke(nameof(ClearMsg));
            hudMsg.text = teks;
            Invoke(nameof(ClearMsg), 2.8f);
        }

        // ================= Traffic (E3) =================
        readonly MRBerhentiWajar berhentiWajar = new MRBerhentiWajar();
        readonly System.Random acakTraffic = new System.Random();
        readonly System.Diagnostics.Stopwatch jamTraffic = new System.Diagnostics.Stopwatch();
        bool distrikBerhenti;
        float frameTrafficMaksMs;

        void SpawnTrafficDistrik()
        {
            var data = MRTrafficDistrik.Untuk(MRDistrik.Aktif, out distrikBerhenti);
            traffic.Spawn(spline, GameSave.Data.carIndex, GameSave.Data.paintIndex, GameSave.Data.quality,
                spline.CumLen[playerIdx], data);
        }

        void TickTraffic(float dt)
        {
            jamTraffic.Restart();
            if (distrikBerhenti) berhentiWajar.Tick(dt, traffic.Logika, spline.CumLen[playerIdx], acakTraffic);
            traffic.Tick(dt, spline.CumLen[playerIdx], spline.Lateral(player.Pos, playerIdx));
            jamTraffic.Stop();
            frameTrafficMaksMs = Mathf.Max(frameTrafficMaksMs, (float)jamTraffic.Elapsed.TotalMilliseconds);
        }

        void CatatFrameTraffic()
        {
            if (frameTrafficMaksMs > 0f)
                Debug.Log($"[MR_TRAFFIC] {MRDistrik.Aktif} unit={(traffic != null ? traffic.JumlahAktif : 0)} maks={frameTrafficMaksMs:0.00} ms");
            frameTrafficMaksMs = 0f;
        }
    }
}
