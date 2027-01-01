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
            Btn(menu, "SPRINT A-B", new Vector2(0.535f, 0.175f), new Vector2(0.685f, 0.175f),
                new Vector2(0, -44), new Vector2(0, 44), () => MulaiTantangan(MRJenisTantangan.Sprint), false, 30);
            Btn(menu, "TIME TRIAL", new Vector2(0.695f, 0.175f), new Vector2(0.845f, 0.175f),
                new Vector2(0, -44), new Vector2(0, 44), () => MulaiTantangan(MRJenisTantangan.TimeTrial), false, 30);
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
            pointToPoint = Arenas.MRArenaResmi.SekaliJalan(arenaIdx) || tantangan != MRJenisTantangan.Tidak;
            if (arenaIdx == 4) finishS = Arenas.ArenaCikampekPurwakarta.Load().finish;
            else if (DiBukit) finishS = JarakSpline(Arenas.ArenaBukitHalimun.Load().finishS);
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

        // Roadblock polisi dibuang total.
        void UpdateRoadblock(float dt, MRKonteksKejar k) { HapusRoadblock(); }

        void HapusRoadblock()
        {
            if (objRoadblock != null) Destroy(objRoadblock);
            objRoadblock = null;
        }
    }
}
