// =============================================================================
//  Pengembangan 10 (G1): bentuk stiker orisinal sebagai poligon (-0.5..0.5) +
//  triangulasi ear-clipping (bentuk cekung: petir, sayap). Logika murni.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRBentukStiker
    {
        public static readonly string[] Semua = { "garis_miring", "bintang", "petir", "angka_balap", "sayap", "lingkaran" };
        public static bool Dikenal(string id) => Array.IndexOf(Semua, id) >= 0;

        public static string Nama(string id)
        {
            switch (id)
            {
                case "garis_miring": return "Garis Miring";
                case "bintang": return "Bintang";
                case "petir": return "Petir";
                case "angka_balap": return "Angka Balap";
                case "sayap": return "Sayap";
                case "lingkaran": return "Lingkaran";
                default: return "?";
            }
        }

        static Vector2[] P(params float[] v)
        {
            var a = new Vector2[v.Length / 2];
            for (int i = 0; i < a.Length; i++) a[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
            return a;
        }

        static Vector2[] Bulat(int n, float r, float rDalam = -1f)
        {
            var a = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float s = Mathf.PI * 0.5f + i * 2f * Mathf.PI / n;
                float jari = rDalam > 0f && i % 2 == 1 ? rDalam : r;
                a[i] = new Vector2((float)Math.Cos(s) * jari, (float)Math.Sin(s) * jari);
            }
            return a;
        }

        public static Vector2[] Poligon(string id)
        {
            switch (id)
            {
                case "garis_miring": return P(-0.5f, -0.16f, 0.26f, -0.16f, 0.5f, 0.16f, -0.26f, 0.16f);
                case "bintang": return Bulat(10, 0.5f, 0.21f);
                case "petir": return P(0.08f, 0.5f, -0.28f, -0.04f, -0.04f, -0.04f, -0.12f, -0.5f, 0.28f, 0.08f, 0.04f, 0.08f);
                case "angka_balap": return P(-0.32f, -0.4f, 0.32f, -0.4f, 0.4f, -0.32f, 0.4f, 0.32f, 0.32f, 0.4f, -0.32f, 0.4f, -0.4f, 0.32f, -0.4f, -0.32f);
                case "sayap": return P(-0.5f, 0.22f, 0.5f, 0.22f, 0.3f, 0.06f, 0.4f, 0.06f, 0.12f, -0.1f, 0.22f, -0.1f, -0.2f, -0.24f, -0.12f, -0.1f);
                case "lingkaran": return Bulat(20, 0.5f);
                default: return new Vector2[0];
            }
        }

        // luas bertanda: positif = berlawanan arah jarum jam
        public static float Luas(Vector2[] p)
        {
            float a = 0f;
            for (int i = 0; i < p.Length; i++)
            {
                var u = p[i]; var v = p[(i + 1) % p.Length];
                a += u.x * v.y - v.x * u.y;
            }
            return a * 0.5f;
        }

        static float Silang(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static bool DiDalam(Vector2 p, Vector2 a, Vector2 b, Vector2 c) =>
            Silang(a, b, p) >= 0f && Silang(b, c, p) >= 0f && Silang(c, a, p) >= 0f;

        // indeks segitiga, semuanya berlawanan arah jarum jam
        public static int[] Segitiga(Vector2[] p)
        {
            var sisa = new List<int>();
            for (int i = 0; i < p.Length; i++) sisa.Add(i);
            if (Luas(p) < 0f) sisa.Reverse();
            var t = new List<int>();
            int pengaman = p.Length * p.Length;
            while (sisa.Count > 3 && pengaman-- > 0)
            {
                for (int i = 0; i < sisa.Count; i++)
                {
                    int ia = sisa[(i + sisa.Count - 1) % sisa.Count], ib = sisa[i], ic = sisa[(i + 1) % sisa.Count];
                    if (Silang(p[ia], p[ib], p[ic]) <= 0f) continue;   // sudut cekung
                    bool kosong = true;
                    foreach (int j in sisa)
                        if (j != ia && j != ib && j != ic && DiDalam(p[j], p[ia], p[ib], p[ic])) { kosong = false; break; }
                    if (!kosong) continue;
                    t.Add(ia); t.Add(ib); t.Add(ic);
                    sisa.RemoveAt(i);
                    break;
                }
            }
            if (sisa.Count == 3) { t.Add(sisa[0]); t.Add(sisa[1]); t.Add(sisa[2]); }
            return t.ToArray();
        }
    }
}
