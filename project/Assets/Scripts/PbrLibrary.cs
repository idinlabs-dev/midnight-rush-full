// PbrLibrary v0.3.0 — 25 permukaan PBR prosedural (catatan diskusi Lovable Chat
// CATATAN-DISKUSI-v031.md §1). Tekstur albedo+normal+mask dibangkitkan runtime
// tileable 256², material URP/Lit bersama. Shader Lit masuk Always Included
// (BuildSetup) + keyword dinyalakan eksplisit — jangan ulangi stripping v0.1.1.
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public enum SurfaceId
    {
        AsphaltCity, AsphaltHighway, RoadPaint, ConcreteSidewalk, ConcreteBarrier,
        RockMountain, RockCanyon, DirtDry, SandDesert, GravelShoulder, Grass,
        FoliageLeaf, TreeBark, FacadeBrick, FacadePlaster, GlassBuilding,
        RoofTileMetal, GuardrailSteel, CarPaintBase, MetalChromeRim, RubberTire,
        GlassCar, LeatherSeat, FabricJacket, CarbonFiber
    }

    public static class PbrLibrary
    {
        struct Def { public Color albedo; public float rough, metal, bump, tiling; public int pattern; }
        static readonly Dictionary<SurfaceId, Def> Defs = new Dictionary<SurfaceId, Def>();
        static readonly Dictionary<SurfaceId, Material> Cache = new Dictionary<SurfaceId, Material>();

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static void D(SurfaceId id, string hex, float r, float m, float n, float t, int pat)
            => Defs[id] = new Def { albedo = Hex(hex), rough = r, metal = m, bump = n, tiling = t, pattern = pat };

        static PbrLibrary()
        {
            D(SurfaceId.AsphaltCity, "#3B3B3D", .82f, 0, .9f, 4, 0);
            D(SurfaceId.AsphaltHighway, "#444547", .75f, 0, .7f, 6, 0);
            D(SurfaceId.RoadPaint, "#E8E6DF", .6f, 0, .4f, 3, 1);
            D(SurfaceId.ConcreteSidewalk, "#9C9890", .85f, 0, .6f, 2, 2);
            D(SurfaceId.ConcreteBarrier, "#A7A39B", .8f, 0, .5f, 3, 2);
            D(SurfaceId.RockMountain, "#6E6A63", .88f, 0, 1.2f, 5, 3);
            D(SurfaceId.RockCanyon, "#B06E45", .9f, 0, 1.1f, 6, 4);
            D(SurfaceId.DirtDry, "#8A7356", .92f, 0, .8f, 3, 0);
            D(SurfaceId.SandDesert, "#D2A66F", .9f, 0, .5f, 4, 5);
            D(SurfaceId.GravelShoulder, "#8C8479", .9f, 0, 1.3f, 2, 6);
            D(SurfaceId.Grass, "#5E7A3A", .85f, 0, .6f, 2, 7);
            D(SurfaceId.FoliageLeaf, "#4F6B2E", .65f, 0, .5f, 1, 7);
            D(SurfaceId.TreeBark, "#5A4636", .9f, 0, 1.4f, 1.5f, 8);
            D(SurfaceId.FacadeBrick, "#8E4F3A", .85f, 0, 1f, 3, 9);
            D(SurfaceId.FacadePlaster, "#C9B9A0", .88f, 0, .5f, 4, 1);
            D(SurfaceId.GlassBuilding, "#3E5566", .08f, .1f, .1f, 6, 10);
            D(SurfaceId.RoofTileMetal, "#7A4A36", .6f, .3f, .9f, 2, 5);
            D(SurfaceId.GuardrailSteel, "#9EA3A6", .45f, 1f, .6f, 4, 8);
            D(SurfaceId.CarPaintBase, "#888888", .1f, 0, .2f, 1, 1);
            D(SurfaceId.MetalChromeRim, "#C8CACC", .2f, 1f, .3f, 1, 8);
            D(SurfaceId.RubberTire, "#1E1E1F", .9f, 0, 1f, 1, 8);
            D(SurfaceId.GlassCar, "#1A2228", .05f, 0, 0, 1, 1);
            D(SurfaceId.LeatherSeat, "#2A2624", .6f, 0, .7f, .3f, 6);
            D(SurfaceId.FabricJacket, "#1F2B44", .85f, 0, .8f, .15f, 11);
            D(SurfaceId.CarbonFiber, "#1C1C1E", .25f, .2f, .5f, .05f, 11);
        }

        // noise tileable: sinus periodik + hash sel periodik
        // v0.3.9: multi-octave fBm noise tileable (detail crisp untuk aspal/batu/beton)
        static float Noise(float u, float v, int seed)
        {
            float s1 = Mathf.Sin((u * 6 + seed) * 6.28318f) * Mathf.Sin((v * 6 - seed) * 6.28318f);
            float s2 = Mathf.Sin((u * 17 + v * 13 + seed * 2.1f) * 6.28318f) * Mathf.Cos((u * 11 - v * 19 + seed) * 6.28318f);
            float s3 = Mathf.Sin((u * 41 - v * 37 + seed * 3.7f) * 6.28318f);
            float s4 = Mathf.Sin((u * 89 + v * 73 - seed * 1.3f) * 6.28318f);
            return 0.5f + 0.24f * s1 + 0.14f * s2 + 0.08f * s3 + 0.04f * s4;
        }
        static float Height(Def d, float u, float v)
        {
            float n = Noise(u, v, (int)d.pattern * 3 + 1);
            switch (d.pattern)
            {
                case 2: n = 0.7f * n + ((Mathf.Floor(u * 2) + Mathf.Floor(v * 2)) % 2) * 0.08f
                        - (Mathf.Abs(Mathf.Repeat(u * 2, 1) - .5f) > .47f || Mathf.Abs(Mathf.Repeat(v * 2, 1) - .5f) > .47f ? .35f : 0); break;
                case 4: n = 0.45f * n + 0.55f * Mathf.Repeat(v * 6 + Noise(u, v, 5) * .4f, 1f); break; // strata canyon
                case 5: n = 0.5f + 0.5f * Mathf.Sin((u * 6 + Noise(u, v, 2) * 1.5f) * 6.28318f); break; // riak pasir/seng
                case 8: n = 0.4f * n + 0.6f * Mathf.Abs(Mathf.Sin(u * 24 * 3.14159f)); break;          // alur vertikal
                case 9: { float row = Mathf.Floor(v * 12); float off = row % 2 * .5f;                   // bata
                          n = (Mathf.Repeat(v * 12, 1) < .12f || Mathf.Repeat(u * 4 + off, 1) < .06f) ? .15f : .55f + .3f * n; } break;
                case 10: n = (Mathf.Repeat(u * 4, 1) < .07f || Mathf.Repeat(v * 2, 1) < .07f) ? .9f : .25f; break; // kusen kaca
                case 11: n = ((Mathf.Floor(u * 16) + Mathf.Floor(v * 16)) % 2) * .5f + .3f * n; break;  // anyaman/carbon
            }
            return Mathf.Clamp01(n);
        }

        public static Material Get(SurfaceId id)
        {
            if (Cache.TryGetValue(id, out var m) && m != null) return m;
            var d = Defs[id]; const int S = 256;
            var alb = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4, name = id + "_A" };
            var nor = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4, name = id + "_N" };
            var msk = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, name = id + "_M" };
            var hmap = new float[S * S];
            for (int y = 0; y < S; y++)
            {
                float v = y / (float)S;
                int row = y * S;
                for (int x = 0; x < S; x++)
                    hmap[row + x] = Height(d, x / (float)S, v);
            }
            var pa = new Color32[S * S]; var pn = new Color32[S * S]; var pm = new Color32[S * S];
            Color cRockA = Hex("#8A4A2E"), cRockB = Hex("#D89A62");
            Color cLeafA = Hex("#3E5A24"), cLeafB = Hex("#7A9A48");
            Color cMullion = Hex("#6E7276");
            for (int y = 0; y < S; y++)
            {
                int row = y * S;
                int rowU = ((y + 1) % S) * S;
                int rowD = ((y - 1 + S) % S) * S;
                for (int x = 0; x < S; x++)
                {
                    int idx = row + x;
                    float h = hmap[idx];
                    float hx = hmap[row + (x + 1) % S] - hmap[row + (x - 1 + S) % S];
                    float hy = hmap[rowU + x] - hmap[rowD + x];
                    float shade = 0.72f + 0.5f * h;
                    var c = d.albedo * shade;
                    if (d.pattern == 4) c = Color.Lerp(cRockA, cRockB, h);
                    if (d.pattern == 7) c = Color.Lerp(cLeafA, cLeafB, h);
                    if (d.pattern == 10 && h > .8f) c = cMullion;
                    pa[idx] = c;
                    var nv = new Vector3(-hx * 3.2f, -hy * 3.2f, 1f).normalized;
                    pn[idx] = new Color(nv.x * .5f + .5f, nv.y * .5f + .5f, nv.z * .5f + .5f, 1f);
                    float ao = 0.55f + 0.45f * h;
                    float smooth = Mathf.Clamp01(1f - d.rough + (h - .5f) * .1f);
                    pm[idx] = new Color(d.metal, ao, 0f, smooth);
                }
            }
            alb.SetPixels32(pa); alb.Apply(true, true);
            nor.SetPixels32(pn); nor.Apply(true, true);
            msk.SetPixels32(pm); msk.Apply(true, true);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh) { name = "MR_PBR_" + id };
            m.SetTexture("_BaseMap", alb); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", d.bump);
            m.SetTexture("_MetallicGlossMap", msk); m.SetTexture("_OcclusionMap", msk);
            m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_OcclusionStrength", 1f);
            float tile = 1f / Mathf.Max(.05f, d.tiling);
            m.SetTextureScale("_BaseMap", new Vector2(tile, tile));
            m.SetTextureScale("_BumpMap", new Vector2(tile, tile));
            m.SetTextureScale("_MetallicGlossMap", new Vector2(tile, tile));
            m.SetTextureScale("_OcclusionMap", new Vector2(tile, tile));
            m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            // AO sudah terpanggang di albedo; _OCCLUSIONMAP dibuang (varian shader meledak)
            Cache[id] = m; return m;
        }

        public static SurfaceId? Lookup(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string n = name.ToLowerInvariant();
            if (n.Contains("marka")) return null;
            if (n.Contains("mark") || n.Contains("mr_road") && n.Contains("mark")) return SurfaceId.RoadPaint;
            if (n.Contains("aspal") || n.Contains("mr_road") || n.Contains("terrain") || n.Contains("ground") || n.Contains("tanah_lapang") || n.Contains("asphalt") || n.Contains("jalan")) return SurfaceId.AsphaltCity;
            if (n.Contains("marka") || n.Contains("paint_line") || n.Contains("garis")) return SurfaceId.RoadPaint;
            if (n.Contains("barrier") || n.Contains("beton") || n.Contains("concrete")) return SurfaceId.ConcreteBarrier;
            if (n.Contains("trotoar") || n.Contains("sidewalk")) return SurfaceId.ConcreteSidewalk;
            if (n.Contains("canyon") || n.Contains("ngarai") || n.Contains("mesa") || n.Contains("redrock")) return SurfaceId.RockCanyon;
            if (n.Contains("rock") || n.Contains("batu") || n.Contains("cliff") || n.Contains("tebing") || n.Contains("gunung")) return SurfaceId.RockMountain;
            if (n.Contains("sand") || n.Contains("pasir") || n.Contains("gurun")) return SurfaceId.SandDesert;
            if (n.Contains("gravel") || n.Contains("kerikil") || n.Contains("bahu")) return SurfaceId.GravelShoulder;
            if (n.Contains("dirt") || n.Contains("tanah")) return SurfaceId.DirtDry;
            if (n.Contains("grass") || n.Contains("rumput")) return SurfaceId.Grass;
            if (n.Contains("leaf") || n.Contains("daun") || n.Contains("pohon") || n.Contains("pine") || n.Contains("cactus") || n.Contains("kaktus") || n.Contains("shrub")) return SurfaceId.FoliageLeaf;
            if (n.Contains("bark") || n.Contains("batang") || n.Contains("trunk")) return SurfaceId.TreeBark;
            if (n.Contains("brick") || n.Contains("bata")) return SurfaceId.FacadeBrick;
            if (n.Contains("facade") || n.Contains("gedung") || n.Contains("building") || n.Contains("plaster")) return SurfaceId.FacadePlaster;
            if (n.Contains("glass") || n.Contains("kaca")) return SurfaceId.GlassBuilding;
            if (n.Contains("roof") || n.Contains("atap")) return SurfaceId.RoofTileMetal;
            if (n.Contains("guardrail") || n.Contains("rail") || n.Contains("steel") || n.Contains("besi") || n.Contains("tiang") || n.Contains("lamp")) return SurfaceId.GuardrailSteel;
            if (n.Contains("carbon")) return SurfaceId.CarbonFiber;
            if (n.Contains("chrome") || n.Contains("rim") || n.Contains("velg")) return SurfaceId.MetalChromeRim;
            if (n.Contains("tire") || n.Contains("ban") || n.Contains("rubber")) return SurfaceId.RubberTire;
            if (n.Contains("leather") || n.Contains("jok")) return SurfaceId.LeatherSeat;
            if (n.Contains("fabric") || n.Contains("jaket") || n.Contains("banner")) return SurfaceId.FabricJacket;
            return null;
        }

        static bool Exempt(Renderer r, Material m)
        {
            if (r is ParticleSystemRenderer) return true;
            if (r.GetComponentInParent<CarRig>() != null) return true;
            string n = (r.transform.root.name + " " + r.gameObject.name + " " + (m != null ? m.name : "")).ToLowerInvariant();
            if (n.Contains("carplayer") || n.Contains("carai") || n.Contains("car_") || n.Contains("mobil") || n.Contains("showcar") || n.Contains("showroom") || n.Contains("cockpit") || n.Contains("driver") || n.Contains("catmetalik") || n.Contains("livery") || n.Contains("rim") || n.Contains("velg") || n.Contains("chrome") || n.Contains("carbon") || n.Contains("taillight")) return true;
            return n.Contains("banner") || n.Contains("contactshadow") || n.Contains("sky")
                || n.Contains("paint") || n.Contains("glass") || n.Contains("kaca")
                || n.Contains("headlight") || n.Contains("brakelight") || n.Contains("lampu_mobil")
                || n.Contains("glow") || n.Contains("neon") || n.Contains("sign") || n.Contains("billboard")
                || n.Contains("poster") || n.Contains("ui") || n.Contains("minimap") || n.Contains("facade")
                || n.Contains("kaca") || n.Contains("window") || n.Contains("windshield");
        }

        // Ganti material FLAT (tanpa BaseMap) di scene dengan PBR terpetakan.
        public static int ApplyToScene()
        {
            int replaced = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || Exempt(r, m)) continue;
                    if (m.shader != null && m.shader.name.StartsWith("MidnightRush/")) continue;
                    bool hasMap = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
                    if (hasMap) continue;
                    var found = Lookup(m.name) ?? Lookup(r.gameObject.name);
                    if (found == null)
                    {
                        string mn = m.name.ToLowerInvariant();
                        if (mn.StartsWith("lit") || mn.Contains("default")) found = SurfaceId.ConcreteBarrier;
                        else continue;
                    }
                    var src = Get(found.Value);
                    var clone = new Material(m) { name = m.name };
                    clone.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                    clone.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
                    clone.SetTexture("_MetallicGlossMap", src.GetTexture("_MetallicGlossMap"));
                    clone.SetTexture("_OcclusionMap", src.GetTexture("_OcclusionMap"));
                    clone.EnableKeyword("_NORMALMAP"); clone.EnableKeyword("_METALLICSPECGLOSSMAP");
                    
                    mats[i] = clone; changed = true; replaced++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return replaced;
        }
    }

    public static class PbrAudit
    {
        public static int Run(string arena)
        {
            int renderers = 0, flat = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                renderers++;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) { flat++; continue; }
                    if (m.shader != null && m.shader.name.StartsWith("MidnightRush/")) continue;
                    string sn = m.shader != null ? m.shader.name : "?";
                    bool okShader = sn.Contains("Universal Render Pipeline/Lit")
                        || sn.Contains("Complex Lit") || sn.Contains("Unlit");
                    bool hasMap = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
                    if ((!okShader || !hasMap) && !PbrLibraryExempt(r, m))
                    {
                        flat++;
                        if (flat <= 8) Debug.Log($"[MR_PBR] FLAT arena={arena} obj={r.gameObject.name} mat={m.name} shader={sn} baseMap={hasMap}");
                    }
                }
            }
            Debug.Log($"[MR_PBR] SUMMARY arena={arena} renderers={renderers} flat={flat} {(flat == 0 ? "OK" : "GAGAL")}");
            return flat;
        }
        static bool PbrLibraryExempt(Renderer r, Material m)
        {
            if (r.GetComponentInParent<CarRig>() != null) return true;
            string n = (r.transform.root.name + " " + r.gameObject.name + " " + m.name).ToLowerInvariant();
            if (n.Contains("carplayer") || n.Contains("carai") || n.Contains("car_") || n.Contains("mobil") || n.Contains("showcar") || n.Contains("showroom") || n.Contains("cockpit") || n.Contains("driver") || n.Contains("catmetalik") || n.Contains("livery") || n.Contains("rim") || n.Contains("velg") || n.Contains("chrome") || n.Contains("carbon") || n.Contains("taillight")) return true;
            return n.Contains("banner") || n.Contains("contactshadow") || n.Contains("paint")
                || n.Contains("glass") || n.Contains("headlight") || n.Contains("brakelight")
                || n.Contains("glow") || n.Contains("sign") || n.Contains("billboard") || n.Contains("poster")
                || n.Contains("facade") || n.Contains("kaca") || n.Contains("window") || n.Contains("windshield");
        }
    }
}
