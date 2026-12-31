// =============================================================================
//  Pengembangan 9: layar ENDGAME (muncul setelah Raja #1, §8 bertahap),
//  layar FITUR LANJUTAN di Pengaturan, dan popup impound (F8).
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        GameObject tombolEndgame, popupImpound;
        readonly GameObject[] tabEndgame = new GameObject[3];
        readonly Text[] teksRematch = new Text[15];
        Text[] teksKelas, teksSulit;
        Text pesanEndgame, teksImpound, teksCuacaMode, teksGhostMode, teksPenaltiMode, teksStatusP9;

        static readonly Vector2 NolP9 = Vector2.zero;

        Text TombolP9(Transform p, string nama, float x0, float x1, float y, float tinggi, System.Action aksi, bool utama = false, int ukuran = 26)
        {
            var b = Btn(p, nama, new Vector2(x0, y), new Vector2(x1, y), new Vector2(0, -tinggi), new Vector2(0, tinggi), aksi, utama, ukuran);
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = NolP9;
            return t;
        }

        void BangunMenuP9()
        {
            var menu = panels[Screen.Menu].transform;
            tombolEndgame = TombolP9(menu, "ENDGAME", 0.70f, 0.96f, 0.475f, 44, () => Show(Screen.Endgame), true, 36)
                .transform.parent.gameObject;
            TombolP9(panels[Screen.Pengaturan].transform, "FITUR LANJUTAN ›", 0.74f, 0.96f, 0.80f, 34, () => Show(Screen.Lanjutan));
            BangunLayarEndgame();
            BangunLayarLanjutan();
            BangunPopupImpound();
        }

        // dipanggil di akhir Show()
        void P9SetelahShow(Screen s)
        {
            if (tombolEndgame != null) tombolEndgame.SetActive(MREndgame.EndgameTerbuka());
            if (popupImpound != null) popupImpound.SetActive(false);
            if (s != Screen.Balap) MatikanHujan();
            if (s == Screen.Endgame) TabEndgame(0);
            if (s == Screen.Lanjutan) SegarkanLanjutan();
        }

        // ================= ENDGAME =================
        void BangunLayarEndgame()
        {
            var p = Panel(Screen.Endgame).transform;
            Img(p, "Bg", Vector2.zero, Vector2.one, NolP9, NolP9, new Color(0.012f, 0.022f, 0.045f, 0.98f));
            Header(p, "ENDGAME", () => Show(Screen.Menu));
            TombolP9(p, "REMATCH RAJA", 0.04f, 0.34f, 0.80f, 34, () => TabEndgame(0));
            TombolP9(p, "TANTANGAN KELAS", 0.35f, 0.65f, 0.80f, 34, () => TabEndgame(1));
            TombolP9(p, "KONTRAK SULIT", 0.66f, 0.96f, 0.80f, 34, () => TabEndgame(2));
            for (int i = 0; i < 3; i++)
                tabEndgame[i] = Rect(p, "Tab" + i, Vector2.zero, Vector2.one, NolP9, NolP9).gameObject;

            for (int i = 0; i < MRRajaPenuh.Jumlah; i++)
            {
                int rank = i + 1;
                float x = 0.04f + (i / 5) * 0.31f;
                teksRematch[i] = TombolP9(tabEndgame[0].transform, "Raja" + rank, x, x + 0.30f, 0.68f - (i % 5) * 0.118f, 45,
                    () => { if (MREndgame.RematchTerbuka(rank)) MulaiRematch(rank); else PesanEndgame($"Kalahkan Raja #{rank} di BLACKLIST dulu"); }, false, 24);
            }
            var kelas = MRTantanganKelas.Katalog.tantangan;
            teksKelas = new Text[kelas.Length];
            for (int i = 0; i < kelas.Length; i++)
            {
                var t = kelas[i];
                float x = i % 2 == 0 ? 0.04f : 0.51f;
                teksKelas[i] = TombolP9(tabEndgame[1].transform, "Kelas" + i, x, x + 0.45f, 0.66f - (i / 2) * 0.19f, 72, () => MulaiKelas(t));
            }
            var sulit = MREndgame.Data.kontrakSulit;
            teksSulit = new Text[sulit.Length];
            for (int i = 0; i < sulit.Length; i++)
            {
                var k = sulit[i];
                teksSulit[i] = TombolP9(tabEndgame[2].transform, "Sulit" + i, 0.15f, 0.85f, 0.65f - i * 0.18f, 66, () => MulaiSulit(k), false, 30);
            }
            pesanEndgame = Txt(p, "", 28, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.08f), new Vector2(0, -30), new Vector2(0, 30), italic: false);
        }

        void PesanEndgame(string s) { if (pesanEndgame != null) pesanEndgame.text = s; }

        void TabEndgame(int tab)
        {
            for (int i = 0; i < 3; i++) tabEndgame[i].SetActive(i == tab);
            var d = GameSave.Data;
            if (tab == 0)
            {
                PesanEndgame("Hadiah rematch di bawah duel pertama dan turun sampai batas minimum.");
                for (int i = 0; i < MRRajaPenuh.Jumlah; i++)
                {
                    var r = MRRajaPenuh.Untuk(i + 1);
                    teksRematch[i].text = MREndgame.RematchTerbuka(i + 1)
                        ? $"#{r.rank} {r.name}\n● {Koin(MREndgame.HadiahRematch(MREndgame.Data, r.rank, MREndgame.Menang(r.rank)))}  •  menang {MREndgame.Menang(r.rank)}x"
                        : $"#{r.rank}\nTERKUNCI";
                }
            }
            else if (tab == 1)
            {
                PesanEndgame("Balap solo lawan waktu. Mobil kelas yang kamu punya dipilih otomatis.");
                var kelas = MRTantanganKelas.Katalog.tantangan;
                for (int i = 0; i < kelas.Length; i++)
                {
                    var t = kelas[i];
                    int car = MRTantanganKelas.MobilSiap(t);
                    float rekor = car < 0 ? 0f : MRRekorPribadi.RekorArena(t.arena, "kelas", car);
                    bool selesai = System.Array.IndexOf(d.kelasSelesai, t.id) >= 0;
                    teksKelas[i].text = $"{(selesai ? "✔ " : "")}{t.nama}  •  {ArenaNames[Mathf.Clamp(t.arena, 0, 4)]}\n" +
                        $"{(car < 0 ? "Butuh: " + MRTantanganKelas.NamaMobil(t) : CarNames[car])}\n" +
                        $"rata-rata {t.targetKmh:0} km/j  •  ● {Koin(t.hadiahKoin)}" + (rekor > 0f ? $"  •  rekor {FormatTime(rekor)}" : "");
                }
            }
            else
            {
                PesanEndgame("Tertangkap tetap menambah strike impound. Bounty dan koin dihitung terpisah.");
                var sulit = MREndgame.Data.kontrakSulit;
                for (int i = 0; i < sulit.Length; i++)
                    teksSulit[i].text = $"{(System.Array.IndexOf(d.kontrakSulitSelesai, sulit[i].id) >= 0 ? "✔ " : "")}{sulit[i].nama}\n{MREndgame.Syarat(sulit[i])}";
            }
        }

        // ================= Fitur lanjutan (Pengaturan) =================
        void BangunLayarLanjutan()
        {
            var p = Panel(Screen.Lanjutan).transform;
            Img(p, "Bg", Vector2.zero, Vector2.one, NolP9, NolP9, new Color(0.02f, 0.035f, 0.07f, 0.98f));
            Header(p, "FITUR LANJUTAN", () => Show(Screen.Pengaturan));
            teksCuacaMode = TombolP9(p, "Cuaca", 0.25f, 0.75f, 0.74f, 40, () =>
            {
                GameSave.Data.modeCuaca = (GameSave.Data.modeCuaca + 1) % (MRSaveV5.ModeCuacaMaks + 1);
                GameSave.Store(); SegarkanLanjutan();
            }, false, 30);
            teksGhostMode = TombolP9(p, "Ghost", 0.25f, 0.75f, 0.62f, 40, () =>
            {
                GameSave.Data.ghostAktif = !GameSave.Data.ghostAktif;
                GameSave.Store(); SegarkanLanjutan();
            }, false, 30);
            teksPenaltiMode = TombolP9(p, "Penalti", 0.25f, 0.75f, 0.50f, 40, () =>
            {
                GameSave.Data.opsiPenaltiDamage = !GameSave.Data.opsiPenaltiDamage;
                GameSave.Store(); SegarkanLanjutan();
            }, false, 30);
            teksStatusP9 = Txt(p, "", 26, Color.white, TextAnchor.UpperCenter,
                new Vector2(0.08f, 0.40f), new Vector2(0.92f, 0.40f), new Vector2(0, -260), new Vector2(0, 0), italic: false);
        }

        void SegarkanLanjutan()
        {
            var d = GameSave.Data;
            teksCuacaMode.text = "CUACA (Kota Neon): " + MRCuacaDinamis.NamaMode[d.modeCuaca].ToUpper();
            teksGhostMode.text = "GHOST REKOR (Kota Neon): " + (d.ghostAktif ? "HIDUP" : "MATI");
            teksPenaltiMode.text = "PENALTI PERFORMA DAMAGE: " + (d.opsiPenaltiDamage ? "HIDUP (maks 8%)" : "MATI");
            string s = "HEAT TERSIMPAN PER MOBIL\n";
            for (int i = 0, n = 0; i < CarNames.Length; i++)
                {
                    if (i != d.carIndex && d.heatPerCar[i] <= 0f && !d.mobilDitahan[i] && d.impoundStrike[i] <= 0) continue;
                    s += $"{CarNames[i]} {d.heatPerCar[i]:0.0}" + (d.mobilDitahan[i] ? " (DITAHAN)" : d.impoundStrike[i] > 0 ? $" (strike {d.impoundStrike[i]})" : "")
                        + (n++ % 3 == 2 ? "\n" : "     ");
                }
            s += "\nLolos Heat 2-3 menaikkan heat. Ganti warna cat sekali setelah lolos menurunkannya.\n" +
                 "Cloud save & multiplayer: baru rancangan, belum ada layanan.";
            teksStatusP9.text = s;
        }

        // ================= Impound =================
        void BangunPopupImpound()
        {
            var bg = Img(canvas.transform, "PopupImpound", Vector2.zero, Vector2.one, NolP9, NolP9, new Color(0f, 0f, 0f, 0.92f));
            popupImpound = bg.gameObject;
            var p = bg.transform;
            teksImpound = Txt(p, "", 34, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.66f), new Vector2(0.9f, 0.66f), new Vector2(0, -150), new Vector2(0, 150), italic: false);
            TombolP9(p, "TEBUS SEKARANG", 0.3f, 0.7f, 0.40f, 44, () =>
            {
                bool ok = MRHeatPerMobil.Tebus(GameSave.Data.carIndex, out var pesan);
                teksImpound.text = pesan;
                if (ok) { RefreshCoins(); popupImpound.SetActive(false); }
            }, true, 32);
            TombolP9(p, "PAKAI MOBIL LAIN", 0.3f, 0.7f, 0.28f, 44, () =>
            {
                int lain = MRHeatPerMobil.MobilLain(GameSave.Data.carIndex);
                if (lain < 0) return;
                PilihMobilDiam(lain);
                popupImpound.SetActive(false);
                BangunUlangShowroom();
                RefreshCarLabels();
                Show(screen);
            }, false, 32);
            TombolP9(p, "TUTUP", 0.4f, 0.6f, 0.16f, 34, () => popupImpound.SetActive(false));
            popupImpound.SetActive(false);
        }

        // true = mobil aktif ditahan; tampilkan pilihan pemulihan, jangan mulai apa pun
        bool TolakMobilDitahan()
        {
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            if (!MRHeatPerMobil.Ditahan(car)) return false;
            int lain = MRHeatPerMobil.MobilLain(car);
            teksImpound.text = $"{CarNames[car]} DITAHAN POLISI\n\nTebus {Koin(MRHeatPerMobil.BiayaTebus(MRHeatPerMobil.Data, GameSave.Data.coins))} koin, " +
                $"atau pakai mobil lain.\nDilepas gratis setelah {GameSave.Data.tahanSisa[car]} sesi balap dengan mobil lain." +
                (lain >= 0 ? $"\nMobil siap: {CarNames[lain]}" : "");
            popupImpound.SetActive(true);
            popupImpound.transform.SetAsLastSibling();
            return true;
        }
    }
}
