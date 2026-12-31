// =============================================================================
//  Gerbang E (E4): beacon misi, bengkel safe house, speedtrap tol.
//  Data: Resources/GerbangE/aktivitas.json. Bounty = skor progres (bukan mata
//  uang). Speedtrap: sekali per sesi aplikasi per titik; setelah pernah lulus
//  koin & bounty berikutnya hanya 40% (anti farming §12).
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public enum MRJenisAktivitas { BeaconMisi, BengkelSafeHouse, Speedtrap }

    [Serializable]
    public class MRAktivitasData
    {
        public string id;
        public string jenis;           // beacon | bengkel | speedtrap
        public string distrik;
        public float splineS = -1f;
        public float targetKmh;
        public int hadiahKoin;
        public int hadiahBounty;
        public string misi;            // beacon: kontrak | sprint | timetrial
    }

    [Serializable]
    public class MRAktivitasKatalog
    {
        public MRAktivitasData[] aktivitas;
        public MRAktivitasLanjutData[] aktivitasLanjutan;
    }

    public static class MRAktivitasJelajah
    {
        public const float PengaliUlang = 0.4f;
        public static MRAktivitasKatalog Katalog { get; private set; } = Kosong();
        static readonly HashSet<string> sudahSesi = new HashSet<string>();

        static MRAktivitasKatalog Kosong() => new MRAktivitasKatalog
        { aktivitas = new MRAktivitasData[0], aktivitasLanjutan = new MRAktivitasLanjutData[0] };

        public static void MuatKatalog()
        {
            var ta = Resources.Load<TextAsset>("GerbangE/aktivitas");
            MRAktivitasKatalog k = null;
            try { if (ta != null) k = JsonUtility.FromJson<MRAktivitasKatalog>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[MR_AKTIVITAS] " + e.Message); }
            Katalog = k ?? Kosong();
            if (Katalog.aktivitas == null) Katalog.aktivitas = new MRAktivitasData[0];
            if (Katalog.aktivitasLanjutan == null) Katalog.aktivitasLanjutan = new MRAktivitasLanjutData[0];
        }

        public static void ResetSesi() => sudahSesi.Clear();

        public static bool AdaBengkel(MRDistrikId d)
        {
            foreach (var a in Katalog.aktivitas)
                if (a.jenis == "bengkel" && a.distrik == MRDistrik.IdTeks(d)) return true;
            return Katalog.aktivitas.Length == 0;   // katalog rusak: bengkel tetap ada
        }

        public static bool SpeedtrapLulus(MRAktivitasData a, float kmhPemain)
            => a != null && a.targetKmh > 0f && kmhPemain >= a.targetKmh;

        // posisi otomatis (splineS < 0): tersebar pada pecahan panjang jalan
        public static float PosisiS(float splineS, float pecahan, float panjang)
        {
            float s = splineS >= 0f ? splineS : pecahan * panjang;
            return ((s % panjang) + panjang) % panjang;
        }

        // titik target dilewati antara dua posisi berurutan (dua arah)
        public static bool Melintas(float sLalu, float s, float target, float panjang)
        {
            float gerak = MRPolisiGerak.Selisih(sLalu, s, panjang);
            if (gerak == 0f || Mathf.Abs(gerak) > 40f) return false;   // teleport tidak dihitung
            float ke = MRPolisiGerak.Selisih(sLalu, target, panjang);
            return gerak > 0f ? ke > 0f && ke <= gerak : ke < 0f && ke >= gerak;
        }

        public static bool KlaimSpeedtrap(MRAktivitasData a, float kmh, out int koin, out int bounty)
        {
            koin = bounty = 0;
            if (!SpeedtrapLulus(a, kmh) || sudahSesi.Contains(a.id)) return false;
            var d = GameSave.Data;
            bool ulang = Array.IndexOf(d.aktivitasSelesai, a.id) >= 0;
            float p = ulang ? PengaliUlang : 1f;
            int k = Mathf.RoundToInt(a.hadiahKoin * p), b = Mathf.RoundToInt(a.hadiahBounty * p);
            var lama = d.aktivitasSelesai;
            d.coins += k; d.bounty += b;
            if (!ulang) d.aktivitasSelesai = MRSaveV4.Tambah(lama, a.id);
            if (!GameSave.Store()) { d.coins -= k; d.bounty -= b; d.aktivitasSelesai = lama; return false; }
            sudahSesi.Add(a.id);
            koin = k; bounty = b;
            return true;
        }
    }

    // safe house terbuka hanya setelah tidak dikejar DAN cooldown habis
    public class MRSafeHouse
    {
        public const float DetikCooldown = 6f;
        public float Sisa { get; private set; }
        public void Tick(float dt, bool dikejar) => Sisa = dikejar ? DetikCooldown : Mathf.Max(0f, Sisa - dt);
        public bool Boleh(bool dikejar) => !dikejar && Sisa <= 0f;
        public void Reset() => Sisa = 0f;
    }
}
