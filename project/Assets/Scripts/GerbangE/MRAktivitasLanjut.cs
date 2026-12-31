// =============================================================================
//  Gerbang E (E5): drift target, duel drag, kurir, kru (estafet), tantangan
//  bersih, kontrak bergilir offline, rekor pribadi lokal. Logika murni.
//  Kontrak bergilir memakai tanggal perangkat: bukan anti-cheat (§10).
//  Ghost replay sengaja tidak ada (§15 jangka panjang).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public enum MRJenisAktivitasLanjut
    {
        DriftTarget, DuelDrag, KurirBerisiko, BalapanKru,
        TantanganBersih, KontrakBergilir, RekorPribadi
    }

    [Serializable]
    public class MRAktivitasLanjutData
    {
        public string id;
        public string jenis;           // drift | drag | kurir | kru | bersih | bergilir
        public string distrik;
        public string nama;
        public float targetSkor;       // drift: poin; bersih: benturan maks
        public float batasDetik;
        public float jarakMeter;
        public int hadiahKoin;
    }

    public enum MRStatusAktivitas { Berjalan, Berhasil, Gagal }

    public class MRSesiAktivitas
    {
        public const int PaketMaksBentur = 3, LegKru = 3;
        public readonly MRAktivitasLanjutData Data;
        public MRStatusAktivitas Status { get; private set; }
        public float Waktu { get; private set; }
        public float Skor { get; private set; }
        public float Jarak { get; private set; }     // kemajuan bersih terjauh
        public int Benturan { get; private set; }
        public string Alasan { get; private set; } = "";
        float posisi, tertunda, jedaBentur, waktuLeg;
        int leg, arah;
        public bool Diklaim;

        public MRSesiAktivitas(MRAktivitasLanjutData d) { Data = d; }

        // maju = meter searah jalan pada tick ini (boleh negatif); driftPoin >= 0
        public void Tick(float dt, float maju, float driftPoin, bool bentur)
        {
            if (Status != MRStatusAktivitas.Berjalan) return;
            Waktu += dt; waktuLeg += dt;
            jedaBentur -= dt;
            if (bentur && jedaBentur <= 0f) { Benturan++; jedaBentur = 0.8f; tertunda = 0f; }

            posisi += maju;
            if (arah == 0 && Mathf.Abs(posisi) > 15f) arah = posisi > 0f ? 1 : -1;
            float jauh = arah == 0 ? 0f : posisi * arah;
            tertunda += driftPoin;
            if (jauh > Jarak)
            {
                Jarak = jauh;
                Skor += tertunda;    // poin drift hanya sah bila benar-benar maju (bukan donat)
                tertunda = 0f;
            }

            switch (Data.jenis)
            {
                case "drift":
                    if (Skor >= Data.targetSkor) Selesai(true, "");
                    else if (Waktu >= Data.batasDetik) Selesai(false, "Waktu habis");
                    break;
                case "kurir":
                    if (Benturan >= PaketMaksBentur) Selesai(false, "Paket rusak");
                    else CekJarak();
                    break;
                case "bersih":
                    if (Benturan > Data.targetSkor) Selesai(false, "Terlalu banyak benturan");
                    else CekJarak();
                    break;
                case "kru":
                    float perLeg = Data.jarakMeter / LegKru;
                    if (Jarak >= perLeg * (leg + 1)) { leg++; waktuLeg = 0f; }
                    if (leg >= LegKru) Selesai(true, "");
                    else if (waktuLeg >= Data.batasDetik / LegKru) Selesai(false, "Leg estafet terlambat");
                    break;
                default:
                    CekJarak();
                    break;
            }
        }

        void CekJarak()
        {
            if (Data.jarakMeter > 0f && Jarak >= Data.jarakMeter) Selesai(true, "");
            else if (Data.batasDetik > 0f && Waktu >= Data.batasDetik) Selesai(false, "Waktu habis");
        }

        void Selesai(bool ok, string alasan)
        {
            Status = ok ? MRStatusAktivitas.Berhasil : MRStatusAktivitas.Gagal;
            Alasan = alasan;
        }

        public string Progres()
        {
            float sisa = Mathf.Max(0f, Data.batasDetik - Waktu);
            switch (Data.jenis)
            {
                case "drift": return $"{Data.nama}  {Skor:0}/{Data.targetSkor:0} poin • {sisa:0} dtk";
                case "kurir": return $"{Data.nama}  {Jarak:0}/{Data.jarakMeter:0} m • {sisa:0} dtk • paket {PaketMaksBentur - Benturan}/{PaketMaksBentur}";
                case "bersih": return $"{Data.nama}  {Jarak:0}/{Data.jarakMeter:0} m • {sisa:0} dtk • benturan {Benturan}/{Data.targetSkor:0}";
                case "kru": return $"{Data.nama}  leg {Mathf.Min(LegKru, leg + 1)}/{LegKru} • {Mathf.Max(0f, Data.batasDetik / LegKru - waktuLeg):0} dtk";
                default: return $"{Data.nama}  {Jarak:0}/{Data.jarakMeter:0} m • {sisa:0} dtk";
            }
        }
    }

    public static class MRAktivitasLanjut
    {
        public static bool DriftTargetLulus(float skor, float target)
            => target > 0f && skor >= target;

        public static string Hari() => DateTime.Now.ToString("yyyy-MM-dd");

        // kontrak bergilir: salah satu aktivitas, target diperketat, hadiah 1,5x
        public static MRAktivitasLanjutData Bergilir(MRAktivitasLanjutData[] daftar, string hari, int ke)
        {
            if (daftar == null || daftar.Length == 0) return null;
            int h = 0;
            foreach (var c in hari) h = (h * 31 + c) & 0xffff;
            var a = daftar[(h + Mathf.Max(0, ke)) % daftar.Length];
            return new MRAktivitasLanjutData
            {
                id = "bergilir_" + a.id, jenis = a.jenis, distrik = a.distrik, nama = "KONTRAK HARIAN: " + a.nama,
                targetSkor = a.jenis == "drift" ? a.targetSkor * 1.1f : a.targetSkor,
                batasDetik = a.jenis == "drift" ? a.batasDetik : a.batasDetik * 0.92f,
                jarakMeter = a.jarakMeter,
                hadiahKoin = Mathf.RoundToInt(a.hadiahKoin * 1.5f),
            };
        }

        public static bool BergilirSudahHariIni(string hari) => GameSave.Data.kontrakGiliranTanggal == hari;

        public static float Rekor(string id)
        {
            var d = GameSave.Data;
            int i = Array.IndexOf(d.rekorId, id);
            return i >= 0 && i < d.rekorNilai.Length ? d.rekorNilai[i] : 0f;
        }

        // satu sesi = paling banyak satu klaim. Ulangan hanya 40% hadiah.
        public static bool Klaim(MRSesiAktivitas s, string hari, out int koin, out bool rekorBaru)
        {
            koin = 0; rekorBaru = false;
            if (s == null || s.Diklaim || s.Status != MRStatusAktivitas.Berhasil) return false;
            var d = GameSave.Data;
            var a = s.Data;
            bool bergilir = a.id.StartsWith("bergilir_");
            if (bergilir && BergilirSudahHariIni(hari)) return false;
            bool ulang = !bergilir && Array.IndexOf(d.aktivitasSelesai, a.id) >= 0;
            int hadiah = Mathf.RoundToInt(a.hadiahKoin * (ulang ? MRAktivitasJelajah.PengaliUlang : 1f));

            var selesai = d.aktivitasSelesai; var rid = d.rekorId; var rn = d.rekorNilai;
            var tgl = d.kontrakGiliranTanggal; int ke = d.kontrakGiliranKe;
            bool skorTinggi = a.jenis == "drift";                  // drift: makin tinggi makin baik
            float nilai = skorTinggi ? s.Skor : s.Waktu;           // lainnya: waktu tercepat
            float lama = Rekor(a.id);
            bool baru = lama <= 0f || (skorTinggi ? nilai > lama : nilai < lama);
            if (baru)
            {
                int i = Array.IndexOf(rid, a.id);
                if (i < 0) { d.rekorId = MRSaveV4.Tambah(rid, a.id); d.rekorNilai = MRSaveV4.Tambah(rn, nilai); }
                else { d.rekorNilai = (float[])rn.Clone(); d.rekorNilai[i] = nilai; }
            }
            d.coins += hadiah;
            if (bergilir) { d.kontrakGiliranTanggal = hari; d.kontrakGiliranKe++; }
            else if (!ulang) d.aktivitasSelesai = MRSaveV4.Tambah(selesai, a.id);
            if (!GameSave.Store())
            {
                d.coins -= hadiah; d.aktivitasSelesai = selesai; d.rekorId = rid; d.rekorNilai = rn;
                d.kontrakGiliranTanggal = tgl; d.kontrakGiliranKe = ke;
                return false;
            }
            s.Diklaim = true;
            koin = hadiah; rekorBaru = baru;
            return true;
        }
    }
}
