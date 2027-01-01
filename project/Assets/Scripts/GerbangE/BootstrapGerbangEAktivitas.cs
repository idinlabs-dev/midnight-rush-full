// =============================================================================
//  Gerbang E (E2 gerbang fisik, E4, E5): isi distrik di mode jelajah.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        enum JenisTitik { Gerbang, Beacon, Speedtrap, Lanjut, Bergilir }

        class Titik
        {
            public JenisTitik jenis;
            public float s, tahan;
            public bool siap;
            public MRDistrikId tujuan;
            public MRAktivitasData aktivitas;
            public MRAktivitasLanjutData lanjut;
            public Image dot;
        }

        readonly List<Titik> titik = new List<Titik>();
        readonly MRSafeHouse safeHouse = new MRSafeHouse();
        GameObject akarIsiDistrik;
        MRSesiAktivitas sesiAktivitas;
        Text hudAktivitas;
        float sLalu, driftLalu;
        bool adaBentur;

        void BuildHudAktivitas()
        {
            hudAktivitas = Txt(hudJelajah.transform, "", 28, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.15f, 0.755f), new Vector2(0.85f, 0.755f), new Vector2(0, -26), new Vector2(0, 26));
        }

        float PanjangS(float s) => Mathf.Repeat(s, spline.Length);

        float SBengkel() => MRBengkelLogika.PilihTitik(spline.Length,
            s => { spline.SampleAt(s, out _, out _, out float k); return k; });

        // posisi gerbang di distrik aktif menuju "ke"; dijauhkan dari bengkel & start
        float SGerbang(MRGerbangTransisi g, int ke)
        {
            float s = MRAktivitasJelajah.PosisiS(g.splineS, ke == 0 ? 0.42f : 0.82f, spline.Length);
            if (AdaBengkel && Mathf.Abs(MRPolisiGerak.Selisih(s, SBengkel(), spline.Length)) < 70f) s = PanjangS(s + 100f);
            return s;
        }

        float PosisiTiba(MRDistrikId asal, MRDistrikId tujuan)
        {
            int n = 0;
            float sTujuan = -1f;
            foreach (var g in MRDistrik.Katalog.gerbangTransisi)
                if (g.dari == MRDistrik.IdTeks(asal) && g.ke == MRDistrik.IdTeks(tujuan)) sTujuan = g.splineSTujuan;
            if (sTujuan >= 0f) return PanjangS(sTujuan);
            foreach (var g in MRDistrik.Katalog.gerbangTransisi)
            {
                if (g.dari != MRDistrik.IdTeks(tujuan)) continue;
                if (g.ke == MRDistrik.IdTeks(asal)) return PanjangS(SGerbang(g, n) + 60f);
                n++;
            }
            return startOffset;
        }

        void BersihkanIsiDistrik()
        {
            foreach (var t in titik) if (t.dot != null) Destroy(t.dot.gameObject);
            titik.Clear();
            if (akarIsiDistrik != null) { akarIsiDistrik.SetActive(false); Destroy(akarIsiDistrik); akarIsiDistrik = null; }
            sesiAktivitas = null;
            if (hudAktivitas != null) hudAktivitas.text = "";
        }

        void SiapkanIsiDistrik()
        {
            BersihkanIsiDistrik();
            var d = MRDistrik.Aktif;
            string id = MRDistrik.IdTeks(d);
            akarIsiDistrik = new GameObject("MR_GerbangE");
            akarIsiDistrik.transform.SetParent(trackRoot.transform, false);
            judulJelajah.text = "JELAJAH • " + MRDistrik.Nama(d).ToUpper();
            safeHouse.Reset();
            sLalu = spline.CumLen[playerIdx];

            int n = 0;
            foreach (var g in MRDistrik.Katalog.gerbangTransisi)
            {
                if (g.dari != id || !MRDistrik.TryId(g.ke, out var ke)) continue;
                var t = TambahTitik(JenisTitik.Gerbang, SGerbang(g, n++), Palette.Gold);
                t.tujuan = ke;
                BangunGerbangDistrik(t.s, g.jenis, ke);
            }

            int beacon = 0, trap = 0;
            foreach (var a in MRAktivitasJelajah.Katalog.aktivitas)
            {
                if (a.distrik != id) continue;
                if (a.jenis == "beacon" && (a.misi == "sprint" || a.misi == "timetrial"))   // beacon kontrak kejaran dibuang
                {
                    var t = TambahTitik(JenisTitik.Beacon, MRAktivitasJelajah.PosisiS(a.splineS, 0.13f + 0.5f * beacon++, spline.Length), Palette.Cyan);
                    t.aktivitas = a;
                    Pilar(t.s, Palette.Cyan, a.misi == "sprint" ? "SPRINT A-B" : "TIME TRIAL");
                }
                else if (a.jenis == "speedtrap")
                {
                    var t = TambahTitik(JenisTitik.Speedtrap, MRAktivitasJelajah.PosisiS(a.splineS, 0.26f + 0.36f * trap++, spline.Length), Color.red);
                    t.aktivitas = a;
                    BangunRadar(t.s, a.targetKmh);
                }
            }

            var daftar = new List<MRAktivitasLanjutData>();
            foreach (var a in MRAktivitasJelajah.Katalog.aktivitasLanjutan) if (a.distrik == id) daftar.Add(a);
            for (int i = 0; i < daftar.Count; i++)
            {
                var t = TambahTitik(JenisTitik.Lanjut, PanjangS(spline.Length * (0.33f + 0.34f * i)), Palette.Magenta);
                t.lanjut = daftar[i];
                Pilar(t.s, Palette.Magenta, daftar[i].nama);
            }
            if (daftar.Count > 0)
            {
                var t = TambahTitik(JenisTitik.Bergilir, PanjangS(spline.Length * 0.94f), Color.white);
                t.lanjut = MRAktivitasLanjut.Bergilir(daftar.ToArray(), MRAktivitasLanjut.Hari(), GameSave.Data.kontrakGiliranKe);
                Pilar(t.s, Color.white, "MISI HARIAN");
            }
        }

        Titik TambahTitik(JenisTitik jenis, float s, Color warna)
        {
            var t = new Titik { jenis = jenis, s = s };
            t.dot = Img(minimapDots, "DotE", Vector2.zero, Vector2.zero, new Vector2(-7, -7), new Vector2(7, 7), warna);
            t.dot.raycastTarget = false;
            if (jenis != JenisTitik.Gerbang) t.dot.sprite = UiKit.Circle;
            spline.SampleAt(s, out var p, out _, out _);
            t.dot.rectTransform.anchorMin = t.dot.rectTransform.anchorMax = WorldToMap(p);
            titik.Add(t);
            return t;
        }

        Transform AkarTitik(float s)
        {
            spline.SampleAt(s, out var p, out var tg, out _);
            var go = new GameObject("Titik");
            go.transform.SetParent(akarIsiDistrik.transform, false);
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(tg.x, tg.z) * Mathf.Rad2Deg, 0f);
            return go.transform;
        }

        // pilar di tepi kiri-kanan jalan + garis lantai: bisa dilewati, berhenti pelan untuk memulai
        void Pilar(float s, Color c, string nama)
        {
            var a = AkarTitik(s);
            var m = Res.FxMat("MR_Pilar", new Color(c.r, c.g, c.b, 0.55f));
            for (int x = -1; x <= 1; x += 2)
                MRPartRig.Balok(a, new Vector3(x * (roadHalf - 0.3f), 3f, 0f), new Vector3(0.3f, 6f, 0.3f), m);
            MRPartRig.Balok(a, new Vector3(0f, 0.08f, 0f), new Vector3(roadHalf * 2f - 0.8f, 0.04f, 0.5f), m);
            MRPartRig.Tulisan(a, nama, new Vector3(0f, 4.6f, 0f), 0f, 0.11f, c);
        }

        void BangunRadar(float s, float kmh)
        {
            var a = AkarTitik(s);
            var tiang = MRPartRig.Bahan("RadarTiang", new Color(0.25f, 0.27f, 0.3f), 0.8f, 0.5f);
            float x = roadHalf + 0.6f;
            MRPartRig.Balok(a, new Vector3(-x, 2.8f, 0f), new Vector3(0.3f, 5.6f, 0.3f), tiang);
            MRPartRig.Balok(a, new Vector3(x, 2.8f, 0f), new Vector3(0.3f, 5.6f, 0.3f), tiang);
            MRPartRig.Balok(a, new Vector3(0f, 5.6f, 0f), new Vector3(x * 2f, 0.3f, 0.4f), tiang);
            MRPartRig.Balok(a, new Vector3(0f, 5.2f, 0f), new Vector3(0.8f, 0.4f, 0.5f), Res.FxMat("MR_Radar", Color.red));
            MRPartRig.Tulisan(a, $"RADAR {kmh:0} KM/J", new Vector3(0f, 6.4f, -0.25f), 0f, 0.13f, Color.white);
        }

        void BangunGerbangDistrik(float s, string jenis, MRDistrikId ke)
        {
            var a = AkarTitik(s);
            var beton = MRPartRig.Bahan("GerbangBeton", new Color(0.23f, 0.25f, 0.29f), 0.1f, 0.25f);
            var neon = Res.FxMat("MR_GerbangNeon", Palette.Gold);
            float x = roadHalf + 1.4f;
            if (jenis == "terowongan")
                for (int i = 0; i < 5; i++)
                {
                    float z = (i - 2) * 4f;
                    MRPartRig.Balok(a, new Vector3(-x, 3f, z), new Vector3(1.2f, 6f, 3.6f), beton);
                    MRPartRig.Balok(a, new Vector3(x, 3f, z), new Vector3(1.2f, 6f, 3.6f), beton);
                    MRPartRig.Balok(a, new Vector3(0f, 6.4f, z), new Vector3(x * 2f + 1.2f, 0.9f, 3.6f), beton);
                    MRPartRig.Balok(a, new Vector3(0f, 5.85f, z), new Vector3(1.6f, 0.1f, 0.4f), neon);
                }
            else
                for (int i = 0; i < 6; i++)
                {
                    float z = (i - 2.5f) * 4f, tinggi = 3f + 3.4f * Mathf.Sin((i + 0.5f) / 6f * Mathf.PI);
                    for (int sisi = -1; sisi <= 1; sisi += 2)
                    {
                        MRPartRig.Balok(a, new Vector3(sisi * x, tinggi * 0.5f, z), new Vector3(0.35f, tinggi, 0.35f), beton);
                        MRPartRig.Balok(a, new Vector3(sisi * x, tinggi, z), new Vector3(0.4f, 0.3f, 4.1f), beton);
                        MRPartRig.Balok(a, new Vector3(sisi * x, 1f, z), new Vector3(0.18f, 0.18f, 4f), neon);
                    }
                }
            MRPartRig.Tulisan(a, "▶ " + MRDistrik.Nama(ke).ToUpper(), new Vector3(0f, 7.6f, -10.2f), 0f, 0.16f, Palette.Gold);
        }

        // dipanggil UpdateJelajah setelah posisi pemain diperbarui
        void UpdateIsiDistrik(float dt)
        {
            float s = spline.CumLen[playerIdx];
            float maju = MRPolisiGerak.Selisih(sLalu, s, spline.Length);
            float driftPoin = Mathf.Max(0f, player.DriftScore - driftLalu);
            driftLalu = player.DriftScore;
            bool dikejar = MRGerbangC.SedangDikejar;
            safeHouse.Tick(dt, dikejar);

            if (sesiAktivitas != null) UpdateSesiAktivitas(dt, Mathf.Abs(maju) < 40f ? maju : 0f, driftPoin);
            adaBentur = false;

            float laju = player.Vel.magnitude;
            string ajakan = "";
            foreach (var t in titik)
            {
                float jarak = Mathf.Abs(MRPolisiGerak.Selisih(s, t.s, spline.Length));
                if (t.jenis == JenisTitik.Gerbang)
                {
                    if (jarak < 90f && jarak > 12f) ajakan = $"▶ {MRDistrik.Nama(t.tujuan).ToUpper()} {jarak:0} m";
                    if (MRAktivitasJelajah.Melintas(sLalu, s, t.s, spline.Length) && streaming.Minta(MRDistrik.Aktif, t.tujuan))
                    {
                        sesiAktivitas = null;   // aktivitas lokal tidak ikut pindah
                        PlayBeep(990f);
                        break;
                    }
                }
                else if (t.jenis == JenisTitik.Speedtrap)
                {
                    if (!MRAktivitasJelajah.Melintas(sLalu, s, t.s, spline.Length)) continue;
                    float kmh = player.SpeedKmh;
                    if (MRAktivitasJelajah.KlaimSpeedtrap(t.aktivitas, kmh, out int koin, out int bounty))
                    {
                        Pesan($"RADAR {kmh:0} km/j • +{koin:N0} koin");
                        RefreshCoins(); PlayBeep(1320f);
                    }
                    else Pesan($"RADAR {kmh:0} km/j" + (kmh < t.aktivitas.targetKmh ? $" • target {t.aktivitas.targetKmh:0}" : " • sudah diklaim sesi ini"));
                }
                else
                {
                    if (jarak > 18f) t.siap = true;
                    if (jarak > 7f) { t.tahan = 0f; continue; }
                    if (sesiAktivitas != null || !t.siap) continue;
                    string nama = t.jenis == JenisTitik.Beacon ? "misi" : t.lanjut.nama;
                    if (t.jenis == JenisTitik.Bergilir && MRAktivitasLanjut.BergilirSudahHariIni(MRAktivitasLanjut.Hari()))
                    { ajakan = "Misi harian sudah selesai. Datang lagi besok."; continue; }
                    if (laju > 4f) { ajakan = "Pelankan untuk memulai " + nama; t.tahan = 0f; continue; }
                    ajakan = "Tahan sebentar…";
                    t.tahan += dt;
                    if (t.tahan < 0.7f) continue;
                    t.tahan = 0f; t.siap = false;
                    MulaiDiTitik(t);
                    if (!MRGerbangB.SedangJelajah) return;   // misi pindah ke sprint / time trial
                    break;
                }
            }
            sLalu = s;
            if (sesiAktivitas == null) hudAktivitas.text = ajakan;
        }

        void MulaiDiTitik(Titik t)
        {
            PlayBeep(1180f);
            if (t.jenis == JenisTitik.Beacon)
            {
                if (t.aktivitas.misi == "sprint") MulaiTantangan(MRJenisTantangan.Sprint);
                else if (t.aktivitas.misi == "timetrial") MulaiTantangan(MRJenisTantangan.TimeTrial);
                // misi kontrak kejaran dibuang total
                return;
            }
            var data = t.jenis == JenisTitik.Bergilir
                ? MRAktivitasLanjut.Bergilir(System.Array.FindAll(MRAktivitasJelajah.Katalog.aktivitasLanjutan,
                    a => a.distrik == MRDistrik.IdTeks(MRDistrik.Aktif)), MRAktivitasLanjut.Hari(), GameSave.Data.kontrakGiliranKe)
                : t.lanjut;
            sesiAktivitas = new MRSesiAktivitas(data);
            float rekor = MRAktivitasLanjut.Rekor(data.id);
            Pesan(data.nama + " MULAI!" + (rekor > 0f ? data.jenis == "drift" ? $"  rekor {rekor:0}" : $"  rekor {rekor:0.0} dtk" : ""));
        }

        void UpdateSesiAktivitas(float dt, float maju, float driftPoin)
        {
            var x = sesiAktivitas;
            x.Tick(dt, maju, driftPoin, adaBentur);
            hudAktivitas.text = x.Progres();
            if (x.Status == MRStatusAktivitas.Berjalan) return;
            sesiAktivitas = null;
            if (x.Status == MRStatusAktivitas.Gagal) { Pesan($"GAGAL • {x.Alasan} • masuk lagi ke pilar untuk ulang"); PlayBeep(330f); }
            else if (MRAktivitasLanjut.Klaim(x, MRAktivitasLanjut.Hari(), out int koin, out bool rekor))
            {
                Pesan($"BERHASIL! +{koin:N0} koin" + (rekor ? " • REKOR BARU" : ""));
                RefreshCoins(); PlayBeep(1320f);
            }
            else Pesan("Berhasil, tetapi hadiah tidak tersimpan");
        }
    }
}
