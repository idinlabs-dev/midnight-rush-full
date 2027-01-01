// =============================================================================
//  Midnight Rush - ArenaBukitHalimun.cs
//  Arena Bukit Halimun: Cicadas -> Ciptagelar (Kab. Sukabumi), sprint menanjak
//  satu arah di jalan tanah. Rute = OSM way 68360047 (ODbL), elevasi ASTER GDEM.
//  Data dibuat offline oleh tools/buat_bukit_halimun.py ->
//  Resources/ArenaBukit/World/{route.txt, seg_XXX.bytes}.
// =============================================================================
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MidnightRush.Arenas
{
    // Hanya dua arena yang bisa dimainkan. Indeks lama (0..3) di save, data Raja,
    // tantangan, dan kelas dipetakan ke sini supaya tidak perlu diubah satu-satu.
    public static class MRArenaResmi
    {
        public const int Cikampek = (int)ArenaId.CikampekPurwakarta;
        public const int Bukit = (int)ArenaId.BukitHalimun;

        public static int Petakan(int arena)
        {
            // Lokal: arena lama 0..3 sudah dihapus & save/data diarahkan ke
            // Cikampek; jangan hidupkan pemetaan Pegunungan/Gurun -> Bukit.
            return arena == Bukit ? Bukit : MRArenaRajaDaftar.Ada(arena) ? arena : Cikampek;
        }

        // pilihan pemain (save/menu): arena Raja hanya untuk duel, tidak pernah jadi pilihan bebas
        public static int PetakanPilihan(int arena) => arena == Bukit ? Bukit : Cikampek;

        public static bool SekaliJalan(int arena) => arena == Cikampek || arena == Bukit || MRArenaRajaDaftar.Ada(arena);
    }

    public static class ArenaBukitHalimun
    {
        public const string Key = "bukit_halimun";
        public const string DisplayName = "Bukit Halimun";
        public const string Subtitle = "Cicadas → Ciptagelar • 8,9 km • tanah becek";
        public const string Attribution = "Peta arena Bukit Halimun © OpenStreetMap contributors (ODbL), openstreetmap.org/way/68360047. Elevasi ASTER GDEM (NASA/METI).";
        public const string WorldPath = "ArenaBukit/World/";

        // Fisika tanah becek (Cikampek/aspal = 1 untuk semua).
        public const float GripLumpur = 0.55f;
        public const float GripGenangan = 0.40f;
        public const float Traksi = 0.80f;
        public const float Rem = 0.66f;
        public const float LajuMaks = 0.74f;
        public const float HambatanGenangan = 0.22f;

        public struct Genangan { public float u, v, ru, rv; }
        public struct Segmen { public int indeks; public Vector3 pusat; }

        public class Route
        {
            public float startS, finishS, setengahLebar, bahu, elevasiAwal;
            public Vector3[] points;
            public float[] jarak;
            public Segmen[] segmen;
            public Genangan[] genangan;

            // Jarak sepanjang rute (meter, koordinat data) dari posisi dunia.
            // hint = indeks titik terakhir (-1 = cari global).
            public float JarakRute(Vector3 pos, ref int hint)
            {
                int dari = 0, sampai = points.Length - 1;
                if (hint >= 0) { dari = Mathf.Max(0, hint - 12); sampai = Mathf.Min(points.Length - 1, hint + 12); }
                int best = dari; float bd = float.MaxValue;
                for (int i = dari; i <= sampai; i++)
                {
                    float d = (points[i] - pos).sqrMagnitude;
                    if (d < bd) { bd = d; best = i; }
                }
                if (hint >= 0 && bd > 900f) { hint = -1; return JarakRute(pos, ref hint); }
                hint = best;
                // proyeksikan ke ruas belakang DAN depan titik terdekat, ambil yang paling dekat
                float hasil = jarak[best]; float sisa = float.MaxValue;
                for (int i = Mathf.Max(0, best - 1); i <= Mathf.Min(points.Length - 2, best); i++)
                {
                    Vector3 ab = points[i + 1] - points[i];
                    float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(pos - points[i], ab) / ab.sqrMagnitude) : 0f;
                    float d = (points[i] + ab * t - pos).sqrMagnitude;
                    if (d < sisa) { sisa = d; hasil = Mathf.Lerp(jarak[i], jarak[i + 1], t); }
                }
                return hasil;
            }

            public Vector3 Titik(float s)
            {
                int lo = 0, hi = jarak.Length - 1;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    if (jarak[mid] <= s) lo = mid; else hi = mid - 1;
                }
                int j = Mathf.Min(lo + 1, points.Length - 1);
                float t = jarak[j] > jarak[lo] ? Mathf.Clamp01((s - jarak[lo]) / (jarak[j] - jarak[lo])) : 0f;
                return Vector3.Lerp(points[lo], points[j], t);
            }

            // lateral: + = kanan arah balap. Posisi genangan sama dengan yang dilukis di tekstur.
            public bool DiGenangan(float lateral, float s)
            {
                float u = lateral / (2f * setengahLebar) + 0.5f;
                if (u < 0f || u > 1f) return false;
                float v = Mathf.Repeat(s / 16f, 1f);
                foreach (var g in genangan)
                {
                    float du = (u - g.u) / g.ru, dv = (Mathf.Repeat(v - g.v + 0.5f, 1f) - 0.5f) / g.rv;
                    if (du * du + dv * dv <= 1f) return true;
                }
                return false;
            }

            public float Mdpl(Vector3 pos) => elevasiAwal + pos.y;
        }

        static Route route;

        public static Route Load()
        {
            if (route != null) return route;
            var ta = Resources.Load<TextAsset>(WorldPath + "route");
            if (ta == null) throw new System.InvalidOperationException("[MR_BUKIT] route.txt tidak ditemukan");
            var inv = CultureInfo.InvariantCulture;
            var r = new Route();
            var pts = new List<Vector3>(); var s = new List<float>();
            var seg = new List<Segmen>(); var gen = new List<Genangan>();
            foreach (var line in ta.text.Split('\n'))
            {
                var f = line.Trim().Split(' ');
                float F(int i) => float.Parse(f[i], inv);
                if (f[0] == "R") { r.startS = F(1); r.finishS = F(2); r.setengahLebar = F(3); r.bahu = F(4); r.elevasiAwal = F(5); }
                else if (f[0] == "P") { pts.Add(new Vector3(F(1), F(2), F(3))); s.Add(F(4)); }
                else if (f[0] == "S") seg.Add(new Segmen { indeks = int.Parse(f[1], inv), pusat = new Vector3(F(2), F(3), F(4)) });
                else if (f[0] == "G") gen.Add(new Genangan { u = F(1), v = F(2), ru = F(3), rv = F(4) });
            }
            if (pts.Count < 4 || seg.Count == 0) throw new System.InvalidOperationException("[MR_BUKIT] route.txt rusak");
            r.points = pts.ToArray(); r.jarak = s.ToArray(); r.segmen = seg.ToArray(); r.genangan = gen.ToArray();
            route = r;
            return r;
        }

        public static Vector3[] ControlPoints() => Load().points;

        public static ArenaDef Def() => new ArenaDef
        {
            id = ArenaId.BukitHalimun, key = Key, displayName = DisplayName, subtitle = Subtitle,
            laps = 1, halfWidth = 3.8f, shoulder = 0.9f, lanes = 1, centerYellow = false,
            aiMaxSpeed = 36f, aiLatAcc = 6f,
            thumbTop = new Color(0.66f, 0.72f, 0.72f), thumbBottom = new Color(0.22f, 0.30f, 0.14f),
            controlPoints = ControlPoints
        };
    }
}
