// =============================================================================
//  Midnight Rush - Gerbang D: penyambungan ke Bootstrap (partial).
//  Roadblock Heat 3 (D3), sprint A-B (D6), checkpoint time trial (D7).
//  Semua lewat StartRace / UpdateRace / UpdateKejaran yang sudah ada.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        MRJenisTantangan tantangan;
        MRTimeTrialLogika timeTrial;
        int tokenTantangan;
        Text hudTantangan;
        GameObject objRoadblock;
        readonly List<GameObject> gerbangCheckpoint = new List<GameObject>();

        void SiapGerbangD()
        {
            try { MRRajaPenuh.MuatData(); MRLiveryData.MuatData(); MRTantangan.MuatData(); }
            catch (System.Exception e) { Debug.LogError("[MR_GERBANG_D] " + e.Message); }

            hudTantangan = Txt(hudRoot.transform, "", 40, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.86f), new Vector2(0.7f, 0.86f), new Vector2(0, -34), new Vector2(0, 34));
            var menu = panels[Screen.Menu].transform;
            Btn(menu, "SPRINT A-B", new Vector2(0.70f, 0.355f), new Vector2(0.825f, 0.355f),
                new Vector2(0, -44), new Vector2(0, 44), () => MulaiTantangan(MRJenisTantangan.Sprint), false, 26);
            Btn(menu, "TIME TRIAL", new Vector2(0.835f, 0.355f), new Vector2(0.96f, 0.355f),
                new Vector2(0, -44), new Vector2(0, 44), () => MulaiTantangan(MRJenisTantangan.TimeTrial), false, 26);
            pausePanel.transform.SetAsLastSibling();
        }

        void MulaiTantangan(MRJenisTantangan jenis)
        {
            if (MRTantangan.Sprint == null || MRTantangan.TimeTrial == null) return;
            ResetModeP9();
            AkhiriJelajah();
            duelAktif = false;
            autoplay = false;
            tantangan = jenis;
            StartRace();
            if (screen != Screen.Balap) tantangan = MRJenisTantangan.Tidak;
        }

        int ArenaTantangan => tantangan == MRJenisTantangan.Sprint ? MRTantangan.Sprint.arena : MRTantangan.TimeTrial.arena;

        // dipanggil StartRace setelah arena siap, sebelum grid
        void SiapkanTantangan(int arenaIdx)
        {
            BersihkanGerbang();
            hudTantangan.text = "";
            timeTrial = null;
            pointToPoint = arenaIdx == 4 || tantangan != MRJenisTantangan.Tidak;
            if (arenaIdx == 4) finishS = Arenas.ArenaCikampekPurwakarta.Load().finish;
            if (tantangan == MRJenisTantangan.Tidak) return;

            tokenTantangan = MRTantangan.MulaiSesi();
            if (tantangan == MRJenisTantangan.Sprint)
            {
                finishS = startOffset + MRTantangan.Sprint.jarakMeter;
                BangunGerbang(finishS, Palette.Gold);
            }
            else
            {
                timeTrial = new MRTimeTrialLogika(MRTantangan.TimeTrial);
                finishS = startOffset + timeTrial.Data.jarakMeter;
                for (int i = 1; i <= timeTrial.Data.jumlahCheckpoint; i++)
                    BangunGerbang(startOffset + timeTrial.JarakCheckpoint(i),
                        i == timeTrial.Data.jumlahCheckpoint ? Palette.Gold : Palette.Cyan);
            }
        }

        static GameObject Balok(Transform induk, string nama, Vector3 pos, Vector3 skala, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = nama;
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            g.transform.SetParent(induk, false);
            g.transform.localPosition = pos;
            g.transform.localScale = skala;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        GameObject AkarDiSpline(string nama, float s)
        {
            spline.SampleAt(s, out var p, out var t, out _);
            var go = new GameObject(nama);
            go.transform.SetParent(trackRoot.transform, false);
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg, 0f);
            return go;
        }

        void BangunGerbang(float s, Color warna)
        {
            var go = AkarDiSpline("MR_Checkpoint", s);
            var m = Res.FxMat("MR_CP", warna);
            float x = roadHalf + 0.4f;
            Balok(go.transform, "TiangKiri", new Vector3(-x, 2.6f, 0f), new Vector3(0.35f, 5.2f, 0.35f), m);
            Balok(go.transform, "TiangKanan", new Vector3(x, 2.6f, 0f), new Vector3(0.35f, 5.2f, 0.35f), m);
            Balok(go.transform, "Palang", new Vector3(0f, 5.3f, 0f), new Vector3(x * 2f, 0.3f, 0.3f), m);
            gerbangCheckpoint.Add(go);
        }

        void BersihkanGerbang()
        {
            foreach (var g in gerbangCheckpoint) if (g != null) Destroy(g);
            gerbangCheckpoint.Clear();
        }

        // dipanggil UpdateRace setelah UpdateProgress
        void UpdateTantangan(float dt)
        {
            if (tantangan != MRJenisTantangan.TimeTrial || timeTrial == null || timeTrial.Selesai) return;
            if (timeTrial.Tick(dt, playerProgress - startOffset))
            {
                int lewat = timeTrial.CheckpointLewat;
                if (lewat <= gerbangCheckpoint.Count) gerbangCheckpoint[lewat - 1].SetActive(false);
                if (!timeTrial.Berhasil) { hudMsg.text = $"CHECKPOINT {lewat}!"; PlayBeep(1180f); Invoke(nameof(ClearMsg), 1.6f); }
            }
            if (timeTrial.Selesai)
            {
                waktuFinisPemain = raceTime;
                if (phase != RacePhase.Finished) finishTimer = 0f;
                phase = RacePhase.Finished;
                hudMsg.text = timeTrial.Berhasil ? "FINIS!" : "WAKTU HABIS";
            }
            float jarak = timeTrial.Berhasil ? 0f : Mathf.Max(0f,
                timeTrial.JarakCheckpoint(timeTrial.CheckpointLewat + 1) - (playerProgress - startOffset));
            hudTantangan.text = $"⏱ {timeTrial.Sisa:0.0}   CP {timeTrial.CheckpointLewat}/{timeTrial.Data.jumlahCheckpoint}   ▲ {jarak:0} m";
            hudTantangan.color = timeTrial.Sisa < 8f ? new Color(1f, 0.4f, 0.4f) : Palette.Gold;
        }

        void HasilTantangan()
        {
            jenisHasil = JenisHasil.Tantangan;
            bool sprint = tantangan == MRJenisTantangan.Sprint;
            int posisi = PlayerPosition();
            bool sukses = sprint ? posisi == 1 : timeTrial != null && timeTrial.Berhasil;
            int koin = !sukses ? 0 : sprint ? MRTantangan.Sprint.hadiahKoin : timeTrial.HadiahKoin;
            bool sah = sukses && MRTantangan.Klaim(tokenTantangan, koin);

            hasilTitle.text = sukses ? (sprint ? "SPRINT DIMENANGKAN!" : "TIME TRIAL LOLOS!")
                : sprint ? $"FINIS POSISI {posisi}" : "WAKTU HABIS";
            hasilTitle.color = sukses ? Palette.Gold : Color.white;
            hasilBody.fontSize = 40;
            string isi = $"{(sprint ? MRTantangan.Sprint.nama : MRTantangan.TimeTrial.nama)}\nWaktu: {FormatTime(waktuFinisPemain)}\n";
            if (!sprint) isi += $"Checkpoint: {timeTrial.CheckpointLewat}/{timeTrial.Data.jumlahCheckpoint} • sisa {timeTrial.Sisa:0.0} dtk\n";
            if (sah) isi += $"Hadiah: +{Koin(koin)} koin • +1 kemenangan\nSaldo: {Koin(GameSave.Data.coins)} koin";
            else if (sukses) isi += "Gagal menyimpan hadiah. Belum ada yang berubah, coba ulangi.";
            else isi += sprint ? "Harus finis pertama untuk mendapat hadiah." : "Gagal: waktu habis sebelum checkpoint berikutnya.";
            hasilBody.text = isi;
            AturTombolHasil("ULANGI", "KEMBALI KE MENU");
            hudTantangan.text = "";
            engineSrc.Stop(); driftSrc.Stop();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            Show(Screen.Hasil);
        }

        // ================= Roadblock Heat 3 =================
        void UpdateRoadblock(float dt, MRKonteksKejar k)
        {
            var e = kontrak.TickRoadblock(dt, k);
            var rb = kontrak.Roadblock;
            switch (e)
            {
                case MRKejadianRoadblock.Muncul:
                    BangunRoadblock(rb, k.batasLat);
                    hudMsg.text = $"ROADBLOCK {rb.Data.jarakPeringatan:0} m • celah {(rb.SisiCelah * rb.Arah > 0 ? "KANAN ▶" : "◀ KIRI")}";
                    PlayBeep(520f); Invoke(nameof(ClearMsg), 3f);
                    break;
                case MRKejadianRoadblock.LewatCelah:
                case MRKejadianRoadblock.Diterobos:
                    if (e == MRKejadianRoadblock.Diterobos)
                    {
                        player.Vel *= 0.45f; shake = 0.35f; fxSrc.PlayOneShot(clipCrash, 0.6f);
                    }
                    hudMsg.text = $"ROADBLOCK TEMBUS! +{rb.Data.bountyTembus} bounty";
                    PlayBeep(1320f); Invoke(nameof(ClearMsg), 2f);
                    break;
                case MRKejadianRoadblock.Tertahan:
                    // mundurkan ke depan barikade, buang laju searah
                    spline.SampleAt(rb.S, out _, out var t, out _);
                    Vector3 maju = t * rb.Arah;
                    float ds = MRPolisiGerak.Selisih(k.sPemain, rb.S, k.panjang) * rb.Arah;
                    player.Pos -= maju * Mathf.Clamp(MRRoadblockLogika.JarakBentur + 0.1f - ds, 0f, 3f);
                    float laju = Vector3.Dot(player.Vel, maju);
                    if (laju > 0f) player.Vel -= maju * (laju * 1.15f);
                    if (laju > 4f) { fxSrc.PlayOneShot(clipCrash, 0.35f); shake = 0.2f; }
                    break;
                case MRKejadianRoadblock.Hilang:
                    HapusRoadblock();
                    break;
            }
        }

        // lat positif = kanan arah spline (sama dengan MRPolisi.Pasang)
        void BangunRoadblock(MRRoadblockLogika rb, float batasLat)
        {
            HapusRoadblock();
            objRoadblock = AkarDiSpline("MR_Roadblock", rb.S);
            var beton = Res.FxMat("MR_RB_Beton", new Color(1f, 0.62f, 0.08f), additive: false, depthWrite: true);
            var merah = Res.FxMat("MR_RB_Merah", new Color(1f, 0.08f, 0.1f));
            var biru = Res.FxMat("MR_RB_Biru", new Color(0.1f, 0.35f, 1f));
            float lebarJalan = batasLat + 0.9f;
            float dari = -lebarJalan, sampai = lebarJalan - rb.Data.lebarCelah - 0.9f;
            int n = Mathf.Max(2, Mathf.CeilToInt((sampai - dari) / 1.8f));
            float lebar = (sampai - dari) / n;
            for (int i = 0; i < n; i++)
            {
                float x = (dari + lebar * (i + 0.5f)) * (rb.SisiCelah > 0 ? 1f : -1f);
                Balok(objRoadblock.transform, "Barikade", new Vector3(x, 0.55f, 0f), new Vector3(lebar * 0.92f, 1.1f, 0.6f), beton);
                Balok(objRoadblock.transform, "Lampu", new Vector3(x, 1.25f, 0f), new Vector3(0.45f, 0.18f, 0.25f), i % 2 == 0 ? merah : biru);
            }
        }

        void HapusRoadblock()
        {
            if (objRoadblock != null) Destroy(objRoadblock);
            objRoadblock = null;
        }
    }
}
