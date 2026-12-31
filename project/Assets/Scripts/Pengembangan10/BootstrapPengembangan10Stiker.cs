// =============================================================================
//  Pengembangan 10 (G1): layar editor stiker. Tombol masuk di Garasi hanya
//  muncul bila stiker.json "presetPartVonisHp" = true.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        GameObject tombolStiker;
        Text teksStikerInfo, teksStikerPesan;
        int stikerPilih;

        void BangunLayarStiker()
        {
            tombolStiker = TombolP9(panels[Screen.Garasi].transform, "STIKER  ▶", 0.05f, 0.27f, 0.075f, 32,
                () => Show(Screen.Stiker), false, 28).transform.parent.gameObject;

            var p = Panel(Screen.Stiker).transform;
            Img(p, "Sisi", new Vector2(0.50f, 0f), Vector2.one, NolP9, new Vector2(0, -119), new Color(0.012f, 0.022f, 0.045f, 0.9f));
            Header(p, "STIKER", () => Show(Screen.Garasi));
            for (int i = 0; i < MRBentukStiker.Semua.Length; i++)
            {
                string id = MRBentukStiker.Semua[i];
                float x = 0.52f + (i % 3) * 0.155f;
                TombolP9(p, "+ " + MRBentukStiker.Nama(id), x, x + 0.148f, 0.78f - (i / 3) * 0.09f, 30, () =>
                {
                    int car = MobilDilihat;
                    bool ok = MREditorStiker.Tambah(car, id, out var pesan);
                    if (ok) stikerPilih = MREditorStiker.Set(car).isi.Length - 1;
                    SetelahUbahStiker(ok, pesan);
                }, false, 22);
            }
            teksStikerInfo = Txt(p, "", 26, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.52f, 0.60f), new Vector2(0.98f, 0.60f), new Vector2(0, -40), new Vector2(0, 40), italic: false);

            TombolStiker(p, "‹ STIKER", 0, 0.50f, () => Pilih(-1));
            TombolStiker(p, "STIKER ›", 1, 0.50f, () => Pilih(1));
            TombolStiker(p, "WARNA", 2, 0.50f, () => Ubah(s => s.warnaAksen = (s.warnaAksen + 1) % Palette.Paints.Length));
            TombolStiker(p, "◄ BUNTUT", 0, 0.41f, () => Ubah(s => s.x -= 0.1f));
            TombolStiker(p, "HIDUNG ►", 1, 0.41f, () => Ubah(s => s.x += 0.1f));
            TombolStiker(p, "NAIK ▲", 2, 0.41f, () => Ubah(s => s.y += 0.1f));
            TombolStiker(p, "KECILKAN", 0, 0.32f, () => Ubah(s => s.skala -= 0.15f));
            TombolStiker(p, "BESARKAN", 1, 0.32f, () => Ubah(s => s.skala += 0.15f));
            TombolStiker(p, "TURUN ▼", 2, 0.32f, () => Ubah(s => s.y -= 0.1f));
            TombolStiker(p, "PUTAR ⟲", 0, 0.23f, () => Ubah(s => s.rotasi -= MREditorStiker.LangkahRotasi));
            TombolStiker(p, "PUTAR ⟳", 1, 0.23f, () => Ubah(s => s.rotasi += MREditorStiker.LangkahRotasi));
            TombolStiker(p, "HAPUS", 2, 0.23f, () =>
                SetelahUbahStiker(MREditorStiker.Hapus(MobilDilihat, stikerPilih), "Stiker dihapus (koin tidak kembali)."));

            teksStikerPesan = Txt(p, "", 25, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.52f, 0.11f), new Vector2(0.98f, 0.11f), new Vector2(0, -36), new Vector2(0, 36), italic: false);
        }

        void TombolStiker(Transform p, string nama, int kolom, float y, System.Action aksi)
        {
            float x = 0.52f + kolom * 0.155f;
            TombolP9(p, nama, x, x + 0.148f, y, 30, aksi, false, 22);
        }

        void BukaStiker()
        {
            stikerPilih = 0;
            teksStikerPesan.text = $"{MREditorStiker.Katalog.hargaKoinPerStiker} koin per stiker.";
            BangunUlangShowroom();
            SegarkanStiker();
        }

        void Pilih(int arah)
        {
            int n = MREditorStiker.Set(MobilDilihat).isi.Length;
            if (n > 0) stikerPilih = (stikerPilih + arah + n) % n;
            SegarkanStiker();
        }

        void Ubah(System.Action<MRStikerMobil> ubah)
        {
            SetelahUbahStiker(MREditorStiker.Ubah(MobilDilihat, stikerPilih, ubah), "");
        }

        void SetelahUbahStiker(bool berubah, string pesan)
        {
            teksStikerPesan.text = pesan;
            if (berubah)
            {
                mobilKotor = true;          // rig balap dibuat ulang
                thumbs.Invalidate();        // thumbnail ikut (lintasan sama)
                TerapkanPartShowroom();
                RefreshCoins();
            }
            SegarkanStiker();
        }

        void SegarkanStiker()
        {
            var isi = MREditorStiker.Set(MobilDilihat).isi;
            stikerPilih = Mathf.Clamp(stikerPilih, 0, Mathf.Max(0, isi.Length - 1));
            teksStikerInfo.text = $"{CarNames[MobilDilihat]}  •  {isi.Length}/{MREditorStiker.Katalog.maksStikerPerMobil}\n" +
                (isi.Length == 0 ? "Belum ada stiker."
                    : $"Dipilih #{stikerPilih + 1}: {MRBentukStiker.Nama(isi[stikerPilih].idBentuk)}");
        }
    }
}
