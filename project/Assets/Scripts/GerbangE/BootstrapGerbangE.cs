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
        const int DuniaKampung = 100;   // kunci builtArena untuk Perkampungan
        readonly MRStreamingDistrik streaming = new MRStreamingDistrik();
        Image tiraiStreaming;
        Text teksStreaming;

        bool AdaBengkel => MRAktivitasJelajah.AdaBengkel(MRDistrik.Aktif);
        int KunciDunia(int arenaIdx) =>
            MRGerbangB.SedangJelajah && MRDistrik.Aktif == MRDistrikId.Kampung ? DuniaKampung : arenaIdx;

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
            if (kunci == DuniaKampung)
            {
                trackRoot = new GameObject("MR_Distrik_Kampung");
                spline = MRDuniaKampung.Bangun(trackRoot);
                startOffset = 30f; roadHalf = MRDuniaKampung.SetengahJalan; roadLimit = roadHalf + 0.7f; aiMaxSpeed = 40f;
            }
            else if (arenaIdx == 0)
            {
                spline = TrackBuilder.MakeSpline();
                trackRoot = new GameObject("KotaSenja");   // v0.5: dunia dari MRWorld
                startOffset = 0f; roadLimit = Spline.RoadHalfWidth - 1.05f; aiMaxSpeed = 52f; roadHalf = Spline.RoadHalfWidth;
            }
            else if (arenaIdx == 4)
            {
                // Cikampek -> Purwakarta: dunia sendiri (MRCikampekWorld), point-to-point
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
            }
            else
            {
                var def = ArenaDefs.Get((ArenaId)arenaIdx);
                var rt = ArenaBuilder.Build(def);
                trackRoot = rt.root;
                MidnightRush.World.MRWorld.HideOld(trackRoot);   // v0.5: dekor lama dimatikan
                spline = new Spline(def.controlPoints(), 48);
                startOffset = rt.startDist;
                roadLimit = def.halfWidth + def.shoulder * 0.55f; roadHalf = def.halfWidth;
                aiMaxSpeed = def.aiMaxSpeed;
                // banner Idin WAJIB di start setiap arena, menghadap grid
                spline.SampleAt(startOffset - 13f, out var gp, out var gt, out _);
                Vector3 gr = Vector3.Cross(Vector3.up, gt).normalized;
                StartBanner.Place(trackRoot.transform, gp, gt, gr, def.halfWidth + def.shoulder, gp.y, ahead: 27f, side: 1f, suffix: "_" + def.key);
                if (arenaIdx == 1)
                    StartBanner.Place(trackRoot.transform, gp, gt, gr, def.halfWidth + def.shoulder + 12f, gp.y, ahead: 57f, side: -1f, suffix: "_tol_kiri");   // +12: di luar jalur lawan
            }
            if (kunci != DuniaKampung)
            {
                if (arenaIdx == 4) MidnightRush.World.MRCikampekWorld.Build(trackRoot, spline);
                else MidnightRush.World.MRWorld.Build(trackRoot, arenaIdx);
            }
            MidnightRush.World.ArenaAtmosphere.BuildRoadDetail(trackRoot.transform, spline, roadHalf, arenaIdx);
            PasangGlbDistrik();
            Debug.Log($"[MR_ARENA] dunia {kunci} panjang {spline.Length:0} m startOffset {startOffset:0}");
        }

        // Berkas distrik opsional (tidak ikut zip): dipakai bila ada dan sesuai anggaran.
        void PasangGlbDistrik()
        {
            if (!MRGerbangB.SedangJelajah) return;
            var d = MRDistrik.Aktif;
            var ta = Resources.Load<TextAsset>("Distrik/" + MRDistrik.IdTeks(d) + ".glb");
            if (ta == null) return;
            var data = ta.bytes;
            if (!MRDistrik.SesuaiAnggaran(d, data.Length))
            {
                Debug.LogWarning($"[MR_DISTRIK] {ta.name} {data.Length / 1048576f:0.0} MB melewati anggaran, dilewati");
                return;
            }
            try
            {
                var akar = new GameObject("MR_GlbDistrik").transform;
                akar.SetParent(trackRoot.transform, false);
                foreach (var kv in MidnightRush.World.MRGlb.Load(data))
                    foreach (var part in kv.Value)
                    {
                        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                        mesh.vertices = part.v; mesh.normals = part.n; mesh.uv = part.uv; mesh.triangles = part.t;
                        mesh.UploadMeshData(true);
                        var go = new GameObject(kv.Key + "_" + part.material);
                        go.transform.SetParent(akar, false);
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        go.AddComponent<MeshRenderer>().sharedMaterial = MRPartRig.Bahan("GlbDistrik", new Color(0.4f, 0.42f, 0.46f));
                    }
            }
            catch (System.Exception e) { Debug.LogWarning("[MR_DISTRIK] GLB dilewati: " + e.Message); }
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
            // kejaran berlanjut: heat, bounty, dan waktu kontrak tidak direset
            if (kontrak.Aktif)
            {
                SembunyikanDotPolisi();
                kontrak.PindahJalan(trackRoot.transform, spline, spline.CumLen[playerIdx], 1);
            }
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
