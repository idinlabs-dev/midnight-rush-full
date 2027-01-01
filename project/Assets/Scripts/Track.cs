using System.Collections.Generic;
using UnityEngine;

// v0.2.1 koreksi Lovable diterapkan di atas basis chunked v0.2.0 (integrasi: chunking dipertahankan).
namespace MidnightRush
{
    // Spline loop tertutup Catmull-Rom, disampel rata per jarak.
    public class Spline
    {
        public Vector3[] Pts;      // titik sampel
        public Vector3[] Tangents;
        public float[] CumLen;     // panjang kumulatif
        public float[] Curvature;  // 1/radius per sampel
        public float Length;
        public int Count => Pts.Length;
        public const float RoadHalfWidth = 7f;
        public readonly bool Terbuka;   // true = rute point-to-point, ujung tidak disambung

        public Spline(Vector3[] control, int samplesPerSegment = 40, bool terbuka = false)
        {
            Terbuka = terbuka;
            // v0.1.1: pesan error jelas bila data trek rusak (sebelumnya crash samar)
            if (control == null || control.Length < 4)
                throw new System.ArgumentException("Spline butuh minimal 4 titik kontrol");
            if (samplesPerSegment < 1) samplesPerSegment = 1;
            var raw = new List<Vector3>();
            int n = control.Length;
            for (int i = 0; i < (terbuka ? n - 1 : n); i++)
            {
                Vector3 p0 = control[Indeks(i - 1, n)], p1 = control[i];
                Vector3 p2 = control[Indeks(i + 1, n)], p3 = control[Indeks(i + 2, n)];
                for (int j = 0; j < samplesPerSegment; j++)
                {
                    float t = j / (float)samplesPerSegment;
                    raw.Add(Catmull(p0, p1, p2, p3, t));
                }
            }
            if (terbuka) raw.Add(control[n - 1]);
            // resample rata ~2m
            var pts = new List<Vector3> { raw[0] };
            float acc = 0f;
            for (int i = 1; i < raw.Count + (terbuka ? 0 : 1); i++)
            {
                Vector3 a = raw[i - 1], b = raw[i % raw.Count];
                acc += Vector3.Distance(a, b);
                if (acc >= 2f) { pts.Add(b); acc = 0f; }
            }
            Pts = pts.ToArray();
            int m = Pts.Length;
            Tangents = new Vector3[m]; CumLen = new float[m]; Curvature = new float[m];
            float total = 0f;
            for (int i = 0; i < m; i++)
            {
                Vector3 prev = Pts[Indeks(i - 1, m)], next = Pts[Indeks(i + 1, m)];
                Tangents[i] = (next - prev).normalized;
                if (i > 0) total += Vector3.Distance(Pts[i - 1], Pts[i]);
                CumLen[i] = total;
            }
            Length = terbuka ? total : total + Vector3.Distance(Pts[m - 1], Pts[0]);
            for (int i = 0; i < m; i++)
            {
                Vector3 t0 = Tangents[Indeks(i - 2, m)], t1 = Tangents[Indeks(i + 2, m)];
                float ang = Vector3.Angle(t0, t1) * Mathf.Deg2Rad;
                Curvature[i] = ang / 8f; // per meter (jendela 4 sampel x 2m)
            }
        }

        static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        // v0.1.1: indeks dibungkus agar indeks di luar rentang (mis. -1 sebelum
        // mobil pertama kali dilacak) tidak melempar IndexOutOfRangeException.
        public int Wrap(int i) => Indeks(i, Count);
        int Indeks(int i, int n) => Terbuka ? Mathf.Clamp(i, 0, n - 1) : ((i % n) + n) % n;

        public Vector3 Right(int i) => Vector3.Cross(Vector3.up, Tangents[Wrap(i)]).normalized;

        // posisi pada jarak s (meter, boleh melebihi Length)
        public void SampleAt(float s, out Vector3 pos, out Vector3 tangent, out float curvature)
        {
            // v0.1.1: s NaN/Infinity (mis. dari mobil yang belum diinisialisasi)
            // dulu menghasilkan posisi NaN yang merusak transform; sekarang jatuh ke 0.
            if (float.IsNaN(s) || float.IsInfinity(s)) s = 0f;
            s = Terbuka ? Mathf.Clamp(s, 0f, Length) : ((s % Length) + Length) % Length;
            int lo = 0, hi = Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (CumLen[mid] <= s) lo = mid; else hi = mid - 1;
            }
            int i = lo, j = Wrap(i + 1);
            float segLen = (j == 0 ? Length : CumLen[j]) - CumLen[i];
            float t = segLen > 0.001f ? (s - CumLen[i]) / segLen : 0f;
            pos = Vector3.Lerp(Pts[i], Pts[j], t);
            tangent = Vector3.Slerp(Tangents[i], Tangents[j], t).normalized;
            curvature = Mathf.Lerp(Curvature[i], Curvature[j], t);
        }

