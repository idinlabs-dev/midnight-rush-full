// =============================================================================
//  Midnight Rush - ArenaBuilder.cs  (v0.3.0)
//  Membangun arena mandiri dari ArenaDef: spline tertutup (Catmull-Rom), jalan
//  per-chunk 60 m (aspal, bahu, marka putih/kuning), sisi (rumput/tebing/jurang/
//  dinding ngarai), guardrail + collider, props digabung per chunk, garis start,
//  start grid 4 slot. Root objek: "MR_Arena_<key>".
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.Arenas
{
    // ---------------------------------------------------------------- SPLINE
    public class ArenaSpline
    {
        public Vector3[] pos, fwd, right; public float[] dist, curv;
        public float Length; public float Step;
        public int Count => pos.Length;
        public Vector3 Center; public bool ClockwiseFromAbove;

        public ArenaSpline(Vector3[] ctrl, float step = 2f)
        {
            Step = step;
            var dense = new List<Vector3>(); int n = ctrl.Length, sub = 24;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = ctrl[(i - 1 + n) % n], p1 = ctrl[i], p2 = ctrl[(i + 1) % n], p3 = ctrl[(i + 2) % n];
                for (int k = 0; k < sub; k++) dense.Add(CatmullRom(p0, p1, p2, p3, k / (float)sub));
            }
            var cum = new float[dense.Count + 1]; for (int i = 1; i <= dense.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(dense[i - 1], dense[i % dense.Count]);
            float total = cum[dense.Count]; int count = Mathf.Max(8, Mathf.RoundToInt(total / step)); Step = total / count; Length = total;
            pos = new Vector3[count]; fwd = new Vector3[count]; right = new Vector3[count]; dist = new float[count]; curv = new float[count];
            int j = 0;
            for (int i = 0; i < count; i++)
            {
                float d = i * Step; while (j < dense.Count - 1 && cum[j + 1] < d) j++;
                float seg = Mathf.Max(1e-4f, cum[j + 1] - cum[j]); float t = (d - cum[j]) / seg;
                pos[i] = Vector3.Lerp(dense[j], dense[(j + 1) % dense.Count], t); dist[i] = d;
            }
            for (int i = 0; i < count; i++)
            {
                Vector3 f = pos[(i + 1) % count] - pos[(i - 1 + count) % count]; f.Normalize(); fwd[i] = f;
                Vector3 flat = new Vector3(f.x, 0, f.z).normalized; right[i] = Vector3.Cross(Vector3.up, flat).normalized;
            }
            float area = 0f; Vector3 c = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Vector3 a = pos[i], b = pos[(i + 1) % count]; area += a.x * b.z - b.x * a.z; c += a;
                Vector3 f0 = fwd[(i - 1 + count) % count], f1 = fwd[(i + 1) % count];
                curv[i] = Vector3.Angle(new Vector3(f0.x, 0, f0.z), new Vector3(f1.x, 0, f1.z)) * Mathf.Deg2Rad / (2f * Step);
            }
            Center = c / count; ClockwiseFromAbove = area < 0f;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public int Wrap(int i) { int n = Count; return ((i % n) + n) % n; }
        public float WrapDist(float d) { d %= Length; if (d < 0) d += Length; return d; }

        public void Sample(float d, out Vector3 p, out Vector3 f, out Vector3 r)
        {
            d = WrapDist(d); float fi = d / Step; int i = Mathf.FloorToInt(fi); float t = fi - i; int a = Wrap(i), b = Wrap(i + 1);
            p = Vector3.Lerp(pos[a], pos[b], t); f = Vector3.Slerp(fwd[a], fwd[b], t).normalized; r = Vector3.Slerp(right[a], right[b], t).normalized;
        }

        public int ClosestIndex(Vector3 p, int hint, int window)
        {
            int best = Wrap(hint); float bd = float.MaxValue;
            for (int k = -window; k <= window; k++) { int i = Wrap(hint + k); float d = (pos[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }
        public int ClosestIndexGlobal(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Count; i += 4) { float d = (pos[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return ClosestIndex(p, best, 6);
        }
        public float MaxCurvatureAhead(int i, int samples) { float m = 0; for (int k = 0; k < samples; k++) m = Mathf.Max(m, curv[Wrap(i + k)]); return m; }
    }

    // ---------------------------------------------------------------- RUNTIME
    public class ArenaRuntime
    {
        public ArenaDef def; public ArenaSpline spline; public GameObject root;
        public float startDist; public readonly List<Pose> slots = new List<Pose>();
        public float RoadEdge => def.halfWidth + def.shoulder;
        public Vector3 bannerPos, bannerFacing; // bannerFacing = arah dari grid ke banner (datar)
    }

    // ---------------------------------------------------------------- BUILDER
    public static class ArenaBuilder
    {
        const int ChunkSamples = 30; // 30 x 2 m = 60 m

        class Sub { public readonly List<int> tri = new List<int>(); }
        class ChunkMesh
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>();
            public readonly Sub[] subs;
            public ChunkMesh(int n) { subs = new Sub[n]; for (int i = 0; i < n; i++) subs[i] = new Sub(); }
            public int V(Vector3 p, Vector2 t) { v.Add(p); uv.Add(t); return v.Count - 1; }
            public void Q(int s, int a, int b, int c, int d) { var t = subs[s].tri; t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d); }
            public Mesh Build(string name)
            {
                var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetUVs(0, uv); m.subMeshCount = subs.Length;
                for (int i = 0; i < subs.Length; i++) m.SetTriangles(subs[i].tri, i);
                m.RecalculateNormals(); m.RecalculateBounds(); return m;
            }
        }

        public static ArenaRuntime Build(ArenaDef def)
        {
            float t0 = Time.realtimeSinceStartup;
            var rt = new ArenaRuntime { def = def };
            rt.spline = new ArenaSpline(def.controlPoints());
            var sp = rt.spline;
            rt.root = new GameObject("MR_Arena_" + def.key);

            // Material arena (albedo PBR wajar, tanpa emisi)
            var asphalt = MRUtil.NewLit("MR_Asphalt_" + def.key, def.asphalt, 0.25f, 0f, Tex.Asphalt(256, 3), new Vector2(1f, 1f));
            var shoulder = MRUtil.NewLit("MR_Shoulder_" + def.key, def.shoulderColor, 0.18f, 0f, Tex.Noise(128, Color.white, 0.25f, 5));
            var white = MRUtil.NewLit("MR_MarkWhite", new Color(0.80f, 0.80f, 0.78f), 0.35f);
            var yellow = MRUtil.NewLit("MR_MarkYellow", new Color(0.85f, 0.65f, 0.12f), 0.35f);
            Material sideMat;
            switch (def.outerSide)
            {
                case SideKind.CanyonWall: sideMat = ArenaProps.Mat("redrock"); break;
                case SideKind.MountainDrop: sideMat = MRUtil.NewLit("MR_Slope", new Color(0.36f, 0.38f, 0.28f), 0.1f, 0f, Tex.Noise(128, Color.white, 0.35f, 6)); break;
                default: sideMat = MRUtil.NewLit("MR_Grass_" + def.key, def.groundColor, 0.1f, 0f, Tex.Noise(128, Color.white, 0.3f, 7)); break;
            }
            Material innerMat = def.innerSide == SideKind.MountainCliff ? ArenaProps.Mat("rock") : sideMat;
            var groundMat = MRUtil.NewLit("MR_Ground_" + def.key, def.groundColor, 0.08f, 0f, Tex.Noise(128, Color.white, 0.3f, 8), new Vector2(150f, 150f));

            // Kiri/kanan relatif arah balap: loop CCW -> dalam = kiri.
            bool innerIsLeft = !sp.ClockwiseFromAbove;
            float minY = float.MaxValue; foreach (var p in sp.pos) minY = Mathf.Min(minY, p.y);
            float groundY = def.outerSide == SideKind.MountainDrop ? minY - 20f : minY - 0.4f;

            int chunks = Mathf.CeilToInt(sp.Count / (float)ChunkSamples);
            var propBuckets = new Dictionary<int, Dictionary<string, List<CombineInstance>>>();

            for (int c = 0; c < chunks; c++)
            {
                int i0 = c * ChunkSamples, i1 = Mathf.Min(sp.Count, i0 + ChunkSamples); // sampel i0..i1 (i1 inklusif lewat wrap)
                var road = new ChunkMesh(4);
                BuildRoad(road, sp, def, i0, i1);
                var roadGo = MakeChunk(rt.root.transform, $"MR_Road_{c}", road.Build($"road_{c}"), new[] { asphalt, shoulder, white, yellow }, true);

                var side = new ChunkMesh(2);
                BuildSide(side, 0, sp, def, i0, i1, innerIsLeft ? def.innerSide : def.outerSide, -1, groundY);
                BuildSide(side, 1, sp, def, i0, i1, innerIsLeft ? def.outerSide : def.innerSide, +1, groundY);
                var leftMat = innerIsLeft ? innerMat : sideMat; var rightMat = innerIsLeft ? sideMat : innerMat;
                MakeChunk(rt.root.transform, $"MR_Side_{c}", side.Build($"side_{c}"), new[] { leftMat, rightMat }, true);

                bool railL = innerIsLeft ? def.guardrailInner : def.guardrailOuter;
                bool railR = innerIsLeft ? def.guardrailOuter : def.guardrailInner;
                if (railL || railR) BuildGuardrail(rt.root.transform, c, sp, def, i0, i1, railL, railR);
            }

            // Tanah luas
            {
                var b = new MeshBuilder(); float ext = 3000f; Vector3 cc = sp.Center; cc.y = groundY;
                int a = b.Vert(cc + new Vector3(-ext, 0, -ext), new Vector2(0, 0)), bb = b.Vert(cc + new Vector3(-ext, 0, ext), new Vector2(0, 1));
                int d = b.Vert(cc + new Vector3(ext, 0, ext), new Vector2(1, 1)), e = b.Vert(cc + new Vector3(ext, 0, -ext), new Vector2(1, 0));
                b.Quad(a, bb, d, e);
                var g = new GameObject("MR_Ground"); g.transform.SetParent(rt.root.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("ground"); g.AddComponent<MeshRenderer>().sharedMaterial = groundMat;
                g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
            }

            // Start / grid
            rt.startDist = FindStraight(sp);
            BuildStartLine(rt);
            BuildGrid(rt);

            // Props
            PlaceProps(rt, propBuckets, innerIsLeft, groundY);
            FlushProps(rt, propBuckets);

            Debug.Log($"[MR_ARENA] Arena '{def.displayName}' dibangun: panjang {sp.Length:0} m, {sp.Count} sampel, {chunks} chunk, start {rt.startDist:0} m, {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
            return rt;
        }

        static GameObject MakeChunk(Transform parent, string name, Mesh mesh, Material[] mats, bool collider)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.Off;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        // ---------------- Jalan + marka
        static void BuildRoad(ChunkMesh m, ArenaSpline sp, ArenaDef def, int i0, int i1)
        {
            float hw = def.halfWidth, e = def.halfWidth + def.shoulder;
            float[] xs = { -e, -hw, hw, e };
            int rows = i1 - i0 + 1; var idx = new int[rows, 4];
            for (int r = 0; r < rows; r++)
            {
                int i = sp.Wrap(i0 + r); Vector3 p = sp.pos[i], rt = sp.right[i]; float vv = (i0 + r) * sp.Step / 8f;
                for (int k = 0; k < 4; k++) idx[r, k] = m.V(p + rt * xs[k], new Vector2(xs[k] / 8f, vv));
            }
            for (int r = 0; r < rows - 1; r++)
            {
                m.Q(1, idx[r, 0], idx[r + 1, 0], idx[r + 1, 1], idx[r, 1]);
                m.Q(0, idx[r, 1], idx[r + 1, 1], idx[r + 1, 2], idx[r, 2]);
                m.Q(1, idx[r, 2], idx[r + 1, 2], idx[r + 1, 3], idx[r, 3]);
            }
            // marka tepi putih
            Line(m, 2, sp, i0, i1, -hw + 0.3f, 0.15f, 0f, 0f);
            Line(m, 2, sp, i0, i1, hw - 0.3f, 0.15f, 0f, 0f);
            if (def.centerYellow && def.lanes == 2)
            {
                Line(m, 3, sp, i0, i1, -0.12f, 0.1f, 0f, 0f);
                Line(m, 3, sp, i0, i1, 0.12f, 0.1f, 0f, 0f);
            }
            else
            {
                float lw = 2f * hw / def.lanes;
                for (int k = 1; k < def.lanes; k++) Line(m, 2, sp, i0, i1, -hw + k * lw, 0.13f, def.lanes >= 3 ? 6f : 3f, def.lanes >= 3 ? 12f : 9f);
            }
        }

        // garis marka: dash=0 -> menerus; else panjang dash & periode (m)
        static void Line(ChunkMesh m, int sub, ArenaSpline sp, int i0, int i1, float x, float w, float dash, float period)
        {
            for (int i = i0; i < i1; i++)
            {
                float d0 = i * sp.Step;
                if (dash > 0f && (d0 % period) >= dash) continue;
                int a = sp.Wrap(i), b = sp.Wrap(i + 1);
                Vector3 up = Vector3.up * 0.015f;
                int v0 = m.V(sp.pos[a] + sp.right[a] * (x - w * 0.5f) + up, Vector2.zero);
                int v1 = m.V(sp.pos[b] + sp.right[b] * (x - w * 0.5f) + up, Vector2.up);
                int v2 = m.V(sp.pos[b] + sp.right[b] * (x + w * 0.5f) + up, Vector2.one);
                int v3 = m.V(sp.pos[a] + sp.right[a] * (x + w * 0.5f) + up, Vector2.right);
                m.Q(sub, v0, v1, v2, v3);
            }
        }

        // ---------------- Profil sisi (offset keluar dari tepi bahu, tinggi relatif jalan)
        public static Vector2[] Profile(SideKind k)
        {
            switch (k)
            {
                case SideKind.MountainCliff: return new[] { new Vector2(0, 0), new Vector2(1.2f, 0.15f), new Vector2(2.5f, 5f), new Vector2(5f, 13f), new Vector2(9f, 21f), new Vector2(14f, 25f), new Vector2(45f, 27f) };
                case SideKind.MountainDrop: return new[] { new Vector2(0, 0), new Vector2(1.5f, -0.3f), new Vector2(6f, -5f), new Vector2(20f, -14f), new Vector2(40f, float.NegativeInfinity) };
                case SideKind.CanyonWall: return new[] { new Vector2(0, 0), new Vector2(4f, 0.1f), new Vector2(7f, 1.5f), new Vector2(10f, 16f), new Vector2(14f, 28f), new Vector2(22f, 36f), new Vector2(60f, 38f) };
                default: return new[] { new Vector2(0, 0), new Vector2(1f, -0.15f), new Vector2(28f, -0.35f), new Vector2(60f, float.NegativeInfinity) };
            }
        }
        public static float WallNoise(SideKind k, float d, int side)
        {
            if (k != SideKind.MountainCliff && k != SideKind.CanyonWall) return 1f;
            return 0.75f + 0.5f * Mathf.PerlinNoise(d * 0.015f, side * 17.3f + 3f);
        }
        // tinggi relatif jalan pada offset o (null-safe untuk titik "ke tanah")
        public static float HeightAt(SideKind k, float o, float noise, float roadY, float groundY)
        {
            var pr = Profile(k);
            for (int j = 0; j < pr.Length - 1; j++)
            {
                if (o <= pr[j + 1].x)
                {
                    float h0 = pr[j].y * (pr[j].y > 2f ? noise : 1f);
                    float h1 = float.IsNegativeInfinity(pr[j + 1].y) ? groundY - roadY : pr[j + 1].y * (pr[j + 1].y > 2f ? noise : 1f);
                    return Mathf.Lerp(h0, h1, Mathf.InverseLerp(pr[j].x, pr[j + 1].x, o));
                }
            }
            var last = pr[pr.Length - 1]; return float.IsNegativeInfinity(last.y) ? groundY - roadY : last.y * noise;
        }

        // side = -1 kiri, +1 kanan. Titik diurut kiri->kanan supaya permukaan menghadap atas/ke jalan.
        static void BuildSide(ChunkMesh m, int sub, ArenaSpline sp, ArenaDef def, int i0, int i1, SideKind kind, int side, float groundY)
        {
            var pr = Profile(kind); int cols = pr.Length; float e = def.halfWidth + def.shoulder;
            int rows = i1 - i0 + 1; var idx = new int[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                int i = sp.Wrap(i0 + r); Vector3 p = sp.pos[i], rt = sp.right[i]; float d = (i0 + r) * sp.Step;
                float noise = WallNoise(kind, d, side);
                for (int c = 0; c < cols; c++)
                {
                    int k = side < 0 ? cols - 1 - c : c;  // kiri: dari jauh ke dekat
                    float o = pr[k].x; float h = HeightAt(kind, o + 0.0001f, noise, p.y, groundY);
                    if (k == 0) h = 0f;
                    Vector3 w = p + rt * (side * (e + o)) + Vector3.up * h;
                    idx[r, c] = m.V(w, new Vector2(d / 30f, (h + 2f) / 40f + o * 0.01f));
                }
            }
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < cols - 1; c++)
                    m.Q(sub, idx[r, c], idx[r + 1, c], idx[r + 1, c + 1], idx[r, c + 1]);
        }

        // ---------------- Guardrail W-beam + tiang + collider tipis dua sisi
        static void BuildGuardrail(Transform parent, int c, ArenaSpline sp, ArenaDef def, int i0, int i1, bool left, bool right)
        {
            var vis = new MeshBuilder(); var col = new MeshBuilder();
            float o = def.halfWidth + def.shoulder + 0.4f;
            for (int s = -1; s <= 1; s += 2)
            {
                if ((s < 0 && !left) || (s > 0 && !right)) continue;
                for (int i = i0; i < i1; i++)
                {
                    int a = sp.Wrap(i), b = sp.Wrap(i + 1);
                    Vector3 pa = sp.pos[a] + sp.right[a] * (s * o), pb = sp.pos[b] + sp.right[b] * (s * o);
                    DoubleQuad(vis, pa + Vector3.up * 0.55f, pb + Vector3.up * 0.55f, pb + Vector3.up * 0.9f, pa + Vector3.up * 0.9f);
                    DoubleQuad(col, pa, pb, pb + Vector3.up * 1.2f, pa + Vector3.up * 1.2f);
                    if (i % 2 == 0)
                        vis.Box(pa + Vector3.up * 0.4f + sp.right[a] * (s * 0.12f), new Vector3(0.1f, 0.8f, 0.1f), Quaternion.LookRotation(sp.fwd[a]));
                }
            }
            var go = new GameObject($"MR_Rail_{c}"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = vis.ToMesh($"rail_{c}");
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = ArenaProps.Mat("steel"); r.shadowCastingMode = ShadowCastingMode.On;
            var cgo = new GameObject($"MR_RailCol_{c}"); cgo.transform.SetParent(parent, false);
            cgo.AddComponent<MeshCollider>().sharedMesh = col.ToMesh($"railcol_{c}");
        }
        static void DoubleQuad(MeshBuilder b, Vector3 a, Vector3 bb, Vector3 c, Vector3 d)
        {
            int i0 = b.Vert(a, new Vector2(0, 0)), i1 = b.Vert(bb, new Vector2(1, 0)), i2 = b.Vert(c, new Vector2(1, 1)), i3 = b.Vert(d, new Vector2(0, 1));
            b.Quad(i0, i1, i2, i3); b.Quad(i0, i3, i2, i1);
        }

        // ---------------- Start
        static float FindStraight(ArenaSpline sp)
        {
            int win = Mathf.RoundToInt(150f / sp.Step), back = Mathf.RoundToInt(60f / sp.Step);
            int best = 0; float bs = float.MaxValue;
            for (int i = 0; i < sp.Count; i += 3)
            {
                float s = 0; for (int k = -back; k < win; k++) s += sp.curv[sp.Wrap(i + k)];
                if (s < bs) { bs = s; best = i; }
            }
            return best * sp.Step;
        }

        static void BuildStartLine(ArenaRuntime rt)
        {
            var sp = rt.spline; sp.Sample(rt.startDist, out var p, out var f, out var r);
            float hw = rt.def.halfWidth;
            var b = new MeshBuilder(); Vector3 up = Vector3.up * 0.02f;
            int a = b.Vert(p - r * hw - f * 0.6f + up, new Vector2(0, 0)), bb = b.Vert(p - r * hw + f * 0.6f + up, new Vector2(0, 1));
            int c = b.Vert(p + r * hw + f * 0.6f + up, new Vector2(hw, 1)), d = b.Vert(p + r * hw - f * 0.6f + up, new Vector2(hw, 0));
            b.Quad(a, bb, c, d);
            var go = new GameObject("MR_StartLine"); go.transform.SetParent(rt.root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("startline");
            go.AddComponent<MeshRenderer>().sharedMaterial = MRUtil.NewLit("MR_Checker", Color.white, 0.3f, 0f, Tex.Checker(64), new Vector2(1f, 1f));
        }

        static void BuildGrid(ArenaRuntime rt)
        {
            var sp = rt.spline; float hw = rt.def.halfWidth;
            var b = new MeshBuilder();
            for (int k = 0; k < 4; k++)
            {
                int row = k / 2, col = k % 2;
                float d = rt.startDist - 7f - row * 9f - col * 4.5f;
                float lat = (col == 0 ? -1f : 1f) * hw * 0.45f;
                sp.Sample(d, out var p, out var f, out var r);
                Vector3 pos = p + r * lat + Vector3.up * 0.6f;
                rt.slots.Add(new Pose(pos, Quaternion.LookRotation(f, Vector3.up)));
                // marka slot putih
                Vector3 c0 = p + r * lat + f * 2.6f + Vector3.up * 0.018f;
                QuadFlat(b, c0, f, r, 1.0f, 0.12f);
            }
            var go = new GameObject("MR_GridMarks"); go.transform.SetParent(rt.root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("grid");
            go.AddComponent<MeshRenderer>().sharedMaterial = MRUtil.NewLit("MR_MarkWhite2", new Color(0.80f, 0.80f, 0.78f), 0.35f);
        }
        static void QuadFlat(MeshBuilder b, Vector3 c, Vector3 f, Vector3 r, float halfAcross, float halfAlong)
        {
            int a = b.Vert(c - r * halfAcross - f * halfAlong, Vector2.zero), bb = b.Vert(c - r * halfAcross + f * halfAlong, Vector2.up);
            int cc = b.Vert(c + r * halfAcross + f * halfAlong, Vector2.one), d = b.Vert(c + r * halfAcross - f * halfAlong, Vector2.right);
            b.Quad(a, bb, cc, d);
        }

        // ---------------- Props
        static void Put(Dictionary<int, Dictionary<string, List<CombineInstance>>> buckets, int chunk, Prop prop, Matrix4x4 m)
        {
            if (!buckets.TryGetValue(chunk, out var dict)) buckets[chunk] = dict = new Dictionary<string, List<CombineInstance>>();
            foreach (var part in prop.parts)
            {
                if (!dict.TryGetValue(part.mat, out var list)) dict[part.mat] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = part.mesh, transform = m, subMeshIndex = 0 });
            }
        }

        static void PlaceProps(ArenaRuntime rt, Dictionary<int, Dictionary<string, List<CombineInstance>>> B, bool innerIsLeft, float groundY)
        {
            var sp = rt.spline; var def = rt.def; float e = rt.RoadEdge; var rnd = new System.Random(def.key.GetHashCode());
            float R() => (float)rnd.NextDouble();
            int startIdx = Mathf.RoundToInt(rt.startDist / sp.Step);
            SideKind KindOf(int s) => (s < 0) == innerIsLeft ? def.innerSide : def.outerSide;

            void Along(string prop, float every, float chance, int sideMask, float oMin, float oMax, float sMin, float sMax, bool alignRoad)
            {
                var pr = ArenaProps.Get(prop);
                int stepI = Mathf.Max(1, Mathf.RoundToInt(every / sp.Step));
                for (int i = 0; i < sp.Count; i += stepI)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if ((sideMask & (s < 0 ? 1 : 2)) == 0 || R() > chance) continue;
                        int ii = sp.Wrap(i + (int)(R() * stepI));
                        if (Mathf.Abs(sp.Wrap(ii - startIdx + sp.Count / 2) - sp.Count / 2) * sp.Step < 45f) continue; // area start bersih (banner)
                        float o = Mathf.Lerp(oMin, oMax, R()); var k = KindOf(s);
                        float h = HeightAt(k, o, WallNoise(k, ii * sp.Step, s), sp.pos[ii].y, groundY);
                        Vector3 p = sp.pos[ii] + sp.right[ii] * (s * (e + o)) + Vector3.up * (h - 0.05f);
                        Quaternion rot = alignRoad ? Quaternion.LookRotation(sp.fwd[ii] * s, Vector3.up) : Quaternion.Euler(0, R() * 360f, 0);
                        float sc = Mathf.Lerp(sMin, sMax, R());
                        Put(B, ii / ChunkSamples, pr, Matrix4x4.TRS(p, rot, Vector3.one * sc));
                    }
                }
            }

            switch (def.id)
            {
                case ArenaId.JalanTol:
                {
                    // tiang lampu sisi luar tiap 40 m, lengan ke arah jalan (lokal -X)
                    var lamp = ArenaProps.Get("lamp"); int outer = innerIsLeft ? 1 : -1;
                    for (int i = 0; i < sp.Count; i += Mathf.RoundToInt(40f / sp.Step))
                    {
                        Vector3 p = sp.pos[i] + sp.right[i] * (outer * (e + 1.6f));
                        Quaternion rot = Quaternion.LookRotation(sp.fwd[i] * outer, Vector3.up);
                        Put(B, i / ChunkSamples, lamp, Matrix4x4.TRS(p, rot, Vector3.one));
                    }
                    // gantry rambu hijau tiap 600 m
                    var gantry = ArenaProps.Gantry(2f * (e + 1.5f), 5.6f);
                    for (float d = rt.startDist + 300f; d < rt.startDist + sp.Length - 100f; d += 600f)
                    {
                        sp.Sample(d, out var p, out var f, out var r); int ci = sp.Wrap(Mathf.RoundToInt(sp.WrapDist(d) / sp.Step)) / ChunkSamples;
                        Put(B, ci, gantry, Matrix4x4.TRS(p, Quaternion.LookRotation(f, Vector3.up), Vector3.one));
                    }
                    // kanopi gerbang tol 140 m setelah start
                    {
                        sp.Sample(rt.startDist + 140f, out var p, out var f, out var r);
                        int ci = sp.Wrap(Mathf.RoundToInt(sp.WrapDist(rt.startDist + 140f) / sp.Step)) / ChunkSamples;
                        Put(B, ci, ArenaProps.TollCanopy(2f * e, 5.8f), Matrix4x4.TRS(p, Quaternion.LookRotation(f, Vector3.up), Vector3.one));
                    }
                    Along("tree", 30f, 0.55f, 3, 8f, 26f, 0.9f, 1.4f, false);
                    // gedung jauh
                    for (int k = 0; k < 70; k++)
                    {
                        float ang = R() * Mathf.PI * 2f; Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                        float ext = 0; foreach (var p in sp.pos) ext = Mathf.Max(ext, Vector3.Dot(p - sp.Center, dir));
                        Vector3 pos = sp.Center + dir * (ext + 160f + R() * 380f); pos.y = groundY;
                        var size = new Vector3(18f + R() * 26f, 30f + R() * 120f, 18f + R() * 26f);
                        Put(B, -1, ArenaProps.Building(size, k % 4), Matrix4x4.TRS(pos, Quaternion.Euler(0, R() * 90f, 0), Vector3.one));
                    }
                    break;
                }
                case ArenaId.Pegunungan:
                {
                    int inner = innerIsLeft ? 1 : 2, outerM = innerIsLeft ? 2 : 1;
                    Along("pine", 6f, 0.55f, outerM, 8f, 38f, 0.8f, 1.5f, false);
                    Along("pine", 7f, 0.5f, inner, 16f, 42f, 0.8f, 1.5f, false);
                    Along("rock", 30f, 0.6f, inner, 1.6f, 3.0f, 0.6f, 1.3f, false);
                    Along("rock", 45f, 0.5f, outerM, 9f, 30f, 0.8f, 1.8f, false);
                    for (int k = 0; k < 16; k++)
                    {
                        float ang = k / 16f * Mathf.PI * 2f + R() * 0.3f; Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                        Vector3 pos = sp.Center + dir * (1250f + R() * 550f); pos.y = groundY;
                        Put(B, -1, ArenaProps.FarMountain(300f + R() * 200f, 250f + R() * 300f, k), Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one));
                    }
                    break;
                }
                case ArenaId.NgaraiGurun:
                {
                    Along("cactus", 18f, 0.6f, 3, 1.6f, 3.6f, 0.7f, 1.3f, false);
                    Along("shrub", 9f, 0.7f, 3, 1.2f, 4.0f, 0.6f, 1.4f, false);
                    Along("redrock", 35f, 0.6f, 3, 4.5f, 6.5f, 0.7f, 1.6f, false);
                    for (int k = 0; k < 12; k++)
                    {
                        float ang = k / 12f * Mathf.PI * 2f + R() * 0.4f; Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                        float ext = 0; foreach (var p in sp.pos) ext = Mathf.Max(ext, Vector3.Dot(p - sp.Center, dir));
                        Vector3 pos = sp.Center + dir * (ext + 300f + R() * 700f); pos.y = groundY;
                        Put(B, -1, ArenaProps.Mesa(60f + R() * 100f, 60f + R() * 80f, k, "redrock"), Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one));
                    }
                    break;
                }
            }
        }

        static void FlushProps(ArenaRuntime rt, Dictionary<int, Dictionary<string, List<CombineInstance>>> B)
        {
            int objs = 0, inst = 0;
            foreach (var kv in B)
            {
                foreach (var mk in kv.Value)
                {
                    var list = mk.Value; if (list.Count == 0) continue;
                    // pecah per 600 instance supaya mesh tidak raksasa
                    for (int s = 0; s < list.Count; s += 600)
                    {
                        var part = list.GetRange(s, Mathf.Min(600, list.Count - s));
                        var mesh = new Mesh { name = $"props_{kv.Key}_{mk.Key}_{s}", indexFormat = IndexFormat.UInt32 };
                        mesh.CombineMeshes(part.ToArray(), true, true); mesh.RecalculateBounds();
                        var go = new GameObject($"MR_Props_{kv.Key}_{mk.Key}"); go.transform.SetParent(rt.root.transform, false);
                        go.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = ArenaProps.Mat(mk.Key);
                        r.shadowCastingMode = kv.Key < 0 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                        objs++; inst += part.Count;
                    }
                }
            }
            Debug.Log($"[MR_ARENA] Props: {inst} instance digabung jadi {objs} renderer (tanpa collider).");
        }
    }
}
