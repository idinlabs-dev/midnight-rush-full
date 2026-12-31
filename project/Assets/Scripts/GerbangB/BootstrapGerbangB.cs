// =============================================================================
//  Midnight Rush - Gerbang B: penyambungan ke Bootstrap (partial).
//  Init, cutscene, beli/kunci mobil, upgrade. Jelajah & drive-in: MRJelajah.cs.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        // arena yang benar-benar dipakai; Jelajah tidak menimpa pilihan arena di save
        int ArenaAktif => MRGerbangB.SedangJelajah ? MRDistrik.ArenaBasis(MRDistrik.Aktif)
            : duelAktif && rajaDuel != null ? rajaDuel.arena
            : kelasAktif != null ? kelasAktif.arena
            : tantangan != MRJenisTantangan.Tidak ? ArenaTantangan
            : Mathf.Clamp(GameSave.Data.arenaIndex, 0, 4);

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
            var info = data != null && data.arena != null && arena < data.arena.Length ? data.arena[arena] : null;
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

        int MobilDilihat => pratinjau >= 0 ? pratinjau : Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
        int CatDilihat => pratinjau >= 0 ? CarPaintDef[pratinjau] : GameSave.Data.paintIndex;
        int LiveryDilihat => pratinjau >= 0 ? 0 : GameSave.Data.liveryIndex;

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
            stage.SetFraming(garage: layarGarasi);
            stage.gameObject.SetActive(screen == Screen.Menu || layarGarasi);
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
            if (!MREkonomi.SudahTerbuka(i))
            {
                int harga = MREkonomi.Harga(i);
                if (GameSave.Data.coins >= harga && konfirmasiBeli != i)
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
                if (terkunci) gembokTeks[i].text = $"TERKUNCI\n● {MREkonomi.Harga(i):N0}";
            }
            if (tombolPakaiText == null) return;
            int car = MobilDilihat;
            tombolPakaiText.text = !MREkonomi.SudahTerbuka(car) ? $"BELI — {MREkonomi.Harga(car):N0}"
                : MRHeatPerMobil.Ditahan(car) ? "DITAHAN — TEBUS  ▶"
                : DiBengkel ? "PAKAI DI BENGKEL  ▶" : "GUNAKAN MOBIL  ▶";
        }

        void AturStatMobil()
        {
            int ci = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            player.MaxSpeed = CarStats[ci, 0];
            player.Accel = CarStats[ci, 1];
            // Pengembangan 11: satu pintu (upgrade + turbo/tuning + part + stance)
            MRUpgradePerforma.PermukaanKasar = ArenaAktif == 3;   // Ngarai Gurun
            MRUpgradePerforma.Terapkan(player, ci);
            // penalti damage hanya bila opsi pemain aktif (atau data E10 memaksa)
            player.MaxSpeed *= MRDamageLanjut.Penalti(GameSave.Data.opsiPenaltiDamage || !damageData.modeVisualSaja, GameSave.Data.damageArea, ci);
        }

        // ================= Garasi: tab cat / upgrade =================
        GameObject isiCat, isiUpgrade, tombolBalapGarasi;
        Text garasiKembaliText, garasiPesan, garasiMobilText;
        readonly Text[] upgradeInfo = new Text[4];
        readonly Text[] upgradeTombol = new Text[4];
        int konfirmasiUpgrade = -1;

        void BuildGarasiGerbangB(Transform p)
        {
            var back = p.Find("Btn_‹ KEMBALI");
            if (back != null) garasiKembaliText = back.GetComponentInChildren<Text>();

            Btn(p, "CAT & LIVERY", new Vector2(0.63f, 0.835f), new Vector2(0.795f, 0.835f),
                new Vector2(0, -28), new Vector2(0, 28), () => TabGarasi(false), false, 26);
            Btn(p, "UPGRADE", new Vector2(0.805f, 0.835f), new Vector2(0.97f, 0.835f),
                new Vector2(0, -28), new Vector2(0, 28), () => TabGarasi(true), true, 26);
            Btn(p, "PILIH MOBIL", new Vector2(0.64f, 0.165f), new Vector2(0.945f, 0.165f),
                new Vector2(0, -36), new Vector2(0, 36), () => Show(Screen.Mobil), true, 34);
            garasiMobilText = Txt(p, "", 40, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.1f), new Vector2(0.55f, 0.1f), new Vector2(0, -30), new Vector2(0, 30));

            var rt = Rect(p, "IsiUpgrade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            isiUpgrade = rt.gameObject;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float y = 0.725f - i * 0.138f;
                upgradeInfo[i] = Txt(rt, "", 26, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.635f, y), new Vector2(0.83f, y), new Vector2(0, -52), new Vector2(0, 52), italic: false);
                var b = Btn(rt, "Upgrade" + i, new Vector2(0.835f, y), new Vector2(0.965f, y),
                    new Vector2(0, -38), new Vector2(0, 38), () => TombolUpgrade((MRKategoriUpgrade)idx), true, 24);
                upgradeTombol[i] = b.GetComponentInChildren<Text>();
            }
            garasiPesan = Txt(rt, "", 26, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.63f, 0.228f), new Vector2(0.97f, 0.228f), new Vector2(0, -30), new Vector2(0, 30), italic: false);
            isiUpgrade.SetActive(false);
        }

        void TabGarasi(bool upgrade)
        {
            isiCat.SetActive(!upgrade);
            isiUpgrade.SetActive(upgrade);
            konfirmasiUpgrade = -1;
            garasiPesan.text = "";
            RefreshGarasiGerbangB();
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

        void RefreshGarasiGerbangB()
        {
            if (garasiMobilText == null) return;
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            garasiMobilText.text = CarNames[car];
            // di dalam bengkel tidak ada jalan pintas ke balapan: keluar dulu
            if (tombolBalapGarasi != null) tombolBalapGarasi.SetActive(!DiBengkel);
            if (garasiKembaliText != null) garasiKembaliText.text = DiBengkel ? "‹ KELUAR" : "‹ KEMBALI";
            for (int i = 0; i < 4; i++)
            {
                var k = (MRKategoriUpgrade)i;
                int lv = MRUpgrade.Level(car, k);
                string kini = MRUpgrade.Pratinjau(CarStats[car, 0], CarStats[car, 1], k, lv);
                string lanjut = lv < MRUpgrade.TingkatMaks
                    ? " → " + MRUpgrade.Pratinjau(CarStats[car, 0], CarStats[car, 1], k, lv + 1) : "";
                upgradeInfo[i].text = $"{k.ToString().ToUpper()}  {new string('■', lv)}{new string('□', MRUpgrade.TingkatMaks - lv)}\n"
                    + $"{MRUpgrade.NamaTingkat[lv]}\n{kini}{lanjut}";
                int harga = MRUpgrade.HargaBerikutnya(car, k);
                upgradeTombol[i].text = harga < 0 ? "MAKS" : konfirmasiUpgrade == i ? "YAKIN?" : $"● {harga:N0}";
            }
        }

        void KembaliDariGarasi()
        {
            if (DiBengkel) { if (!TolakMobilDitahan()) KeluarBengkel(); }
            else Show(Screen.Menu);
        }
    }
}
