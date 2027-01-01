// =============================================================================
//  Midnight Rush - Bukit Halimun: penyambungan ke Bootstrap (partial).
//  Tanah becek, tanjakan, mobil kotor, Jelajah Halimun. Tetap satu jalur StartRace().
// =============================================================================
using MidnightRush.Arenas;
using UnityEngine;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        bool jelajahHalimun;        // bebas di rute Bukit Halimun: tanpa lawan/finis
        int hintRute = -1;
        bool diGenangan;

        bool DiBukit => builtArena == MRArenaResmi.Bukit;

        void StartJelajahHalimun()
        {
            ResetModeP9();
            AkhiriJelajah();
            duelAktif = false;
            autoplay = false;
            tantangan = MRJenisTantangan.Tidak;
            MRGerbangB.Mode = MRGameMode.Balap;   // bukan distrik lama (tanpa bengkel/traffic)
            jelajahHalimun = true;
            StartRace();
            if (screen != Screen.Balap) jelajahHalimun = false;
        }

        // Jarak data rute -> jarak spline (keduanya beda sedikit karena resampling).
        float JarakSpline(float jarakRute)
        {
            var p = ArenaBukitHalimun.Load().Titik(jarakRute);
            return spline.CumLen[spline.NearestIndex(p, 0, spline.Count)];
        }

        void BangunDuniaBukit()
        {
            var def = ArenaDefs.Get(ArenaId.BukitHalimun);
            var route = ArenaBukitHalimun.Load();
            trackRoot = new GameObject("MR_Arena_" + def.key);
            spline = new Spline(def.controlPoints(), 48, terbuka: true);
            startOffset = JarakSpline(route.startS);
            roadLimit = def.halfWidth + def.shoulder * 0.55f; roadHalf = def.halfWidth;
            aiMaxSpeed = def.aiMaxSpeed;
            // banner WEB DEVELOPER di lapangan start, menghadap grid
            spline.SampleAt(startOffset - 13f, out var gp, out var gt, out _);
            Vector3 gr = Vector3.Cross(Vector3.up, gt).normalized;
            StartBanner.Place(trackRoot.transform, gp, gt, gr, def.halfWidth + def.shoulder + 1.2f, gp.y, ahead: 27f, side: 1f, suffix: "_" + def.key);
        }

        // dipanggil tiap frame sebelum fisika pemain
        void FisikaPermukaan()
        {
            if (!DiBukit)
            {
                player.PermukaanGrip = player.TraksiMul = player.RemMul = player.LajuMul = 1f;
                player.Hambatan = player.Kemiringan = 0f;
                diGenangan = false;
                return;
            }
            var route = ArenaBukitHalimun.Load();
            float lat = spline.Lateral(player.Pos, playerIdx);
            float s = route.JarakRute(player.Pos, ref hintRute);
            diGenangan = route.DiGenangan(lat - 0.9f, s) || route.DiGenangan(lat + 0.9f, s);
            bool diRumput = Mathf.Abs(lat) > route.setengahLebar;
            player.PermukaanGrip = diGenangan ? ArenaBukitHalimun.GripGenangan
                : diRumput ? ArenaBukitHalimun.GripLumpur * 0.9f : ArenaBukitHalimun.GripLumpur;
            player.TraksiMul = ArenaBukitHalimun.Traksi;
            player.RemMul = ArenaBukitHalimun.Rem;
            player.LajuMul = ArenaBukitHalimun.LajuMaks;
            player.Hambatan = diGenangan ? ArenaBukitHalimun.HambatanGenangan : 0f;

            Vector3 t = spline.Tangents[spline.Wrap(playerIdx)];
            var datar = new Vector3(t.x, 0f, t.z);
            float h = datar.magnitude;
            player.Kemiringan = h > 0.1f ? t.y / h * Vector3.Dot(player.Forward, datar / h) : 0f;
        }

        // ketinggian jalan yang mulus di bawah mobil pemain
        float TinggiJalan()
        {
            if (DiBukit)
            {
                var route = ArenaBukitHalimun.Load();
                return route.Titik(route.JarakRute(player.Pos, ref hintRute)).y;
            }
            spline.SampleAt(playerProgress, out var p, out _, out _);
            return p.y;
        }

        // mobil ikut mendongak/menunduk sesuai tanjakan
        Quaternion RotasiMobil(float jarakSpline, float yaw)
        {
            if (!DiBukit) return Quaternion.Euler(0f, yaw, 0f);
            spline.SampleAt(jarakSpline, out _, out var t, out _);
            var datar = new Vector3(t.x, 0f, t.z);
            float h = Mathf.Max(0.1f, datar.magnitude);
            var hadap = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float naik = t.y / h * Vector3.Dot(hadap, datar / h);
            return Quaternion.Euler(-Mathf.Atan(naik) * Mathf.Rad2Deg, yaw, 0f);
        }

        void UpdateLumpur(float dt)
        {
            if (!DiBukit || phase != RacePhase.Racing) return;
            if (playerRig != null) MRLumpurMobil.Pasang(playerRig).Tambah(player.SpeedForward, diGenangan, dt);
            foreach (var ai in aiCars)
                if (ai.Rig != null) MRLumpurMobil.Pasang(ai.Rig).Tambah(ai.Speed, false, dt);
        }

        void BersihkanLumpur()
        {
            hintRute = -1;
            // grip kembali ke aspal; FisikaPermukaan mengisinya lagi tiap frame di Bukit
            player.PermukaanGrip = player.TraksiMul = player.RemMul = player.LajuMul = 1f;
            player.Hambatan = player.Kemiringan = 0f;
            if (playerRig == null) return;
            var m = playerRig.GetComponent<MRLumpurMobil>();
            if (m != null) m.Bersihkan();
        }

        string TeksKetinggian => DiBukit ? $"  •  {ArenaBukitHalimun.Load().Mdpl(player.Pos):0} mdpl" : "";
    }
}
