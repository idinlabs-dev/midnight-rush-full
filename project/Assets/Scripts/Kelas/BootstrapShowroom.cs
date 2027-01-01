// =============================================================================
//  Menu SHOWROOM: 16 mobil, kelas + stat, preview berputar, cat warna.
//  Memakai ShowroomStage yang sama (mode pameran: putar penuh + lampu sorot).
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MidnightRush
{
    public class MRGeserMobil : MonoBehaviour, IDragHandler
    {
        public Action<float> Geser;
        public void OnDrag(PointerEventData e) => Geser?.Invoke(e.delta.x);
    }

    public partial class Bootstrap
    {
        static readonly string[] MobilPameran =
        {
            "kencana_saga", "banteng_v8", "arjuna_hyper", "rimba_rally", "senja_drift", "toro_revuelto",
            "veloce_sf90", "alsace_chiron", "albion_senna", "stuttgart_gt3rs", "toro_sto", "stuttgart_amg_one",
            "albion_valkyrie", "arjuna_jesko", "veloce_huayra", "dragon_march"
        };

        int pameranIdx = -1;
        readonly Image[] pameranKartu = new Image[16];
        readonly Text[] pameranKartuTeks = new Text[16];
        readonly RectTransform[] pameranBarKini = new RectTransform[6];
        readonly RectTransform[] pameranBarMaks = new RectTransform[6];
        readonly Text[] pameranAngka = new Text[6];
        readonly Image[] pameranSwatch = new Image[8];
        Text pameranNama, pameranKelas, pameranPeran, pameranCat, pameranTombol;
        bool pameranSiap;

        void BangunPameran()
        {
            pameranSiap = true;
            var p = Panel(Screen.Pameran).transform;

            // area geser di tengah: putar mobil dengan jari
            var geser = Img(p, "AreaGeser", new Vector2(0.31f, 0.02f), new Vector2(0.655f, 0.86f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.001f));
            geser.gameObject.AddComponent<MRGeserMobil>().Geser = dx => { if (stage != null) stage.Orbit(dx); };

            Img(p, "PanelKiri", Vector2.zero, new Vector2(0.305f, 1f), Vector2.zero, Vector2.zero, new Color(0.008f, 0.02f, 0.05f, 0.82f));
            Img(p, "PanelKanan", new Vector2(0.66f, 0f), Vector2.one, Vector2.zero, Vector2.zero, new Color(0.008f, 0.02f, 0.05f, 0.85f));
            Header(p, "SHOWROOM", () => Show(Screen.Menu));

            for (int n = 0; n < MobilPameran.Length; n++)
            {
                int slot = n;
                float x0 = 0.012f + (n % 2) * 0.144f;
                float y1 = 0.875f - (n / 2) * 0.107f;
                var kartu = Img(p, "Pameran" + n, new Vector2(x0, y1 - 0.099f), new Vector2(x0 + 0.138f, y1), Vector2.zero, Vector2.zero, Color.white);
                UiKit.Style(kartu, UiKit.Round(14), new Color(0.03f, 0.08f, 0.16f, 0.95f));
                var tombol = kartu.gameObject.AddComponent<Button>();
                tombol.targetGraphic = kartu;
                FixButtonColors(tombol);
                tombol.onClick.AddListener(() => PilihPameran(slot));
                pameranKartu[n] = kartu;
                pameranKartuTeks[n] = Txt(kartu.transform, "", 21, Color.white, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(6, 4), new Vector2(-6, -4));
            }

            pameranNama = Txt(p, "", 44, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.675f, 0.82f), new Vector2(0.99f, 0.875f), Vector2.zero, Vector2.zero);
            pameranKelas = Txt(p, "", 26, Palette.Gold, TextAnchor.MiddleLeft,
                new Vector2(0.675f, 0.775f), new Vector2(0.99f, 0.82f), Vector2.zero, Vector2.zero);
            pameranPeran = Txt(p, "", 21, new Color(0.8f, 0.92f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.675f, 0.73f), new Vector2(0.985f, 0.775f), Vector2.zero, Vector2.zero, italic: false);
            pameranPeran.horizontalOverflow = HorizontalWrapMode.Wrap;

            for (int i = 0; i < 6; i++)
            {
                float y = 0.69f - i * 0.058f;
                Txt(p, MRStatModif.Nama[i], 21, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.675f, y), new Vector2(0.835f, y + 0.03f), Vector2.zero, Vector2.zero);
                pameranAngka[i] = Txt(p, "", 21, Palette.Cyan, TextAnchor.MiddleRight,
                    new Vector2(0.80f, y), new Vector2(0.975f, y + 0.03f), Vector2.zero, Vector2.zero);
                var alas = Img(p, "Bar" + i, new Vector2(0.675f, y - 0.012f), new Vector2(0.975f, y - 0.002f), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.12f));
                pameranBarMaks[i] = Img(alas.transform, "Maks", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 0.78f, 0.25f, 0.45f)).rectTransform;
                pameranBarKini[i] = Img(alas.transform, "Kini", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Palette.Cyan).rectTransform;
            }

            pameranCat = Txt(p, "", 22, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.675f, 0.315f), new Vector2(0.98f, 0.35f), Vector2.zero, Vector2.zero);
            for (int c = 0; c < Palette.Paints.Length && c < 8; c++)
            {
                int warna = c;
                float x0 = 0.675f + (c % 4) * 0.076f;
                float y1 = 0.31f - (c / 4) * 0.074f;
                var sw = Img(p, "Cat" + c, new Vector2(x0, y1 - 0.066f), new Vector2(x0 + 0.07f, y1), Vector2.zero, Vector2.zero, Color.white);
                UiKit.Style(sw, UiKit.Round(14), Palette.Paints[c].col);
                var tombol = sw.gameObject.AddComponent<Button>();
                tombol.targetGraphic = sw;
                FixButtonColors(tombol);
                tombol.onClick.AddListener(() => CatPameran(warna));
                pameranSwatch[c] = sw;
            }

            var pakai = Btn(p, "PAKAI", new Vector2(0.675f, 0.085f), new Vector2(0.975f, 0.085f),
                new Vector2(0, -46), new Vector2(0, 46), TombolPameran, true, 32);
            pameranTombol = pakai.GetComponentInChildren<Text>();
        }

        int IndeksPameran(int slot) => Array.IndexOf(CarModelKeys, MobilPameran[slot]);

        // dipanggil di akhir Show()
        void PameranSetelahShow(Screen s, Screen sebelumnya)
        {
            if (s == Screen.Pameran)
            {
                if (!pameranSiap) return;
                if (pameranIdx < 0 || sebelumnya != Screen.Pameran)
                {
                    int aktif = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
                    pameranIdx = Array.IndexOf(MobilPameran, CarModelKeys[aktif]) >= 0 ? aktif : IndeksPameran(0);
                }
                SetPratinjau(-1);
                BangunUlangShowroom();
                SegarkanPameran();
            }
            else if (sebelumnya == Screen.Pameran)
            {
                pameranIdx = -1;
                BangunUlangShowroom();   // kembali ke mobil pemain
                Resources.UnloadUnusedAssets();
            }
        }

        void PilihPameran(int slot)
        {
            int idx = IndeksPameran(slot);
            if (idx < 0 || idx == pameranIdx) return;
            pameranIdx = idx;
            BangunUlangShowroom();
            SegarkanPameran();
            PlayBeep(880f);
            Resources.UnloadUnusedAssets();   // HP RAM 4 GB: buang model/tekstur mobil sebelumnya
        }

        // cat tersimpan per mobil; mobil terkunci hanya pratinjau
        void CatPameran(int warna)
        {
            if (stage == null || pameranIdx < 0) return;
            stage.Look?.SetPaint(Palette.Paints[warna].col);
            var d = GameSave.Data;
            if (MREkonomi.SudahTerbuka(pameranIdx))
            {
                d.paintPerCar[pameranIdx] = warna;
                if (pameranIdx == d.carIndex) d.paintIndex = warna;
                GameSave.Store();
                mobilKotor = true;
                thumbs.Invalidate();
                pameranCat.text = "CAT: " + Palette.Paints[warna].name;
            }
            else pameranCat.text = "PRATINJAU: " + Palette.Paints[warna].name + " (belum tersimpan)";
            TandaiSwatch(warna);
            PlayBeep(990f);
        }

        void TandaiSwatch(int warna)
        {
            for (int c = 0; c < pameranSwatch.Length; c++)
                if (pameranSwatch[c] != null) pameranSwatch[c].rectTransform.localScale = Vector3.one * (c == warna ? 1.14f : 0.92f);
        }

        void TombolPameran()
        {
            if (pameranIdx < 0) return;
            if (!MREkonomi.SudahTerbuka(pameranIdx))
            {
                if (MRMobilRaja.RankUntukMobil(pameranIdx) > 0) Show(Screen.Blacklist);
                return;
            }
            PilihMobil(pameranIdx);
            SegarkanPameran();
        }

        void SegarkanPameran()
        {
            var d = GameSave.Data;
            for (int n = 0; n < MobilPameran.Length; n++)
            {
                int i = IndeksPameran(n);
                var def = MRKelasMobil.Cari(MobilPameran[n]);
                if (i < 0 || def == null) continue;
                var s = MRKelasMobil.Hitung(def, MRUpgradePerforma.PasangKelas(i, MRGarasiPribadi.Konfig(i)));
                bool terbuka = MREkonomi.SudahTerbuka(i);
                pameranKartuTeks[n].text = CarNames[i] + "\n" + (terbuka ? "KELAS " + MRKelasMobil.Kelas(MRKelasMobil.Skor(s)) : "TERKUNCI");
                pameranKartuTeks[n].color = terbuka ? Color.white : new Color(1f, 0.55f, 0.45f);
                pameranKartu[n].color = i == pameranIdx ? new Color(0f, 0.45f, 0.62f, 1f) : new Color(0.03f, 0.08f, 0.16f, 0.95f);
            }

            var dipilih = MRKelasMobil.Cari(CarModelKeys[pameranIdx]);
            if (dipilih == null) return;
            var pasang = MRUpgradePerforma.PasangKelas(pameranIdx, MRGarasiPribadi.Konfig(pameranIdx));
            var kini = MRKelasMobil.Hitung(dipilih, pasang);
            var maks = MRKelasMobil.Hitung(dipilih, MRKelasPasang.Maks);
            bool punya = MREkonomi.SudahTerbuka(pameranIdx);

            pameranNama.text = CarNames[pameranIdx];
            pameranKelas.text = $"KELAS {MRKelasMobil.Kelas(MRKelasMobil.Skor(kini))}  (skor {MRKelasMobil.Skor(kini):0})  •  MAKS {MRKelasMobil.KelasMaks(dipilih)}";
            pameranPeran.text = dipilih.peran;
            float[] a = { kini.kecepatan, kini.akselerasi, kini.handling, kini.grip, kini.rem, kini.nitro };
            float[] b = { maks.kecepatan, maks.akselerasi, maks.handling, maks.grip, maks.rem, maks.nitro };
            float[] skala = { 420f, 27f, 100f, 100f, 100f, 100f };
            string[] format = { "0' km/j'", "0.0' m/s²'", "0", "0", "0", "0" };
            for (int k = 0; k < 6; k++)
            {
                pameranAngka[k].text = a[k].ToString(format[k]) + "  →  " + b[k].ToString(format[k]);
                pameranBarKini[k].anchorMax = new Vector2(Mathf.Clamp01(a[k] / skala[k]), 1f);
                pameranBarMaks[k].anchorMax = new Vector2(Mathf.Clamp01(b[k] / skala[k]), 1f);
            }
            int warna = Mathf.Clamp(d.paintPerCar[pameranIdx], 0, Palette.Paints.Length - 1);
            pameranCat.text = "CAT: " + Palette.Paints[warna].name;
            TandaiSwatch(warna);
            pameranTombol.text = !punya ? $"TANTANG RAJA #{MRMobilRaja.RankUntukMobil(pameranIdx)}  ▶"
                : pameranIdx == d.carIndex ? "SEDANG DIPAKAI" : "PAKAI UNTUK BALAP";
        }
    }
}
