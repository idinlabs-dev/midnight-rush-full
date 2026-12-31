// =============================================================================
//  Midnight Rush - ArenaCikampekPurwakarta.cs
//  Arena ke-5: Cikampek -> Purwakarta, point-to-point, mengikuti jalan arteri asli
//  (Ahmad Yani - Cikopo - Cibungur - Veteran - Sudirman - RE. Martadinata).
//  Rute dan tata letak dihitung offline oleh tools/buat_rute.py dari data
//  OpenStreetMap (ODbL, (c) OpenStreetMap contributors) dan disimpan di
//  Resources/ArenaCikampek/World/route.txt + layout.txt.
// =============================================================================
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MidnightRush.Arenas
{
    public static class ArenaCikampekPurwakarta
    {
        public const string Key = "cikampek_purwakarta";
        public const string DisplayName = "Cikampek - Purwakarta";
        public const string Subtitle = "Rute asli OSM • 5,7 km sekali jalan";
        public const string Attribution = "Peta arena Cikampek-Purwakarta © OpenStreetMap contributors (ODbL).";
        public const string WorldPath = "ArenaCikampek/World/";

        public static readonly Vector2 CikampekLatLon = new Vector2(-6.413f, 107.447f);

        public struct Zone { public float from, to; public bool town; }

        public class Route
        {
            public float start, finish, visibleFrom, visibleTo;
            public Vector3[] points;
            public Zone[] zones;
        }

        static Route route;

        public static Route Load()
        {
            if (route != null) return route;
            var ta = Resources.Load<TextAsset>(WorldPath + "route");
            if (ta == null) throw new System.InvalidOperationException("[MR_CK] route.txt tidak ditemukan");
            var inv = CultureInfo.InvariantCulture;
            var r = new Route();
            var pts = new List<Vector3>();
            var zones = new List<Zone>();
            foreach (var line in ta.text.Split('\n'))
            {
                var f = line.Trim().Split(' ');
                if (f[0] == "R")
                {
                    r.start = float.Parse(f[1], inv); r.finish = float.Parse(f[2], inv);
                    r.visibleFrom = float.Parse(f[3], inv); r.visibleTo = float.Parse(f[4], inv);
                }
                else if (f[0] == "Z")
                    zones.Add(new Zone { from = float.Parse(f[1], inv), to = float.Parse(f[2], inv), town = f[3] == "1" });
                else if (f[0] == "P")
                    pts.Add(new Vector3(float.Parse(f[1], inv), 0f, float.Parse(f[2], inv)));
            }
            r.points = pts.ToArray();
            r.zones = zones.ToArray();
            route = r;
            return r;
        }

        // Meter lokal (x = timur, z = utara) dengan asal di Cikampek.
        public static Vector3 LatLonToLocal(double lat, double lon)
        {
            const double R = 6371000.0;
            double lat0 = CikampekLatLon.x * System.Math.PI / 180.0;
            double x = (lon - CikampekLatLon.y) * System.Math.PI / 180.0 * R * System.Math.Cos(lat0);
            double z = (lat - CikampekLatLon.x) * System.Math.PI / 180.0 * R;
            return new Vector3((float)x, 0f, (float)z);
        }

        public static Vector3[] ControlPoints() => Load().points;

        public static ArenaDef Def() => new ArenaDef
        {
            id = ArenaId.CikampekPurwakarta, key = Key, displayName = DisplayName, subtitle = Subtitle,
            laps = 1, halfWidth = 5.5f, shoulder = 1.5f, lanes = 4, centerYellow = true,
            aiMaxSpeed = 64f, aiLatAcc = 10f,
            thumbTop = new Color(0.45f, 0.65f, 0.95f), thumbBottom = new Color(0.30f, 0.42f, 0.20f),
            controlPoints = ControlPoints
        };
    }
}
