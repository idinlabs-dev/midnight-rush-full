// =============================================================================
//  Midnight Rush - Gerbang C: penyambungan ke Bootstrap (partial).
//  Sistem bounty/polisi/kontrak kejaran DIBUANG TOTAL (perintah Idin
//  1 Jan 2027). Yang tersisa: papan Blacklist + duel Raja, layar hasil.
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

        MRKontrakKejaran kontrak;   // komponen lama, tidak pernah aktif (bounty/polisi dibuang)
        MRBlacklistPenuh papan;
        MRRajaData rajaDuel;
        Text judulJelajah;
        Text tombolHasilUtama, tombolHasilKedua;
        JenisHasil jenisHasil;
        MRStatusKejaran statusTerakhir;
        float jedaHasil, waktuFinisPemain;
        int arahPemain = 1, tokenDuel;
        bool duelAktif, duelMenang;

        void SiapGerbangC()
        {
            // Bounty/polisi dibuang: tidak ada tombol kontrak, HUD kejaran,
            // atau muat data bounty. Blacklist + duel Raja tetap.
            kontrak = gameObject.AddComponent<MRKontrakKejaran>();
            var p = Panel(Screen.Blacklist);
            Header(p.transform, "BLACKLIST", () => Show(Screen.Menu));
            papan = MRBlacklistPenuh.Bangun(p.transform, font, MulaiDuelRaja);
            Btn(panels[Screen.Menu].transform, "BLACKLIST", new Vector2(0.855f, 0.175f), new Vector2(0.985f, 0.175f),
                new Vector2(0, -44), new Vector2(0, 44), () => Show(Screen.Blacklist), false, 30);
        }

        // Kontrak kejaran dibuang total: pemanggil lama tidak melakukan apa pun.
        void TombolKontrak() { }
        void MulaiKontrak() { }

        void PosisiPetunjuk(float y)
        {
            var rt = jelajahPetunjuk.rectTransform;
            rt.anchorMin = new Vector2(0.2f, y);
            rt.anchorMax = new Vector2(0.8f, y);
        }

        // dipanggil UpdateJelajah; kejaran polisi sudah dibuang total.
        void UpdateKejaran(float dt) { MRGerbangC.ResetSesi(); }

        void SembunyikanDotPolisi() { }

        // keluar / pindah arena / batal: pastikan tidak ada sisa kejaran.
        void BersihkanKejaran()
        {
            MRTelemetriBalancing.BatalEvent();
            if (kontrak != null) kontrak.Batalkan();
            BersihkanBreaker();
            HapusRoadblock();
            jedaHasil = 0f;
            statusTerakhir = MRStatusKejaran.Aman;
            MRGerbangC.ResetSesi();
            if (judulJelajah != null) judulJelajah.gameObject.SetActive(true);
            if (jelajahPetunjuk != null) PosisiPetunjuk(0.83f);
        }

        void AturTombolHasil(string utama, string kedua)
        {
            tombolHasilUtama.text = utama;
            tombolHasilKedua.text = kedua;
        }

        static string Koin(int v) => v.ToString("N0").Replace(",", ".");

        void LanjutJelajah()
        {
            BersihkanKejaran();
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
                    LanjutJelajah();   // kontrak kejaran dibuang
                    break;
                case JenisHasil.Duel:
                    if (rematchAktif) MulaiRematch(rajaDuel.rank);
                    else if (duelMenang) { ExitRace(); StartKarawang(); }
                    else if (rajaDuel != null) MulaiDuelRaja(rajaDuel.rank);
                    break;
                default: StartRace(); break;
            }
        }

        void HasilTombolKedua()
        {
            if (jenisHasil != JenisHasil.Kejaran) { ExitRace(); return; }
            sulitAktif = null;
            LanjutJelajah();
        }

        // ================= Duel Raja #1..#15 =================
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
            bool bosIdin = r.rank == MRRajaIdin.Rank;
            if (!bosIdin) MRLiveryRival.Terapkan(rig, r.rank);   // Dragon March: livery aslinya
            else rig.SetLivery(0);
            float skill = MRRajaPenuh.SkillAI(r.rank);
            var profil = MRSpekMobil.Raja(r, ci);
            if (rematchAktif)   // rematch tetap makin berat per kemenangan
                profil.tempo *= MREndgame.SkillRematch(MREndgame.Data, r.rank, MREndgame.Menang(r.rank)) / skill;
            aiCars.Add(new AICar { Rig = rig, CarIndex = ci, Skill = skill, Lane = 2.6f, LaneTarget = 2.6f,
                Profil = profil, Agresif = r.gaya == "agresif" || r.gaya == "dewa", BosIdin = bosIdin });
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
            if (duelMenang && sah)
            {
                int mobilRaja = MRMobilRaja.MobilPerRank[r.rank - 1];
                hasilBody.text += $"\n{CarNames[mobilRaja]} sekarang milikmu — terbuka permanen, pakai dari GARASI.";
                if (r.rank == MRRajaIdin.Rank) hasilTitle.text = "MR. IDIN TUMBANG!";
            }
            if (duelMenang && sah && MRProgresPart.BeriHadiahPart(MRProgresPart.PartHadiahRaja, out var hadiahPart))
                hasilBody.text += "\n" + hadiahPart;
            AturTombolHasil(duelMenang ? "JELAJAH  ▶" : "DUEL LAGI", "KEMBALI KE MENU");
            engineSrc.Stop(); driftSrc.Stop();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            Show(Screen.Hasil);
        }

        // kembali dari latar belakang: jeda dulu
        void OnApplicationPause(bool berhenti)
        {
            if (berhenti) SimpanDamage();
            if (berhenti) { LepasSemuaTombol(); jedaTertunda = screen == Screen.Balap && streaming.Sibuk; }
            if (berhenti && screen == Screen.Balap && !paused && !streaming.Sibuk) PauseRace();   // tirai transisi menutupi panel jeda
        }
    }
}