        // indeks sampel terdekat di sekitar tebakan (untuk progres mobil)
        public int NearestIndex(Vector3 pos, int guess, int window = 60)
        {
            guess = Wrap(guess);
            // rute berliku: jendela sempit supaya indeks tidak melompat ke kaki hairpin sebelah
            if (Terbuka && window < Count) window = Mathf.Min(window, 14);
            int best = guess; float bestD = float.MaxValue;
            for (int k = -window; k <= window; k++)
            {
                int i = Wrap(guess + k);
                float d = (Pts[i] - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // jarak lateral bertanda dari garis tengah (+ = kanan arah jalan)
        public float Lateral(Vector3 pos, int idx)
        {
            idx = Wrap(idx);
            Vector3 d = pos - Pts[idx];
            return Vector3.Dot(d, Right(idx));
        }
    }

    // pembangun mesh gabungan sederhana (anti draw-call)
    public class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = V.Count;
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            // v0.4.0 FIX: aspal/marka/tanah/atap tersusun terbalik (normal ke bawah) sehingga
            // dibuang backface culling. Semua quad mendatar di game ini harus menghadap ATAS.
            if (n.y < -0.7f)
            {
                var sv = b; b = d; d = sv;
                var su = ub; ub = ud; ud = su;
                n = -n;
            }
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            for (int k = 0; k < 4; k++) N.Add(n);
            U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
            T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        // kotak bertekstur: uv diskala ukuran dunia / tile
        public void Box(Vector3 center, Vector3 size, Quaternion rot, float tileX = 24f, float tileY = 66f)
        {
            Vector3 P(float x, float y, float z) =>
                center + rot * new Vector3(x * size.x / 2, y * size.y / 2, z * size.z / 2);
            float uw = size.x / tileX, ud = size.z / tileX, uh = size.y / tileY;
            // atas
            Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1),
                 new Vector2(0, 0), new Vector2(uw, 0), new Vector2(uw, ud), new Vector2(0, ud));
            // selatan (+z)
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1),
                 new Vector2(0, 0), new Vector2(uw, 0), new Vector2(uw, uh), new Vector2(0, uh));
            // utara (-z)
            Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1),
                 new Vector2(0, 0), new Vector2(uw, 0), new Vector2(uw, uh), new Vector2(0, uh));
            // timur (+x)
            Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1),
                 new Vector2(0, 0), new Vector2(ud, 0), new Vector2(ud, uh), new Vector2(0, uh));
            // barat (-x)
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1),
                 new Vector2(0, 0), new Vector2(ud, 0), new Vector2(ud, uh), new Vector2(0, uh));
        }

        public void Cylinder(Vector3 p0, Vector3 p1, float r, int seg = 8)
        {
            Vector3 axis = (p1 - p0).normalized;
            Vector3 side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            Vector3 side2 = Vector3.Cross(axis, side).normalized;
            int start = V.Count;
            float len = Vector3.Distance(p0, p1);
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg;
                Vector3 dir = side * Mathf.Cos(a) + side2 * Mathf.Sin(a);
                V.Add(p0 + dir * r); V.Add(p1 + dir * r);
                N.Add(dir); N.Add(dir);
                U.Add(new Vector2(i / (float)seg, 0)); U.Add(new Vector2(i / (float)seg, len / 3f));
            }
            for (int i = 0; i < seg; i++)
            {
                int b = start + i * 2;
                T.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
        }

        // kartu tegak menghadap arah (normal = rot * +Z)
        public void Card(Vector3 center, float w, float h, Quaternion rot, bool legacyUV = false)
        {
            Vector3 r = rot * Vector3.right * w / 2, u = rot * Vector3.up * h / 2;
            // v0.2.1: UV dibalik agar tulisan neon tidak terbalik cermin; chevron legacyUV
            if (legacyUV)
                Quad(center - r - u, center + r - u, center + r + u, center - r + u,
                     new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            else
                Quad(center - r - u, center + r - u, center + r + u, center - r + u,
                     new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1));
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }

        public GameObject Build(string name, Material mat, Transform parent, bool shadow = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadow
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
