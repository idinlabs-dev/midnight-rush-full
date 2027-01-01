// =============================================================================
//  Midnight Rush - Gerbang B: penyambungan ke Bootstrap (partial).
//  Init, cutscene, beli/kunci mobil, upgrade. Jelajah & drive-in: MRJelajah.cs.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;
using MidnightRush.Arenas;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        // Dua arena resmi. Jelajah Cikampek (bengkel/traffic) tetap Cikampek;
        // Jelajah Halimun bebas di Bukit; duel/kelas/tantangan mengikuti datanya
        // (dipetakan, arena lama -> Cikampek); balap biasa mengikuti pilihan.
        int ArenaAktif => jelajahHalimun ? MRArenaResmi.Bukit
            : MRGerbangB.SedangJelajah ? ArenaCikampek
            : MRArenaResmi.Petakan(duelAktif && rajaDuel != null ? rajaDuel.arena
                : kelasAktif != null ? kelasAktif.arena
                : tantangan != MRJenisTantangan.Tidak ? ArenaTantangan
                : GameSave.Data.arenaIndex);
        static readonly int[] KartuArena = { MRArenaResmi.Cikampek, MRArenaResmi.Bukit };
        int ArenaDipilih => MRArenaResmi.PetakanPilihan(GameSave.Data.arenaIndex);

        MRCutscene cutscene;
        MRTraffic traffic;
        MRBengkel bengkel;
        int tokenHadiah;
        float waktuBengkel;
        Vector3 keluarA, keluarB, keluarC;

        bool DiBengkel => MRGerbangB.SedangJelajah && bengkel != null && bengkel.State == MRBengkelState.Terbuka;

        void SiapGerbangB()
        {
            cutscene = gameObject.AddComponent<MRCutscene>();
            var src = GameSave.Sumber;
            if (src == MRSumberMuat.Sementara || src == MRSumberMuat.Cadangan || src == MRSumberMuat.ResetKarenaRusak)
            {
                string isi = src == MRSumberMuat.ResetKarenaRusak
                    ? "Save rusak dan tidak bisa dipulihkan. File lama disimpan sebagai .rusak"
                    : "Save utama rusak. Progres dipulihkan dari cadangan.";
                Txt(panels[Screen.Menu].transform, isi, 26, Palette.Gold, TextAnchor.MiddleRight,
                    new Vector2(0.35f, 0.16f), new Vector2(0.975f, 0.16f), new Vector2(0, -24), new Vector2(0, 24), italic: false);
            }
        }

        // ================= Cutscene =================
        void MulaiCutscene(int arena)
        {
            AICar raja = null;
            foreach (var a in aiCars) if (raja == null || a.Skill > raja.Skill) raja = a;
            var data = MRCutscene.Data;
            var info = data != null && data.arena != null && data.arena.Length > 0 ? data.arena[0] : null;
            string judul = info != null ? info.misi : ArenaNames[arena].ToUpper();
            string sub = info != null && raja != null ? info.raja + "  •  " + CarNames[raja.CarIndex] : "";

            if (duelAktif)
            {
                var r = rajaDuel;
                judul = $"BLACKLIST #{r.rank} • DUEL 1 LAWAN 1";
                sub = $"{r.name} \"{r.alias}\"  •  {CarNames[raja.CarIndex]}\n\"{r.dialog}\"";
            }

            else if (MRPembukaKarier.SedangBerjalan && kelasAktif == null && tantangan == MRJenisTantangan.Tidak)
            {
                judul = MRPembukaKarier.JudulCutscene;   // P10 G5: motivasi singkat balapan pertama
                sub = MRPembukaKarier.SubCutscene;
            }

            phase = RacePhase.Cutscene;
            MRAudioPack.RivalSting();
            var hud = hudRoot.GetComponent<CanvasGroup>();
            hud.alpha = 0f; hud.interactable = false; hud.blocksRaycasts = false;
            cutscene.Mulai(cam, playerRig.transform, raja != null ? raja.Rig.transform : null, canvas, font, judul, sub,
                () =>
                {
                    hud.alpha = 1f; hud.interactable = true; hud.blocksRaycasts = true;
                    phase = RacePhase.Countdown;
                    countdownT = 3.6f;
                    camRig = MRRaceCamera.Create(cam, playerRig);
                    FeedCameraTelemetry();
                });
        }

        // ================= Mobil: beli, kunci, stat =================
        int pratinjau = -1;          // mobil terkunci yang sedang dilihat (-1 = mobil dipakai)
        int konfirmasiBeli = -1;
        Text tombolPakaiText;
        readonly GameObject[] gembok = new GameObject[CarNames.Length];
        readonly Text[] gembokTeks = new Text[CarNames.Length];

        bool DiPameran => screen == Screen.Pameran && pameranIdx >= 0;
        int MobilDilihat => DiPameran ? pameranIdx : pratinjau >= 0 ? pratinjau : Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
        int CatDilihat => DiPameran ? GameSave.Data.paintPerCar[pameranIdx] : pratinjau >= 0 ? CarPaintDef[pratinjau] : GameSave.Data.paintIndex;
        int LiveryDilihat => DiPameran ? GameSave.Data.liveryPerCar[pameranIdx] : pratinjau >= 0 ? 0 : GameSave.Data.liveryIndex;

        void SetPratinjau(int idx)
        {
            pratinjau = idx;
            konfirmasiBeli = -1;
        }

        void BangunUlangShowroom()
        {
            if (stage == null) return;
            // DestroyImmediate: OnDestroy lama (memulihkan RenderSettings) harus jalan SEBELUM
            // showroom baru dibangun, kalau tidak pencahayaan ruangan tertimpa di akhir frame.
            DestroyImmediate(stage.gameObject);
            stage = null; showroom = null; showCar = null;
            BuildShowroom();
            bool layarGarasi = screen == Screen.Mobil || screen == Screen.Garasi || screen == Screen.Modif
                || screen == Screen.Stiker || screen == Screen.Toko || screen == Screen.Pribadi;
            stage.SetPameran(screen == Screen.Pameran);
            stage.SetFraming(garage: layarGarasi, tengah: screen == Screen.Garasi || screen == Screen.Pameran);
            stage.gameObject.SetActive(screen == Screen.Menu || screen == Screen.Pameran || screen == Screen.Blacklist || layarGarasi);
            if (stage.gameObject.activeSelf) stage.ApplyRoomSettings();
        }

        void PilihMobil(int idx)
        {
            var d = GameSave.Data;
            idx = Mathf.Clamp(idx, 0, CarNames.Length - 1);
            if (MRMuseumMobil.IsArsip(idx)) return;   // fosil museum terkunci, tidak bisa dipilih
            if (MREkonomi.SudahTerbuka(idx))
            {
                SetPratinjau(-1);
                d.carIndex = idx;
                d.paintIndex = d.paintPerCar[idx];
                d.liveryIndex = d.liveryPerCar[idx];
                GameSave.Store();
                Debug.Log($"[MR_CAR] Mobil dipilih {CarNames[idx]}");
            }
            else SetPratinjau(idx);
            PlayBeep(990f);
            mobilArenaText.color = new Color(0.8f, 0.9f, 1f);
            BangunUlangShowroom();
            RefreshCarLabels();
            RefreshArenaLabels();
            RefreshThumbnails();
        }

        // tombol besar di layar Pilih Mobil: BELI bila terkunci, pakai bila sudah punya
        void TombolPakaiMobil()
        {
            int i = MobilDilihat;
            if (MRMobilRaja.RankUntukMobil(i) > 0 && !MREkonomi.SudahTerbuka(i))
            {
                // mobil raja tidak dijual: terbuka sesudah rajanya kalah
                if (!DiBengkel) { SetPratinjau(-1); Show(Screen.Blacklist); }
                else mobilArenaText.text = MRMobilRaja.PesanKunci(i);
                return;
            }
            if (!MREkonomi.SudahTerbuka(i))
            {
                int harga = MREkonomi.Harga(i);
                if (i != MRDragonMarch.Indeks && GameSave.Data.coins >= harga && konfirmasiBeli != i)
                {
                    konfirmasiBeli = i;
                    tombolPakaiText.text = $"YAKIN? {harga:N0}";
                    return;
                }
                bool ok = MREkonomi.CobaBeli(i, out string pesan);
                if (ok) PilihMobil(i);
                RefreshCoins();
                RefreshCarLabels();
                mobilArenaText.color = ok ? Palette.Gold : new Color(1f, 0.5f, 0.4f);
                mobilArenaText.text = pesan;
                return;
            }
            if (DiBengkel) Show(Screen.Garasi);
            else StartRace();
        }

        void KembaliDariMobil()
        {
            bool tadiPratinjau = pratinjau >= 0;
            SetPratinjau(-1);
            if (tadiPratinjau) { BangunUlangShowroom(); RefreshCarLabels(); }
            Show(DiBengkel ? Screen.Garasi : Screen.Menu);
        }

        void RefreshKunci()
        {
            for (int i = 0; i < CarNames.Length; i++)
            {
                if (gembok[i] == null) continue;
                bool terkunci = !MREkonomi.SudahTerbuka(i);
                gembok[i].SetActive(terkunci);
                if (terkunci) gembokTeks[i].text = MRMobilRaja.RankUntukMobil(i) > 0
                    ? $"TERKUNCI\nKALAHKAN RAJA #{MRMobilRaja.RankUntukMobil(i)}"
                    : $"TERKUNCI\n● {MREkonomi.Harga(i):N0}";
            }
            if (tombolPakaiText == null) return;
            int car = MobilDilihat;
            tombolPakaiText.text = !MREkonomi.SudahTerbuka(car) ? (MRMobilRaja.RankUntukMobil(car) > 0
                    ? $"TANTANG RAJA #{MRMobilRaja.RankUntukMobil(car)}  ▶" : $"BELI — {MREkonomi.Harga(car):N0}")
                : DiBengkel ? "PAKAI DI BENGKEL  ▶" : "GUNAKAN MOBIL  ▶";
        }

        void AturStatMobil()
        {
            int ci = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            player.MaxSpeed = CarStats[ci, 0];
            player.Accel = CarStats[ci, 1];
            // Pengembangan 11: satu pintu (upgrade + turbo/tuning + part + stance)
            MRUpgradePerforma.PermukaanKasar = false;
            MRUpgradePerforma.Terapkan(player, ci);
            // fitur kerusakan mati: tidak ada penalti performa karena tabrakan
        }

        // ================= Garasi: tab cat / upgrade =================
        GameObject isiCat, isiUpgrade, tombolBalapGarasi;
        Text garasiKembaliText, garasiPesan, garasiMobilText;
        readonly Text[] upgradeInfo = new Text[4];
        readonly Text[] upgradeTombol = new Text[4];
        int konfirmasiUpgrade = -1;



        string PratinjauUpgrade(int car, MRKategoriUpgrade k, int level)
        {
            var def = MRKelasMobil.Cari(CarModelKeys[car]);
            if (def == null) return MRUpgrade.Pratinjau(CarStats[car, 0], CarStats[car, 1], k, level);
            var pasang = MRUpgradePerforma.PasangKelas(car, MRGarasiPribadi.Konfig(car));
            if (k == MRKategoriUpgrade.Mesin) pasang.mesin = level;
            else if (k == MRKategoriUpgrade.Ban) pasang.ban = level;
            else if (k == MRKategoriUpgrade.Rem) pasang.rem = level;
            else pasang.nitro = level;
            var s = MRKelasMobil.Hitung(def, pasang);
            return k == MRKategoriUpgrade.Mesin ? $"{s.kecepatan:0} km/j"
                : k == MRKategoriUpgrade.Ban ? $"grip {s.grip:0}"
                : k == MRKategoriUpgrade.Rem ? $"rem {s.rem:0}" : $"nitro {s.nitro:0}";
        }

        void TombolUpgrade(MRKategoriUpgrade k)
        {
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            if (!DiBengkel)
            {
                garasiPesan.text = "Garasi menu bukan toko. Beli upgrade di BENGKEL mode Jelajah.";
                return;
            }
            int harga = MRUpgrade.HargaBerikutnya(car, k);
            if (harga >= 0 && GameSave.Data.coins >= harga && konfirmasiUpgrade != (int)k)
            {
                konfirmasiUpgrade = (int)k;
                RefreshGarasiGerbangB();
                return;
            }
            konfirmasiUpgrade = -1;
            MRUpgrade.CobaBeli(car, k, out string pesan);
            RefreshCoins();
            RefreshGarasiGerbangB();
            garasiPesan.text = pesan;
        }

    }
}
