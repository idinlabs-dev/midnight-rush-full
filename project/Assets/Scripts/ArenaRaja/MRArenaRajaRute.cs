// Rute arena Raja: Resources/ArenaRaja/rajaNN/route.txt (dari OSM, dibuat tools/buat_arena_raja.py).
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MidnightRush.Arenas
{
    public sealed class MRArenaRajaRute
    {
        public float startS, finishS;   // meter sepanjang titik rute
        public Vector3[] titik;

        static readonly Dictionary<string, MRArenaRajaRute> cache = new Dictionary<string, MRArenaRajaRute>();

        public static MRArenaRajaRute Urai(string teks)
        {
            var inv = CultureInfo.InvariantCulture;
            var r = new MRArenaRajaRute();
            var pts = new List<Vector3>();
            foreach (var baris in teks.Split('\n'))
            {
                var f = baris.Trim().Split(' ');
                if (f[0] == "R") { r.startS = float.Parse(f[1], inv); r.finishS = float.Parse(f[2], inv); }
                else if (f[0] == "P") pts.Add(new Vector3(float.Parse(f[1], inv), 0f, float.Parse(f[2], inv)));
            }
            if (pts.Count < 4 || r.finishS <= r.startS) throw new System.InvalidOperationException("[MR_RAJA] route.txt rusak");
            r.titik = pts.ToArray();
            return r;
        }

        public static MRArenaRajaRute Muat(MRArenaRajaInfo info)
        {
            if (cache.TryGetValue(info.folder, out var r)) return r;
            var ta = Resources.Load<TextAsset>(info.folder + "route");
            if (ta == null) throw new System.InvalidOperationException("[MR_RAJA] route.txt hilang: " + info.folder);
            return cache[info.folder] = Urai(ta.text);
        }

        public Vector3 Titik(float s)
        {
            for (int i = 1; i < titik.Length; i++)
            {
                float L = Vector3.Distance(titik[i - 1], titik[i]);
                if (s <= L) return Vector3.Lerp(titik[i - 1], titik[i], L > 1e-4f ? s / L : 0f);
                s -= L;
            }
            return titik[titik.Length - 1];
        }

        public static ArenaDef Def(MRArenaRajaInfo a) => new ArenaDef
        {
            id = (ArenaId)a.arenaId, key = a.key, displayName = a.nama, subtitle = a.subjudul,
            laps = 1, halfWidth = a.setengahLebar, shoulder = a.bahu, lanes = a.lajur, centerYellow = true,
            aiMaxSpeed = a.aiMaxSpeed, aiLatAcc = a.aiLatAcc,
            thumbTop = new Color(a.cakrawala[0], a.cakrawala[1], a.cakrawala[2]),
            thumbBottom = new Color(a.ambTanah[0], a.ambTanah[1], a.ambTanah[2]),
            controlPoints = () => Muat(a).titik
        };
    }
}
