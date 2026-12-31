// Midnight Rush v0.4.0 - NeonDecor: dekorasi trek dibangun dari spline (tidak bergantung
// pada penamaan mesh ArenaBuilder): aspal basah, marka, garis neon, lampu, palem,
// bianglala, menara neon, serta lampu belakang mobil.
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.Graphics
{
    // penampung mesh sederhana (quad menghadap atas otomatis tidak penting: shader dua sisi)
    class Geo
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<Vector2> U2 = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            for (int k = 0; k < 4; k++) { N.Add(n); U2.Add(Vector2.one); }
            U.Add(new Vector2(0, 0)); U.Add(new Vector2(1, 0)); U.Add(new Vector2(1, 1)); U.Add(new Vector2(0, 1));
            T.Add(i); T.Add(i + 2); T.Add(i + 1); T.Add(i); T.Add(i + 3); T.Add(i + 2);
        }

        public void Halo(Vector3 p, float w, float h)
        {
            Quad(p, p, p, p, Vector3.up);
            for (int k = 0; k < 4; k++) U2[U2.Count - 1 - k] = new Vector2(w, h);
        }

        public void Tube(Vector3 a, Vector3 b, float ra, float rb, int seg = 6)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 s = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 s2 = Vector3.Cross(axis, s);
            for (int k = 0; k < seg; k++)
            {
                float a0 = k * Mathf.PI * 2 / seg, a1 = (k + 1) * Mathf.PI * 2 / seg;
                Vector3 d0 = s * Mathf.Cos(a0) + s2 * Mathf.Sin(a0), d1 = s * Mathf.Cos(a1) + s2 * Mathf.Sin(a1);
                Quad(a + d1 * ra, a + d0 * ra, b + d0 * rb, b + d1 * rb, (d0 + d1).normalized);
            }
        }

        public void Emit(Transform parent, string name, Material mat)
        {
            if (V.Count == 0 || mat == null) return;
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetUVs(1, U2); m.SetTriangles(T, 0);
            m.RecalculateBounds();
            var b = m.bounds; b.Expand(10f); m.bounds = b;
            var go = new GameObject("MR_" + name);
            go.transform.SetParent(parent, true);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    public static class NeonDecor
    {
        public static Material Glow(Color c, bool billboard, bool solid)
        {
            var sh = DayLookFix.Load("MRGlow");
            if (sh == null) return null;
            var m = new Material(sh) { name = "MR_Glow" };
            m.SetColor("_Color", c);
            m.SetFloat("_Billboard", billboard ? 1f : 0f);
            m.SetFloat("_Solid", solid ? 1f : 0f);
            return m;
        }

        static Material Surface(Color c, Color emission, float cull = 0f)
        {
            var sh = DayLookFix.Load("MRSurface");
            if (sh == null) return null;
            var m = new Material(sh) { name = "MR_Dekor" };
            m.SetColor("_BaseColor", c); m.SetColor("_EmissionColor", emission);
            m.SetFloat("_Cull", cull);
            return m;
        }

        static void Frame(Spline sp, float s, out Vector3 p, out Vector3 t, out Vector3 r)
        {
            float c;
            sp.SampleAt(s, out p, out t, out c);
            r = Vector3.Cross(Vector3.up, t).normalized;
        }

        // pita di sepanjang spline pada offset lateral [x0,x1]
        static void Ribbon(Geo g, Spline sp, float s0, float s1, float x0, float x1, float y)
        {
            Vector3 p, t, r, q, u, w;
            Frame(sp, s0, out p, out t, out r);
            Frame(sp, s1, out q, out u, out w);
            Vector3 up = Vector3.up * y;
            g.Quad(p + r * x0 + up, p + r * x1 + up, q + w * x1 + up, q + w * x0 + up, Vector3.up);
        }

        public static void Build(GameObject track, Spline sp, int arena, float hw, LookPreset look)
        {
            var root = new GameObject("MR_NeonDecor").transform;
            root.SetParent(track.transform, true);
            if (arena == 0) hw = Spline.RoadHalfWidth;
            else hw = arena == 1 ? 8.5f : arena == 2 ? 5.5f : 6.5f; // ArenaDefs: halfWidth + sebagian bahu

            // ---------- aspal + marka (dipotong per ~100 m agar culling jalan) ----------
            var roadSh = DayLookFix.Load("MRRoad");
            Material road = null;
            if (roadSh != null)
            {
                road = new Material(roadSh) { name = "MR_Aspal" };
                road.SetColor("_BaseColor", look.road);
            }
            Color lineCol = Color.Lerp(new Color(0.34f, 0.36f, 0.42f), new Color(0.75f, 0.74f, 0.70f), 1f - look.night);
            var white = Surface(lineCol, lineCol * 0.25f);
            var yellow = Surface(new Color(0.85f, 0.58f, 0.08f), new Color(0.16f, 0.10f, 0f));
            bool yellowCentre = arena >= 2;
            int chunks = Mathf.CeilToInt(sp.Length / 100f);
            float chunk = sp.Length / chunks;
            for (int c = 0; c < chunks; c++)
            {
                var g = new Geo(); var lw = new Geo(); var ly = new Geo();
                int steps = Mathf.CeilToInt(chunk / 2.5f);
                for (int i = 0; i < steps; i++)
                {
                    float a = c * chunk + chunk * i / steps, b = c * chunk + chunk * (i + 1) / steps;
                    Ribbon(g, sp, a, b, -hw, 0f, 0.02f);
                    Ribbon(g, sp, a, b, 0f, hw, 0.02f);
                    Ribbon(lw, sp, a, b, -hw + 0.35f, -hw + 0.53f, 0.028f);
                    Ribbon(lw, sp, a, b, hw - 0.53f, hw - 0.35f, 0.028f);
                    if (yellowCentre)
                    {
                        Ribbon(ly, sp, a, b, -0.24f, -0.10f, 0.028f);
                        Ribbon(ly, sp, a, b, 0.10f, 0.24f, 0.028f);
                    }
                }
                if (!yellowCentre)
                    for (float s = c * chunk; s < (c + 1) * chunk - 3f; s += 9f)
                        foreach (float x in new[] { -hw / 3f, hw / 3f })
                            Ribbon(lw, sp, s, s + 3.5f, x - 0.08f, x + 0.08f, 0.028f);
                g.Emit(root, "Aspal" + c, road);
                lw.Emit(root, "MarkaPutih" + c, white);
                ly.Emit(root, "MarkaKuning" + c, yellow);
            }

            if (arena == 0) City(root, sp, hw, look);
            else if (arena == 1) Toll(root, sp, hw, look);
            else Country(root, sp, hw, arena);

            var lights = track.GetComponent<CarLights>();
            if (lights == null) track.AddComponent<CarLights>();
        }

        // garis neon + pancaran lembut di atas pembatas
        static void EdgeNeon(Transform root, Spline sp, float x, float y, Color col, string name)
        {
            var core = new Geo(); var halo = new Geo();
            for (float s = 0f; s < sp.Length; s += 4f)
            {
                Vector3 p, t, r, q, u, w;
                Frame(sp, s, out p, out t, out r);
                Frame(sp, Mathf.Min(sp.Length, s + 3.6f), out q, out u, out w);
                Vector3 a = p + r * x + Vector3.up * y, b = q + w * x + Vector3.up * y;
                core.Quad(a - Vector3.up * 0.045f, b - Vector3.up * 0.045f, b + Vector3.up * 0.045f, a + Vector3.up * 0.045f, -r);
                halo.Halo((a + b) * 0.5f, 3.2f, 0.9f);
            }
            core.Emit(root, name, Glow(col, false, true));
            halo.Emit(root, name + "Halo", Glow(new Color(col.r, col.g, col.b, 0.3f), true, false));
        }

        static void City(Transform root, Spline sp, float hw, LookPreset look)
        {
            EdgeNeon(root, sp, -(hw + 0.26f), 0.82f, look.neonA, "NeonKiri");
            EdgeNeon(root, sp, hw + 0.26f, 0.82f, look.neonB, "NeonKanan");

            // lampu jalan (posisi sama dengan tiang TrackBuilder)
            var halo = new Geo(); var pool = new Geo();
            for (float s = 10f; s < sp.Length; s += 34f)
            {
                Vector3 p, t, r; Frame(sp, s, out p, out t, out r);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 head = p + r * side * (hw - 0.2f) + Vector3.up * 8.3f;
                    halo.Halo(head, 3.6f, 3.6f);
                    Vector3 c = p + r * side * (hw - 2f) + Vector3.up * 0.05f;
                    pool.Quad(c - r * 3f - t * 6f, c + r * 3f - t * 6f, c + r * 3f + t * 6f, c - r * 3f + t * 6f, Vector3.up);
                }
            }
            halo.Emit(root, "HaloLampu", Glow(new Color(1f, 0.70f, 0.38f, 0.85f), true, false));
            pool.Emit(root, "KolamLampu", Glow(new Color(0.55f, 0.36f, 0.20f, 0.22f), false, false));

            Palms(root, sp, hw + 1.9f, 34f, 27f, true, 45f);
            FerrisWheel(root, new Vector3(-30f, 62f, 500f), 46f, look);
            Towers(root, sp, look);
        }

        static void Toll(Transform root, Spline sp, float hw, LookPreset look)
        {
            EdgeNeon(root, sp, -(hw + 0.3f), 0.55f, look.neonA * 0.7f, "ReflektorKiri");
            EdgeNeon(root, sp, hw + 0.3f, 0.55f, look.neonB * 0.7f, "ReflektorKanan");
            var poles = new Geo(); var halo = new Geo(); var pool = new Geo();
            for (float s = 20f; s < sp.Length; s += 45f)
            {
                Vector3 p, t, r; Frame(sp, s, out p, out t, out r);
                Vector3 foot = p + r * (hw + 1.4f), top = foot + Vector3.up * 9f, arm = top - r * 2.6f;
                poles.Tube(foot, top, 0.14f, 0.1f);
                poles.Tube(top, arm, 0.08f, 0.07f);
                halo.Halo(arm, 3.4f, 3.4f);
                Vector3 c = p + r * (hw - 3f) + Vector3.up * 0.05f;
                pool.Quad(c - r * 4f - t * 8f, c + r * 4f - t * 8f, c + r * 4f + t * 8f, c - r * 4f + t * 8f, Vector3.up);
            }
            poles.Emit(root, "TiangTol", Surface(new Color(0.22f, 0.24f, 0.28f), Color.black));
            halo.Emit(root, "LampuTol", Glow(new Color(1f, 0.82f, 0.55f, 0.9f), true, false));
            pool.Emit(root, "KolamTol", Glow(new Color(0.45f, 0.32f, 0.20f, 0.2f), false, false));
            Palms(root, sp, hw + 4f, 26f, 8f, false, 0f);
        }

        static void Country(Transform root, Spline sp, float hw, int arena)
        {
            // tiang reflektor kecil di tepi jalan: memberi rasa kecepatan
            var post = new Geo(); var dot = new Geo();
            for (float s = 0f; s < sp.Length; s += 12f)
            {
                Vector3 p, t, r; Frame(sp, s, out p, out t, out r);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 b = p + r * side * (hw + 0.15f);
                    post.Tube(b, b + Vector3.up * 0.7f, 0.07f, 0.06f, 5);
                    dot.Halo(b + Vector3.up * 0.66f, 0.4f, 0.4f);
                }
            }
            post.Emit(root, "Patok", Surface(new Color(0.75f, 0.74f, 0.70f), Color.black));
            dot.Emit(root, "Reflektor", Glow(new Color(1f, 0.45f, 0.08f, arena == 2 ? 0.8f : 0.55f), true, false));
        }

        static void Palms(Transform root, Spline sp, float x, float every, float start, bool both, float skipRightUntil)
        {
            var trunk = new Geo(); var leaf = new Geo();
            var rng = new System.Random(77);
            for (float s = start; s < sp.Length; s += every)
            {
                Vector3 p, t, r; Frame(sp, s, out p, out t, out r);
                foreach (float side in new[] { -1f, 1f })
                {
                    if (!both && side < 0) continue;
                    if (side > 0 && s < skipRightUntil) continue;   // zona banner start
                    float h = 6.5f + (float)rng.NextDouble() * 2.5f;
                    Vector3 foot = p + r * side * x;
                    Vector3 mid = foot + Vector3.up * h * 0.55f + r * side * 0.25f;
                    Vector3 top = foot + Vector3.up * h - r * side * 0.15f;
                    trunk.Tube(foot, mid, 0.22f, 0.16f);
                    trunk.Tube(mid, top, 0.16f, 0.11f);
                    float rot = (float)rng.NextDouble() * 6.28f;
                    for (int k = 0; k < 7; k++)
                    {
                        float a = rot + k * Mathf.PI * 2f / 7f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), w = new Vector3(-d.z, 0, d.x);
                        Vector3 m = top + d * 1.5f + Vector3.up * 0.55f, e = top + d * 3.1f - Vector3.up * 0.6f;
                        leaf.Quad(top - w * 0.08f, top + w * 0.08f, m + w * 0.48f, m - w * 0.48f, Vector3.up);
                        leaf.Quad(m - w * 0.48f, m + w * 0.48f, e + w * 0.03f, e - w * 0.03f, Vector3.up);
                    }
                }
            }
            trunk.Emit(root, "BatangPalem", Surface(new Color(0.17f, 0.12f, 0.10f), Color.black));
            leaf.Emit(root, "DaunPalem", Surface(new Color(0.07f, 0.20f, 0.13f), Color.black));
        }

        static void FerrisWheel(Transform root, Vector3 c, float radius, LookPreset look)
        {
            var a = new Geo(); var b = new Geo(); var h = new Geo();
            const int n = 24;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * radius;
                Vector3 p1 = c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius;
                a.Tube(p0, p1, 0.7f, 0.7f, 4);
                if (i % 2 == 0) b.Tube(c, p0, 0.28f, 0.28f, 4);
                h.Halo(p0, 7f, 7f);
            }
            a.Emit(root, "Bianglala", Glow(look.neonB, false, true));
            b.Emit(root, "JariBianglala", Glow(look.neonA * 0.6f, false, true));
            h.Emit(root, "LampuBianglala", Glow(look.neonB * 0.7f, true, false));
        }

        static void Towers(Transform root, Spline sp, LookPreset look)
        {
            var sh = DayLookFix.Load("MRBuilding");
            if (sh == null) return;
            var body = new Geo(); var na = new Geo(); var nb = new Geo(); var beacon = new Geo();
            var pos = new[] { new Vector3(70, 0, 470), new Vector3(-150, 0, 380), new Vector3(440, 0, 260), new Vector3(470, 0, -130), new Vector3(-190, 0, 40), new Vector3(190, 0, -380) };
            for (int i = 0; i < pos.Length; i++)
            {
                float height = 120f + (i * 37 % 70), w = 13f;
                Vector3 c = pos[i];
                Vector3[] k = { new Vector3(-w, 0, -w), new Vector3(w, 0, -w), new Vector3(w, 0, w), new Vector3(-w, 0, w) };
                Vector3[] nr = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
                for (int f = 0; f < 4; f++)
                {
                    Vector3 p0 = c + k[f], p1 = c + k[(f + 1) % 4], up = Vector3.up * height;
                    body.Quad(p0, p1, p1 + up, p0 + up, nr[f]);
                    (i % 2 == 0 ? na : nb).Tube(p0, p0 + up, 0.45f, 0.45f, 4);
                }
                Vector3 tip = c + Vector3.up * (height + 34f);
                (i % 2 == 0 ? nb : na).Tube(c + Vector3.up * height, tip, 1.2f, 0.15f, 5);
                beacon.Halo(tip, 9f, 9f);
            }
            var m = new Material(sh) { name = "MR_Menara" };
            m.SetColor("_BaseColor", new Color(0.05f, 0.06f, 0.11f));
            body.Emit(root, "Menara", m);
            na.Emit(root, "MenaraNeonA", Glow(look.neonA, false, true));
            nb.Emit(root, "MenaraNeonB", Glow(look.neonB, false, true));
            beacon.Emit(root, "Suar", Glow(new Color(1f, 0.2f, 0.3f, 1f), true, false));
        }
    }

    // posisi mobil untuk pantulan lampu di aspal + lampu belakang merah menyala
    public class CarLights : MonoBehaviour
    {
        readonly List<CarRig> _cars = new List<CarRig>();
        readonly Vector4[] _pos = new Vector4[4], _dir = new Vector4[4];
        float _next;
        static Material _red, _cyan;

        void OnDisable() { Shader.SetGlobalFloat("_MR_CarCount", 0f); }

        void Rescan()
        {
            _cars.Clear();
            var cam = Camera.main;
            foreach (var c in FindObjectsByType<CarRig>(FindObjectsSortMode.None))
            {
                if (c.gameObject.name.StartsWith("Mobil") || c.gameObject.name.StartsWith("Car")) _cars.Add(c);
            }
            // pemain (MobilPemain) selalu di urutan pertama
            _cars.Sort((a, b) => (b.name == "MobilPemain" ? 1 : 0) - (a.name == "MobilPemain" ? 1 : 0));
            foreach (var c in _cars) Dress(c);
        }

        public static void Dress(CarRig car)
        {
            if (car.transform.Find("MR_Lampu") != null) return;
            if (_red == null) _red = NeonDecor.Glow(new Color(1f, 0.03f, 0.05f, 0.95f), true, false);
            if (_cyan == null) _cyan = NeonDecor.Glow(new Color(0.02f, 0.7f, 1f, 0.45f), true, false);
            var root = new GameObject("MR_Lampu").transform;
            root.SetParent(car.transform, false);
            float len = car.Bounds.size.z > 1f ? car.Bounds.size.z : 4.4f;
            float h = car.Bounds.size.y > 0.5f ? car.Bounds.size.y : 1.3f;
            var tail = new Geo(); var under = new Geo();
            foreach (float x in new[] { -0.66f, 0.66f })
            {
                tail.Halo(new Vector3(x, h * 0.55f, -len * 0.5f - 0.06f), 0.85f, 0.42f);
                under.Halo(new Vector3(x, 0.2f, -len * 0.42f), 1.1f, 0.3f);
            }
            Local(tail, root, "Belakang", _red);
            if (!car.gameObject.name.StartsWith("CarAI")) Local(under, root, "Kolong", _cyan);   // lawan cukup bayangan
        }

        static void Local(Geo g, Transform parent, string name, Material m)
        {
            g.Emit(parent, name, m);
            var t = parent.Find("MR_" + name);
            if (t == null) return;
            t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= _next) { _next = Time.unscaledTime + 1f; Rescan(); }
            int n = 0;
            for (int i = 0; i < _cars.Count && n < 4; i++)
            {
                var c = _cars[i];
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                Vector3 p = c.transform.position, f = c.transform.forward;
                _pos[n] = new Vector4(p.x, p.y, p.z, 1f);
                _dir[n] = new Vector4(f.x, 0f, f.z, 1f);
                n++;
            }
            Shader.SetGlobalVectorArray("_MR_CarPos", _pos);
            Shader.SetGlobalVectorArray("_MR_CarDir", _dir);
            Shader.SetGlobalFloat("_MR_CarCount", n);
        }
    }

    // hujan tipis di depan kamera (khusus Kota Neon)
    public static class RainOverlay
    {
        static GameObject _go;
        public static void Set(Camera cam, bool on)
        {
            if (_go == null)
            {
                if (!on) return;
                var sh = DayLookFix.Load("MRRain");
                if (sh == null) return;
                _go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                _go.name = "MR_Hujan";
                Object.Destroy(_go.GetComponent<Collider>());
                var mr = _go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = new Material(sh);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _go.transform.SetParent(cam.transform, false);
                _go.transform.localPosition = new Vector3(0, 0, 1f);
                _go.transform.localScale = new Vector3(4f, 2f, 1f);
            }
            _go.SetActive(on);
        }
    }
}
