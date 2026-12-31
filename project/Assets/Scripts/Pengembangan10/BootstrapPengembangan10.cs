// =============================================================================
//  Pengembangan 10 (G8): titik sambung P10 (partial Bootstrap).
//  Tidak ada jalur start kedua: tetap StartRace()/StartJelajah() yang lama.
//  G2/G3 hanya mencatat. Stiker: ...Stiker.cs.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        MRPemantauPerforma pemantau;
        float setirP10;
        bool p10Lolos, jedaTertunda;
        int winsAwalP10;

        HoldButton[] tombolSentuh;
        Vector2[] posisiAsli;

        GameObject petunjukPembuka, popupCerita;
        Text teksPetunjukPembuka;
        readonly Text[] teksNyaman = new Text[7];
        Text teksRingkasanP10, teksPerfP10, tombolHapusData;
        bool konfirmasiHapusData;

        void SiapkanPengembangan10()
        {
            MRKenyamanan.Muat();
            MREditorStiker.Muat();
            MRTelemetriBalancing.Siapkan(Application.persistentDataPath, GameSave.Data.coins);
            GameSave.SetelahSimpan = MRTelemetriBalancing.AmatiSaldo;

            pemantau = gameObject.AddComponent<MRPemantauPerforma>();
            pemantau.Skenario = SkenarioPerforma;

            BangunLayarKenyamanan();
            BangunLayarStiker();
            BangunPembukaKarier();
            TerapkanKenyamanan();
            if (tiraiStreaming != null) tiraiStreaming.transform.SetAsLastSibling();
        }

        // dipanggil di akhir Show()
        void P10SetelahShow(Screen s)
        {
            if (popupCerita != null) popupCerita.SetActive(false);
            if (petunjukPembuka != null) SegarkanPembuka(s);
            if (s == Screen.Kenyamanan) { konfirmasiHapusData = false; SegarkanKenyamanan(); }
            if (s == Screen.Stiker) BukaStiker();
            if (tombolStiker != null) tombolStiker.SetActive(MREditorStiker.Terbuka);
            if (s == Screen.Hasil) CatatHasilP10();
        }

        // ================= Sesi (G2 + G5) =================
        // dipanggil di akhir StartRace
        void SiapkanSesiP10()
        {
            setirP10 = 0f;
            MRTelemetriBalancing.BatalEvent();
            if (MRGerbangB.SedangJelajah) { MRPembukaKarier.Tandai(MRPembukaKarier.BitJelajah); return; }
            if (autoplay) return;
            string mode = rematchAktif ? "rematch" : kelasAktif != null ? "kelas" : duelAktif ? "duel"
                : tantangan == MRJenisTantangan.Sprint ? "sprint" : tantangan == MRJenisTantangan.TimeTrial ? "timetrial" : "balap";
            MulaiEventP10(mode + ":" + Mathf.Clamp(builtArena, 0, 99));
        }

        void MulaiEventP10(string id)
        {
            winsAwalP10 = GameSave.Data.wins;
            MRTelemetriBalancing.MulaiEvent(id, GameSave.Data.coins);
        }

        void CatatHasilP10()
        {
            // pembuka karier: balap cepat selesai (finis posisi berapa pun)
            if (jenisHasil == JenisHasil.Balap) MRPembukaKarier.Tandai(MRPembukaKarier.BitBalap);

            bool kejaran = jenisHasil == JenisHasil.Kejaran;
            bool menang = kejaran ? p10Lolos
                : jenisHasil == JenisHasil.Duel ? duelMenang
                : GameSave.Data.wins > winsAwalP10;
            float detik = kejaran ? kontrak.DurasiDikejar : raceTime;
            int posisi = jenisHasil == JenisHasil.Balap ? PlayerPosition() : 0;
            MRTelemetriBalancing.SelesaiEvent(menang, detik, posisi, GameSave.Data.coins);
        }

        // ================= Kontrol (G4) =================
        CarInput TerapkanKenyamananInput(CarInput input)
        {
            var k = MRKenyamanan.Data;
            input.Throttle = Mathf.Max(input.Throttle, MRKenyamanan.Gas(btnGas.Held, input.Brake > 0.1f, k.autoGas));
            setirP10 = MRKenyamanan.Setir(setirP10, input.Steer, k.sensitivitas, Time.deltaTime);
            input.Steer = setirP10;
            return input;
        }

        void TerapkanKenyamanan()
        {
            var k = MRKenyamanan.Data;
            if (tombolSentuh == null)
            {
                tombolSentuh = new[] { btnLeft, btnRight, btnBrake, btnGas, btnNitro };
                posisiAsli = new Vector2[tombolSentuh.Length];
                for (int i = 0; i < tombolSentuh.Length; i++)
                    posisiAsli[i] = ((RectTransform)tombolSentuh[i].transform).anchoredPosition;
            }
            Canvas.ForceUpdateCanvases();
            float tinggiKanvas = ((RectTransform)canvas.transform).rect.height;
            float skala = MRKenyamanan.SkalaMuat(k.skalaTombol, k.posisiTombol, tinggiKanvas > 1f ? tinggiKanvas : 900f, out float tambah);
            for (int i = 0; i < tombolSentuh.Length; i++)
            {
                var rt = (RectTransform)tombolSentuh[i].transform;
                rt.anchoredPosition = posisiAsli[i] * MRKenyamanan.FaktorJarak(skala) + new Vector2(0f, tambah);
                tombolSentuh[i].AturSkala(skala);
            }
            MRRaceCamera.PengaliGerak = MRKenyamanan.PengaliGerak(k.kurangiShake);
        }

        // jeda / aplikasi ke latar belakang: jangan ada tombol yang tersangkut tertahan
        void LepasSemuaTombol()
        {
            if (tombolSentuh != null) foreach (var b in tombolSentuh) b.Lepas();
            setirP10 = 0f;
        }

        // latar belakang saat transisi distrik: jeda setelah transisi selesai
        void CekJedaTertunda()
        {
            if (!jedaTertunda || streaming.Sibuk) return;
            jedaTertunda = false;
            if (screen == Screen.Balap && !paused) PauseRace();
        }

        // ================= Performa (G3) =================
        string SkenarioPerforma()
        {
            if (screen != Screen.Balap || paused || phase != RacePhase.Racing) return null;
            return MRUkurPerforma.Skenario(Mathf.Clamp(builtArena, 0, 4), MRGerbangB.SedangJelajah,
                GameSave.Data.distrikTerakhir, MRGerbangC.Heat, traffic != null ? traffic.JumlahAktif : 0,
                hujan != null && hujan.gameObject.activeSelf,
                ghostRig != null && ghostRig.gameObject.activeSelf);
        }

        // ================= Layar Kenyamanan & Performa =================
        void BangunLayarKenyamanan()
        {
            TombolP9(panels[Screen.Pengaturan].transform, "KENYAMANAN ›", 0.04f, 0.26f, 0.80f, 34, () => Show(Screen.Kenyamanan));

            var p = Panel(Screen.Kenyamanan).transform;
            Img(p, "Bg", Vector2.zero, Vector2.one, NolP9, NolP9, new Color(0.02f, 0.035f, 0.07f, 0.98f));
            Header(p, "KENYAMANAN & PERFORMA", () => Show(Screen.Pengaturan));

            System.Action<MRPengaturanKenyamanan>[] aksi =
            {
                k => k.skalaTombol = k.skalaTombol >= MRKenyamanan.Konfig.skalaTombolMaks - 0.01f ? MRKenyamanan.Konfig.skalaTombolMin : k.skalaTombol + 0.1f,
                k => k.posisiTombol = (k.posisiTombol + 1) % MRKenyamanan.NamaPosisi.Length,
                k => k.sensitivitas = k.sensitivitas >= MRKenyamanan.SensMaks - 0.01f ? MRKenyamanan.SensMin : k.sensitivitas + 0.1f,
                k => k.autoGas = !k.autoGas,
                k => k.haptic = !k.haptic,
                k => k.kurangiShake = !k.kurangiShake,
                k => k.ukurPerforma = !k.ukurPerforma,
            };
            for (int i = 0; i < teksNyaman.Length; i++)
            {
                var a = aksi[i];
                teksNyaman[i] = TombolP9(p, "Nyaman" + i, 0.04f, 0.46f, 0.78f - i * 0.11f, 34, () =>
                {
                    if (!MRKenyamanan.Ubah(a)) return;
                    TerapkanKenyamanan(); SegarkanKenyamanan();
                }, false, 27);
            }

            teksRingkasanP10 = Txt(p, "", 23, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.52f, 0.45f), new Vector2(0.97f, 0.83f), Vector2.zero, Vector2.zero, italic: false);
            teksRingkasanP10.horizontalOverflow = HorizontalWrapMode.Wrap;
            teksPerfP10 = Txt(p, "", 23, new Color(0.75f, 0.9f, 1f), TextAnchor.UpperLeft,
                new Vector2(0.52f, 0.17f), new Vector2(0.97f, 0.43f), Vector2.zero, Vector2.zero, italic: false);
            teksPerfP10.horizontalOverflow = HorizontalWrapMode.Wrap;

            TombolP9(p, "EKSPOR RINGKASAN", 0.52f, 0.74f, 0.09f, 34, () =>
            {
                string f = MRTelemetriBalancing.Ekspor();
                if (f != null) GUIUtility.systemCopyBuffer = MRTelemetriBalancing.Ringkasan();
                teksPerfP10.text = f != null ? "Tersalin ke papan klip dan disimpan:\n" + f : "Ekspor gagal.";
            }, false, 24);
            tombolHapusData = TombolP9(p, "HAPUS DATA", 0.76f, 0.97f, 0.09f, 34, () =>
            {
                if (konfirmasiHapusData) MRTelemetriBalancing.Hapus();
                konfirmasiHapusData = !konfirmasiHapusData;
                SegarkanKenyamanan();
            }, false, 24);
        }

        void SegarkanKenyamanan()
        {
            var k = MRKenyamanan.Data;
            string H(bool b) => b ? "HIDUP" : "MATI";
            teksNyaman[0].text = $"UKURAN TOMBOL: {Mathf.RoundToInt(k.skalaTombol * 100)}%";
            teksNyaman[1].text = "POSISI TOMBOL: " + MRKenyamanan.NamaPosisi[k.posisiTombol].ToUpper();
            teksNyaman[2].text = $"SENSITIVITAS SETIR: {Mathf.RoundToInt(k.sensitivitas * 100)}%";
            teksNyaman[3].text = "AUTO-GAS: " + H(k.autoGas);
            teksNyaman[4].text = "GETAR (benturan & nitro): " + H(k.haptic);
            teksNyaman[5].text = "KURANGI GUNCANGAN & BLUR: " + H(k.kurangiShake);
            teksNyaman[6].text = "UKUR PERFORMA: " + H(k.ukurPerforma);
            tombolHapusData.text = konfirmasiHapusData ? "YAKIN HAPUS?" : "HAPUS DATA";
            teksRingkasanP10.text = MRTelemetriBalancing.Ringkasan();

            var s = pemantau.Terakhir;
            string perf = "PERFORMA (target 30 FPS)\n";
            if (s == null) perf += k.ukurPerforma ? "Balapan dulu minimal 7 detik." : "Hidupkan UKUR PERFORMA lalu balapan.";
            else
            {
                perf += $"{s.skenario}\n{s.fps:0} FPS (1% rendah {s.fps1:0}) • terburuk {s.msMaks:0} ms\nMemori {s.memMB:0} MB";
                if (s.suhuBateraiC > 0f) perf += $" • baterai {s.suhuBateraiC:0.#}°C";
                int saran = MRUkurPerforma.SaranPreset(s.fps, s.fps1, s.preset);
                if (saran != s.preset) perf += "\nSaran preset: " + MRUkurPerforma.NamaPreset[saran];
                if (MRRustP10Ffi.LayakDikaji(pemantau.SampelTerberat, pemantau.FpsTerberat))
                    perf += "\nSkenario terberat di bawah target: profil CPU/GPU dulu.";
            }
            teksPerfP10.text = perf + "\n" + MRKeputusanLayanan.Status;
        }

        // ================= Pembuka karier (G5) =================
        void BangunPembukaKarier()
        {
            var menu = panels[Screen.Menu].transform;
            var kotak = Img(menu, "PetunjukPembuka", new Vector2(0.66f, 0.56f), new Vector2(0.97f, 0.84f), NolP9, NolP9,
                new Color(0.01f, 0.03f, 0.08f, 0.85f));
            petunjukPembuka = kotak.gameObject;
            teksPetunjukPembuka = Txt(kotak.transform, "", 26, Color.white, TextAnchor.UpperCenter,
                new Vector2(0f, 0.28f), Vector2.one, NolP9, new Vector2(0f, -14f), italic: false);
            TombolP9(kotak.transform, "LEWATI TUTORIAL", 0.15f, 0.85f, 0.14f, 24, () =>
            {
                if (MRPembukaKarier.Lewati()) SegarkanPembuka(Screen.Menu);
            }, false, 22);

            var bg = Img(canvas.transform, "PopupCerita", Vector2.zero, Vector2.one, NolP9, NolP9, new Color(0.005f, 0.01f, 0.025f, 0.96f));
            popupCerita = bg.gameObject;
            Txt(bg.transform, MRPembukaKarier.JudulCutscene, 72, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.78f), new Vector2(0.9f, 0.78f), new Vector2(0, -50), new Vector2(0, 50));
            Txt(bg.transform, MRPembukaKarier.Cerita, 34, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.52f), new Vector2(0.92f, 0.52f), new Vector2(0, -150), new Vector2(0, 150), italic: false);
            TombolP9(bg.transform, "MULAI", 0.35f, 0.65f, 0.24f, 48, () =>
            {
                MRPembukaKarier.Tandai(MRPembukaKarier.BitCerita);
                popupCerita.SetActive(false);
            }, true, 40);
            TombolP9(bg.transform, "LEWATI TUTORIAL", 0.40f, 0.60f, 0.11f, 32, () =>
            {
                MRPembukaKarier.Lewati();
                SegarkanPembuka(Screen.Menu);
            }, false, 24);
            popupCerita.SetActive(false);
        }

        void SegarkanPembuka(Screen s)
        {
            bool berjalan = MRPembukaKarier.SedangBerjalan;
            petunjukPembuka.SetActive(berjalan);
            teksPetunjukPembuka.text = MRPembukaKarier.Petunjuk();
            var blacklist = panels[Screen.Menu].transform.Find("Btn_BLACKLIST");
            if (blacklist != null) blacklist.gameObject.SetActive(!MRPembukaKarier.BlacklistTerkunci);
            bool cerita = s == Screen.Menu && MRPembukaKarier.CeritaPerlu;
            popupCerita.SetActive(cerita);
            if (cerita) popupCerita.transform.SetAsLastSibling();
        }
    }
}
