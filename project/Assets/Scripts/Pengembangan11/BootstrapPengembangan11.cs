// =============================================================================
//  Pengembangan 11 (H12): TOKO BENGKEL (Jelajah: beli -> inventaris) dan
//  GARASI PRIBADI (pasang/lepas, tampilan, tuning + preset, stiker).
//  Satu sistem baris tombol besar (multitouch), mengikuti gaya layar modif.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        const int BarisP11 = 11, TombolPerBaris = 3;
        enum TabPribadi { Part, Tuning }   // TAMPILAN/STIKER dihapus: modif body hilang

        class BarisUi
        {
            public GameObject go;
            public Text label;
            public readonly Text[] tombol = new Text[TombolPerBaris];
            public readonly Action[] aksi = new Action[TombolPerBaris];
        }

        class LayarP11
        {
            public readonly BarisUi[] baris = new BarisUi[BarisP11];
            public Text stat, pesan, mobil;
        }

        LayarP11 layarToko, layarPribadi;
        GameObject tombolTokoP11;
        TabPribadi tabPribadi;
        int kategoriP11, halamanP11;
        string konfirmasiP11 = "";
        Screen asalPribadi = Screen.Menu;
        enum KonteksP11 { Semua, Performa, Tampilan }
        KonteksP11 konteksP11;
        readonly GameObject[] tabP11 = new GameObject[2];
        static bool KategoriBoleh(string k, KonteksP11 konteks)
        {
            if (MRBodi.KategoriBodi(k)) return false;
            bool tampilan = k == "velg" || k == "neon" || k == "knalpot" || k == "kacaFilm";
            return konteks == KonteksP11.Semua || tampilan == (konteks == KonteksP11.Tampilan);
        }

        void SiapkanPengembangan11()
        {
            MRKatalogPart.Muat();
            MRGarasiPribadi.PemainDiBengkel = () => DiBengkel && MRGerbangC.BolehMasukBengkel();

            layarToko = BangunLayarP11(Screen.Toko, "TOKO UPGRADE", () => Show(Screen.Garasi));
            layarPribadi = BangunLayarP11(Screen.Pribadi, "GARASI PRIBADI", () => Show(DiBengkel ? Screen.Garasi : asalPribadi));
            string[] tab = { "UPGRADE", "TUNING" };
            for (int i = 0; i < tab.Length; i++)
            {
                int idx = i;
                float x = 0.515f + i * 0.24f;
                tabP11[i] = TombolP9(panels[Screen.Pribadi].transform, tab[i], x, x + 0.23f, 0.818f, 26, () =>
                {
                    tabPribadi = (TabPribadi)idx;
                    halamanP11 = 0;
                    BatalPreviewP11();
                    SegarkanP11("");
                }, false, 22).transform.parent.gameObject;
            }

            if (tiraiStreaming != null) tiraiStreaming.transform.SetAsLastSibling();
        }

        LayarP11 BangunLayarP11(Screen s, string judul, Action kembali)
        {
            var u = new LayarP11();
            var p = Panel(s).transform;
            Img(p, "Sisi", new Vector2(0.50f, 0f), Vector2.one, Vector2.zero, new Vector2(0, -119), new Color(0.012f, 0.022f, 0.045f, 0.92f));
            Header(p, judul, () => { BatalPreviewP11(); kembali(); });
            for (int i = 0; i < BarisP11; i++)
            {
                var b = u.baris[i] = new BarisUi();
                float y = 0.745f - i * 0.066f;
                var rt = Rect(p, "BarisP11_" + i, new Vector2(0.515f, y), new Vector2(0.985f, y), new Vector2(0, -27), new Vector2(0, 27));
                b.go = rt.gameObject;
                b.label = Txt(rt, "", 22, Color.white, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0.56f, 1f), Vector2.zero, Vector2.zero, italic: false);
                b.label.resizeTextForBestFit = true; b.label.resizeTextMinSize = 13; b.label.resizeTextMaxSize = 22;
                b.label.horizontalOverflow = HorizontalWrapMode.Wrap; b.label.verticalOverflow = VerticalWrapMode.Truncate;
                for (int j = 0; j < TombolPerBaris; j++)
                {
                    int kolom = j;
                    float x = 0.57f + j * 0.145f;
                    var btn = Btn(rt, "P11_" + j, new Vector2(x, 0.04f), new Vector2(x + 0.135f, 0.96f), Vector2.zero, Vector2.zero,
                        () => b.aksi[kolom]?.Invoke(), false, 20);
                    var t = btn.GetComponentInChildren<Text>();
                    t.alignment = TextAnchor.MiddleCenter;
                    t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
                    b.tombol[j] = t;
                }
            }
            u.stat = Txt(p, "", 24, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.025f, 0.84f), new Vector2(0.48f, 0.84f), new Vector2(0, -200), Vector2.zero, italic: false);
            u.pesan = Txt(p, "", 23, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.515f, 0.035f), new Vector2(0.985f, 0.035f), new Vector2(0, -26), new Vector2(0, 26), italic: false);
            u.mobil = Txt(p, "", 30, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.11f, 0.08f), new Vector2(0.39f, 0.08f), new Vector2(0, -40), new Vector2(0, 40));
            TombolP9(p, "‹", 0.03f, 0.10f, 0.08f, 34, () => GantiMobilP11(-1), false, 34);
            TombolP9(p, "›", 0.40f, 0.47f, 0.08f, 34, () => GantiMobilP11(1), false, 34);
            return u;
        }

        void BukaTokoBengkelP11()
        {
            if (!DiBengkel) return;
            halamanP11 = 0;
            Show(Screen.Toko);
        }

        void BukaGarasiPribadiP11()
        {
            konteksP11 = screen == Screen.Menu ? KonteksP11.Semua : KonteksP11.Performa;
            asalPribadi = screen == Screen.Menu ? Screen.Menu : Screen.Garasi;
            tabPribadi = TabPribadi.Part;
            halamanP11 = 0;
            SetPratinjau(-1);
            Show(Screen.Pribadi);
        }

        // dipanggil di akhir Show()
        void P11SetelahShow(Screen s)
        {
            if (tombolTokoP11 != null) tombolTokoP11.SetActive(DiBengkel);
            if (s != Screen.Toko && s != Screen.Pribadi) { MRPreviewPart.Batal(); return; }
            MRPreviewPart.Batal();
            BangunUlangShowroom();
            SegarkanP11(s == Screen.Toko ? "Upgrade performa saja. Beli sekali, pasang di GARASI PRIBADI." : "");
        }

        void GantiMobilP11(int arah)
        {
            int car = MobilModif;
            for (int i = 1; i < CarNames.Length; i++)
            {
                int c = ((car + arah * i) % CarNames.Length + CarNames.Length) % CarNames.Length;
                if (MRMuseumMobil.IsArsip(c) || !MREkonomi.SudahTerbuka(c)) continue;   // lewati fosil museum
                MRPreviewPart.Batal();
                PilihMobil(c);
                mobilKotor = true;
                SegarkanP11("");
                return;
            }
        }

        void BatalPreviewP11()
        {
            konfirmasiP11 = "";
            if (!MRPreviewPart.Aktif) return;
            MRPreviewPart.Batal();
            BangunUlangShowroom();
        }

        // setelah konfigurasi tersimpan berubah: rig balap, thumbnail, showroom ikut
        void SetelahUbahP11(string pesan)
        {
            mobilKotor = true;
            thumbs.Invalidate();
            BangunUlangShowroom();
            RefreshCoins();
            SegarkanP11(pesan);
        }

        void IsiBaris(LayarP11 u, int i, string label, params (string nama, Action aksi)[] tombol)
        {
            if (i >= BarisP11) return;
            var b = u.baris[i];
            b.go.SetActive(true);
            b.label.text = label;
            for (int j = 0; j < TombolPerBaris; j++)
            {
                // tombol dirapatkan ke kanan
                int k = j - (TombolPerBaris - tombol.Length);
                bool ada = k >= 0;
                b.tombol[j].transform.parent.gameObject.SetActive(ada);
                b.aksi[j] = ada ? tombol[k].aksi : null;
                if (ada) b.tombol[j].text = tombol[k].nama;
            }
        }

        void SegarkanP11(string pesan)
        {
            if (screen != Screen.Toko && screen != Screen.Pribadi) return;
            bool toko = screen == Screen.Toko;
            var u = toko ? layarToko : layarPribadi;
            if (toko) konteksP11 = KonteksP11.Semua;
            for (int i = 0; i < tabP11.Length; i++)
                if (tabP11[i] != null) tabP11[i].SetActive(konteksP11 != KonteksP11.Tampilan || i == 0);
            if (!KategoriBoleh(MRKatalogPart.Kategori[kategoriP11], konteksP11))
                kategoriP11 = Array.FindIndex(MRKatalogPart.Kategori, x => KategoriBoleh(x, konteksP11));
            foreach (var b in u.baris) b.go.SetActive(false);
            int car = MobilModif;
            u.mobil.text = CarNames[car] + "\n● " + GameSave.Data.coins.ToString("N0") + " koin";
            if (pesan != null) u.pesan.text = pesan;
            u.stat.text = TeksStatP11(car);

            if (toko || tabPribadi == TabPribadi.Part) IsiPartP11(u, car, toko);
            else IsiTuningP11(u, car);
        }

        string TeksStatP11(int car)
        {
            var a = MRStatModif.Hitung(car).Urut;
            int[] b = null;
            if (MRPreviewPart.Aktif)
            {
                var k = MRGarasiPribadi.Konfig(car).Salin();
                var p = MRPreviewPart.Part;
                k.Isi(p.kategori, p.id, p.gaya);
                b = MRStatModif.Hitung(car, k).Urut;
            }
            var t = "";
            for (int i = 0; i < a.Length; i++)
            {
                t += MRStatModif.Nama[i] + "   " + a[i];
                if (b != null && b[i] != a[i])
                    t += $"  →  <color={(b[i] > a[i] ? "#6CFF8A" : "#FF7A6C")}>{b[i]} ({b[i] - a[i]:+#;-#})</color>";
                t += "\n";
            }
            return t;
        }

        // ---------------- PART (toko & garasi) ----------------
        void IsiPartP11(LayarP11 u, int car, bool toko)
        {
            var kategori = MRKatalogPart.Kategori[kategoriP11];
            int n = MRKatalogPart.Kategori.Length;
            Action<int> ganti = arah =>
            {
                do kategoriP11 = (kategoriP11 + arah + n) % n;
                while (!KategoriBoleh(MRKatalogPart.Kategori[kategoriP11], konteksP11));
                halamanP11 = 0;
                BatalPreviewP11();
                SegarkanP11("");
            };
            IsiBaris(u, 0, "Kategori: " + MRKatalogPart.NamaKategori[kategoriP11], ("‹", () => ganti(-1)), ("›", () => ganti(1)));

            var pasang = MRKatalogPart.Cari(MRGarasiPribadi.Konfig(car).Slot(kategori));
            if (pasang == null) IsiBaris(u, 1, "Terpasang: stok");
            else if (toko) IsiBaris(u, 1, "Terpasang: " + pasang.nama);
            else IsiBaris(u, 1, "Terpasang: " + pasang.nama, ("LEPAS", () =>
            {
                bool ok = MRGarasiPribadi.Lepas(car, kategori);
                SetelahUbahP11(ok ? "Dilepas. Part tetap di garasi pribadi." : "Gagal menyimpan.");
            }));

            if (MRPreviewPart.Aktif) { IsiPreviewP11(u, toko); return; }

            string key = CarModelKeys[car];
            var daftar = toko
                ? new List<MRPartModif>(Array.FindAll(MRKatalogPart.Katalog.part, x => x.kategori == kategori && MRKatalogPart.Didukung(x, key)))
                : MRGarasiPribadi.UntukMobil(car, kategori);
            if (daftar.Count == 0)
            {
                IsiBaris(u, 2, toko ? "Tidak ada part untuk mobil ini." : "Belum punya. Beli di BENGKEL (Jelajah).");
                return;
            }
            const int PerHal = 6;
            int halaman = (daftar.Count + PerHal - 1) / PerHal;
            halamanP11 %= halaman;
            for (int i = 0; i < PerHal && halamanP11 * PerHal + i < daftar.Count; i++)
            {
                var p = daftar[halamanP11 * PerHal + i];
                bool punya = MRGarasiPribadi.Dimiliki(p.id);
                string ket = p == pasang ? "  ✓ terpasang" : toko && punya ? "  • sudah di garasi" : toko ? $"  • {p.hargaKoin:N0} koin" : "";
                IsiBaris(u, 2 + i, p.nama + ket, ("LIHAT", () =>
                {
                    MRPreviewPart.Mulai(car, p);
                    konfirmasiP11 = "";
                    BangunUlangShowroom();
                    SegarkanP11("Pratinjau: koin belum dipotong.");
                }));
            }
            if (halaman > 1) IsiBaris(u, 8, $"Halaman {halamanP11 + 1}/{halaman}", ("›", () => { halamanP11++; SegarkanP11(""); }));
        }

        void IsiPreviewP11(LayarP11 u, bool toko)
        {
            var p = MRPreviewPart.Part;
            bool punya = MRGarasiPribadi.Dimiliki(p.id);
            IsiBaris(u, 2, p.nama);
            IsiBaris(u, 3, MRStatModif.TeksDelta(MRStatModif.DeltaPasang(MobilModif, p)));
            IsiBaris(u, 4, MRProgresPart.TeksSyarat(p));
            if (toko && punya) IsiBaris(u, 6, "Sudah di garasi pribadi.");
            else
            {
                string nama = punya ? "PASANG" : konfirmasiP11 == p.id ? "YAKIN?" : "BELI";
                IsiBaris(u, 6, punya ? "Milikmu" : $"Harga {p.hargaKoin:N0} koin", (nama, () =>
                {
                    if (!punya && konfirmasiP11 != p.id) { konfirmasiP11 = p.id; SegarkanP11("Tekan YAKIN? untuk membayar."); return; }
                    konfirmasiP11 = "";
                    bool ok = MRPreviewPart.KonfirmasiBeli(out var psn);
                    if (ok) SetelahUbahP11(psn);
                    else SegarkanP11(psn);
                }));
            }
            IsiBaris(u, 7, "", ("BATAL", () => { BatalPreviewP11(); SegarkanP11(""); }));
        }

        // ---------------- TUNING + PRESET ----------------
        void IsiTuningP11(LayarP11 u, int car)
        {
            string[] label = { "Transmisi (akselerasi ↔ top speed)", "Suspensi (grip ↔ drift)", "Rem (seimbang ↔ agresif)", "Nitro (awet ↔ kuat)" };
            for (int i = 0; i < 4; i++)
            {
                string s = MRTuningPemain.NamaSlider[i];
                float v = MRTuningPemain.Slider(car, s);
                Action<float> geser = d =>
                {
                    MRTuningPemain.AturSlider(car, s, v + d);
                    SegarkanP11("Tuning tersimpan.");
                };
                IsiBaris(u, i, $"{label[i]}: {v * 100f:+0;-0;0}", ("−", () => geser(-0.25f)), ("+", () => geser(0.25f)));
            }
            IsiBaris(u, 4, "Semua slider ke 0, part tidak dilepas", ("AWAL", () => { MRTuningPemain.SetelanAwal(car); SegarkanP11("Setelan Awal."); }));
            for (int i = 0; i < MRTuningPemain.NamaPreset.Length; i++)
            {
                int slot = i;
                bool ada = !string.IsNullOrEmpty(MRTuningPemain.Tersimpan(car, i).nama);
                IsiBaris(u, 6 + i, MRTuningPemain.NamaPreset[i] + (ada ? " (simpananmu)" : " (bawaan)"),
                    ("PAKAI", () =>
                    {
                        MRTuningPemain.MuatPreset(car, slot, out var p);
                        SetelahUbahP11(p);
                    }),
                    ("SIMPAN", () =>
                    {
                        MRTuningPemain.SimpanPreset(car, slot, out var p);
                        SegarkanP11(p);
                    }));
            }
        }

    }
}
