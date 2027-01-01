// Gerbang D (D5): papan Blacklist 15 Raja, bisa digeser. Syarat hanya
// urutan raja + kemenangan balap (bounty dibuang); Raja jauh hanya siluet.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public class MRBlacklistPenuh : MonoBehaviour
    {
        const float TinggiKartu = 210f, Jarak = 14f;

        class Kartu
        {
            public Text judul, info, menang, status, tombolTeks;
            public RectTransform menangIsi;
            public GameObject bar;
            public Image bodi, atap, garis;
            public Button tombol;
        }

        readonly Kartu[] kartu = new Kartu[MRRajaPenuh.Jumlah];
        RectTransform isi;
        Text ringkas;

        static RectTransform Kotak(Transform induk, string nama, float x0, float y0, float x1, float y1)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static Image Warna(RectTransform rt, Color c, bool raycast = false)
        {
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c;
            im.raycastTarget = raycast;
            return im;
        }

        static Text Teks(RectTransform rt, Font font, int ukuran, Color warna, TextAnchor rata = TextAnchor.MiddleLeft)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = ukuran; t.color = warna; t.alignment = rata;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static MRBlacklistPenuh Bangun(Transform induk, Font font, Action<int> onDuelRank)
        {
            var root = Kotak(induk, "PapanBlacklist", 0f, 0f, 1f, 1f);
            var b = root.gameObject.AddComponent<MRBlacklistPenuh>();
            b.ringkas = Teks(Kotak(root, "Ringkas", 0.04f, 0.80f, 0.62f, 0.85f), font, 28, Palette.Cyan);

            // area geser: kiri layar, showroom mobil tetap terlihat di kanan
            var lihat = Kotak(root, "Geser", 0.03f, 0.03f, 0.64f, 0.79f);
            Warna(lihat, new Color(0f, 0f, 0f, 0.01f), true);   // menangkap geseran di sela kartu
            lihat.gameObject.AddComponent<RectMask2D>();
            var scroll = lihat.gameObject.AddComponent<ScrollRect>();
            b.isi = Kotak(lihat, "Isi", 0f, 1f, 1f, 1f);
            b.isi.pivot = new Vector2(0.5f, 1f);
            b.isi.sizeDelta = new Vector2(0f, MRRajaPenuh.Jumlah * (TinggiKartu + Jarak));
            scroll.content = b.isi;
            scroll.viewport = lihat;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            for (int i = 0; i < MRRajaPenuh.Jumlah; i++)
            {
                int rank = MRRajaPenuh.Jumlah - i;   // papan urut duel: #15 di atas .. #1 di bawah
                var k = b.kartu[i] = new Kartu();
                var rt = Kotak(b.isi, "Raja" + rank, 0f, 1f, 1f, 1f);
                float atas = i * (TinggiKartu + Jarak);
                rt.offsetMin = new Vector2(0f, -atas - TinggiKartu);
                rt.offsetMax = new Vector2(0f, -atas);
                UiKit.Style(Warna(rt, Color.white, true), UiKit.Round(24), new Color(0.01f, 0.04f, 0.10f, 0.92f));

                // ikon mobil: bodi + atap + stripe sesuai preset livery yang dipakai di lintasan
                var ikon = Kotak(rt, "Ikon", 0.015f, 0.12f, 0.19f, 0.88f);
                k.atap = Warna(Kotak(ikon, "Atap", 0.28f, 0.52f, 0.70f, 0.72f), Color.gray);
                k.bodi = Warna(Kotak(ikon, "Bodi", 0.04f, 0.30f, 0.96f, 0.54f), Color.gray);
                k.garis = Warna(Kotak(ikon, "Stripe", 0.04f, 0.40f, 0.96f, 0.44f), Color.white);
                foreach (float x in new[] { 0.16f, 0.66f })
                    UiKit.Style(Warna(Kotak(ikon, "Roda", x, 0.18f, x + 0.18f, 0.36f), Color.white), UiKit.Circle, Color.black);

                k.judul = Teks(Kotak(rt, "Judul", 0.21f, 0.74f, 0.74f, 0.97f), font, 32, Color.white);
                k.info = Teks(Kotak(rt, "Info", 0.21f, 0.49f, 0.75f, 0.75f), font, 19, new Color(0.8f, 0.88f, 1f));
                k.menang = Teks(Kotak(rt, "Menang", 0.21f, 0.30f, 0.74f, 0.48f), font, 23, Color.white);
                var bar = Kotak(rt, "Bar", 0.21f, 0.23f, 0.74f, 0.27f);
                k.bar = bar.gameObject;
                Warna(bar, new Color(1f, 1f, 1f, 0.16f));
                k.menangIsi = Kotak(bar, "IsiBar", 0f, 0f, 0f, 1f);
                Warna(k.menangIsi, Palette.Gold);
                k.status = Teks(Kotak(rt, "Status", 0.21f, 0.01f, 0.98f, 0.22f), font, 20, Color.white);

                var t = Kotak(rt, "Btn_DUEL", 0.76f, 0.34f, 0.97f, 0.80f);
                var im = Warna(t, Color.white, true);
                UiKit.Style(im, UiKit.Round(14), UiKit.Cyan);
                k.tombol = t.gameObject.AddComponent<Button>();
                k.tombol.targetGraphic = im;
                k.tombol.onClick.AddListener(() => onDuelRank?.Invoke(rank));
                k.tombolTeks = Teks(Kotak(t, "Label", 0f, 0f, 1f, 1f), font, 30, new Color(0.02f, 0.06f, 0.09f), TextAnchor.MiddleCenter);
            }
            return b;
        }

        static string Angka(int v) => v.ToString("N0").Replace(",", ".");

        public void Segarkan()
        {
            try { MRRajaPenuh.MuatData(); MRLiveryData.MuatData(); }
            catch (Exception e)
            {
                Debug.LogError("[MR_RAJA] " + e.Message);
                ringkas.text = "DATA RAJA RUSAK: " + e.Message;
                foreach (var k in kartu) k.tombol.interactable = false;
                return;
            }
            var d = GameSave.Data;
            int tumbang = 0;
            for (int i = 0; i < kartu.Length; i++)
            {
                var k = kartu[i];
                var r = MRRajaPenuh.Semua[MRRajaPenuh.Jumlah - 1 - i];   // kartu i = rank 15-i
                var st = MRRajaPenuh.Status(r.rank);
                bool tampak = MRRajaPenuh.Terungkap(r.rank);
                if (st == MRStatusRaja.Terkalahkan) tumbang++;

                var p = MRLiveryData.Untuk(r.rank);
                var bodi = tampak ? MRLiveryRival.Warna(r.colorHex, Palette.Cyan) : new Color(0.14f, 0.16f, 0.2f);
                k.bodi.color = k.atap.color = bodi;
                k.garis.color = tampak ? MRLiveryRival.Warna(p.warnaStripe, Color.white) : bodi;
                if (tampak && p.stripe == 3) k.atap.color = k.garis.color;

                k.judul.text = tampak ? $"#{r.rank}  {r.name.ToUpper()} \"{r.alias}\"" : $"#{r.rank}  ???";
                int mi = MRMuseumMobil.MigrasiIndeks(Mathf.Max(0, Array.IndexOf(Bootstrap.CarModelKeys, r.carModel)));   // nama mobil Raja = mobil aktif padanan arsip
                k.info.text = tampak
                    ? $"{Bootstrap.CarNames[mi]} • {Bootstrap.ArenaNames[Arenas.MRArenaResmi.Petakan(r.arena)]} • {Angka(r.rewardCoins)} koin\n{r.keahlian}"
                    : "Identitas terungkap saat kamu makin dekat.";
                // tanpa syarat menang/bounty: baris itu dipakai untuk kesiapan mobil
                bool siapan = tampak && r.reqWins == 0 && st != MRStatusRaja.Terkalahkan;
                k.bar.SetActive(!siapan);
                k.menang.rectTransform.anchorMin = new Vector2(0.21f, siapan ? 0.21f : 0.30f);
                k.menang.rectTransform.anchorMax = new Vector2(0.75f, siapan ? 0.49f : 0.48f);
                k.menang.fontSize = siapan ? 19 : 23;
                k.menang.text = siapan ? MRSpekMobil.Kesiapan(r, mi)
                    : tampak ? (r.reqWins > 0
                        ? $"{(d.wins >= r.reqWins ? "✔" : "✘")} Menang {Mathf.Min(d.wins, r.reqWins)}/{r.reqWins}"
                        : "✔ Syarat kemenangan terpenuhi") : "";
                k.menangIsi.anchorMax = new Vector2(tampak
                    ? (r.reqWins > 0 ? Mathf.Clamp01(d.wins / (float)r.reqWins) : 1f) : 0f, 1f);

                if (st == MRStatusRaja.Terkalahkan)
                {
                    k.status.text = $"★ TERKALAHKAN — {Bootstrap.CarNames[mi]} TERBUKA PERMANEN"; k.status.color = Palette.Gold;
                }
                else if (st == MRStatusRaja.Terbuka)
                {
                    k.status.text = $"▶ TERBUKA — \"{r.dialog}\""; k.status.color = Palette.Cyan;
                }
                else
                {
                    MRRajaPenuh.SyaratTerpenuhi(r, out string alasan);
                    k.status.text = "■ TERKUNCI" + (tampak ? " — " + alasan.Replace("\n", " • ") : "");
                    k.status.color = new Color(1f, 0.5f, 0.45f);
                }
                k.tombol.interactable = st == MRStatusRaja.Terbuka;
                k.tombolTeks.text = st == MRStatusRaja.Terbuka ? "DUEL ▶" : st == MRStatusRaja.Terkalahkan ? "MENANG" : "TERKUNCI";
            }
            ringkas.text = tumbang == MRRajaPenuh.Jumlah ? "SEMUA RAJA TUMBANG — KAMU RAJA TENGAH MALAM!"
                : $"{tumbang}/15 Raja tumbang";

            // gulung otomatis ke target berikutnya (posisi kartu rank r = 15-r)
            int berikut = MRKarierLanjut.RankBerikutnya();
            float y = (berikut == 0 ? MRRajaPenuh.Jumlah - 1 : MRRajaPenuh.Jumlah - berikut) * (TinggiKartu + Jarak);
            isi.anchoredPosition = new Vector2(0f, Mathf.Max(0f, y - (TinggiKartu + Jarak)));
        }
    }
}
