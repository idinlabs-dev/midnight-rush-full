// Sambungan arena Raja ke Bootstrap. Tetap satu jalur StartRace()/BangunDunia().
using MidnightRush.Arenas;
using UnityEngine;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        bool DiArenaRaja => MRArenaRajaDaftar.Ada(builtArena);

        void BangunDuniaRaja(MRArenaRajaInfo info)
        {
            var def = ArenaDefs.Get((ArenaId)info.arenaId);
            var rute = MRArenaRajaRute.Muat(info);
            trackRoot = new GameObject("MR_Arena_" + info.key);
            spline = new Spline(rute.titik, 6, terbuka: true);
            startOffset = JarakDiSpline(rute.Titik(rute.startS));
            roadLimit = def.halfWidth + def.shoulder * 0.55f; roadHalf = def.halfWidth;
            aiMaxSpeed = def.aiMaxSpeed;
            // banner WEB DEVELOPER di start, menghadap grid (StartBanner memverifikasi arah & tegaknya)
            spline.SampleAt(startOffset - 13f, out var gp, out var gt, out _);
            Vector3 gr = Vector3.Cross(Vector3.up, gt).normalized;
            StartBanner.Place(trackRoot.transform, gp, gt, gr, def.halfWidth + def.shoulder, gp.y, ahead: 27f, side: 1f, suffix: "_" + def.key);
            MidnightRush.World.MRArenaRajaDunia.Build(trackRoot, spline, info);
            Debug.Log($"[MR_RAJA] dunia {info.nama} panjang {spline.Length:0} m startOffset {startOffset:0}");
        }

        float JarakDiSpline(Vector3 p) => spline.CumLen[spline.NearestIndex(p, 0, spline.Count)];

        float FinisArenaRaja(int arenaIdx)
        {
            var info = MRArenaRajaDaftar.CariArena(arenaIdx);
            if (info == null) return 0f;
            var rute = MRArenaRajaRute.Muat(info);
            return JarakDiSpline(rute.Titik(rute.finishS));
        }
    }
}
