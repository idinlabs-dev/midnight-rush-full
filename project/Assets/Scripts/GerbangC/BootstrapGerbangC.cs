// =============================================================================
//  Midnight Rush - Gerbang C: penyambungan ke Bootstrap (partial).
//  Kontrak kejaran di JELAJAH, layar hasil, papan Blacklist, duel Raja #15.
//  Memakai jalur StartRace / UpdateJelajah / Show yang sudah ada.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        enum JenisHasil { Balap, Kejaran, Duel, Tantangan }

        MRKontrakKejaran kontrak;
        MRHudKejaran hudKejaran;
        MRBlacklistPenuh papan;
        MRRajaData rajaDuel;
        Text tombolKontrakText, judulJelajah;
        Text tombolHasilUtama, tombolHasilKedua;
        JenisHasil jenisHasil;
        MRStatusKejaran statusTerakhir;
        float jedaHasil, waktuFinisPemain;
        int arahPemain = 1, tokenDuel;
        bool duelAktif, duelMenang;
        readonly Image[] dotPolisi = new Image[4];
        readonly List<Vector2> hambatan = new List<Vector2>();

        void SiapGerbangC()
        {
            try { MRBounty.MuatData(); }
            catch (System.Exception e) { Debug.LogError("[MR_GERBANG_C] " + e.Message); }

            kontrak = gameObject.AddComponent<MRKontrakKejaran>();
            hudKejaran = MRHudKejaran.Bangun(hudRoot.transform, font);

            var tr = Vector2.one;
            var b = Btn(hudJelajah.transform, "KONTRAK", tr, tr, new Vector2(-430, -262), new Vector2(-40, -182),
                TombolKontrak, true, 30);
            tombolKontrakText = b.GetComponentInChildren<Text>();
            tombolKontrakText.text = "TERIMA KONTRAK ▲";
            pausePanel.transform.SetAsLastSibling();

            var p = Panel(Screen.Blacklist);
            Header(p.transform, "BLACKLIST", () => Show(Screen.Menu));
            papan = MRBlacklistPenuh.Bangun(p.transform, font, MulaiDuelRaja);
            Btn(panels[Screen.Menu].transform, "BLACKLIST", new Vector2(0.70f, 0.235f), new Vector2(0.96f, 0.235f),
                new Vector2(0, -44), new Vector2(0, 44), () => Show(Screen.Blacklist), false, 36);
        }

        // ================= Kontrak kejaran =================
        void TombolKontrak()
        {
            if (kontrak.Aktif) { sulitAktif = null; BersihkanKejaran(); hudMsg.text = "KONTRAK DIBATALKAN"; Invoke(nameof(ClearMsg), 2f); return; }
            MulaiKontrak();
        }

        void MulaiKontrak()
        {
            if (!MRGerbangB.SedangJelajah || screen != Screen.Balap || jedaHasil > 0f) return;
            if (bengkel == null || bengkel.State != MRBengkelState.Tertutup) return;
            try
            {
                if (!kontrak.TerimaKontrak(trackRoot.transform, spline, spline.CumLen[playerIdx], arahPemain)) return;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MR_KONTRAK] " + e);
                BersihkanKejaran();
                hudMsg.text = "Kontrak gagal dimulai";
                return;
            }
            statusTerakhir = MRStatusKejaran.Aman;
            autoplay = false;
            SiapkanKontrakP9();
            MulaiEventP10("kontrak:" + kontrak.Data.nama);
            tombolKontrakText.text = "BATALKAN KONTRAK";
            judulJelajah.gameObject.SetActive(false);
            PosisiPetunjuk(0.66f);
            hudMsg.text = kontrak.Data.nama + "!";
            Invoke(nameof(ClearMsg), 2f);
            PlayBeep(660f);
        }

        void PosisiPetunjuk(float y)
        {
            var rt = jelajahPetunjuk.rectTransform;
            rt.anchorMin = new Vector2(0.2f, y);
            rt.anchorMax = new Vector2(0.8f, y);
        }

        // dipanggil UpdateJelajah (satu titik update kejaran)
        void UpdateKejaran(float dt)
        {
            if (jedaHasil > 0f)
            {
                if (kontrak.Logika.Status == MRStatusKejaran.Tertangkap) player.Vel *= Mathf.Exp(-6f * dt);
                jedaHasil -= dt;
                if (jedaHasil <= 0f) TampilkanHasilKejaran();
                return;
            }
            if (!kontrak.Aktif) return;

            Vector3 tangen = spline.Tangents[playerIdx];
            float searah = Vector3.Dot(player.Vel, tangen);
            if (Mathf.Abs(searah) > 3f) arahPemain = searah > 0f ? 1 : -1;

            hambatan.Clear();
            var lalu = traffic != null ? traffic.Logika : null;
            if (lalu != null)
                foreach (var m in lalu.Mobil) hambatan.Add(new Vector2(m.S, m.Lane));

            var konteks = new MRKonteksKejar
            {
                panjang = spline.Length,
                sPemain = spline.CumLen[playerIdx],
                latPemain = spline.Lateral(player.Pos, playerIdx),
                arahPemain = arahPemain,
                lajuPemain = player.Vel.magnitude,
                lajuMaksArena = aiMaxSpeed,
                batasLat = roadLimit,
                kelengkungan = s => { spline.SampleAt(s, out _, out _, out float c); return c; },
            };
            int heatLalu = MRGerbangC.Heat;
            var status = kontrak.Tick(dt, konteks, hambatan);
            SenggolPolisi();
            if (kontrak.Aktif) UpdateRoadblock(dt, konteks);
            if (kontrak.Aktif && MRGerbangC.Heat > heatLalu)
            {
                hudMsg.text = $"HEAT {MRGerbangC.Heat}! " + (MRGerbangC.Heat >= 3 ? "Roadblock & unit tambahan" : "Polisi mulai memotong jalur");
                Invoke(nameof(ClearMsg), 2.5f);
                PlayBeep(520f);
            }

            if (status != statusTerakhir)
            {
                statusTerakhir = status;
                if (status == MRStatusKejaran.Terdeteksi || status == MRStatusKejaran.Dikejar) PlayBeep(700f);
                else if (status == MRStatusKejaran.LepasDeteksi) PlayBeep(990f);
            }
            var l = kontrak.Logika;
            hudKejaran.Tampilkan(status, MRGerbangC.Heat, MRGerbangC.BountySesi, l.CooldownSisa, l.Data.cooldownDetik,
                l.BustedBar, kontrak.SisaTarget, kontrak.Data.durasiTargetDetik, l.Alasan);
            UpdateDotPolisi();

            if (!kontrak.Aktif)
            {
                jedaHasil = 1.6f;
                hudMsg.text = status == MRStatusKejaran.Lolos ? "LOLOS!" : "TERTANGKAP!";
                PlayBeep(status == MRStatusKejaran.Lolos ? 1320f : 330f);
                if (status == MRStatusKejaran.Lolos) SembunyikanDotPolisi();
            }
        }

        // memepet lembut; side-swipe hanya saat ManuverSisa > 0 (Heat 2-3)
        void SenggolPolisi()
        {
            bool didorong = false;
            foreach (var u in kontrak.Unit)
            {
                if (u == null || u.Rig == null) continue;
                Vector3 d = player.Pos - u.Rig.transform.position;
                d.y = 0f;
                float jarak = d.magnitude;
                if (jarak >= 2.6f || jarak < 0.05f) continue;
                Vector3 n = d / jarak;
                didorong = true;
                player.Pos += n * (2.6f - jarak) * 0.35f;
                float tabrak = Vector3.Dot(player.Vel, -n);
                Benturan(-n, tabrak);
                if (tabrak > 0f) player.Vel += n * tabrak * 0.3f;
                u.Unit.Speed *= 0.97f;
                if (u.Unit.ManuverSisa > 0f)   // side-swipe: dorongan menyamping, sekali per manuver
                {
                    Vector3 samping = n - player.Forward * Vector3.Dot(n, player.Forward);
                    player.Vel += samping.normalized * 3.5f;
                    u.Unit.ManuverSisa = 0f;
                    fxSrc.PlayOneShot(clipCrash, 0.3f); shake = 0.2f;
                }
                if (tabrak > 4f) { fxSrc.PlayOneShot(clipCrash, 0.3f); shake = 0.18f; }
            }
            if (!didorong) return;
            bengkel.Lokal(player.Pos, out float ds, out float lat);
            // di pelataran bengkel batas jalannya lain (sudah diurus BatasiJelajah)
            if (lat < 0f || Mathf.Abs(ds) > MRBengkelLogika.DsPelataranHabis) CollideWithTrack();
        }

        // minimap: polisi = KOTAK merah (bentuk beda dari pemain & bengkel, bukan warna saja)
        void UpdateDotPolisi()
        {
            for (int i = 0; i < dotPolisi.Length; i++)
            {
                bool ada = i < kontrak.Unit.Count && kontrak.Unit[i] != null && kontrak.Unit[i].Rig != null;
                if (dotPolisi[i] == null)
                {
                    if (!ada) continue;
                    dotPolisi[i] = Img(minimapDots, "DotPolisi" + i, Vector2.zero, Vector2.zero,
                        new Vector2(-9, -9), new Vector2(9, 9), new Color(1f, 0.2f, 0.2f));
                    dotPolisi[i].raycastTarget = false;
                    dotPolisi[i].gameObject.AddComponent<Outline>().effectColor = Color.white;
                }
                dotPolisi[i].gameObject.SetActive(ada);
                if (!ada) continue;
                var rt = dotPolisi[i].rectTransform;
                rt.anchorMin = rt.anchorMax = WorldToMap(kontrak.Unit[i].Rig.transform.position);
                dotPolisi[i].transform.SetAsLastSibling();
            }
        }

        void SembunyikanDotPolisi()
        {
            foreach (var d in dotPolisi) if (d != null) d.gameObject.SetActive(false);
        }

        // keluar / pindah arena / batal: tidak ada unit, HUD, atau sirine yang tertinggal
        void BersihkanKejaran()
        {
            MRTelemetriBalancing.BatalEvent();   // P10: kontrak dibatalkan tidak dicatat
            if (kontrak == null) return;
            // keluar saat jeda sebelum layar hasil tidak menghapus heat/strike
            if (jedaHasil > 0f) CatatHasilKejaranP9(kontrak.Logika.Status == MRStatusKejaran.Lolos);
            BersihkanBreaker();
            kontrak.Batalkan();
            HapusRoadblock();
            jedaHasil = 0f;
            statusTerakhir = MRStatusKejaran.Aman;
            hudKejaran.Sembunyikan();
            SembunyikanDotPolisi();
            if (tombolKontrakText != null) tombolKontrakText.text = "TERIMA KONTRAK ▲";
            if (judulJelajah != null) judulJelajah.gameObject.SetActive(true);
            if (jelajahPetunjuk != null) PosisiPetunjuk(0.83f);
        }

        void AturTombolHasil(string utama, string kedua)
        {
            tombolHasilUtama.text = utama;
            tombolHasilKedua.text = kedua;
        }

        static string Koin(int v) => v.ToString("N0").Replace(",", ".");

        void TampilkanHasilKejaran()
        {
            jedaHasil = 0f;
            jenisHasil = JenisHasil.Kejaran;
            var h = kontrak.Hasil;
            bool lolos = kontrak.Logika.Status == MRStatusKejaran.Lolos;
            p10Lolos = lolos;
            hasilTitle.text = lolos ? "LOLOS!" : "TERTANGKAP";
            hasilTitle.color = lolos ? Palette.Gold : new Color(1f, 0.4f, 0.4f);
            hasilBody.fontSize = 36;
            string waktu = $"Waktu dikejar: {FormatTime(kontrak.DurasiDikejar)}\n";
            if (kontrak.GagalSimpan)
                hasilBody.text = waktu + "Gagal menyimpan. Belum ada yang berubah.\nTekan SIMPAN ULANG.";
            else if (lolos)
            {
                int berikut = MRKarierLanjut.RankBerikutnya();
                string alasan = "";
                if (berikut > 0) MRRajaPenuh.SyaratTerpenuhi(MRRajaPenuh.Untuk(berikut), out alasan);
                hasilBody.text = waktu +
                    $"Bounty sah: +{Koin(h.bountySesi)}  (total {Koin(GameSave.Data.bounty)})\n" +
                    $"Hadiah koin: +{Koin(h.koinHadiah)}  (saldo {Koin(GameSave.Data.coins)})\n" +
                    (berikut == 0 ? ""
                        : alasan.Length == 0 ? $"Tantangan RAJA #{berikut} TERBUKA — cek BLACKLIST!" : alasan);
            }
            else
                hasilBody.text = waktu +
                    $"Penyebab: {kontrak.Logika.Alasan.ToLower()}\n" +
                    $"Bounty sesi hangus. Denda: -{Koin(h.denda)} koin\n" +
                    $"Karier aman: bounty {Koin(GameSave.Data.bounty)}, saldo {Koin(GameSave.Data.coins)}\n" +
                    "Tip: jangan berhenti di dekat polisi.";
            if (!kontrak.GagalSimpan) hasilBody.text += CatatHasilKejaranP9(lolos);
            AturTombolHasil(kontrak.GagalSimpan ? "SIMPAN ULANG" : "ULANGI KONTRAK", "KEMBALI JELAJAH");
            engineSrc.Stop(); driftSrc.Stop();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            hudKejaran.Sembunyikan();
            Show(Screen.Hasil);
        }

        void LanjutJelajah()
        {
            BersihkanKejaran();
            if (MRHeatPerMobil.Ditahan(GameSave.Data.carIndex)) { ExitRace(); TolakMobilDitahan(); return; }
            player.Vel = Vector3.zero;
            player.Drifting = false;
            hudMsg.text = "";
            Show(Screen.Balap);
            if (camRig != null) camRig.Dispose();
            camRig = MRRaceCamera.Create(cam, playerRig);
            FeedCameraTelemetry();
            engineSrc.Play(); driftSrc.Play();
        }

        void HasilTombolUtama()
        {
            switch (jenisHasil)
            {
                case JenisHasil.Kejaran:
                    if (kontrak.GagalSimpan) { kontrak.SimpanHasil(); TampilkanHasilKejaran(); return; }
                    LanjutJelajah();
                    MulaiKontrak();
                    break;
                case JenisHasil.Duel:
                    if (rematchAktif) MulaiRematch(rajaDuel.rank);
                    else if (duelMenang) { ExitRace(); StartJelajah(); }
                    else if (rajaDuel != null) MulaiDuelRaja(rajaDuel.rank);
                    break;
                default: StartRace(); break;
            }
        }

        void HasilTombolKedua()
        {
            if (jenisHasil != JenisHasil.Kejaran) { ExitRace(); return; }
            if (kontrak.GagalSimpan && !kontrak.SimpanHasil()) { TampilkanHasilKejaran(); return; }
            sulitAktif = null;
            LanjutJelajah();
        }

        // ================= Duel Raja #15..#1 =================
        void MulaiDuelRaja(int rank)
        {
            var target = MRRajaPenuh.Untuk(rank);
            if (target == null || MRRajaPenuh.Status(rank) != MRStatusRaja.Terbuka) return;
            ResetModeP9();
            BersihkanKejaran();
            AkhiriJelajah();
            autoplay = false;
            tantangan = MRJenisTantangan.Tidak;
            rajaDuel = target;
            duelAktif = true;
            duelMenang = false;
            tokenDuel = MRRajaPenuh.MulaiSesi(rank);
            StartRace();
            if (screen != Screen.Balap) duelAktif = false;
        }

        void SpawnRaja()
        {
            var r = rajaDuel;
            // Raja yang mobilnya 9 mobil pertama (arsip museum) memakai mobil aktif padanannya
            int ci = MRMuseumMobil.MigrasiIndeks(Mathf.Max(0, System.Array.IndexOf(CarModelKeys, r.carModel)));
            if (!ColorUtility.TryParseHtmlString(r.colorHex, out var warna)) warna = Palette.Cyan;
            var rig = CarRig.Create("CarAI", warna, MRLiveryData.Untuk(r.rank).livery, isPlayer: false, modelKey: CarModelKeys[ci]);
            rig.gameObject.name = "CarRaja_" + r.name;
            rig.transform.localScale = new Vector3(CarScale[ci, 0], CarScale[ci, 1], CarScale[ci, 2]);
            MRLiveryRival.Terapkan(rig, r.rank);
            float skill = (rematchAktif ? MREndgame.SkillRematch(MREndgame.Data, r.rank, MREndgame.Menang(r.rank)) : MRRajaPenuh.SkillAI(r.rank)) + (r.gaya == "topspeed" ? 0.015f : 0f);
            float tikung = r.gaya == "grip" ? 1.06f : r.gaya == "drift" ? 1.03f : 1f;
            aiCars.Add(new AICar { Rig = rig, CarIndex = ci, Skill = skill, Lane = 2.6f, LaneTarget = 2.6f,
                Tikung = tikung, Agresif = r.gaya == "agresif" });
            StyleMapDot(1, warna);
        }

        void HasilDuel()
        {
            var r = rajaDuel;
            var lawan = aiCars.Count > 0 ? aiCars[0] : null;
            duelMenang = lawan == null || !lawan.Finished || lawan.FinishTime > waktuFinisPemain;
            bool sah = MRRajaPenuh.SelesaikanDuel(tokenDuel, duelMenang, out int koin);
            jenisHasil = JenisHasil.Duel;
            hasilTitle.text = duelMenang ? $"RAJA #{r.rank} TUMBANG!" : "KALAH DUEL";
            hasilTitle.color = duelMenang ? Palette.Gold : Color.white;
            hasilBody.fontSize = 40;
            string waktu = $"Waktumu: {FormatTime(waktuFinisPemain)}\n";
            if (!duelMenang)
                hasilBody.text = waktu + $"{r.name} \"{r.alias}\" finis lebih dulu.\nProgres dan koinmu utuh. Coba lagi kapan saja.\n" +
                    "Tip: upgrade mobil di Garasi.";
            else if (sah)
                hasilBody.text = waktu + $"{r.name} \"{r.alias}\" dikalahkan.\nHadiah: +{Koin(koin)} koin\nSaldo: {Koin(GameSave.Data.coins)} koin";
            else
            {
                hasilBody.text = waktu + "Gagal menyimpan hadiah. Ulangi duel dari BLACKLIST.";
                duelMenang = false;
            }
            if (duelMenang && sah && MRProgresPart.BeriHadiahPart(MRProgresPart.PartHadiahRaja, out var hadiahPart))
                hasilBody.text += "\n" + hadiahPart;
            AturTombolHasil(duelMenang ? "JELAJAH  ▶" : "DUEL LAGI", "KEMBALI KE MENU");
            engineSrc.Stop(); driftSrc.Stop();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            Show(Screen.Hasil);
        }

        // kembali dari latar belakang: jeda dulu + masa aman, tidak langsung tertangkap
        void OnApplicationPause(bool berhenti)
        {
            if (kontrak == null) return;
            if (berhenti) SimpanDamage();
            if (kontrak.Aktif) kontrak.BeriMasaAman(3f);
            if (berhenti) { LepasSemuaTombol(); jedaTertunda = screen == Screen.Balap && streaming.Sibuk; }
            if (berhenti && screen == Screen.Balap && !paused && !streaming.Sibuk) PauseRace();   // tirai transisi menutupi panel jeda
        }
    }
}
