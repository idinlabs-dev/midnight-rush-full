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

        public Spline(Vector3[] control, int samplesPerSegment = 40)
        {
            // v0.1.1: pesan error jelas bila data trek rusak (sebelumnya crash samar)
            if (control == null || control.Length < 4)
                throw new System.ArgumentException("Spline butuh minimal 4 titik kontrol");
            if (samplesPerSegment < 1) samplesPerSegment = 1;
            var raw = new List<Vector3>();
            int n = control.Length;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = control[(i - 1 + n) % n], p1 = control[i];
                Vector3 p2 = control[(i + 1) % n], p3 = control[(i + 2) % n];
                for (int j = 0; j < samplesPerSegment; j++)
                {
                    float t = j / (float)samplesPerSegment;
                    raw.Add(Catmull(p0, p1, p2, p3, t));
                }
            }
            // resample rata ~2m
            var pts = new List<Vector3> { raw[0] };
            float acc = 0f;
            for (int i = 1; i <= raw.Count; i++)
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
                Vector3 prev = Pts[(i - 1 + m) % m], next = Pts[(i + 1) % m];
                Tangents[i] = (next - prev).normalized;
                if (i > 0) total += Vector3.Distance(Pts[i - 1], Pts[i]);
                CumLen[i] = total;
            }
            Length = total + Vector3.Distance(Pts[m - 1], Pts[0]);
            for (int i = 0; i < m; i++)
            {
                Vector3 t0 = Tangents[(i - 2 + m) % m], t1 = Tangents[(i + 2) % m];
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
        public int Wrap(int i) => ((i % Count) + Count) % Count;

        public Vector3 Right(int i) => Vector3.Cross(Vector3.up, Tangents[Wrap(i)]).normalized;

        // posisi pada jarak s (meter, boleh melebihi Length)
        public void SampleAt(float s, out Vector3 pos, out Vector3 tangent, out float curvature)
        {
            // v0.1.1: s NaN/Infinity (mis. dari mobil yang belum diinisialisasi)
            // dulu menghasilkan posisi NaN yang merusak transform; sekarang jatuh ke 0.
            if (float.IsNaN(s) || float.IsInfinity(s)) s = 0f;
            s = ((s % Length) + Length) % Length;
            int lo = 0, hi = Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (CumLen[mid] <= s) lo = mid; else hi = mid - 1;
            }
            int i = lo, j = (i + 1) % Count;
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
            int best = guess; float bestD = float.MaxValue;
            for (int k = -window; k <= window; k++)
            {
                int i = ((guess + k) % Count + Count) % Count;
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

    public static class TrackBuilder
    {
        public static Spline MakeSpline()
        {
            // loop Kota Neon ±1,25 km: lurus start, hairpin, esses, tikungan cepat
            var c = new[]
            {
                new Vector3(0, 0, -190), new Vector3(0, 0, -60), new Vector3(6, 0, 80),
                new Vector3(40, 0, 190), new Vector3(130, 0, 240), new Vector3(230, 0, 215),
                new Vector3(285, 0, 130), new Vector3(260, 0, 40), new Vector3(300, 0, -60),
                new Vector3(270, 0, -165), new Vector3(175, 0, -215), new Vector3(80, 0, -225),
            };
            return new Spline(c, 48);
        }

        public static GameObject Build(Spline sp)
        {
            var root = new GameObject("KotaNeon");
            var rng = new System.Random(1234);
            float hw = Spline.RoadHalfWidth;

            // ---------- aspal basah + marka + trotoar ----------
            // v0.2.0: mesh dipotong per 120 m (ChunkedMeshBuilder Lovable) agar frustum culling bekerja
            var road = new ChunkedMeshBuilder(sp); var mark = new ChunkedMeshBuilder(sp); var walk = new ChunkedMeshBuilder(sp);
            int n = sp.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 p0 = sp.Pts[i], p1 = sp.Pts[j];
                Vector3 r0 = sp.Right(i), r1 = sp.Right(j);
                float v0 = sp.CumLen[i] / 12f, v1 = (j == 0 ? sp.Length : sp.CumLen[j]) / 12f;
                // aspal: uv dunia kasar (tile 12m)
                road.At(sp.CumLen[i]).Quad(p0 - r0 * hw, p0 + r0 * hw, p1 + r1 * hw, p1 - r1 * hw,
                    new Vector2(-hw / 6f, v0), new Vector2(hw / 6f, v0),
                    new Vector2(hw / 6f, v1), new Vector2(-hw / 6f, v1));
                // marka overlay
                Vector3 up = Vector3.up * 0.02f;
                mark.At(sp.CumLen[i]).Quad(p0 - r0 * hw + up, p0 + r0 * hw + up, p1 + r1 * hw + up, p1 - r1 * hw + up,
                    new Vector2(0, v0), new Vector2(1, v0), new Vector2(1, v1), new Vector2(0, v1));
                // trotoar dua sisi
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 a0 = p0 + r0 * s * hw, b0 = p0 + r0 * s * (hw + 3.2f);
                    Vector3 a1 = p1 + r1 * s * hw, b1 = p1 + r1 * s * (hw + 3.2f);
                    Vector3 lift = Vector3.up * 0.14f;
                    if (s > 0)
                        walk.At(sp.CumLen[i]).Quad(a0 + lift, b0 + lift, b1 + lift, a1 + lift,
                            new Vector2(0, v0 * 3), new Vector2(0.8f, v0 * 3), new Vector2(0.8f, v1 * 3), new Vector2(0, v1 * 3));
                    else
                        walk.At(sp.CumLen[i]).Quad(b0 + lift, a0 + lift, a1 + lift, b1 + lift,
                            new Vector2(0.8f, v0 * 3), new Vector2(0, v0 * 3), new Vector2(0, v1 * 3), new Vector2(0.8f, v1 * 3));
                    // dinding curb
                    Vector3 c0 = p0 + r0 * s * hw, c1 = p1 + r1 * s * hw;
                    if (s > 0)
                        walk.At(sp.CumLen[i]).Quad(c0, c1, c1 + lift, c0 + lift,
                            new Vector2(v0 * 3, 0), new Vector2(v1 * 3, 0), new Vector2(v1 * 3, 0.04f), new Vector2(v0 * 3, 0.04f));
                    else
                        walk.At(sp.CumLen[i]).Quad(c1, c0, c0 + lift, c1 + lift,
                            new Vector2(v1 * 3, 0), new Vector2(v0 * 3, 0), new Vector2(v0 * 3, 0.04f), new Vector2(v1 * 3, 0.04f));
                }
            }
            road.Build("Aspal", Res.LitMat("AspalBasah", Color.white, "asphalt_albedo", "asphalt_normal",
                "asphalt_mask", smoothness: 0.8f), root.transform, shadow: false);   // v0.2.1: smoothness 1 -> 0.8
            var markMat = Res.FxMat("Marka", new Color(0.8f, 0.8f, 0.82f, 0.9f), "marking", additive: false);
            markMat.renderQueue = 2001;
            mark.Build("Marka", markMat, root.transform, shadow: false);
            walk.Build("Trotoar", Res.LitMat("Trotoar", Color.white, "sidewalk_albedo", "sidewalk_normal",
                smoothness: 0.55f), root.transform, shadow: false);

            // garis start/finis checker
            sp.SampleAt(0, out var sPos, out var sTan, out _);
            var checker = new MeshBuilder();
            Vector3 sRight = Vector3.Cross(Vector3.up, sTan).normalized;
            checker.Quad(sPos - sRight * hw + Vector3.up * 0.03f, sPos + sRight * hw + Vector3.up * 0.03f,
                sPos + sRight * hw + sTan * 3f + Vector3.up * 0.03f, sPos - sRight * hw + sTan * 3f + Vector3.up * 0.03f,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            checker.Build("StartFinish", Res.LitMat("Checker", Color.white, "checker", smoothness: 0.5f),
                root.transform, shadow: false);

            // ---------- pembatas beton + reflektor ----------
            var barrier = new ChunkedMeshBuilder(sp);
            for (float s = 0; s < sp.Length; s += 8f)
            {
                sp.SampleAt(s, out var p, out var t, out _);
                Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
                Quaternion rot = Quaternion.LookRotation(t, Vector3.up);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 c = p + r * side * (hw + 0.55f) + Vector3.up * 0.5f;
                    barrier.At(s).Box(c, new Vector3(0.55f, 1.0f, 8.05f), rot, tileX: 8f, tileY: 1.6f);
                }
            }
            barrier.Build("Pembatas", Res.LitMat("BetonReflektor", Color.white, "barrier_albedo",
                emissiveTex: "barrier_emissive", emissive: new Color(0f, 1.3f, 1.7f), smoothness: 0.45f),
                root.transform);

            // ---------- gedung + papan neon + billboard ----------
            var facadeBuilders = new ChunkedMeshBuilder[4];
            for (int i = 0; i < 4; i++) facadeBuilders[i] = new ChunkedMeshBuilder(sp);
            var signBuilders = new Dictionary<int, ChunkedMeshBuilder>();
            var vsignBuilders = new Dictionary<int, ChunkedMeshBuilder>();
            var billBuilders = new Dictionary<int, ChunkedMeshBuilder>();
            var streaksCyan = new ChunkedMeshBuilder(sp); var streaksMag = new ChunkedMeshBuilder(sp); var streaksWarm = new ChunkedMeshBuilder(sp);

            for (float s = 6f; s < sp.Length; s += 15f)
            {
                sp.SampleAt(s, out var p, out var t, out _);
                Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
                foreach (float side in new[] { -1f, 1f })
                {
                    if (rng.NextDouble() < 0.12) continue; // celah gang
                    float depth = 16f + (float)rng.NextDouble() * 14f;
                    float width = 18f + (float)rng.NextDouble() * 16f;
                    float height = 26f + (float)Mathf.Pow((float)rng.NextDouble(), 1.4f) * 78f;
                    float dist = hw + 6.5f + depth / 2f + (float)rng.NextDouble() * 10f;
                    Vector3 c = p + r * side * dist + Vector3.up * (height / 2f - 0.5f);
                    Quaternion rot = Quaternion.LookRotation(-r * side, Vector3.up);
                    int fi = rng.Next(4);
                    // zona banner Idin: sisi kanan sesudah start dikosongkan
                    // (gedung/papan acak tidak menabrak billboard poster)
                    bool bannerZone = side > 0 && s < 45f;
                    if (!bannerZone)
                        facadeBuilders[fi].At(s).Box(c, new Vector3(width, height, depth), rot);
                    // atap: kotak AC + tangki
                    if (rng.NextDouble() < 0.7 && !bannerZone)
                        facadeBuilders[fi].At(s).Box(c + Vector3.up * (height / 2f + 1.1f) + r * side * 2f,
                            new Vector3(5f, 2.2f, 4f), rot, tileX: 24f, tileY: 66f);

                    Vector3 face = p + r * side * (hw + 6.2f);
                    Quaternion faceRot = Quaternion.LookRotation(-r * side, Vector3.up);
                    double roll = rng.NextDouble();
                    if (bannerZone) { /* kosong: plaza banner start */ }
                    else if (roll < 0.42)
                    {
                        int si = rng.Next(8);
                        if (!signBuilders.TryGetValue(si, out var sb)) signBuilders[si] = sb = new ChunkedMeshBuilder(sp);
                        float sy = 6f + (float)rng.NextDouble() * 9f;
                        sb.At(s).Card(face + Vector3.up * sy, 11f, 3.4f, faceRot);
                        AddStreak(side < 0 ? streaksMag : streaksCyan, s, p, t, r, side, hw);
                    }
                    else if (roll < 0.58)
                    {
                        int si = rng.Next(3);
                        if (!vsignBuilders.TryGetValue(si, out var sb)) vsignBuilders[si] = sb = new ChunkedMeshBuilder(sp);
                        sb.At(s).Card(face + Vector3.up * 10f, 2.2f, 8.8f, faceRot);
                        AddStreak(streaksMag, s, p, t, r, side, hw);
                    }
                    else if (roll < 0.70)
                    {
                        int bi = rng.Next(3);
                        if (!billBuilders.TryGetValue(bi, out var bb)) billBuilders[bi] = bb = new ChunkedMeshBuilder(sp);
                        bb.At(s).Card(face + Vector3.up * (13f + (float)rng.NextDouble() * 8f), 15f, 7.5f, faceRot);
                    }
                }
            }
            for (int i = 0; i < 4; i++)
                facadeBuilders[i].Build("Gedung" + i, Res.LitMat("Fasad" + i, Color.white,
                    $"facade{i}_albedo", emissiveTex: $"facade{i}_emissive",
                    emissive: new Color(0.55f, 0.55f, 0.6f), smoothness: 0.38f), root.transform);   // v0.2.1: fasad 1.25 -> 0.55
            foreach (var kv in signBuilders)
                kv.Value.Build("Neon" + kv.Key, Res.FxMat("Neon" + kv.Key,
                    new Color(1.5f, 1.5f, 1.5f, 1f), "sign" + kv.Key, additive: false), root.transform, shadow: false);
            foreach (var kv in vsignBuilders)
                kv.Value.Build("NeonV" + kv.Key, Res.FxMat("NeonV" + kv.Key,
                    new Color(1.2f, 1.2f, 1.2f, 1f), "vsign" + kv.Key, additive: false), root.transform, shadow: false);
            foreach (var kv in billBuilders)
                kv.Value.Build("Billboard" + kv.Key, Res.FxMat("Billboard" + kv.Key,
                    new Color(0.75f, 0.75f, 0.78f, 1f), "billboard" + kv.Key, additive: false), root.transform, shadow: false);

            // ---------- lampu jalan + halo + kolam cahaya ----------
            var poles = new ChunkedMeshBuilder(sp); var heads = new ChunkedMeshBuilder(sp);
            var halos = new ChunkedMeshBuilder(sp); var pools = new ChunkedMeshBuilder(sp);
            for (float s = 10f; s < sp.Length; s += 34f)
            {
                sp.SampleAt(s, out var p, out var t, out _);
                Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 baseP = p + r * side * (hw + 2.4f);
                    Vector3 top = baseP + Vector3.up * 8.5f;
                    Vector3 armEnd = top - r * side * 2.6f;
                    poles.At(s).Cylinder(baseP, top, 0.09f, 7);
                    poles.At(s).Cylinder(top, armEnd, 0.07f, 7);
                    Quaternion rot = Quaternion.LookRotation(t, Vector3.up);
                    heads.At(s).Box(armEnd + Vector3.up * -0.08f, new Vector3(0.34f, 0.14f, 1.15f), rot, 2f, 2f);
                    halos.At(s).Card(armEnd + Vector3.up * -0.25f, 3.6f, 3.6f, rot);
                    // kolam cahaya + streak basah di aspal
                    Vector3 poolC = p + r * side * (hw - 1.6f) + Vector3.up * 0.035f;
                    // v0.2.1: kolam cahaya 5.2x14 -> 4.2x9 m elips lembut
                    pools.At(s).Quad(poolC - r * 2.1f - t * 4.5f, poolC + r * 2.1f - t * 4.5f,
                               poolC + r * 2.1f + t * 4.5f, poolC - r * 2.1f + t * 4.5f,
                               new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
                }
            }
            poles.Build("TiangLampu", Res.LitMat("LogamGelap", new Color(0.16f, 0.18f, 0.22f),
                metallic: 0.85f, smoothness: 0.5f), root.transform);
            heads.Build("KepalaLampu", Res.LitMat("LampuJalan", new Color(0.1f, 0.1f, 0.1f),
                emissive: new Color(2.6f, 2.2f, 1.5f), smoothness: 0.4f), root.transform, shadow: false);
            var haloMat = Res.FxMat("HaloLampu", new Color(1f, 0.85f, 0.62f, 0.3f), "halo");
            halos.Build("HaloLampu", haloMat, root.transform, shadow: false);
            // v0.2.0: pantulan neon aspal basah pakai NeonPuddleReflection (Lovable):
            // riak UV + fresnel + kedip; _Tint = warna lama x2 (HDR, kena bloom)
            pools.Build("KolamCahaya", PuddleMat("KolamCahaya", new Color(0.9f, 0.68f, 0.42f, 0.22f), 1f, 0.5f, 0f),
                root.transform, shadow: false);
            streaksCyan.Build("PantulanCyan", PuddleMat("PantulanCyan", new Color(0f, 0.85f, 1.25f, 0.30f), 0f, 1f, 0.045f),
                root.transform, shadow: false);
            streaksMag.Build("PantulanMagenta", PuddleMat("PantulanMagenta", new Color(1.15f, 0.18f, 0.85f, 0.30f), 0f, 1f, 0.045f),
                root.transform, shadow: false);
            streaksWarm.Build("PantulanHangat", PuddleMat("PantulanHangat", new Color(1.0f, 0.62f, 0.3f, 0.22f), 0f, 1f, 0.04f),
                root.transform, shadow: false);

            // ---------- papan chevron di tikungan ----------
            var chev = new ChunkedMeshBuilder(sp);
            for (float s = 0; s < sp.Length; s += 18f)
            {
                sp.SampleAt(s + 26f, out var ahead, out var aTan, out float curv);
                if (curv < 0.012f) continue;
                sp.SampleAt(s, out var p, out var t, out _);
                Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
                float side = Vector3.Dot(aTan - t, r) > 0 ? 1f : -1f; // sisi luar tikungan
                Vector3 c = p + r * -side * (hw + 1.6f) + Vector3.up * 1.7f;
                Quaternion rot = Quaternion.LookRotation(-t, Vector3.up);
                if (side < 0) rot = Quaternion.LookRotation(-t, Vector3.up) * Quaternion.Euler(0, 180, 0);
                chev.At(s).Card(c, 2.6f, 1.5f, rot, legacyUV: true);
            }
            chev.Build("Chevron", Res.FxMat("Chevron", new Color(1.25f, 1.25f, 1.25f, 1f), "chevron", additive: false),
                root.transform, shadow: false);

            // ---------- gerbang start ----------
            var gantry = new MeshBuilder(); var banner = new MeshBuilder();
            {
                Vector3 c = sPos; Vector3 r = sRight;
                Quaternion rot = Quaternion.LookRotation(sTan, Vector3.up);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 leg = c + r * side * (hw + 1.2f);
                    gantry.Box(leg + Vector3.up * 4.5f, new Vector3(0.7f, 9f, 0.7f), rot, 3f, 3f);
                }
                gantry.Box(c + Vector3.up * 8.6f, new Vector3((hw + 1.2f) * 2f, 0.8f, 0.8f), rot, 3f, 3f);
                Quaternion faceRot = Quaternion.LookRotation(-sTan, Vector3.up);
                banner.Card(c + Vector3.up * 6.9f, (hw + 1f) * 2f, 2.4f, faceRot);
            }
            gantry.Build("Gerbang", Res.LitMat("TrussLogam", new Color(0.22f, 0.25f, 0.30f),
                metallic: 0.9f, smoothness: 0.45f), root.transform);
            banner.Build("BannerStart", Res.FxMat("Banner", new Color(1.25f, 1.25f, 1.25f, 1f), "banner",
                additive: false), root.transform, shadow: false);

            // ---------- banner poster Idin di zona start ----------
            // Perintah Idin: poster WEB DEVELOPER jadi banner di jalan, cukup
            // di awal start. Satu billboard persegi sisi kanan 14 m sesudah
            // garis start, menghadap grid pemain (s=-26) agar terbaca saat
            // countdown dan tiap lap lewat. Gedung/papan acak sisi kanan
            // s<45 dikosongkan di atas supaya tidak menabrak/menutupi.
            {
                sp.SampleAt(14f, out var bPos, out var bTan, out _);
                Vector3 bRight = Vector3.Cross(Vector3.up, bTan).normalized;
                Vector3 bCenter = bPos + bRight * (hw + 8f) + Vector3.up * 8f;
                Vector3 toGrid = (sPos - sTan * 26f) - bCenter; toGrid.y = 0f;
                Quaternion faceRot = Quaternion.LookRotation(toGrid.normalized, Vector3.up);
                Vector3 normal = faceRot * Vector3.forward;

                var frame = new MeshBuilder();
                frame.Box(bCenter - normal * 0.28f, new Vector3(13.7f, 13.7f, 0.4f), faceRot, 3f, 3f);
                foreach (float px in new[] { -4.6f, 4.6f })
                {
                    Vector3 top = bCenter + faceRot * new Vector3(px, -4.5f, -0.45f);
                    Vector3 foot = top; foot.y = 0f;
                    frame.Cylinder(foot, top, 0.22f, 10);
                    frame.Box(foot + Vector3.up * 0.25f, new Vector3(1.5f, 0.5f, 1.5f), faceRot, 3f, 3f);
                }
                frame.Build("BannerIdinFrame", Res.LitMat("RangkaBanner", new Color(0.13f, 0.15f, 0.20f),
                    metallic: 0.85f, smoothness: 0.45f), root.transform);

                var poster = new MeshBuilder();
                poster.Card(bCenter, 13f, 13f, faceRot);
                // Lit + emisi tekstur 0.55 (sekelas fasad v0.2.1): terbaca di
                // malam neon, di bawah ambang bloom 1.1, tidak meledak putih.
                poster.Build("BannerIdin", Res.LitMat("PosterIdin", Color.white, "banner_idin",
                    emissiveTex: "banner_idin", emissive: new Color(0.55f, 0.55f, 0.55f),
                    smoothness: 0.35f), root.transform, shadow: false);

                var strip = new MeshBuilder();
                strip.Box(bCenter + faceRot * new Vector3(0f, 6.95f, 0.1f),
                    new Vector3(13.7f, 0.18f, 0.18f), faceRot, 3f, 3f);
                strip.Build("BannerIdinStrip", Res.LitMat("StripBanner", new Color(0.05f, 0.05f, 0.05f),
                    emissive: new Color(0f, 1.1f, 1.4f), smoothness: 0.4f),
                    root.transform, shadow: false);
            }

            // ---------- tanah kota + skyline silinder ----------
            var ground = new MeshBuilder();
            ground.Quad(new Vector3(-420, -0.25f, -520), new Vector3(720, -0.25f, -520),
                        new Vector3(720, -0.25f, 560), new Vector3(-420, -0.25f, 560),
                        new Vector2(0, 0), new Vector2(140, 0), new Vector2(140, 135), new Vector2(0, 135));
            ground.Build("TanahKota", Res.LitMat("TanahKota", new Color(0.35f, 0.38f, 0.45f),
                "sidewalk_albedo", smoothness: 0.35f), root.transform, shadow: false);

            var sky = new MeshBuilder();
            Vector3 center = new Vector3(150, 0, 0);
            int seg = 48; float radius = 640f, skyH = 190f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                // quad menghadap ke dalam
                sky.Quad(p1 + Vector3.up * -6f, p0 + Vector3.up * -6f,
                         p0 + Vector3.up * skyH, p1 + Vector3.up * skyH,
                         new Vector2(i * 2f / seg, 0), new Vector2((i + 1) * 2f / seg, 0),
                         new Vector2((i + 1) * 2f / seg, 1), new Vector2(i * 2f / seg, 1));
            }
            var skyMat = Res.FxMat("Skyline", new Color(0.8f, 0.8f, 0.85f, 1f), "skyline", additive: false);
            skyMat.renderQueue = 1000;
            sky.Build("Skyline", skyMat, root.transform, shadow: false);

            // ---------- lampu-lampu kunci ----------
            var moon = new GameObject("MoonLight");
            moon.transform.SetParent(root.transform, false);
            moon.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
            var dl = moon.AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.color = new Color(0.55f, 0.68f, 0.95f);
            dl.intensity = 0.7f;
            dl.shadows = LightShadows.Soft;
            dl.shadowStrength = 0.75f;

            ApplyRaceSettings();
            return root;
        }

        // v0.2.1: shader puddle tepi lembut + terang dibatasi; fallback FxMat bila shader ter-strip
        static Material PuddleMat(string name, Color hdrTint, float shape, float fresnel, float ripple)
        {
            var sh = Shader.Find("MidnightRush/NeonPuddleReflection");
            if (sh == null)
            {
                Debug.LogWarning("MR_TRACK: shader NeonPuddleReflection tidak ada di build, pakai FxMat lama");
                return Res.FxMat(name, new Color(hdrTint.r, hdrTint.g, hdrTint.b, hdrTint.a * 0.5f), "streak");
            }
            var m = new Material(sh) { name = name };
            m.SetColor("_Tint", hdrTint);
            m.SetFloat("_Shape", shape);
            m.SetFloat("_EdgeSoft", shape > 0.5f ? 0.4f : 0.35f);
            m.SetFloat("_UseFresnel", fresnel);
            m.SetFloat("_RippleAmp", ripple);
            m.SetFloat("_Flicker", shape > 0.5f ? 0f : 0.1f);
            m.SetFloat("_MaxBright", 1.8f);
            return m;
        }

        // RenderSettings global trek malam; dipanggil Bootstrap tiap masuk balap
        // agar fog/ambient showroom tidak bocor (dan sebaliknya).
        public static void ApplyRaceSettings()
        {
            // v0.2.1: ambient Trilight + cubemap neon jalan + exposure balap netral
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.17f, 0.20f, 0.32f);
            RenderSettings.ambientEquatorColor = new Color(0.11f, 0.09f, 0.17f);
            RenderSettings.ambientGroundColor = new Color(0.035f, 0.035f, 0.05f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.06f, 0.12f);
            RenderSettings.fogDensity = 0.0028f;
            GraphicsSetup.ApplyEnvironment(studio: false, intensity: 1f);
            GraphicsSetup.SetSceneLook(SceneLook.Race);
        }

        static void AddStreak(ChunkedMeshBuilder mb, float s, Vector3 p, Vector3 t, Vector3 r, float side, float hw)
        {
            Vector3 c = p + r * side * (hw - 2.2f) + Vector3.up * 0.04f;
            mb.At(s).Quad(c - r * 1.5f - t * 9f, c + r * 1.5f - t * 9f,
                    c + r * 1.5f + t * 9f, c - r * 1.5f + t * 9f,
                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
        }
    }
}
