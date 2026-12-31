// =============================================================================
//  Gerbang C (C7): HUD kejaran (roadmap Fase 2, §9.1, §13).
//  HEAT, BOUNTY sesi, status (teks + simbol, bukan warna saja), alasan status,
//  bar target/cooldown, bar BUSTED. Panel kecil di tengah atas, tidak menutupi
//  tombol sentuh. Disembunyikan total saat tidak ada kontrak.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public class MRHudKejaran : MonoBehaviour
    {
        Text heatText, bountyText, statusText, infoText, bustedLabel;
        RectTransform waktuIsi, bustedIsi;
        Image waktuWarna;

        static RectTransform Kotak(Transform induk, string nama, Vector2 min, Vector2 max, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = oMin; rt.offsetMax = oMax;
            return rt;
        }

        static Image Warna(RectTransform rt, Color c)
        {
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c;
            im.raycastTarget = false;
            return im;
        }

        static Text Teks(Transform induk, Font font, int ukuran, TextAnchor rata, float yAtas, float tinggi)
        {
            var t = Kotak(induk, "Teks", new Vector2(0f, 1f), Vector2.one,
                new Vector2(16f, -yAtas - tinggi), new Vector2(-16f, -yAtas)).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = ukuran; t.alignment = rata; t.color = Color.white;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static RectTransform Bar(Transform induk, float yAtas, float tinggi, Color isi, out Image warna)
        {
            var bg = Kotak(induk, "Bar", new Vector2(0f, 1f), Vector2.one,
                new Vector2(16f, -yAtas - tinggi), new Vector2(-16f, -yAtas));
            Warna(bg, new Color(1f, 1f, 1f, 0.16f));
            var f = Kotak(bg, "Isi", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            warna = Warna(f, isi);
            return f;
        }

        public static MRHudKejaran Bangun(Transform induk, Font font)
        {
            var atas = new Vector2(0.5f, 1f);
            var rt = Kotak(induk, "HudKejaran", atas, atas, new Vector2(-240f, -204f), new Vector2(180f, -8f));
            var h = rt.gameObject.AddComponent<MRHudKejaran>();
            Warna(rt, new Color(0.01f, 0.03f, 0.08f, 0.80f));
            h.heatText = Teks(rt, font, 28, TextAnchor.MiddleLeft, 6f, 32f);
            h.bountyText = Teks(rt, font, 28, TextAnchor.MiddleRight, 6f, 32f);
            h.statusText = Teks(rt, font, 36, TextAnchor.MiddleCenter, 42f, 42f);
            h.infoText = Teks(rt, font, 19, TextAnchor.MiddleCenter, 86f, 48f);
            h.waktuIsi = Bar(rt, 138f, 10f, Palette.Cyan, out h.waktuWarna);
            h.bustedLabel = Teks(rt, font, 20, TextAnchor.MiddleLeft, 152f, 22f);
            h.bustedIsi = Bar(rt, 176f, 14f, new Color(1f, 0.15f, 0.18f), out _);
            h.Sembunyikan();
            return h;
        }

        public void Tampilkan(MRStatusKejaran status, int heat, int bountySesi, float cooldownSisa,
                              float cooldownPenuh, float bustedBar, float sisaTarget, float target, string alasan)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            heatText.text = "HEAT " + heat;
            bountyText.text = "BOUNTY SESI " + bountySesi.ToString("N0").Replace(",", ".");

            bool kabur = status == MRStatusKejaran.LepasDeteksi;
            string s; Color c;
            switch (status)
            {
                case MRStatusKejaran.Aman: s = "● POLISI MENDEKAT"; c = Color.white; break;
                case MRStatusKejaran.Terdeteksi: s = "! TERDETEKSI !"; c = Palette.Gold; break;
                case MRStatusKejaran.Dikejar: s = "▲ TERKEJAR ▲"; c = new Color(1f, 0.35f, 0.35f); break;
                case MRStatusKejaran.LepasDeteksi: s = sisaTarget > 0f ? "◇ LEPAS DETEKSI" : "◇ KABUR ◇"; c = Palette.Cyan; break;
                case MRStatusKejaran.Lolos: s = "✔ LOLOS"; c = Palette.Cyan; break;
                default: s = "■ TERTANGKAP"; c = new Color(1f, 0.25f, 0.25f); break;
            }
            statusText.text = s;
            statusText.color = c;

            string tujuan;
            float isi;
            if (sisaTarget > 0f)
            {
                tujuan = $"Bertahan {Mathf.CeilToInt(sisaTarget)} dtk lagi" + (kabur ? " (polisi masih memantau)" : "");
                isi = 1f - sisaTarget / Mathf.Max(1f, target);
                waktuWarna.color = Palette.Gold;
            }
            else if (kabur)
            {
                tujuan = $"COOLDOWN {cooldownSisa:0.0} dtk • jangan sampai terlihat";
                isi = cooldownSisa / Mathf.Max(0.1f, cooldownPenuh);
                waktuWarna.color = Palette.Cyan;
            }
            else
            {
                tujuan = "Target tercapai • menjauh untuk LOLOS";
                isi = 1f;
                waktuWarna.color = Palette.Cyan;
            }
            infoText.text = string.IsNullOrEmpty(alasan) ? tujuan : alasan + "\n" + tujuan;
            waktuIsi.anchorMax = new Vector2(Mathf.Clamp01(isi), 1f);
            bustedLabel.text = bustedBar > 0.01f ? $"BUSTED {Mathf.RoundToInt(bustedBar * 100f)}% • gas, jauhi polisi!" : "BUSTED";
            bustedIsi.anchorMax = new Vector2(Mathf.Clamp01(bustedBar), 1f);
        }

        public void Sembunyikan()
        {
            gameObject.SetActive(false);
        }
    }
}
