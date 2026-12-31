// =============================================================================
//  Midnight Rush v0.4.2 - CityLife: dunia yang bergerak di sekitar trek.
//  Semua prosedural (tanpa aset), satu material vertex-color, objek jauh dimatikan.
//   Kota Neon : lalu lintas dua arah, pejalan kaki, ruko + kios, papan nama neon,
//               kereta layang, penonton, balon udara iklan.
//   Jalan Tol : jalan layang berisi mobil/bus/truk, gedung berjendela, rambu hijau,
//               rest area, penonton.
//   Pegunungan: desa terasering, pohon, warung, penonton, burung, balon udara.
//   Gurun     : SPBU, kafe, truk parkir, kincir angin, tiang listrik, rumput gelinding.
//  Kendaraan selalu menghadap arah geraknya (depan model = +Z, LookRotation arah jalan).
//  Log: [MR_LIFE]
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.Graphics
{
    // penampung mesh berwarna
    class VMesh
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();
        public int Count => v.Count;

        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col)
        {
            int i = v.Count;
            var nr = Vector3.Cross(b - a, e - a).normalized;
            v.Add(a); v.Add(b); v.Add(d); v.Add(e);
            for (int k = 0; k < 4; k++) { n.Add(nr); c.Add(col); }
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void Box(Vector3 p, Vector3 size, Color col, Quaternion rot)
        {
            Vector3 x = rot * Vector3.right * size.x * 0.5f, y = rot * Vector3.up * size.y * 0.5f,
                    z = rot * Vector3.forward * size.z * 0.5f;
            Quad(p - x + y - z, p - x + y + z, p + x + y + z, p + x + y - z, col); // atas
            Quad(p - x - y + z, p - x - y - z, p + x - y - z, p + x - y + z, col); // bawah
            Quad(p - x - y + z, p + x - y + z, p + x + y + z, p - x + y + z, col); // depan
            Quad(p + x - y - z, p - x - y - z, p - x + y - z, p + x + y - z, col); // belakang
            Quad(p + x - y + z, p + x - y - z, p + x + y - z, p + x + y + z, col); // kanan
            Quad(p - x - y - z, p - x - y + z, p - x + y + z, p - x + y - z, col); // kiri
        }
        public void Box(Vector3 p, Vector3 size, Color col) => Box(p, size, col, Quaternion.identity);
        public void Box(float x, float y, float z, float sx, float sy, float sz, Color col)
            => Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), col, Quaternion.identity);

        // benda putar bersegi banyak; rad[i] = jari-jari pada ketinggian y[i] (jari-jari 0 = pucuk)
        public void Lathe(Vector3 p, float[] y, float[] rad, int seg, Color a, Color b)
        {
            for (int k = 0; k < seg; k++)
            {
                float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                var col = k % 2 == 0 ? a : b;
                for (int i = 0; i + 1 < y.Length; i++)
                {
                    Vector3 l0 = p + d0 * rad[i] + Vector3.up * y[i], l1 = p + d1 * rad[i] + Vector3.up * y[i];
                    Vector3 h0 = p + d0 * rad[i + 1] + Vector3.up * y[i + 1], h1 = p + d1 * rad[i + 1] + Vector3.up * y[i + 1];
                    // pucuk atas: segitiga dibentuk sebagai quad dengan sudut awal yang tidak berimpit
                    if (rad[i + 1] <= 0.001f) Quad(l1, l0, h0, h1, col);
                    else Quad(l0, h0, h1, l1, col);
                }
            }
        }

        // kotak meruncing: alas (bw x bl) ke atap (tw x tl) yang digeser tz
        public void Taper(Vector3 p, float bw, float bl, float tw, float tl, float h, float tz, Color col)
        {
            Vector3 a = p + new Vector3(-bw, 0, -bl) * 0.5f, b = p + new Vector3(bw, 0, -bl) * 0.5f,
                    c = p + new Vector3(bw, 0, bl) * 0.5f, d = p + new Vector3(-bw, 0, bl) * 0.5f;
            var up = new Vector3(0, h, tz);
            Vector3 e = p + up + new Vector3(-tw, 0, -tl) * 0.5f, f = p + up + new Vector3(tw, 0, -tl) * 0.5f,
                    g = p + up + new Vector3(tw, 0, tl) * 0.5f, i = p + up + new Vector3(-tw, 0, tl) * 0.5f;
            Quad(e, i, g, f, col);           // atap
            Quad(d, c, g, i, col);           // depan
            Quad(b, a, e, f, col);           // belakang
            Quad(c, b, f, g, col);           // kanan
            Quad(a, d, i, e, col);           // kiri
        }

        public Mesh ToMesh()
        {
            var m = new Mesh { name = "MR_Life", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    public class CityLife : MonoBehaviour
    {
        // ---------------- gerak ----------------
        enum Kind { Road, Walker, Bob, Spin, Fly, Roll }
        class Mover
        {
            public Kind kind;
            public Transform tr, legL, legR;
            public float s, lat, height, speed, phase, radius;
            public Vector3 home;
            public bool visible = true;
        }

        readonly List<Mover> movers = new List<Mover>();
        Spline sp;
        System.Random rng;
        Material mat;
        Transform root;
        float start, hw;
        float nextCull;
        readonly HashSet<Mesh> owned = new HashSet<Mesh>();

        void OnDestroy()
        {
            foreach (var m in owned) if (m != null) Destroy(m);
            if (mat != null) Destroy(mat);
        }

        const string NodeName = "MR_CityLife";

        public static void Ensure(GameObject track, Spline spline, int arena, float startOffset)
        {
            if (DayLookFix.Disabled || track == null || spline == null) return;
            if (track.transform.Find(NodeName) != null) return;
            var sh = DayLookFix.Load("MRLife");
            if (sh == null) return;
            var go = new GameObject(NodeName);
            go.transform.SetParent(track.transform, false);
            var life = go.AddComponent<CityLife>();
            life.sp = spline; life.root = go.transform; life.start = startOffset;
            life.mat = new Material(sh) { name = "MR_Life" };
            life.rng = new System.Random(4100 + arena);
            // samakan dengan lebar aspal NeonDecor
            life.hw = arena == 0 ? Spline.RoadHalfWidth : arena == 1 ? 8.5f : arena == 2 ? 5.5f : 6.5f;
            try
            {
                if (arena == 0) life.City();
                else if (arena == 1) life.Toll();
                else if (arena == 2) life.Mountain();
                else life.Desert();
                life.StartCrowd(arena);
            }
            catch (System.Exception e) { Debug.LogWarning("[MR_LIFE] " + e); }
            Debug.Log($"[MR_LIFE] arena {arena}: {life.movers.Count} objek bergerak");
        }

        // ---------------- utilitas ----------------
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        T Pick<T>(T[] a) => a[rng.Next(a.Length)];
        static Color C(float r, float g, float b, float glow = 0f) => new Color(r, g, b, glow);

        void Frame(float s, out Vector3 p, out Vector3 t, out Vector3 r)
        {
            sp.SampleAt(s, out p, out t, out _);
            r = Vector3.Cross(Vector3.up, t).normalized;
        }

        // true bila titik menjorok ke badan jalan (bagian trek lain yang berdekatan)
        bool OnRoad(Vector3 p, float margin)
        {
            float lim = (hw + margin) * (hw + margin);
            for (int i = 0; i < sp.Count; i += 2)
            {
                float dx = sp.Pts[i].x - p.x, dz = sp.Pts[i].z - p.z;
                if (dx * dx + dz * dz < lim) return true;
            }
            return false;
        }

        // posisi + rotasi di tepi trek; rotasi "menghadap jalan"
        bool Spot(float s, float lat, float margin, out Vector3 pos, out Quaternion face)
        {
            Frame(s, out var p, out var t, out var r);
            pos = p + r * lat;
            face = Quaternion.LookRotation(-r * Mathf.Sign(lat), Vector3.up);
            return !OnRoad(pos, margin);
        }

        Transform Node(string name, Mesh mesh, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            owned.Add(mesh);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        // statik dikelompokkan per 100 m supaya culling kamera bekerja
        readonly Dictionary<int, VMesh> chunks = new Dictionary<int, VMesh>();
        VMesh At(float s)
        {
            int k = Mathf.FloorToInt(Mathf.Repeat(s, sp.Length) / 100f);
            if (!chunks.TryGetValue(k, out var m)) chunks[k] = m = new VMesh();
            return m;
        }
        void Flush()
        {
            foreach (var kv in chunks)
                if (kv.Value.Count > 0) Node("Statik" + kv.Key, kv.Value.ToMesh(), root, Vector3.zero, Quaternion.identity);
            chunks.Clear();
        }

        // tambah bentuk di ruang lokal (pos, rot): z+ = menghadap jalan
        static void Local(VMesh m, Vector3 pos, Quaternion rot, float x, float y, float z, float sx, float sy, float sz, Color c)
            => m.Box(pos + rot * new Vector3(x, y, z), new Vector3(sx, sy, sz), c, rot);

        // ---------------- kendaraan ----------------
        Mesh[] cars; Mesh bus, truck;
        void BuildVehicles()
        {
            var paints = new[] { C(0.85f, 0.08f, 0.10f), C(0.92f, 0.92f, 0.94f), C(0.08f, 0.30f, 0.80f),
                                 C(0.95f, 0.72f, 0.05f, 0.15f), C(0.12f, 0.13f, 0.16f), C(0.10f, 0.55f, 0.45f) };
            cars = new Mesh[paints.Length];
            for (int i = 0; i < paints.Length; i++)
            {
                var m = new VMesh();
                m.Taper(new Vector3(0, 0.30f, 0), 1.80f, 4.20f, 1.88f, 4.30f, 0.34f, 0f, paints[i]);   // bemper
                m.Taper(new Vector3(0, 0.64f, 0), 1.88f, 4.30f, 1.70f, 3.95f, 0.28f, -0.05f, paints[i]); // bodi
                m.Taper(new Vector3(0, 0.92f, -0.20f), 1.66f, 2.55f, 1.34f, 1.35f, 0.50f, -0.20f, C(0.10f, 0.16f, 0.24f)); // kaca
                m.Box(0, 1.45f, -0.40f, 1.36f, 0.07f, 1.37f, paints[i]);
                if (i == 3) m.Box(0, 1.52f, -0.35f, 0.6f, 0.2f, 0.3f, C(1f, 0.95f, 0.6f, 1f)); // taksi
                Wheels(m, 0.93f, 1.35f, 0.36f);
                Lamps(m, 0.62f, 0.68f, 2.11f);
                cars[i] = m.ToMesh();
            }
            var b = new VMesh();
            b.Box(0, 1.85f, 0, 2.5f, 2.7f, 10f, C(0.10f, 0.45f, 0.75f));
            foreach (float x in new[] { -1.27f, 1.27f })
                for (float z = -4f; z <= 4f; z += 1.6f) b.Box(x, 2.35f, z, 0.04f, 0.9f, 1.2f, C(1f, 0.86f, 0.55f, 0.8f));
            b.Box(0, 2.3f, 5.02f, 2.2f, 1.3f, 0.04f, C(0.12f, 0.18f, 0.26f));
            Wheels(b, 1.22f, 3.6f, 0.55f); Lamps(b, 0.85f, 0.9f, 5.02f);
            bus = b.ToMesh();
            var tk = new VMesh();
            tk.Box(0, 2.1f, -1.2f, 2.5f, 2.7f, 7.4f, C(0.78f, 0.78f, 0.75f));
            tk.Box(0, 1.65f, 3.9f, 2.4f, 2.2f, 2.3f, C(0.80f, 0.25f, 0.08f));
            tk.Box(0, 2.1f, 5.07f, 2.1f, 0.8f, 0.04f, C(0.12f, 0.18f, 0.26f));
            Wheels(tk, 1.2f, 3.6f, 0.55f); Lamps(tk, 0.85f, 0.9f, 5.07f);
            truck = tk.ToMesh();
        }
        static void Wheels(VMesh m, float x, float z, float r)
        {
            var black = C(0.025f, 0.025f, 0.03f);
            foreach (float sx in new[] { -x, x })
                foreach (float sz in new[] { -z, z })
                {
                    m.Box(new Vector3(sx, r, sz), new Vector3(0.24f, r * 2f, r * 1.45f), black);
                    m.Box(new Vector3(sx, r, sz), new Vector3(0.23f, r * 1.45f, r * 2f), black);
                }
        }
        // depan (+z) lampu putih, belakang (-z) lampu merah
        static void Lamps(VMesh m, float x, float y, float z)
        {
            foreach (float sx in new[] { -x, x })
            {
                m.Box(sx, y, z, 0.38f, 0.17f, 0.05f, C(1f, 0.96f, 0.82f, 1f));
                m.Box(sx, y, -z, 0.38f, 0.17f, 0.05f, C(1f, 0.04f, 0.04f, 1f));
            }
        }

        // lajur lalu lintas sepanjang spline; dir +1 searah balapan, -1 berlawanan
        void Traffic(float lat, float height, float dir, float gap, float speed, bool heavy)
        {
            for (float s = R(0, gap); s < sp.Length - gap * 0.5f; s += gap)
            {
                double roll = heavy ? rng.NextDouble() : 1.0;
                var mesh = roll < 0.14 ? bus : roll < 0.3 ? truck : Pick(cars);
                var tr = Node("LaluLintas", mesh, root, Vector3.zero, Quaternion.identity);
                // kecepatan sama per lajur supaya tidak saling tembus
                movers.Add(new Mover { kind = Kind.Road, tr = tr, s = s, lat = lat, height = height, speed = speed * dir });
            }
        }

        void Parked(float s, float lat, Mesh mesh)
        {
            if (!Spot(s, lat, 1.2f, out var p, out _)) return;
            Frame(s, out _, out var t, out _);
            Node("Parkir", mesh, root, p, Quaternion.LookRotation(t, Vector3.up));
        }

        // ---------------- manusia ----------------
        Mesh[] torsos; Mesh leg;
        static readonly float[,] Skin = { { 0.80f, 0.58f, 0.42f }, { 0.62f, 0.43f, 0.30f }, { 0.92f, 0.72f, 0.58f } };
        static readonly float[,] Shirt = { { 0.85f, 0.15f, 0.18f }, { 0.10f, 0.50f, 0.85f }, { 0.95f, 0.75f, 0.10f },
                                           { 0.92f, 0.92f, 0.92f }, { 0.15f, 0.65f, 0.35f }, { 0.55f, 0.20f, 0.70f }, { 0.95f, 0.45f, 0.10f } };

        void Torso(VMesh m, float x, float z, bool cheer, bool umbrella)
        {
            int si = rng.Next(7), sk = rng.Next(3);
            var shirt = C(Shirt[si, 0], Shirt[si, 1], Shirt[si, 2], 0.12f);
            var skin = C(Skin[sk, 0], Skin[sk, 1], Skin[sk, 2], 0.1f);
            m.Box(x, 1.16f, z, 0.46f, 0.62f, 0.27f, shirt);
            m.Box(x, 1.66f, z, 0.27f, 0.29f, 0.27f, skin);
            m.Box(x, 1.82f, z - 0.02f, 0.30f, 0.09f, 0.30f, C(0.06f, 0.04f, 0.03f));
            foreach (float ax in new[] { -0.30f, 0.30f })
                m.Box(x + ax, cheer ? 1.62f : 1.13f, z, 0.11f, 0.58f, 0.13f, shirt);
            if (umbrella)
            {
                int ui = rng.Next(7);
                var u = C(Shirt[ui, 0], Shirt[ui, 1], Shirt[ui, 2], 0.3f);
                m.Box(x + 0.22f, 1.75f, z + 0.1f, 0.04f, 0.9f, 0.04f, C(0.2f, 0.2f, 0.22f));
                m.Box(x + 0.1f, 2.2f, z, 1.15f, 0.08f, 1.15f, u);
                m.Box(x + 0.1f, 2.29f, z, 0.7f, 0.1f, 0.7f, u);
            }
        }

        void BuildPeople(bool rain)
        {
            torsos = new Mesh[10];
            for (int i = 0; i < torsos.Length; i++)
            {
                var m = new VMesh(); Torso(m, 0, 0, false, rain && i % 2 == 0); torsos[i] = m.ToMesh();
            }
            var l = new VMesh(); l.Box(0, -0.43f, 0, 0.17f, 0.86f, 0.19f, C(0.09f, 0.11f, 0.18f)); leg = l.ToMesh();
        }

        // range > 0: mondar-mandir di sekitar titik awal; 0 = keliling trotoar
        void Walker(float s, float lat, float height, float range = 0f)
        {
            var tr = Node("Orang", Pick(torsos), root, Vector3.zero, Quaternion.identity);
            var a = Node("KakiKiri", leg, tr, new Vector3(-0.12f, 0.87f, 0), Quaternion.identity);
            var b = Node("KakiKanan", leg, tr, new Vector3(0.12f, 0.87f, 0), Quaternion.identity);
            movers.Add(new Mover { kind = Kind.Walker, tr = tr, legL = a, legR = b, s = s, lat = lat, height = height, radius = range, home = new Vector3(s, 0, 0),
                                   speed = R(0.9f, 1.6f) * (rng.Next(2) == 0 ? 1f : -1f), phase = R(0, 6f) });
        }

        // kelompok penonton yang melompat-lompat + bendera
        void Crowd(Vector3 pos, Quaternion face, int count)
        {
            var m = new VMesh();
            for (int i = 0; i < count; i++)
            {
                float x = (i - count * 0.5f) * 0.72f, z = R(-0.25f, 0.25f);
                Torso(m, x, z, rng.Next(2) == 0, false);
                m.Box(x - 0.12f, 0.43f, z, 0.17f, 0.86f, 0.19f, C(0.09f, 0.11f, 0.18f));
                m.Box(x + 0.12f, 0.43f, z, 0.17f, 0.86f, 0.19f, C(0.09f, 0.11f, 0.18f));
            }
            int fi = rng.Next(7);
            m.Box(0, 2.0f, 0, 0.05f, 1.6f, 0.05f, C(0.8f, 0.8f, 0.8f));
            m.Box(0.45f, 2.62f, 0, 0.85f, 0.45f, 0.03f, C(Shirt[fi, 0], Shirt[fi, 1], Shirt[fi, 2], 0.5f));
            var tr = Node("Penonton", m.ToMesh(), root, pos, face);
            movers.Add(new Mover { kind = Kind.Bob, tr = tr, home = pos, phase = R(0, 6f), speed = R(4f, 7f) });
        }

        void StartCrowd(int arena)
        {
            if (torsos == null) BuildPeople(arena == 0);
            float lat = arena == 0 ? hw + 2.4f : hw + 3f;
            for (float s = start - 48f; s < start - 4f; s += 6.5f)
                foreach (float side in new[] { -1f, 1f })
                {
                    if (!Spot(s, side * lat, 1.2f, out var p, out var face)) continue;
                    Crowd(p + Vector3.up * 0.15f, face, 6);
                    // pagar + podium rendah
                    var m = At(s);
                    Local(m, p, face, 0, 0.6f, 0.75f, 5.8f, 0.12f, 0.12f, C(0.9f, 0.9f, 0.95f, 0.3f));
                    Local(m, p, face, 0, 0.07f, 0, 6f, 0.16f, 1.5f, C(0.16f, 0.17f, 0.22f));
                }
            Flush();
        }

        // ---------------- tanaman & bangunan ----------------
        void Tree(VMesh m, Vector3 p, float h)
        {
            m.Box(p + Vector3.up * h * 0.3f, new Vector3(0.35f, h * 0.6f, 0.35f), C(0.22f, 0.13f, 0.07f));
            var g = C(R(0.08f, 0.16f), R(0.30f, 0.45f), R(0.08f, 0.18f));
            var g2 = new Color(g.r * 1.25f, g.g * 1.2f, g.b, 0f);
            m.Lathe(p + Vector3.up * h * 0.40f,
                    new[] { 0f, h * 0.12f, h * 0.30f, h * 0.48f, h * 0.60f },
                    new[] { h * 0.10f, h * 0.27f, h * 0.29f, h * 0.17f, 0f }, 7, g, g2);
        }

        void House(VMesh m, Vector3 p, Quaternion rot, float w, float h, float d)
        {
            var walls = new[] { C(0.90f, 0.84f, 0.70f), C(0.72f, 0.82f, 0.86f), C(0.92f, 0.70f, 0.55f), C(0.88f, 0.88f, 0.86f) };
            var roofs = new[] { C(0.66f, 0.20f, 0.12f), C(0.45f, 0.14f, 0.10f), C(0.14f, 0.28f, 0.40f) };
            var roof = Pick(roofs);
            Local(m, p, rot, 0, h * 0.5f, 0, w, h, d, Pick(walls));
            // atap pelana
            float rw = d * 0.62f;
            foreach (float z in new[] { -1f, 1f })
                m.Box(p + rot * new Vector3(0, h + d * 0.17f, z * d * 0.25f), new Vector3(w + 0.6f, 0.18f, rw),
                      roof, rot * Quaternion.Euler(z * 32f, 0, 0));
            Local(m, p, rot, 0, 1.1f, d * 0.5f + 0.02f, 1.1f, 2.2f, 0.06f, C(0.28f, 0.16f, 0.09f));
            foreach (float x in new[] { -w * 0.3f, w * 0.3f })
                Local(m, p, rot, x, h * 0.58f, d * 0.5f + 0.02f, 1.2f, 1.1f, 0.06f, C(1f, 0.82f, 0.45f, 0.65f));
        }

        // warung / toko: etalase menyala, kanopi belang, meja, papan nama
        void Shop(VMesh m, Vector3 p, Quaternion rot, float w, string name, Color accent)
        {
            Local(m, p, rot, 0, 1.75f, -0.35f, w, 3.5f, 0.5f, C(0.20f, 0.18f, 0.22f));
            Local(m, p, rot, 0, 1.35f, -0.08f, w - 0.8f, 2.1f, 0.06f, C(1f, 0.80f, 0.48f, 0.8f));
            for (float x = -w * 0.5f + 0.4f; x <= w * 0.5f - 0.3f; x += 1.3f)
                Local(m, p, rot, x, 1.35f, -0.03f, 0.07f, 2.1f, 0.05f, C(0.12f, 0.10f, 0.12f));
            int n = Mathf.RoundToInt(w / 0.6f);
            for (int i = 0; i < n; i++)
                Local(m, p, rot, -w * 0.5f + (i + 0.5f) * w / n, 2.65f, 0.2f, w / n, 0.12f, 0.9f,
                      i % 2 == 0 ? accent : C(0.94f, 0.94f, 0.92f, 0.2f));
            Local(m, p, rot, 0, 3.35f, 0f, w * 0.9f, 0.9f, 0.1f, C(0.04f, 0.04f, 0.07f));
            Text(m, p + rot * new Vector3(0, 3.35f, 0.08f), rot, name, 0.11f, new Color(accent.r, accent.g, accent.b, 1f));
        }

        // ---------------- huruf LED 5x7 (tanpa font/tekstur) ----------------
        static readonly Dictionary<char, string> Font = new Dictionary<char, string>
        {
            {'A',"01110100011000111111100011000110001"}, {'B',"11110100011000111110100011000111110"},
            {'C',"01110100011000010000100001000101110"}, {'D',"11110100011000110001100011000111110"},
            {'E',"11111100001000011110100001000011111"}, {'F',"11111100001000011110100001000010000"},
            {'G',"01110100011000010111100011000101110"}, {'H',"10001100011000111111100011000110001"},
            {'I',"01110001000010000100001000010001110"}, {'J',"00111000100001000010000101001001100"},
            {'K',"10001100101010011000101001001010001"}, {'L',"10000100001000010000100001000011111"},
            {'M',"10001110111010110101100011000110001"}, {'N',"10001110011010110011100011000110001"},
            {'O',"01110100011000110001100011000101110"}, {'P',"11110100011000111110100001000010000"},
            {'R',"11110100011000111110101001001010001"}, {'S',"01111100001000001110000010000111110"},
            {'T',"11111001000010000100001000010000100"}, {'U',"10001100011000110001100011000101110"},
            {'W',"10001100011000110101101011010101010"}, {'Y',"10001100010101000100001000010000100"},
            {'1',"00100011000010000100001000010001110"}, {'2',"01110100010000100010001000100011111"},
            {'4',"00010001100101010010111110001000010"}, {'0',"01110100011001110101110011000101110"},
            {'5',"11111100001111000001000011000101110"}, {'8',"01110100011000101110100011000101110"},
        };

        // rot * +Z = arah pembaca; huruf dibaca benar dari depan
        static void Text(VMesh m, Vector3 center, Quaternion rot, string text, float px, Color col, bool vertical = false)
        {
            Vector3 right = rot * Vector3.left, up = Vector3.up;
            float w = vertical ? 5f * px : (text.Length * 6 - 1) * px, h = vertical ? (text.Length * 8 - 1) * px : 7f * px;
            var topLeft = center - right * w * 0.5f + up * h * 0.5f;
            for (int i = 0; i < text.Length; i++)
            {
                if (!Font.TryGetValue(text[i], out var bits)) continue;
                var o = topLeft + (vertical ? -up * (i * 8 * px) : right * (i * 6 * px));
                for (int y = 0; y < 7; y++)
                    for (int x = 0; x < 5; x++)
                    {
                        if (bits[y * 5 + x] != '1') continue;
                        var a = o + right * (x * px) - up * (y * px);
                        m.Quad(a, a + right * px * 0.92f, a + right * px * 0.92f - up * px * 0.92f, a - up * px * 0.92f, col);
                    }
            }
        }

        // gedung dengan jendela menyala acak
        void Block(VMesh m, Vector3 p, Quaternion rot, float w, float h, float d)
        {
            var wall = C(R(0.10f, 0.22f), R(0.12f, 0.24f), R(0.20f, 0.34f));
            Local(m, p, rot, 0, h * 0.5f, 0, w, h, d, wall);
            var lit = new[] { C(1f, 0.80f, 0.45f, 0.9f), C(0.65f, 0.85f, 1f, 0.85f), C(0.08f, 0.10f, 0.16f), C(0.08f, 0.10f, 0.16f) };
            for (float y = 3f; y < h - 2f; y += 3.6f)
                for (float x = -w * 0.5f + 1.6f; x <= w * 0.5f - 1.4f; x += 2.8f)
                {
                    var col = Pick(lit);
                    var a = p + rot * new Vector3(x - 0.8f, y, d * 0.5f + 0.05f);
                    var e = rot * Vector3.right * 1.6f; var u = Vector3.up * 1.9f;
                    m.Quad(a, a + e, a + e + u, a + u, col);
                }
            Local(m, p, rot, 0, h + 0.25f, 0, w + 0.4f, 0.5f, d + 0.4f, C(0.2f, 0.8f, 1f, 0.55f));
        }

        void Balloon(Vector3 pos, Color a, Color b, string label)
        {
            var m = new VMesh();
            m.Lathe(Vector3.zero, new[] { -1.2f, 1.2f, 4.5f, 8f, 11.5f, 13.8f, 14.8f },
                    new[] { 1.6f, 4.2f, 6.8f, 7.4f, 6f, 3.2f, 0f }, 14, a, b);
            m.Box(0, -5f, 0, 2.6f, 1.8f, 2.6f, C(0.35f, 0.22f, 0.10f));
            foreach (float x in new[] { -1.2f, 1.2f }) m.Box(x, -2.8f, 0, 0.1f, 3.4f, 0.1f, C(0.1f, 0.1f, 0.1f));
            if (label != null) Text(m, new Vector3(0, 7.5f, 7.9f), Quaternion.identity, label, 0.45f, C(1f, 1f, 1f, 1f));
            var tr = Node("BalonUdara", m.ToMesh(), root, pos, Quaternion.identity);
            movers.Add(new Mover { kind = Kind.Fly, tr = tr, home = pos, radius = 35f, speed = 0.04f, phase = R(0, 6f) });
        }

        void Birds(Vector3 center, float radius, int count, Color col)
        {
            var m = new VMesh();
            m.Box(0, 0, 0, 0.22f, 0.18f, 0.8f, col);
            m.Box(new Vector3(-0.6f, 0.12f, 0), new Vector3(1.1f, 0.05f, 0.35f), col, Quaternion.Euler(0, 0, -16f));
            m.Box(new Vector3(0.6f, 0.12f, 0), new Vector3(1.1f, 0.05f, 0.35f), col, Quaternion.Euler(0, 0, 16f));
            var mesh = m.ToMesh();
            for (int i = 0; i < count; i++)
            {
                var tr = Node("Burung", mesh, root, center, Quaternion.identity);
                movers.Add(new Mover { kind = Kind.Fly, tr = tr, home = center + new Vector3(R(-4, 4), R(-3, 3), R(-4, 4)),
                                       radius = radius + R(-5f, 5f), speed = 0.28f, phase = i * 0.22f });
            }
        }

        Vector3 Middle()
        {
            var c = Vector3.zero;
            foreach (var p in sp.Pts) c += p;
            return c / sp.Count;
        }

        // +1 bila sisi kanan (lateral positif) adalah sisi LUAR loop
        float OuterSide()
        {
            var c = Middle(); float sum = 0f;
            for (int i = 0; i < sp.Count; i++) sum += Vector3.Dot(sp.Right(i), sp.Pts[i] - c);
            return sum >= 0f ? 1f : -1f;
        }

        // =============== KOTA NEON ===============
        void City()
        {
            BuildVehicles(); BuildPeople(true);
            var road = C(0.035f, 0.04f, 0.06f); var line = C(0.75f, 0.70f, 0.45f, 0.25f);
            // jalan pinggir di belakang trotoar (x = hw+3.3 .. hw+5.9)
            for (float s = 0; s < sp.Length; s += 4f)
            {
                Frame(s, out var p, out _, out var r);
                Frame(s + 4.1f, out var q, out _, out var w);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 up = Vector3.up * 0.03f;
                    At(s).Quad(p + r * side * (hw + 3.25f) + up, q + w * side * (hw + 3.25f) + up,
                               q + w * side * (hw + 5.95f) + up, p + r * side * (hw + 5.95f) + up, road);
                    At(s).Quad(p + r * side * (hw + 3.28f) + up * 1.4f, q + w * side * (hw + 3.28f) + up * 1.4f,
                               q + w * side * (hw + 3.38f) + up * 1.4f, p + r * side * (hw + 3.38f) + up * 1.4f, line);
                }
            }
            // lajur kiri searah, kanan berlawanan (seperti lalu lintas Indonesia)
            Traffic(-(hw + 4.6f), 0.03f, 1f, 34f, 9f, false);
            Traffic(hw + 4.6f, 0.03f, -1f, 30f, 8f, false);

            for (float s = 3f; s < sp.Length; s += 9f)
                foreach (float side in new[] { -1f, 1f })
                {
                    if (side > 0 && s < 45f) continue; // zona banner
                    if (rng.NextDouble() < 0.75) Walker(s + R(-3, 3), side * (hw + R(1.25f, 1.6f)), 0.15f);
                    if (rng.NextDouble() < 0.35) Walker(s + R(-3, 3), side * (hw + R(2.8f, 3.0f)), 0.15f);
                }

            string[] shops = { "WARKOP", "BENGKEL", "SOTO", "ARCADE", "HOTEL", "KOPI", "SATE", "BAKSO", "DISTRO", "24 JAM" };
            string[] tall = { "KARAOKE", "HOTEL", "NEON", "BILYARD", "MALL", "BANK", "PIJAT" };
            var accents = new[] { C(0.05f, 0.90f, 1f, 1f), C(1f, 0.15f, 0.70f, 1f), C(1f, 0.75f, 0.10f, 1f),
                                  C(0.30f, 1f, 0.40f, 1f), C(1f, 0.20f, 0.20f, 1f) };
            var halos = new Geo[accents.Length];
            for (int i = 0; i < halos.Length; i++) halos[i] = new Geo();
            int k = 0;
            for (float s = 9f; s < sp.Length; s += 8.5f)
                foreach (float side in new[] { -1f, 1f })
                {
                    if (side > 0 && s < 55f) continue;
                    if (!Spot(s, side * (hw + 6.35f), 4f, out var p, out var face)) continue;
                    int ai = rng.Next(accents.Length);
                    var accent = accents[ai];
                    Shop(At(s), p, face, 7.4f, Pick(shops), accent);
                    halos[ai].Halo(p + face * new Vector3(0f, 3.35f, 0.5f), 8f, 2.6f);
                    if (++k % 5 == 0)
                    {
                        // papan vertikal tegak lurus jalan, terbaca oleh pengemudi
                        Frame(s, out _, out var t, out var r);
                        var rot = Quaternion.LookRotation(-t, Vector3.up);
                        string word = Pick(tall);
                        var c = p - r * side * 0.9f + Vector3.up * (2.8f + (word.Length * 1.6f + 0.6f) * 0.5f);
                        At(s).Box(c, new Vector3(1.5f, word.Length * 1.6f + 0.6f, 0.2f), C(0.04f, 0.03f, 0.08f), rot);
                        Text(At(s), c + rot * Vector3.forward * 0.13f, rot, word, 0.2f, accent, true);
                        halos[ai].Halo(c, 5f, word.Length * 1.6f + 3f);
                    }
                }
            Flush();
            for (int i = 0; i < halos.Length; i++)
                halos[i].Emit(root, "PancaranPapan" + i, NeonDecor.Glow(new Color(accents[i].r, accents[i].g, accents[i].b, 0.2f), true, false));
            SkyTrain(-(hw + 3.1f), 11.5f);
            var mid = Middle();
            Balloon(mid + new Vector3(0, 85f, 120f), C(0.9f, 0.1f, 0.5f, 0.6f), C(0.1f, 0.7f, 1f, 0.6f), "MIDNIGHT");
            Balloon(mid + new Vector3(-90f, 70f, -80f), C(1f, 0.7f, 0.1f, 0.6f), C(0.8f, 0.15f, 0.2f, 0.6f), null);
        }

        // kereta layang di atas trotoar, dengan rel dan tiang
        void SkyTrain(float lat, float height)
        {
            for (float s = 0; s < sp.Length; s += 6f)
            {
                Frame(s, out var p, out _, out var r);
                Frame(s + 6f, out var q, out _, out var w);
                Vector3 a = p + r * lat + Vector3.up * (height - 0.35f), b = q + w * lat + Vector3.up * (height - 0.35f);
                var rot = Quaternion.LookRotation(b - a, Vector3.up);
                At(s).Box((a + b) * 0.5f, new Vector3(1.8f, 0.45f, Vector3.Distance(a, b) + 0.1f), C(0.20f, 0.22f, 0.30f), rot);
                At(s).Box((a + b) * 0.5f - Vector3.up * 0.25f, new Vector3(1.84f, 0.07f, Vector3.Distance(a, b)), C(0.1f, 0.8f, 1f, 0.8f), rot);
                if (Mathf.Repeat(s, 36f) < 6f)
                    At(s).Box(new Vector3(a.x, p.y + height * 0.5f - 0.3f, a.z), new Vector3(0.45f, height - 0.6f, 0.45f), C(0.18f, 0.20f, 0.26f));
            }
            Flush();
            var m = new VMesh();
            m.Box(0, 1.35f, 0, 2.3f, 2.3f, 11f, C(0.82f, 0.86f, 0.92f));
            foreach (float x in new[] { -1.17f, 1.17f })
            {
                for (float z = -4.4f; z <= 4.4f; z += 1.45f) m.Box(x, 1.65f, z, 0.04f, 0.95f, 1.1f, C(1f, 0.88f, 0.58f, 0.95f));
                m.Box(x, 0.65f, 0, 0.05f, 0.18f, 10.8f, C(1f, 0.15f, 0.6f, 0.8f));
            }
            m.Box(0, 1.6f, 5.52f, 1.9f, 1.1f, 0.05f, C(0.1f, 0.16f, 0.25f));
            var car = m.ToMesh();
            foreach (float head in new[] { 80f, sp.Length * 0.5f })
                for (int i = 0; i < 4; i++)
                {
                    var tr = Node("KeretaLayang", car, root, Vector3.zero, Quaternion.identity);
                    movers.Add(new Mover { kind = Kind.Road, tr = tr, s = head - i * 11.6f, lat = lat, height = height, speed = 16f });
                }
        }

        // =============== JALAN TOL ===============
        void Toll()
        {
            BuildVehicles(); BuildPeople(false);
            float outer = OuterSide();
            // dua jalan layang: kiri searah, kanan berlawanan
            foreach (float side in new[] { -1f, 1f })
            {
                float lat = side * (hw + 16f);
                for (float s = 0; s < sp.Length; s += 8f)
                {
                    Frame(s, out var p, out _, out var r);
                    Frame(s + 8f, out var q, out _, out var w);
                    Vector3 a = p + r * lat + Vector3.up * 7.6f, b = q + w * lat + Vector3.up * 7.6f;
                    var rot = Quaternion.LookRotation(b - a, Vector3.up);
                    float len = Vector3.Distance(a, b) + 0.15f;
                    var mid = (a + b) * 0.5f;
                    At(s).Box(mid, new Vector3(8f, 0.6f, len), C(0.30f, 0.31f, 0.36f), rot);
                    foreach (float x in new[] { -3.95f, 3.95f })
                        At(s).Box(mid + rot * new Vector3(x, 0.6f, 0), new Vector3(0.25f, 0.7f, len), C(0.55f, 0.56f, 0.60f), rot);
                    if (Mathf.Repeat(s, 40f) < 8f && !OnRoad(a, 1.5f))
                        At(s).Box(new Vector3(a.x, p.y + 2.6f, a.z), new Vector3(1.6f, 10f, 1.6f), C(0.42f, 0.43f, 0.46f), rot);
                }
                Traffic(lat - 2f, 7.9f, -side, 46f, side < 0 ? 17f : 15f, true);
                Traffic(lat + 2f, 7.9f, -side, 58f, side < 0 ? 20f : 18f, true);
            }
            // gedung-gedung kota di kiri kanan
            for (float s = 0; s < sp.Length; s += 34f)
                foreach (float side in new[] { -1f, 1f })
                {
                    if (rng.NextDouble() < 0.3) continue;
                    if (!Spot(s + R(-8, 8), side * R(hw + 34f, hw + 65f), 24f, out var p, out var face)) continue;
                    Block(At(s), p - Vector3.up * 8f, face, R(12f, 22f), R(20f, side == outer ? 52f : 38f), R(10f, 16f));
                }
            // rambu penunjuk arah hijau di atas jalan
            string[][] signs = { new[] { "JAKARTA 12", "BANDARA 8" }, new[] { "BANDUNG 48", "REST AREA" },
                                 new[] { "SURABAYA 210", "KOTA 4" }, new[] { "BOGOR 24", "TOL DALAM KOTA" } };
            int k = 0;
            for (float s = start + 160f; s < start + sp.Length - 60f; s += 420f)
            {
                Frame(s, out var p, out var t, out var r);
                var m = At(s);
                var rot = Quaternion.LookRotation(-t, Vector3.up);
                foreach (float side in new[] { -1f, 1f })
                    m.Box(p + r * side * (hw + 1.8f) + Vector3.up * 4f, new Vector3(0.4f, 8f, 0.4f), C(0.55f, 0.57f, 0.6f), rot);
                m.Box(p + Vector3.up * 7.9f, new Vector3((hw + 1.8f) * 2f, 0.35f, 0.35f), C(0.55f, 0.57f, 0.6f), rot);
                var pair = signs[k++ % signs.Length];
                for (int i = 0; i < 2; i++)
                {
                    var c = p + r * (i == 0 ? -4f : 4f) + Vector3.up * 7.1f;
                    m.Box(c, new Vector3(7.4f, 1.9f, 0.15f), C(0.02f, 0.36f, 0.22f, 0.5f), rot);
                    Text(m, c + rot * Vector3.forward * 0.1f, rot, pair[i], Mathf.Min(0.13f, 6.6f / (pair[i].Length * 6f)), C(1f, 1f, 1f, 1f));
                }
            }
            // rest area
            for (float s = 90f; s < sp.Length; s += 520f)
                for (int i = 0; i < 4; i++)
                {
                    if (Spot(s + i * 9f, -(hw + 8.5f), 4f, out var p, out var face))
                        Shop(At(s), p, face, 7.6f, i == 0 ? "REST AREA" : i == 1 ? "KOPI" : i == 2 ? "SOTO" : "BENGKEL", C(1f, 0.55f, 0.10f, 1f));
                    if (i < 3) Parked(s + i * 7f + 3f, -(hw + 5f), Pick(cars));
                    Walker(s + i * 8f, -(hw + 6.8f), 0.05f, 6f);
                }
            Flush();
            Balloon(Middle() + new Vector3(100f, 75f, 0), C(0.9f, 0.2f, 0.2f, 0.5f), C(0.95f, 0.9f, 0.85f, 0.4f), "MIDNIGHT RUSH");
        }

        // =============== PEGUNUNGAN ===============
        void Mountain()
        {
            BuildVehicles(); BuildPeople(false);
            float outer = OuterSide();
            // desa terasering di sisi jurang: tiap rumah punya pondasi tanah agar tidak melayang
            for (float s = 8f; s < sp.Length; s += 17f)
            {
                bool village = Mathf.Repeat(s, 260f) < 130f;
                if (!Spot(s + R(-4, 4), outer * (hw + R(13f, 34f)), 9f, out var p, out var face)) continue;
                var top = p - Vector3.up * R(3f, 6f);
                var m = At(s);
                Local(m, top, face, 0, -14f, 0, 10f, 28f, 9f, C(0.30f, 0.25f, 0.13f));
                Local(m, top, face, 0, 0.1f, 0, 10.2f, 0.3f, 9.2f, C(0.20f, 0.40f, 0.14f));
                if (village) House(m, top + Vector3.up * 0.25f, face, R(4.5f, 6.5f), R(2.8f, 3.8f), R(4f, 5f));
                Tree(m, top + face * new Vector3(4f, 0, 2f), R(4f, 6f));
                if (!village) Tree(m, top + face * new Vector3(-3f, 0, -1f), R(5f, 8f));
            }
            // semak & bunga di kaki tebing dan tepi jurang
            var flowers = new[] { C(1f, 0.25f, 0.45f, 0.3f), C(1f, 0.85f, 0.15f, 0.3f), C(0.95f, 0.95f, 0.95f, 0.2f) };
            for (float s = 0; s < sp.Length; s += 3.5f)
            {
                if (!Spot(s, -outer * (hw + R(0.25f, 0.8f)), 0.2f, out var p, out _)) continue;
                var q = Quaternion.Euler(0, R(0, 90), 0);
                float br = R(0.35f, 0.65f), bh = R(0.45f, 0.85f);
                var leafCol = C(0.10f, R(0.28f, 0.42f), 0.10f);
                At(s).Lathe(p, new[] { 0f, bh * 0.45f, bh * 0.85f, bh }, new[] { br * 0.75f, br, br * 0.55f, 0f }, 7, leafCol, leafCol);
                if (rng.NextDouble() < 0.35) At(s).Box(p + Vector3.up * 0.75f, Vector3.one * 0.22f, Pick(flowers), q);
            }
            // pos pandang: warung + penonton
            string[] names = { "WARUNG KOPI", "SATE", "BAKSO", "KOPI" };
            int k = 0;
            for (float s = 140f; s < sp.Length; s += 330f, k++)
            {
                if (!Spot(s, outer * (hw + 6.5f), 3f, out var p, out var face)) continue;
                var m = At(s);
                Local(m, p, face, 0, -10f, -0.5f, 17f, 20f, 7f, C(0.32f, 0.27f, 0.18f));
                Shop(m, p + face * new Vector3(-3.5f, 0, -1.5f), face, 7f, names[k % names.Length], C(0.9f, 0.25f, 0.12f, 0.8f));
                Crowd(p + face * new Vector3(4f, 0.05f, 1.2f), face, 5);
                Parked(s + 13f, outer * (hw + 3f), Pick(cars));
            }
            Flush();
            var mid = Middle();
            Birds(mid + Vector3.up * 35f, 60f, 7, C(0.08f, 0.07f, 0.08f));
            sp.SampleAt(start + 300f, out var view, out _, out _);
            Birds(view + Vector3.up * 24f, 28f, 6, C(0.95f, 0.95f, 0.95f));
            Balloon(mid + new Vector3(180f, 65f, 90f), C(0.9f, 0.2f, 0.15f, 0.2f), C(1f, 0.75f, 0.15f, 0.2f), null);
        }

        // =============== NGARAI GURUN ===============
        void Desert()
        {
            BuildVehicles(); BuildPeople(false);
            // pos peradaban: SPBU, kafe, truk parkir, orang
            int k = 0;
            for (float s = 110f; s < sp.Length; s += 300f, k++)
            {
                float side = k % 2 == 0 ? 1f : -1f;
                if (!Spot(s, side * (hw + 7.5f), 4.5f, out var p, out var face)) continue;
                var m = At(s);
                if (k % 2 == 0)
                {
                    // SPBU
                    Local(m, p, face, 0, 4.4f, 0.5f, 11f, 0.6f, 5f, C(0.92f, 0.92f, 0.9f));
                    Local(m, p, face, 0, 4.4f, 3.05f, 11f, 0.35f, 0.12f, C(1f, 0.15f, 0.1f, 0.8f));
                    foreach (float x in new[] { -4.5f, 4.5f }) Local(m, p, face, x, 2.1f, 0.5f, 0.3f, 4.2f, 0.3f, C(0.8f, 0.8f, 0.8f));
                    foreach (float x in new[] { -2f, 2f })
                    {
                        Local(m, p, face, x, 0.85f, 0.8f, 0.8f, 1.7f, 0.5f, C(0.85f, 0.12f, 0.08f));
                        Local(m, p, face, x, 1.3f, 1.07f, 0.5f, 0.35f, 0.05f, C(0.6f, 1f, 0.8f, 1f));
                    }
                    Text(m, p + face * new Vector3(0, 5.2f, 3f), face, "SPBU 24 JAM", 0.13f, C(1f, 0.85f, 0.2f, 1f));
                }
                else
                {
                    Shop(m, p, face, 8f, "KAFE GURUN", C(1f, 0.45f, 0.08f, 0.8f));
                    Crowd(p + face * new Vector3(0, 0.05f, 2f), face, 4);
                }
                Parked(s + 11f, side * (hw + 5f), truck);
                Parked(s - 10f, side * (hw + 4f), Pick(cars));
                for (int i = 0; i < 3; i++) Walker(s - 4f + i * 4f, side * (hw + 4.2f), 0.05f, 5f);
            }
            // tiang listrik + kabel
            Vector3 prev = Vector3.zero; bool has = false;
            for (float s = 0; s < sp.Length; s += 32f)
            {
                if (!Spot(s, hw + 2.6f, 1f, out var p, out _)) { has = false; continue; }
                Frame(s, out _, out var t, out _);
                var rot = Quaternion.LookRotation(t, Vector3.up);
                At(s).Box(p + Vector3.up * 3.8f, new Vector3(0.25f, 7.6f, 0.25f), C(0.25f, 0.16f, 0.09f), rot);
                At(s).Box(p + Vector3.up * 7.2f, new Vector3(2f, 0.15f, 0.15f), C(0.25f, 0.16f, 0.09f), rot);
                var top = p + Vector3.up * 7.3f;
                if (has) At(s).Box((prev + top) * 0.5f, new Vector3(0.04f, 0.04f, Vector3.Distance(prev, top)),
                                   C(0.05f, 0.05f, 0.05f), Quaternion.LookRotation(top - prev, Vector3.up));
                prev = top; has = true;
            }
            // kincir angin
            var blade = new VMesh();
            for (int i = 0; i < 6; i++)
            {
                var q = Quaternion.Euler(0, 0, i * 60f);
                blade.Box(q * new Vector3(0, 1.6f, 0), new Vector3(0.55f, 2.6f, 0.08f), C(0.85f, 0.86f, 0.88f), q);
            }
            var bm = blade.ToMesh();
            for (float s = 60f; s < sp.Length; s += 230f)
            {
                if (!Spot(s, -(hw + 7f), 3f, out var p, out _)) continue;
                Frame(s, out _, out var t, out _);
                At(s).Box(p + Vector3.up * 4.5f, new Vector3(0.35f, 9f, 0.35f), C(0.45f, 0.32f, 0.22f));
                var rot = Quaternion.LookRotation(-t, Vector3.up);
                var tr = Node("Kincir", bm, root, p + Vector3.up * 9f + rot * Vector3.forward * 0.3f, rot);
                movers.Add(new Mover { kind = Kind.Spin, tr = tr, speed = R(50f, 90f) });
            }
            Flush();
            // rumput gelinding di tepi jalan
            var weed = new VMesh();
            for (int i = 0; i < 7; i++)
                weed.Box(Vector3.zero, new Vector3(1.0f, 0.07f, 0.07f), C(0.55f, 0.40f, 0.18f), Quaternion.Euler(i * 51f, i * 77f, i * 23f));
            var wm = weed.ToMesh();
            for (float s = 40f; s < sp.Length; s += 130f)
            {
                var tr = Node("RumputGelinding", wm, root, Vector3.zero, Quaternion.identity);
                movers.Add(new Mover { kind = Kind.Roll, tr = tr, s = s, lat = hw + 1.2f, height = 0.55f, speed = R(2f, 4f) });
            }
            var mid = Middle();
            Birds(mid + Vector3.up * 45f, 50f, 4, C(0.12f, 0.07f, 0.05f));
            Balloon(mid + new Vector3(-60f, 70f, 110f), C(0.2f, 0.6f, 0.9f, 0.2f), C(0.95f, 0.9f, 0.8f, 0.2f), null);
        }

        // ---------------- update ----------------
        void Update()
        {
            float dt = Time.deltaTime, time = Time.time;
            var cam = Camera.main;
            bool cull = time >= nextCull;
            if (cull) nextCull = time + 0.4f;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;

            foreach (var m in movers)
            {
                if (m.tr == null) continue;
                Vector3 pos;
                switch (m.kind)
                {
                    case Kind.Road:
                    case Kind.Walker:
                    case Kind.Roll:
                    {
                        m.s = Mathf.Repeat(m.s + m.speed * dt, sp.Length);
                        if (m.kind == Kind.Walker && m.radius > 0f)
                        {
                            float away = Mathf.Repeat(m.s - m.home.x + sp.Length * 0.5f, sp.Length) - sp.Length * 0.5f;
                            if (away * Mathf.Sign(m.speed) > m.radius) m.speed = -m.speed;
                        }
                        Frame(m.s, out var p, out var t, out var r);
                        pos = p + r * m.lat + Vector3.up * m.height;
                        if (!Visible(m, pos, eye, cull, m.kind == Kind.Road ? 260f : 120f)) continue;
                        m.tr.position = pos;
                        // hidung SELALU ke arah gerak
                        var rot = Quaternion.LookRotation(m.speed >= 0f ? t : -t, Vector3.up);
                        if (m.kind == Kind.Roll) rot *= Quaternion.Euler(time * m.speed * 110f, 0, 0);
                        m.tr.rotation = rot;
                        if (m.kind == Kind.Walker)
                        {
                            float swing = Mathf.Sin(time * 6.5f + m.phase) * 28f;
                            m.legL.localRotation = Quaternion.Euler(swing, 0, 0);
                            m.legR.localRotation = Quaternion.Euler(-swing, 0, 0);
                        }
                        break;
                    }
                    case Kind.Bob:
                        if (!Visible(m, m.home, eye, cull, 150f)) continue;
                        m.tr.position = m.home + Vector3.up * Mathf.Abs(Mathf.Sin(time * m.speed + m.phase)) * 0.22f;
                        break;
                    case Kind.Spin:
                        m.tr.Rotate(0f, 0f, m.speed * dt, Space.Self);
                        break;
                    case Kind.Fly:
                    {
                        float a = time * m.speed + m.phase;
                        m.tr.position = m.home + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 3f) * 0.05f, Mathf.Sin(a)) * m.radius;
                        // burung menghadap arah terbang; balon tetap tegak
                        if (m.radius > 0f && m.speed > 0.1f)
                            m.tr.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)), Vector3.up);
                        break;
                    }
                }
            }
        }

        static bool Visible(Mover m, Vector3 pos, Vector3 eye, bool cull, float range)
        {
            if (cull)
            {
                bool v = (pos - eye).sqrMagnitude < range * range;
                if (v != m.visible) { m.visible = v; m.tr.gameObject.SetActive(v); }
            }
            return m.visible;
        }
    }
}
