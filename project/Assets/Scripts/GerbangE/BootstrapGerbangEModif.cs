// =============================================================================
//  Gerbang E (E6/E7/E8/E10 UI) + E9 ekspor/impor save.
//  Layar MODIF dibuka dari Garasi (menu maupun bengkel).
// =============================================================================
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        enum TabModif { Turbo, Tuning, Part, Cat, Bodi }
        const int BarisMaks = 7, PerHalaman = 6;

        class Baris { public GameObject go; public Text label, tombol; public Action aksi; }

        readonly Baris[] baris = new Baris[BarisMaks];
        TabModif tabModif;
        Text modifPesan, modifMobil;
        int halamanPart;
        MRPartVisualData partDipilih;
        bool bandingkanAsli;
        int konfirmasiTurbo = -1;

        void BuildModif()
        {
            Btn(panels[Screen.Garasi].transform, "TUNING & PART  ▶", new Vector2(0.64f, 0.075f), new Vector2(0.945f, 0.075f),
                new Vector2(0, -32), new Vector2(0, 32), () => { Show(Screen.Modif); }, true, 30);

            var p = Panel(Screen.Modif);
            Img(p.transform, "Sisi", new Vector2(0.50f, 0f), Vector2.one, Vector2.zero, new Vector2(0, -119), new Color(0.012f, 0.022f, 0.045f, 0.9f));
            Header(p.transform, "TUNING & PART", () => { AkhiriPratinjauPart(); Show(Screen.Garasi); });
            string[] nama = { "TURBO", "TUNING", "PART", "CAT+", "BODI" };
            for (int i = 0; i < nama.Length; i++)
            {
                int idx = i;
                float x = 0.515f + i * 0.095f;
                Btn(p.transform, nama[i], new Vector2(x, 0.815f), new Vector2(x + 0.088f, 0.815f),
                    new Vector2(0, -28), new Vector2(0, 28), () => BukaTab((TabModif)idx), false, 24);
            }
            for (int i = 0; i < BarisMaks; i++)
            {
                var b = baris[i] = new Baris();
                float y = 0.72f - i * 0.092f;
                var rt = Rect(p.transform, "Baris" + i, new Vector2(0.515f, y), new Vector2(0.985f, y), new Vector2(0, -38), new Vector2(0, 38));
                b.go = rt.gameObject;
                b.label = Txt(rt, "", 24, Color.white, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero, italic: false);
                var tombol = Btn(rt, "Aksi" + i, new Vector2(0.70f, 0.08f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero,
                    () => b.aksi?.Invoke(), false, 24);
                b.tombol = tombol.GetComponentInChildren<Text>();
            }
            modifPesan = Txt(p.transform, "", 26, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.515f, 0.055f), new Vector2(0.985f, 0.055f), new Vector2(0, -32), new Vector2(0, 32), italic: false);
            modifMobil = Txt(p.transform, "", 32, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.08f), new Vector2(0.47f, 0.08f), new Vector2(0, -60), new Vector2(0, 60));
        }

        int MobilModif => Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);

        void BukaTab(TabModif t)
        {
            // Pengembangan 11: part E8 lama digantikan sparepart di garasi pribadi
            if (t == TabModif.Part) { BukaGarasiPribadiP11(); return; }
            AkhiriPratinjauPart();
            tabModif = t;
            halamanPart = 0;
            konfirmasiTurbo = -1;
            modifPesan.text = "";
            RefreshModif();
        }

        void AkhiriPratinjauPart()
        {
            if (partDipilih == null && !bandingkanAsli) return;
            partDipilih = null; bandingkanAsli = false;
            BangunUlangShowroom();
        }

        void SetelahUbahVisual()
        {
            mobilKotor = true;
            thumbs.Invalidate();
            BangunUlangShowroom();
            RefreshCoins();
            RefreshModif();
        }

        // showroom menampilkan konfigurasi tersimpan, atau pratinjau part yang dipilih
        void TerapkanPartShowroom()
        {
            if (stage == null || stage.Rig == null) return;
            int car = MobilDilihat;
            var k = MRPartVisual.Konfig(car).Salin();
            if (partDipilih != null && !bandingkanAsli) k.Pasang(partDipilih.kategori, partDipilih.id);
            MRPartRig.Terapkan(stage.Rig, k);
            MRStikerRig.Terapkan(stage.Rig, car);
            var d = new MRDamageBodi();
            d.Muat(car);
            MRPartRig.Kerusakan(stage.Rig, d.Area);
            TerapkanDamageLanjut(stage.Rig, d.Area, car);
            MRModifRig.Terapkan(stage.Rig, MRPreviewPart.Konfig(car));
        }

        void Isi(int i, string label, string tombol, Action aksi)
        {
            var b = baris[i];
            b.go.SetActive(true);
            b.label.text = label;
            b.aksi = aksi;
            b.tombol.text = tombol ?? "";
            b.tombol.transform.parent.gameObject.SetActive(tombol != null);
        }

        static string Arah(float v, string kiri, string kanan) =>
            Mathf.Abs(v) < 0.01f ? "netral" : $"{Mathf.Abs(v) * 100f:0}% {(v < 0f ? kiri : kanan)}";

        void RefreshModif()
        {
            foreach (var b in baris) b.go.SetActive(false);
            int car = MobilModif;
            modifMobil.text = CarNames[car] + "\n● " + GameSave.Data.coins.ToString("N0") + " koin";
            switch (tabModif)
            {
                case TabModif.Turbo: TabTurbo(car); break;
                case TabModif.Tuning: TabTuning(car); break;
                case TabModif.Part: TabPart(car); break;
                case TabModif.Cat: TabCat(car); break;
                default: TabBodi(car); break;
            }
        }

        void TabTurbo(int car)
        {
            int lv = MRTuning.Turbo(car);
            var p = new CarPhysics { MaxSpeed = CarStats[car, 0], Accel = CarStats[car, 1] };
            MRUpgrade.Terapkan(p, car);
            Isi(0, $"Turbo/Transmisi: {MRUpgrade.NamaTingkat[lv]}", null, null);
            Isi(1, "Sekarang: " + MRTuning.Pratinjau(p.MaxSpeed, p.Accel, lv), null, null);
            if (lv >= 3) { Isi(2, "Sudah tingkat maksimum.", null, null); return; }
            int harga = MRTuning.HargaTurbo(car);
            Isi(2, $"Sesudah ({MRUpgrade.NamaTingkat[lv + 1]}): " + MRTuning.Pratinjau(p.MaxSpeed, p.Accel, lv + 1), null, null);
            Isi(3, $"Harga {harga:N0} koin", konfirmasiTurbo == car ? "YAKIN?" : "BELI", () =>
            {
                if (!DiBengkel) { modifPesan.text = "Beli turbo di BENGKEL mode Jelajah."; return; }
                if (konfirmasiTurbo != car) { konfirmasiTurbo = car; RefreshModif(); return; }
                konfirmasiTurbo = -1;
                MRTuning.CobaBeliTurbo(car, out string pesan);
                modifPesan.text = pesan;
                RefreshCoins(); RefreshModif();
            });
        }

        void TabTuning(int car)
        {
            var t = MRTuning.Untuk(car);
            Action<Action<MRTuningData>> ubah = f =>
            {
                var x = MRTuning.Untuk(car);
                f(x);
                modifPesan.text = MRTuning.Simpan(car, x) ? "Tuning tersimpan (gratis, batas ±10%)." : "Gagal menyimpan.";
                RefreshModif();
            };
            // tiap ketuk: -100 -> -50 -> 0 -> +50 -> +100 -> -100
            Func<float, float> geser = v => v >= 0.99f ? -1f : Mathf.Min(1f, v + 0.5f);
            Isi(0, "Grip ↔ Drift: " + Arah(t.gripVsDrift, "grip", "drift"), "UBAH", () => ubah(x => x.gripVsDrift = geser(x.gripVsDrift)));
            Isi(1, "Akselerasi ↔ Top speed: " + Arah(t.akselerasiVsTopSpeed, "akselerasi", "top speed"), "UBAH",
                () => ubah(x => x.akselerasiVsTopSpeed = geser(x.akselerasiVsTopSpeed)));
            Isi(2, "Nitro awet ↔ kuat: " + Arah(t.nitroKuatVsTahanLama, "awet", "kuat"), "UBAH",
                () => ubah(x => x.nitroKuatVsTahanLama = geser(x.nitroKuatVsTahanLama)));
            for (int i = 0; i < MRTuning.NamaPreset.Length; i++)
            {
                int idx = i;
                Isi(3 + i, "Preset " + MRTuning.NamaPreset[i] + (i == 0 ? " (reset stok)" : ""), "PAKAI", () =>
                {
                    modifPesan.text = MRTuning.Simpan(car, MRTuning.Preset(idx)) ? "Preset " + MRTuning.NamaPreset[idx] + " dipakai." : "Gagal menyimpan.";
                    RefreshModif();
                });
            }
        }

        void TabPart(int car)
        {
            var semua = Array.FindAll(MRTuning.Katalog.partVisual, x => MRPartVisual.Didukung(x, CarModelKeys[car]));
            if (partDipilih != null)
            {
                var p = partDipilih;
                bool punya = MRPartVisual.Dimiliki(car, p.id);
                Isi(0, "Pratinjau: " + p.nama, null, null);
                Isi(1, "Tampilan " + (bandingkanAsli ? "SEBELUM" : "SESUDAH"), "BANDINGKAN",
                    () => { bandingkanAsli = !bandingkanAsli; BangunUlangShowroom(); RefreshModif(); });
                Isi(2, punya ? "Sudah dimiliki" : $"Harga {p.hargaKoin:N0} koin", punya ? "PASANG" : "BELI", () =>
                {
                    MRPartVisual.BeliDanPasang(car, p, out string pesan);
                    modifPesan.text = pesan;
                    partDipilih = null; bandingkanAsli = false;
                    SetelahUbahVisual();
                });
                Isi(3, "", "BATAL", () => { AkhiriPratinjauPart(); RefreshModif(); });
                return;
            }
            int halaman = Mathf.Max(1, (semua.Length + PerHalaman - 1) / PerHalaman);
            halamanPart %= halaman;
            for (int i = 0; i < PerHalaman && halamanPart * PerHalaman + i < semua.Length; i++)
            {
                var p = semua[halamanPart * PerHalaman + i];
                bool terpasang = MRPartVisual.Konfig(car).Slot(p.kategori) == p.id;
                bool punya = MRPartVisual.Dimiliki(car, p.id);
                Isi(i, p.nama + (terpasang ? "  ✓" : punya ? "  (punya)" : $"  • {p.hargaKoin:N0}"), terpasang ? "LEPAS" : "LIHAT", () =>
                {
                    if (terpasang)
                    {
                        modifPesan.text = MRPartVisual.UbahKonfig(car, k => k.Pasang(p.kategori, "")) ? p.nama + " dilepas." : "Gagal menyimpan.";
                        SetelahUbahVisual();
                        return;
                    }
                    partDipilih = p; bandingkanAsli = false;
                    BangunUlangShowroom(); RefreshModif();
                });
            }
            if (halaman > 1) Isi(PerHalaman, $"Halaman {halamanPart + 1}/{halaman}", "LANJUT ›", () => { halamanPart++; RefreshModif(); });
        }

        void TabCat(int car)
        {
            var k = MRPartVisual.Konfig(car);
            Action<Action<MRKonfigVisualMobil>> ubah = f =>
            {
                modifPesan.text = MRPartVisual.UbahKonfig(car, f) ? "Tersimpan." : "Gagal menyimpan.";
                SetelahUbahVisual();
            };
            Isi(0, "Jenis cat: " + (MRJenisCat)k.jenisCat, "GANTI", () => ubah(x => x.jenisCat = (x.jenisCat + 1) % 3));
            Isi(1, "Warna aksen (spoiler/kit): " + Palette.Paints[k.warnaAksen].name, "GANTI",
                () => ubah(x => x.warnaAksen = (x.warnaAksen + 1) % Palette.Paints.Length));
            if (k.nomorBalap > 0)
            {
                Isi(2, "Nomor balap: " + k.nomorBalap, "+1", () => ubah(x => x.nomorBalap = x.nomorBalap % 99 + 1));
                Isi(3, "", "+10", () => ubah(x => x.nomorBalap = (x.nomorBalap + 9) % 99 + 1));
            }
            else Isi(2, "Nomor balap: beli di tab PART", null, null);
            Isi(4, "Warna cat & livery ada di Garasi.", null, null);
        }

        void TabBodi(int car)
        {
            var d = new MRDamageBodi();
            d.Muat(car);
            for (int i = 0; i < 4; i++) Isi(i, $"{(MRAreaDamage)i}: {d.Area[i]}", null, null);
            int biaya = MRDamageBodi.BiayaRepair(damageData, car);
            Isi(4, damageData.modeVisualSaja ? "Mode visual: performa tidak berubah." : "Kerusakan mengurangi performa (maks 8%).", null, null);
            Isi(5, biaya == 0 ? "Bodi utuh." : $"Biaya repair {biaya:N0} koin", biaya == 0 ? null : "PERBAIKI", () =>
            {
                MRDamageBodi.Perbaiki(damageData, car, out string pesan);
                modifPesan.text = pesan;
                damage.Muat(car);
                SetelahUbahVisual();
            });
        }

        // ================= Ekspor / impor save (E9) =================
        Text savePesan, tombolImporText;
        string imporMenunggu;

        void BuildSaveUi()
        {
            var p = panels[Screen.Pengaturan].transform;
            Btn(p, "EKSPOR SAVE", new Vector2(0.24f, 0.11f), new Vector2(0.475f, 0.11f),
                new Vector2(0, -34), new Vector2(0, 34), EksporSave, false, 28);
            var b = Btn(p, "IMPOR SAVE", new Vector2(0.525f, 0.11f), new Vector2(0.76f, 0.11f),
                new Vector2(0, -34), new Vector2(0, 34), ImporSave, false, 28);
            tombolImporText = b.GetComponentInChildren<Text>();
            savePesan = Txt(p, "", 22, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.04f), new Vector2(0, -26), new Vector2(0, 26), italic: false);
        }

        void EksporSave()
        {
            try
            {
                string teks = MRSaveV4.Ekspor();
                File.WriteAllText(MRSaveV4.JalurBerkas(), teks);
                GUIUtility.systemCopyBuffer = teks;
                savePesan.text = "Tersalin ke papan klip dan disimpan: " + MRSaveV4.JalurBerkas();
            }
            catch (Exception e) { savePesan.text = "Ekspor gagal: " + e.Message; }
        }

        void ImporSave()
        {
            if (imporMenunggu == null)
            {
                string teks = GUIUtility.systemCopyBuffer;
                if (!MRSaveV4.Periksa(teks, out _, out _) && File.Exists(MRSaveV4.JalurBerkas()))
                    teks = File.ReadAllText(MRSaveV4.JalurBerkas());
                if (!MRSaveV4.Periksa(teks, out _, out string info)) { savePesan.text = info; return; }
                imporMenunggu = teks;
                tombolImporText.text = "TIMPA SAVE?";
                savePesan.text = info + " Ketuk lagi untuk menimpa progres sekarang.";
                return;
            }
            bool ok = MRSaveV4.Periksa(imporMenunggu, out var data, out _) && GameSave.Impor(data);
            imporMenunggu = null;
            tombolImporText.text = "IMPOR SAVE";
            savePesan.text = ok ? "Save diimpor. Save lama disimpan sebagai .sebelum-impor.bak" : "Impor gagal, save lama tidak diubah.";
            if (!ok) return;
            MRTelemetriBalancing.AturDasar(GameSave.Data.coins);   // impor bukan penghasilan
            TerapkanKenyamanan();
            mobilKotor = true;
            thumbs.Invalidate();
            QualityApplier.Apply(GameSave.Data.quality);
            BangunUlangShowroom();
            RefreshCoins(); RefreshCarLabels(); RefreshArenaLabels();
        }

        void BatalImpor()
        {
            if (imporMenunggu == null) return;
            imporMenunggu = null;
            tombolImporText.text = "IMPOR SAVE";
            savePesan.text = "";
        }
    }
}
