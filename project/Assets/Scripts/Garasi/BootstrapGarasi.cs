// =============================================================================
//  Midnight Rush - Remake GARASI (UI/UX/tata letak).
//  Kiri atas KEMBALI + judul, kanan atas koin (+), kiri daftar mobil miring,
//  tengah mobil 3D di panggung neon (ShowroomStage), kanan nama/kelas/stat +
//  UPGRADE, kiri bawah TENTANG MOBIL INI, kanan bawah 3 kartu.
//  Semua tombol memakai fungsi yang sudah ada (PilihMobil, SetPaint, SetLivery,
//  TombolUpgrade, Show, StartRace). Tidak ada fungsi bayangan.
// =============================================================================
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MidnightRush
{
    // geser di area tengah = putar panggung
    public class MRGeserPanggung : MonoBehaviour, IDragHandler
    {
        public Action<float> Geser;
        public void OnDrag(PointerEventData e) => Geser?.Invoke(e.delta.x);
    }

    // nyala berdenyut pada kartu terpilih & tombol UPGRADE
    public class MRDenyut : MonoBehaviour
    {
        public Graphic target; public float dasar = 0.55f, ayun = 0.3f;
        void Update()
        {
            if (target == null) return;
            var c = target.color;
            c.a = dasar + ayun * Mathf.Sin(Time.unscaledTime * 3.2f);
            target.color = c;
        }
    }

    [Serializable] public class MRTentangEntri { public int indeks; public string teks; }
    [Serializable] public class MRTentangData { public MRTentangEntri[] mobil; }

    public struct MRAngkaStat
    {
        public int topKmh, handling, rem;
        public float detik;
        public string kelas;
    }

    public partial class Bootstrap
    {
        enum ModeGarasi { Utama, Warna, Upgrade }
        ModeGarasi modeGarasi;

        // Dragon March paling atas supaya status terkuncinya terlihat
        static readonly int[] DaftarGarasi = SusunDaftarGarasi();
        static int[] SusunDaftarGarasi()
        {
            var a = MRMuseumMobil.IndeksAktif;
            var hasil = new int[a.Length + 1];
            hasil[0] = MRDragonMarch.Indeks;
            for (int i = 0, n = 1; i < a.Length; i++)
                if (a[i] != MRDragonMarch.Indeks) hasil[n++] = a[i];
            return hasil;
        }

        const int BarisDaftar = 4;
        int daftarAwal;
        readonly GameObject[] itemDaftar = new GameObject[CarNames.Length];
        readonly GameObject[] nyalaDaftar = new GameObject[CarNames.Length];
        readonly GameObject[] kunciDaftar = new GameObject[CarNames.Length];
        Button panahAtas, panahBawah;
        Text posisiDaftar;

        GameObject grpDaftar, grpStat, grpBawah;
        Text brandText, namaBesarText, kelasHurufText, tentangText, tentangJudul, upgradeUtamaText, jenisCatText;
        Image kelasBg;
        readonly Text[] angkaStat = new Text[4];
        readonly RectTransform[] isiBar = new RectTransform[4];
        MRTentangData tentang;
        static readonly Color KuningUpgrade = new Color(1f, 0.80f, 0.06f, 1f);
        static readonly Color BiruPilih = new Color(0.10f, 0.55f, 1f, 1f);

        // ================= Stat: satu rumus untuk Garasi dan Pilih Mobil =================
        // Ambang kelas S/A mengikuti game lama; batas B/C (75 m/s) angka SEMENTARA.
        static string HurufKelas(float maxSpeedMs) =>
            maxSpeedMs >= 95f ? "S" : maxSpeedMs >= 85f ? "A" : maxSpeedMs >= 75f ? "B" : "C";

        MRAngkaStat AngkaStat(int car)
        {
            var p = new CarPhysics { MaxSpeed = CarStats[car, 0], Accel = CarStats[car, 1] };
            MRUpgradePerforma.Terapkan(p, car);
            float hnd = Mathf.Clamp((CarKelincahan[car] - 1f) + (p.GripMul - 1f) * 5f + (p.SteerMul - 1f) * 5f, 6.5f, 9.8f);
            return new MRAngkaStat
            {
                topKmh = Mathf.RoundToInt(p.MaxSpeed * 3.6f),
                detik = Mathf.Clamp(27.78f / Mathf.Max(10f, p.Accel), 1.2f, 4.5f),
                handling = Mathf.RoundToInt(hnd * 10f),
                rem = MRStatModif.Hitung(car).rem,
                kelas = HurufKelas(p.MaxSpeed),
            };
        }

        // ================= Bangun layar =================
        RectTransform Grup(Transform p, string nama) =>
            Rect(p, nama, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Image Kotak(Transform p, string nama, float x0, float y0, float x1, float y1, Color c, int sudut = 18, bool garis = true)
        {
            var im = Img(p, nama, new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero, c);
            UiKit.Style(im, UiKit.Round(sudut), c);
            if (garis) UiKit.Fill(im.transform, UiKit.RoundLine(sudut, 2f), new Color(0f, 0.8f, 1f, 0.45f), 0f, true);
            return im;
        }

        Text Label(Transform p, string isi, int ukuran, Color warna, float x0, float y0, float x1, float y1,
            TextAnchor rata = TextAnchor.MiddleLeft, bool miring = true, int minimal = 14)
        {
            var t = Txt(p, isi, ukuran, warna, rata, new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero, miring);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = minimal; t.resizeTextMaxSize = ukuran;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        Button Tombol(Transform p, string label, float x0, float y0, float x1, float y1, Action aksi, bool utama = false, int ukuran = 26)
        {
            var b = Btn(p, label, new Vector2(x0, y0), new Vector2(x1, y1), Vector2.zero, Vector2.zero, aksi, utama, ukuran);
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            return b;
        }

        void BuildGarasi()
        {
            var ta = Resources.Load<TextAsset>("Garasi/tentang-mobil");
            tentang = ta != null ? JsonUtility.FromJson<MRTentangData>(ta.text) : new MRTentangData();

            var p = Panel(Screen.Garasi).transform;

            // area putar (paling bawah supaya tombol lain tetap di atasnya)
            var geser = Img(p, "AreaPutar", new Vector2(0.17f, 0.30f), new Vector2(0.69f, 0.80f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            geser.gameObject.AddComponent<MRGeserPanggung>().Geser = dx => { if (stage != null) stage.PutarPanggung(dx); };
            Img(p, "GelapAtas", new Vector2(0, 0.86f), Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.02f, 0.05f, 0.45f));

            // ---- kiri atas ----
            var back = Tombol(p, "‹ KEMBALI", 0.012f, 0.895f, 0.135f, 0.975f, KembaliDariGarasi, false, 28);
            garasiKembaliText = back.GetComponentInChildren<Text>();
            Label(p, "GARASI", 52, Color.white, 0.152f, 0.915f, 0.45f, 0.995f);
            Label(p, "MY GARAGE", 22, Palette.Cyan, 0.154f, 0.878f, 0.45f, 0.920f, TextAnchor.MiddleLeft, false);

            // ---- kanan atas: koin + ----
            var koin = Kotak(p, "Koin", 0.775f, 0.900f, 0.945f, 0.972f, UiKit.Glass, 30);
            coinTexts.Add(Label(koin.transform, "", 34, Palette.Gold, 0.04f, 0f, 0.96f, 1f, TextAnchor.MiddleCenter));
            Tombol(p, "+", 0.950f, 0.900f, 0.990f, 0.972f, TambahKoinLewatBalap, true, 38);

            // bengkel Jelajah saja
            tombolTokoP11 = Tombol(p, "TOKO SPAREPART", 0.175f, 0.795f, 0.335f, 0.860f, () => BukaTokoBengkelP11(), true, 22).gameObject;

            BangunDaftarMobil(p);
            BangunPanelStat(p);
            BangunPanelBawah(p);
            BangunModeWarna(p);
            BangunModeUpgrade(p);

            garasiPesan = Label(p, "", 24, Palette.Gold, 0.19f, 0.295f, 0.68f, 0.350f, TextAnchor.MiddleCenter, false);
            TabGarasi(false);
        }

        // ---- kiri: daftar mobil vertikal, thumbnail miring ----
        void BangunDaftarMobil(Transform p)
        {
            var g = Grup(p, "GrupDaftar"); grpDaftar = g.gameObject;
            panahAtas = Tombol(g, "▲", 0.030f, 0.812f, 0.130f, 0.862f, () => GeserDaftar(-3), false, 24);
            panahBawah = Tombol(g, "▼", 0.030f, 0.258f, 0.130f, 0.308f, () => GeserDaftar(3), false, 24);
            posisiDaftar = Label(g, "", 18, new Color(0.75f, 0.85f, 1f), 0.135f, 0.258f, 0.18f, 0.308f, TextAnchor.MiddleLeft, false, 10);

            foreach (int i in DaftarGarasi)
            {
                int idx = i;
                var item = Rect(g, "Daftar" + i, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                itemDaftar[i] = item.gameObject;

                var nyala = Img(item, "Nyala", Vector2.zero, Vector2.one, new Vector2(-7, -6), new Vector2(7, 6), BiruPilih);
                UiKit.Style(nyala, UiKit.Round(22), BiruPilih);
                UiKit.Skew(nyala, 0.18f);
                nyala.raycastTarget = false;
                nyala.gameObject.AddComponent<MRDenyut>().target = nyala;
                nyalaDaftar[i] = nyala.gameObject;

                var bg = Img(item, "Kartu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.035f, 0.085f, 0.16f, 0.96f));
                UiKit.Skew(bg, 0.18f);
                var btn = bg.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg; FixButtonColors(btn, primary: true);
                btn.onClick.AddListener(() => PilihDariDaftar(idx));

                var fotoRt = Rect(bg.transform, "Foto", Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
                var foto = fotoRt.gameObject.AddComponent<RawImage>();
                foto.raycastTarget = false;
                foto.uvRect = new UnityEngine.Rect(0f, 0.17f, 1f, 0.66f);   // potong atas-bawah studio foto
                var miring = fotoRt.gameObject.AddComponent<UiSkew>(); miring.amount = 0.18f;
                thumbs.RegisterGarasi(i, foto);

                var teks = Label(bg.transform, CarNames[i], 18, Color.white, 0.06f, 0.0f, 0.96f, 0.30f, TextAnchor.LowerLeft, true, 10);
                teks.rectTransform.offsetMin = new Vector2(0, 3);

                var kunci = Img(bg.transform, "Kunci", Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4), new Color(0.01f, 0.02f, 0.05f, 0.70f));
                UiKit.Skew(kunci, 0.18f);
                kunci.raycastTarget = false;
                Label(kunci.transform, "TERKUNCI", 24, Palette.Gold, 0f, 0.2f, 1f, 0.85f, TextAnchor.MiddleCenter);
                kunciDaftar[i] = kunci.gameObject;
            }
        }

        // ---- kanan: nama, brand, kelas, stat, UPGRADE ----
        void BangunPanelStat(Transform p)
        {
            var g = Grup(p, "GrupStat"); grpStat = g.gameObject;
            Kotak(g, "Panel", 0.702f, 0.305f, 0.990f, 0.868f, new Color(0.015f, 0.045f, 0.10f, 0.86f), 24);
            brandText = Label(g, "", 24, Palette.Cyan, 0.716f, 0.805f, 0.900f, 0.855f);
            namaBesarText = Label(g, "", 46, Color.white, 0.716f, 0.730f, 0.910f, 0.808f, TextAnchor.MiddleLeft, true, 20);
            kelasBg = Kotak(g, "Kelas", 0.920f, 0.755f, 0.976f, 0.848f, Palette.Cyan, 16, false);
            kelasHurufText = Label(kelasBg.transform, "S", 54, new Color(0.02f, 0.05f, 0.08f), 0f, 0.18f, 1f, 1f, TextAnchor.MiddleCenter);
            Label(kelasBg.transform, "KELAS", 14, new Color(0.02f, 0.05f, 0.08f), 0f, 0.02f, 1f, 0.28f, TextAnchor.MiddleCenter, false, 8);

            string[] nama = { "TOP SPEED", "AKSELERASI 0–100", "HANDLING", "REM" };
            for (int i = 0; i < 4; i++)
            {
                float y = 0.642f - i * 0.098f;
                Label(g, nama[i], 22, new Color(0.80f, 0.88f, 0.98f), 0.716f, y, 0.860f, y + 0.055f, TextAnchor.MiddleLeft, false);
                angkaStat[i] = Label(g, "-", 30, Color.white, 0.855f, y, 0.976f, y + 0.055f, TextAnchor.MiddleRight);
                var dasar = Img(g, "Bar" + i, new Vector2(0.716f, y - 0.018f), new Vector2(0.976f, y - 0.002f), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0.14f));
                isiBar[i] = Img(dasar.transform, "Isi", Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero, Palette.Cyan).rectTransform;
            }

            var nyala = Img(g, "NyalaUpgrade", new Vector2(0.702f, 0.205f), new Vector2(0.990f, 0.290f), new Vector2(-9, -8), new Vector2(9, 8), KuningUpgrade);
            UiKit.Style(nyala, UiKit.Round(30), KuningUpgrade);
            nyala.raycastTarget = false;
            var d = nyala.gameObject.AddComponent<MRDenyut>(); d.target = nyala; d.dasar = 0.32f; d.ayun = 0.18f;
            var up = Img(g, "TombolUpgradeUtama", new Vector2(0.702f, 0.205f), new Vector2(0.990f, 0.290f), Vector2.zero, Vector2.zero, KuningUpgrade);
            UiKit.Style(up, UiKit.Round(24), KuningUpgrade);
            var b = up.gameObject.AddComponent<Button>(); b.targetGraphic = up;
            b.onClick.AddListener(() => { MRAudioPack.UiClick(); BukaModeUpgrade(); });
            upgradeUtamaText = Label(up.transform, "UPGRADE  ▲", 38, new Color(0.10f, 0.07f, 0f), 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter);
        }

        // ---- kiri bawah: TENTANG; kanan bawah: 3 kartu ----
        void BangunPanelBawah(Transform p)
        {
            var g = Grup(p, "GrupBawah"); grpBawah = g.gameObject;
            var t = Kotak(g, "Tentang", 0.012f, 0.025f, 0.372f, 0.235f, new Color(0.015f, 0.045f, 0.10f, 0.86f), 22);
            tentangJudul = Label(t.transform, "TENTANG MOBIL INI", 22, Palette.Cyan, 0.045f, 0.70f, 0.96f, 0.95f);
            tentangText = Label(t.transform, "", 24, new Color(0.90f, 0.94f, 1f), 0.045f, 0.06f, 0.96f, 0.70f, TextAnchor.UpperLeft, false, 14);

            var cat = Kartu(g, "CAT & LIVERY", "Warna & stiker", 0.388f, 0.583f, BukaModeWarna);
            for (int i = 0; i < 3; i++)
                UiKit.Icon(cat, UiKit.Circle, Palette.Paints[1 + i * 2].col, 38, new Vector2(-34 + i * 34, 22));
            var tun = Kartu(g, "TUNING & PART", "Upgrade performa", 0.592f, 0.787f, BukaTuningDariGarasi);
            UiKit.Icon(tun, UiKit.Bolt, Palette.Gold, 60, new Vector2(0, 22));
            var pil = Kartu(g, "PILIH MOBIL", "Semua mobil", 0.796f, 0.990f, () => Show(Screen.Mobil));
            UiKit.Icon(pil, UiKit.Right, Palette.Cyan, 58, new Vector2(-14, 22));
            UiKit.Icon(pil, UiKit.Right, Palette.Cyan, 58, new Vector2(18, 22));

            tombolBalapGarasi = Tombol(g, "BALAP SEKARANG  ▶", 0.432f, 0.215f, 0.640f, 0.285f, () => StartRace(), true, 26).gameObject;
        }

        Transform Kartu(Transform p, string judul, string sub, float x0, float x1, Action aksi)
        {
            var k = Kotak(p, "Btn_" + judul, x0, 0.025f, x1, 0.190f, new Color(0.025f, 0.07f, 0.15f, 0.94f), 22);
            var b = k.gameObject.AddComponent<Button>(); b.targetGraphic = k; FixButtonColors(b, primary: true);
            b.onClick.AddListener(() => { MRAudioPack.UiClick(); aksi(); });
            Label(k.transform, judul, 27, Color.white, 0.04f, 0.17f, 0.96f, 0.43f, TextAnchor.MiddleCenter);
            Label(k.transform, sub, 17, new Color(0.65f, 0.80f, 0.95f), 0.04f, 0.02f, 0.96f, 0.19f, TextAnchor.MiddleCenter, false, 11);
            return k.transform;
        }

        // ---- mode ganti warna ----
        void BangunModeWarna(Transform p)
        {
            var g = Grup(p, "IsiCat"); isiCat = g.gameObject;
            Kotak(g, "Panel", 0.702f, 0.025f, 0.990f, 0.868f, new Color(0.015f, 0.045f, 0.10f, 0.90f), 24);
            garasiMobilText = Label(g, "", 30, Color.white, 0.716f, 0.805f, 0.976f, 0.855f);
            Label(g, "WARNA CAT", 22, new Color(0.80f, 0.88f, 0.98f), 0.716f, 0.760f, 0.976f, 0.805f, TextAnchor.MiddleLeft, false);
            paintNameText = Label(g, "", 24, Palette.Cyan, 0.716f, 0.715f, 0.976f, 0.762f, TextAnchor.MiddleLeft, false, 12);
            for (int i = 0; i < Palette.Paints.Length; i++)
            {
                int idx = i;
                float x0 = 0.716f + (i % 4) * 0.066f;
                float y1 = 0.712f - (i / 4) * 0.105f;
                var sw = Img(g, "Cat" + i, new Vector2(x0, y1 - 0.095f), new Vector2(x0 + 0.060f, y1), Vector2.zero, Vector2.zero, Palette.Paints[i].col);
                UiKit.Style(sw, UiKit.Round(26), Palette.Paints[i].col);
                paintSwatches.Add(sw);
                var tanda = UiKit.Fill(sw.transform, UiKit.RoundLine(26, 5f), Color.white, -4f, true);
                tandaCat[i] = tanda.gameObject;
                var btn = sw.gameObject.AddComponent<Button>();
                btn.targetGraphic = sw; FixButtonColors(btn);
                btn.onClick.AddListener(() => SetPaint(idx));
            }
            jenisCatText = Tombol(g, "JENIS CAT", 0.716f, 0.430f, 0.976f, 0.492f, GantiJenisCat, false, 22).GetComponentInChildren<Text>();
            liveryNameText = Label(g, "", 22, Palette.Magenta, 0.716f, 0.375f, 0.976f, 0.420f, TextAnchor.MiddleLeft, false, 12);
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float x0 = 0.716f + i * 0.066f;
                var card = Img(g, "Livery" + i, new Vector2(x0, 0.280f), new Vector2(x0 + 0.060f, 0.372f), Vector2.zero, Vector2.zero,
                    i == 0 ? new Color(0.12f, 0.14f, 0.18f) : Color.white, i == 0 ? null : Res.Tex($"livery{i - 1}_side"));
                if (i == 0) Label(card.transform, "POLOS", 18, Color.white, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter, true, 9);
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card; FixButtonColors(btn);
                btn.onClick.AddListener(() => SetLivery(idx));
            }
            tombolStiker = Tombol(g, "STIKER", 0.716f, 0.198f, 0.842f, 0.260f, () => Show(Screen.Stiker), false, 22).gameObject;
            Tombol(g, "STIKER BEBAS", 0.850f, 0.198f, 0.976f, 0.260f, () => BukaTampilanDariGarasi(TabPribadi.Part), false, 20);
            Tombol(g, "VELG, LAMPU & STANCE", 0.716f, 0.124f, 0.976f, 0.186f, () => BukaTampilanDariGarasi(TabPribadi.Part), false, 20);
            Tombol(g, "SELESAI  ✓", 0.716f, 0.040f, 0.976f, 0.112f, () => TabGarasi(false), true, 30);
        }
        readonly GameObject[] tandaCat = new GameObject[16];

        // ---- mode upgrade (Mesin / Ban / Rem / Nitro) ----
        void BangunModeUpgrade(Transform p)
        {
            var g = Grup(p, "IsiUpgrade"); isiUpgrade = g.gameObject;
            Kotak(g, "Panel", 0.640f, 0.025f, 0.990f, 0.868f, new Color(0.015f, 0.045f, 0.10f, 0.92f), 24);
            Label(g, "UPGRADE PERFORMA", 30, KuningUpgrade, 0.655f, 0.800f, 0.975f, 0.855f);
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float y = 0.660f - i * 0.140f;
                upgradeInfo[i] = Label(g, "", 24, Color.white, 0.655f, y, 0.855f, y + 0.130f, TextAnchor.MiddleLeft, false, 14);
                upgradeTombol[i] = Tombol(g, "Upgrade" + i, 0.860f, y + 0.025f, 0.975f, y + 0.105f,
                    () => TombolUpgrade((MRKategoriUpgrade)idx), true, 24).GetComponentInChildren<Text>();
            }
            Label(g, "Pembelian upgrade dilakukan di BENGKEL (mode Jelajah).", 18, new Color(0.65f, 0.80f, 0.95f),
                0.655f, 0.135f, 0.975f, 0.200f, TextAnchor.MiddleCenter, false, 11);
            Tombol(g, "SELESAI  ✓", 0.700f, 0.040f, 0.930f, 0.112f, () => TabGarasi(false), true, 30);
        }

        // ================= Aksi =================
        void PilihDariDaftar(int idx)
        {
            PilihMobil(idx);   // fungsi lama: terbuka = dipakai, terkunci = pratinjau
            garasiPesan.text = "";
            RefreshGarasiGerbangB();
        }

        void GeserDaftar(int arah)
        {
            daftarAwal = Mathf.Clamp(daftarAwal + arah, 0, Mathf.Max(0, DaftarGarasi.Length - BarisDaftar));
            SusunDaftar();
        }

        // geser daftar supaya mobil yang dipilih kelihatan
        void FokusDaftar()
        {
            int pos = Array.IndexOf(DaftarGarasi, MobilDilihat);
            if (pos >= 0 && (pos < daftarAwal || pos >= daftarAwal + BarisDaftar))
                daftarAwal = Mathf.Clamp(pos - 1, 0, Mathf.Max(0, DaftarGarasi.Length - BarisDaftar));
        }

        void SusunDaftar()
        {
            var d = GameSave.Data;
            int dipilih = MobilDilihat;
            for (int pos = 0; pos < DaftarGarasi.Length; pos++)
            {
                int car = DaftarGarasi[pos];
                var item = itemDaftar[car];
                if (item == null) continue;
                int baris = pos - daftarAwal;
                bool tampil = baris >= 0 && baris < BarisDaftar;
                item.SetActive(tampil);
                if (!tampil) continue;
                var rt = (RectTransform)item.transform;
                float y1 = 0.800f - baris * 0.122f;
                float x = car == dipilih ? 0.024f : 0.016f;
                rt.anchorMin = new Vector2(x, y1 - 0.108f); rt.anchorMax = new Vector2(x + 0.132f, y1);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                nyalaDaftar[car].SetActive(car == dipilih);
                kunciDaftar[car].SetActive(!MREkonomi.SudahTerbuka(car));
                // warna thumbnail = warna tersimpan mobil itu (difoto hanya saat garasi terbuka)
                if (screen == Screen.Garasi) thumbs.RequestGarasi(car, car == d.carIndex ? d.paintIndex : d.paintPerCar[car],
                    car == d.carIndex ? d.liveryIndex : d.liveryPerCar[car]);
            }
            panahAtas.interactable = daftarAwal > 0;
            panahBawah.interactable = daftarAwal < DaftarGarasi.Length - BarisDaftar;
            posisiDaftar.text = $"{Array.IndexOf(DaftarGarasi, dipilih) + 1}/{DaftarGarasi.Length}";
        }

        bool TolakPratinjau()
        {
            if (pratinjau < 0) return false;
            garasiPesan.text = MRMobilRaja.RankUntukMobil(pratinjau) > 0
                ? MRMobilRaja.PesanKunci(pratinjau)
                : "Beli mobil ini dulu (tombol PILIH MOBIL).";
            return true;
        }

        void BukaModeWarna()
        {
            if (TolakPratinjau()) return;
            modeGarasi = ModeGarasi.Warna; garasiPesan.text = "";
            TerapkanModeGarasi();
        }

        void BukaModeUpgrade()
        {
            if (TolakPratinjau()) return;
            TabGarasi(true);
        }

        void BukaTuningDariGarasi()
        {
            if (TolakPratinjau()) return;
            Show(Screen.Modif);
        }

        void BukaTampilanDariGarasi(TabPribadi tab)
        {
            konteksP11 = KonteksP11.Tampilan;
            asalPribadi = Screen.Garasi;
            tabPribadi = tab; halamanP11 = 0;
            Show(Screen.Pribadi);
        }

        void TambahKoinLewatBalap()
        {
            // koin hanya datang dari balapan: buka persiapan balap yang sudah ada
            SetPratinjau(-1);
            BangunUlangShowroom();
            Show(Screen.Mobil);
            mobilArenaText.color = Palette.Gold;
            mobilArenaText.text = "Koin didapat dari balapan. Pilih mobil lalu mulai.";
        }

        void GantiJenisCat()
        {
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            if (!MRPartVisual.UbahKonfig(car, k => k.jenisCat = (k.jenisCat + 1) % 3)) { garasiPesan.text = "Gagal menyimpan."; return; }
            mobilKotor = true;
            thumbs.Invalidate();
            BangunUlangShowroom();
            RefreshGarasiGerbangB();
        }

        // ================= Refresh =================
        void TerapkanModeGarasi()
        {
            bool utama = modeGarasi == ModeGarasi.Utama;
            grpDaftar.SetActive(utama);
            grpStat.SetActive(utama);
            grpBawah.SetActive(utama);
            isiCat.SetActive(modeGarasi == ModeGarasi.Warna);
            isiUpgrade.SetActive(modeGarasi == ModeGarasi.Upgrade);
            RefreshGarasiGerbangB();
        }

        // false = tampilan utama, true = panel upgrade
        void TabGarasi(bool upgrade)
        {
            modeGarasi = upgrade ? ModeGarasi.Upgrade : ModeGarasi.Utama;
            konfirmasiUpgrade = -1;
            garasiPesan.text = "";
            TerapkanModeGarasi();
        }

        void RefreshGarasiGerbangB()
        {
            if (garasiMobilText == null || namaBesarText == null) return;
            // di dalam bengkel tidak ada jalan pintas ke balapan: keluar dulu
            tombolBalapGarasi.SetActive(!DiBengkel && pratinjau < 0);
            garasiKembaliText.text = DiBengkel && modeGarasi == ModeGarasi.Utama ? "‹ KELUAR" : "‹ KEMBALI";
            if (MREkonomi.Katalog == null || thumbs == null) return;

            int car = MobilDilihat;
            string nama = CarNames[car];
            int spasi = nama.IndexOf(' ');
            bool naga = car == MRDragonMarch.Indeks;
            brandText.text = naga ? "EDISI EKSKLUSIF" : spasi > 0 ? nama.Substring(0, spasi) : nama;
            namaBesarText.text = naga || spasi <= 0 ? nama : nama.Substring(spasi + 1);
            garasiMobilText.text = nama;

            var s = AngkaStat(car);
            kelasHurufText.text = s.kelas;
            kelasBg.color = s.kelas == "S" ? KuningUpgrade : s.kelas == "A" ? new Color(1f, 0.35f, 0.70f)
                : s.kelas == "B" ? Palette.Cyan : new Color(0.65f, 0.75f, 0.85f);
            string[] fmt = { s.topKmh + " km/j", s.detik.ToString("0.0").Replace(".", ",") + " detik", s.handling + "%", s.rem + "%" };
            float[] norm = { s.topKmh / 480f, 1f - (s.detik - 1.1f) / 3.4f, s.handling / 100f, s.rem / 100f };
            for (int i = 0; i < 4; i++)
            {
                angkaStat[i].text = fmt[i];
                isiBar[i].anchorMax = new Vector2(Mathf.Clamp(norm[i], 0.05f, 1f), 1f);
            }

            bool terkunci = !MREkonomi.SudahTerbuka(car);
            tentangJudul.text = terkunci ? "TENTANG MOBIL INI  •  TERKUNCI" : "TENTANG MOBIL INI";
            string isi = CarSubs[car];
            if (tentang != null && tentang.mobil != null)
                foreach (var e in tentang.mobil) if (e.indeks == car) isi = e.teks;
            if (terkunci) isi += MRMobilRaja.RankUntukMobil(car) > 0
                ? "\n" + MRMobilRaja.PesanKunci(car)
                : $"\nHarga: {MREkonomi.Harga(car):N0} koin (beli di PILIH MOBIL).";
            tentangText.text = isi;
            upgradeUtamaText.text = terkunci ? "TERKUNCI" : "UPGRADE  ▲";

            int jc = MRPartVisual.Konfig(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1)).jenisCat;
            jenisCatText.text = "JENIS CAT: " + ((MRJenisCat)jc).ToString().ToUpper() + "  ›";

            int dipakai = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            for (int i = 0; i < 4; i++)
            {
                var k = (MRKategoriUpgrade)i;
                int lv = MRUpgrade.Level(dipakai, k);
                string kini = PratinjauUpgrade(dipakai, k, lv);
                string lanjut = lv < MRUpgrade.TingkatMaks
                    ? " → " + PratinjauUpgrade(dipakai, k, lv + 1) : "";
                upgradeInfo[i].text = $"{k.ToString().ToUpper()}  {new string('■', lv)}{new string('□', MRUpgrade.TingkatMaks - lv)}\n"
                    + $"{MRUpgrade.NamaTingkat[lv]}\n{kini}{lanjut}";
                int harga = MRUpgrade.HargaBerikutnya(dipakai, k);
                upgradeTombol[i].text = harga < 0 ? "MAKS" : konfirmasiUpgrade == i ? "YAKIN?" : $"● {harga:N0}";
            }
            FokusDaftarBilaPerlu();
            SusunDaftar();
        }

        int mobilTerakhirDaftar = -1;
        // panah atas/bawah bebas digeser; daftar baru meloncat bila pilihan berubah
        void FokusDaftarBilaPerlu()
        {
            if (mobilTerakhirDaftar == MobilDilihat) return;
            mobilTerakhirDaftar = MobilDilihat;
            FokusDaftar();
        }

        void KembaliDariGarasi()
        {
            if (modeGarasi != ModeGarasi.Utama) { TabGarasi(false); return; }
            if (pratinjau >= 0) { SetPratinjau(-1); BangunUlangShowroom(); }
            if (DiBengkel) { if (!TolakMobilDitahan()) KeluarBengkel(); }
            else Show(Screen.Menu);
        }
    }
}
