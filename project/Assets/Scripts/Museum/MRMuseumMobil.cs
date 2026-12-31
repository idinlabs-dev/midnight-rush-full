// =============================================================================
//  Midnight Rush - Museum Mobil (perintah Idin 31 Des 2026).
//
//  9 mobil pertama (indeks katalog 0..8) DIARSIPKAN: tidak lagi tampil di
//  Pilih Mobil, tidak bisa dipilih/dipakai balapan, dan tidak masuk pool
//  lawan AI / traffic / Raja / polisi. Indeks katalog 42 mobil TIDAK digeser
//  supaya save lama, ekonomi, dan data per-mobil tetap valid; yang berubah
//  hanya statusnya: arsip.
//
//  Dari 9 mobil pertama, 4 bentuknya kembar dengan mobil sport aktif karena
//  model sumbernya sama persis (bukti di README patch museum):
//    VELOCE ROSSO  = VELOCE QUARANTA  (Ferrari F40, Black Snow)
//    BAVARIA GT    = BAVARIA M4 CSL   (BMW M4 Competition)
//    ALBION AERO   = ALBION F1        (McLaren F1 LM, No Limits)
//    TORO WEDGE    = TORO STO         (Lamborghini Huracan EVO, Galaxy)
//  Empat kembaran itu TIDAK dipajang di museum (bentuknya masih hidup di
//  katalog aktif), jadi fosil unik museum = 5: STUTTGART S, ALSACE ROYALE,
//  STREET TUNER, RALLY, DRIFT. Museum hanya untuk dilihat: TERKUNCI,
//  tanpa tombol pakai/gunakan/beli.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public static class MRMuseumMobil
    {
        // indeks katalog 9 mobil pertama yang diarsipkan
        public const int IndeksArsipAwal = 0;
        public const int IndeksArsipAkhir = 8;

        // fosil unik yang dipajang (kembaran mobil sport aktif sudah dikurangi)
        public static readonly int[] IndeksFosil = { 2, 5, 6, 7, 8 };

        // mobil yang masih bisa dipilih/dipakai: 5 mobil baru + 28 sport = 33
        public static readonly int[] IndeksAktif =
        {
            9, 10, 11, 12, 13,
            14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29,
            30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41
        };

        public static bool IsArsip(int idx) => idx >= IndeksArsipAwal && idx <= IndeksArsipAkhir;

        public static bool IsFosil(int idx)
        {
            foreach (int f in IndeksFosil) if (f == idx) return true;
            return false;
        }

        // Migrasi save lama: mobil tersimpan yang menunjuk arsip 0..8 dipindah
        // ke mobil aktif padanannya (kembaran sport bila ada, sisanya mobil
        // aktif sekelas/sejenis). Indeks aktif tidak berubah sama sekali.
        public static int MigrasiIndeks(int idx)
        {
            switch (idx)
            {
                case 0: return 14;  // VELOCE ROSSO  -> VELOCE QUARANTA (bentuk sama, F40)
                case 1: return 24;  // BAVARIA GT    -> BAVARIA M4 CSL (bentuk sama, M4)
                case 2: return 22;  // STUTTGART S   -> STUTTGART GT3 RS
                case 3: return 29;  // ALBION AERO   -> ALBION F1 (bentuk sama, F1 LM)
                case 4: return 20;  // TORO WEDGE    -> TORO STO (bentuk sama, Huracan EVO)
                case 5: return 19;  // ALSACE ROYALE -> ALSACE CHIRON
                case 6: return 23;  // STREET TUNER  -> SENJA GT-R R35
                case 7: return 12;  // RALLY         -> RIMBA RALLY
                case 8: return 13;  // DRIFT         -> SENJA DRIFT
                default: return idx;
            }
        }
    }

    public partial class Bootstrap
    {
        // ================= Museum Mobil =================
        // Hanya untuk dilihat. Kartu fosil TIDAK punya komponen Button,
        // jadi tidak bisa dipilih, dibeli, atau dipakai balapan.
        void BuildMuseum()
        {
            var p = Panel(Screen.Museum);
            Img(p.transform, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.035f, 0.07f, 1f));
            Header(p.transform, "MUSEUM MOBIL", () => Show(Screen.Menu));
            Txt(p.transform, "Fosil purba — 9 mobil pertama yang menghidupkan Midnight Rush. " +
                "Sudah diarsipkan dan terkunci: hanya untuk dilihat, tidak bisa dipakai balapan.",
                28, new Color(0.80f, 0.92f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.815f), new Vector2(0.92f, 0.875f), Vector2.zero, Vector2.zero, italic: false);

            int n = MRMuseumMobil.IndeksFosil.Length;
            for (int k = 0; k < n; k++)
            {
                int i = MRMuseumMobil.IndeksFosil[k];
                float x0 = 0.03f + k * 0.19f;
                var card = Img(p.transform, "Fosil" + i, new Vector2(x0, 0.16f), new Vector2(x0 + 0.175f, 0.79f),
                    Vector2.zero, Vector2.zero, new Color(0.035f, 0.085f, 0.16f, 1f));
                Img(card.transform, "Tepi", new Vector2(0, 0.985f), new Vector2(1, 1), Vector2.zero, Vector2.zero,
                    Palette.Gold);
                var fotoRt = Rect(card.transform, "Foto", new Vector2(0.03f, 0.52f), new Vector2(0.97f, 0.965f),
                    Vector2.zero, Vector2.zero);
                var foto = fotoRt.gameObject.AddComponent<RawImage>();
                foto.raycastTarget = false;
                if (thumbs != null) thumbs.RegisterMuseum(i, foto);
                Txt(card.transform, CarNames[i], 30, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0.02f, 0.40f), new Vector2(0.98f, 0.50f), Vector2.zero, Vector2.zero);
                Txt(card.transform, CarSubs[i], 20, new Color(0.80f, 0.92f, 1f), TextAnchor.MiddleCenter,
                    new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.40f), Vector2.zero, Vector2.zero, italic: false);
                Txt(card.transform, "🔒 TERKUNCI\nFOSIL PURBA • ARSIP", 22, Palette.Gold, TextAnchor.MiddleCenter,
                    new Vector2(0.02f, 0.06f), new Vector2(0.98f, 0.24f), Vector2.zero, Vector2.zero);
            }
            Txt(p.transform, "Empat mobil pertama lain bentuknya sama dengan mobil sport aktif " +
                "(F40, M4, F1 LM, Huracán), jadi tidak dipajang dobel di sini.",
                22, new Color(0.65f, 0.78f, 0.92f), TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.045f), new Vector2(0.92f, 0.115f), Vector2.zero, Vector2.zero, italic: false);
        }

        void RefreshMuseum()
        {
            if (thumbs == null) return;
            foreach (int i in MRMuseumMobil.IndeksFosil)
                thumbs.RequestMuseum(i, CarPaintDef[i], 0);
        }
    }
}
