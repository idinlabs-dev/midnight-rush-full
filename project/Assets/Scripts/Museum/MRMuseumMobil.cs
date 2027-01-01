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

        // mobil yang masih bisa dipilih/dipakai: 5 mobil baru + final 10 sport = 15.
        // 18 sport lama dibuang 1 Jan 2027 (perintah Idin: yang kepakai saja);
        // GLB-nya dihapus, indeks katalognya dipertahankan supaya save lama
        // tidak bergeser, tapi tidak lagi aktif. Dragon March (42) belum masuk
        // daftar ini: terkunci sampai kalahkan Mr. Idin The Dragon.
        public static readonly int[] IndeksAktif =
        {
            9, 10, 11, 12, 13,
            16, 19, 20, 21, 22, 26, 34, 39, 40, 41
        };

        public static bool IsAktif(int idx)
        {
            foreach (int a in IndeksAktif) if (a == idx) return true;
            return false;
        }

        // arsip museum 0..8 + 18 sport lama yang dibuang = tidak bisa dipakai
        public static bool IsArsip(int idx) =>
            (idx >= IndeksArsipAwal && idx <= IndeksArsipAkhir) ||
            (idx >= 14 && idx <= 41 && !IsAktif(idx));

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
                case 0: return 26;  // VELOCE ROSSO  -> TORO REVUELTO
                case 1: return 22;  // BAVARIA GT    -> STUTTGART GT3 RS
                case 2: return 22;  // STUTTGART S   -> STUTTGART GT3 RS
                case 3: return 16;  // ALBION AERO   -> ALBION SENNA
                case 4: return 20;  // TORO WEDGE    -> TORO STO (bentuk sama, Huracan EVO)
                case 5: return 19;  // ALSACE ROYALE -> ALSACE CHIRON
                case 6: return 13;  // STREET TUNER  -> SENJA DRIFT
                case 7: return 12;  // RALLY         -> RIMBA RALLY
                case 8: return 13;  // DRIFT         -> SENJA DRIFT
                // 18 sport lama yang dibuang 1 Jan 2027 -> padanan final 10
                case 14: return 21; // VELOCE QUARANTA   -> VELOCE SF90
                case 15: return 26; // TORO SVJ          -> TORO REVUELTO
                case 17: return 13; // SENJA SUPRA MK4   -> SENJA DRIFT
                case 18: return 13; // SENJA RX-7 FD     -> SENJA DRIFT
                case 23: return 20; // SENJA GT-R R35    -> TORO STO
                case 24: return 22; // BAVARIA M4 CSL    -> STUTTGART GT3 RS
                case 25: return 19; // ALSACE DIVO       -> ALSACE CHIRON
                case 27: return 21; // VELOCE LAFERRARI  -> VELOCE SF90
                case 28: return 16; // ALBION P1         -> ALBION SENNA
                case 29: return 16; // ALBION F1         -> ALBION SENNA
                case 30: return 34; // STUTTGART TAYCAN  -> STUTTGART AMG ONE
                case 31: return 13; // SENJA GR SUPRA    -> SENJA DRIFT
                case 32: return 20; // SENJA NSX         -> TORO STO
                case 33: return 22; // BAVARIA R8 V10    -> STUTTGART GT3 RS
                case 35: return 34; // STUTTGART AMG GT  -> STUTTGART AMG ONE
                case 36: return 41; // ALBION FORD GT    -> ALBION VALKYRIE
                case 37: return 10; // BANTENG CORVETTE  -> BANTENG V8
                case 38: return 10; // BANTENG VIPER     -> BANTENG V8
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
