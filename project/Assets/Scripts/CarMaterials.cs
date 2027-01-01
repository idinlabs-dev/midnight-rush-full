// Midnight Rush - CarMaterials.cs  v0.2.1
// Material PBR mobil untuk URP: cat metalik + clearcoat + flake, kaca, ban, velg, krom, lampu HDR.
// Pakai:
//   var look = CarMaterials.ApplyToCar(carGO, paintColor, hero: true);   // mobil pemain/showroom
//   look.SetPaint(warnaSwatch);                                        // garasi: ganti warna live
//   look.SetBrake(brake01);                                            // lampu rem
//
// Perubahan v0.2.1 - kenapa mobil jadi siluet hitam:
//  1. Metallic 0.75 + warna gelap (Grafit) = hampir tanpa cahaya difus; warna yang terlihat 100% dari
//     pantulan lingkungan, padahal lingkungannya hitam. -> metallic 0.5 (cat mobil asli: basecoat difus +
//     flake), warna sangat gelap diangkat ke luminans minimal 0.14, lingkungan diisi cubemap neon
//     (GraphicsSetup.ApplyEnvironment).
//  2. _DETAIL_MULX2 tanpa _DetailAlbedoMap memakai tekstur default yang tidak netral -> sekarang diberi
//     tekstur abu 50% sRGB (pengali tepat 1.0).
//  3. Kalau nama material model tidak cocok kata kunci, cat TIDAK pernah dipasang (material asli tetap).
//     -> fallback: material di renderer terbesar dianggap bodi, dan semua nama material dicatat di log
//     "MR_CARMATS" supaya kata kuncinya bisa disesuaikan.
//  4. Quad datar di bawah mobil (bayangan/underglow/kolam lampu) dengan tekstur yang gagal dimuat tampil
//     sebagai trapesium putih. -> diganti glow elips lembut redup (FixGroundQuads).
//  5. Lampu depan 7 -> 4, lampu belakang 3.2 -> 2.2 (bloom tidak lagi menyilaukan).
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public class CarLook
    {
        public Material Paint, Livery, Head, Tail;
        public Color WarnaDasar;   // warna bawaan mobil ini; pilihan garasi dihitung relatif dari sini
        public Color? WarnaRem;   // Pengembangan 11: warna lampu belakang pilihan pemain
        public void SetPaint(Color c, float metallic = -1f)
        {
            if (Paint == null) return;
            Color pilihan = c;
            c = CarMaterials.ReadablePaint(c);
            Paint.SetColor("_BaseColor", c);
            float lum = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
            // putih/perak terang: metallic rendah (kesan pearl, tidak jadi krom). Lainnya 0.5.
            float m = metallic >= 0f ? metallic : (lum > 0.72f ? 0.22f : 0.48f);
            Paint.SetFloat("_Metallic", m);
            // Bodi mobil baru = tekstur material "livery" (material "paint" hanya
            // permukaan bawah/aksen). Warna garasi diterapkan sebagai geser hue +
            // skala saturasi/terang relatif warna bawaan mobil, jadi gradasi
            // tekstur tetap hidup dan warna sheet utuh saat pilihan = bawaan.
            if (Livery != null)
            {
                Color.RGBToHSV(WarnaDasar, out float h0, out float s0, out float v0);
                Color.RGBToHSV(pilihan, out float h1, out float s1, out float v1);
                float geser = h1 - h0;
                if (geser > 0.5f) geser -= 1f; else if (geser < -0.5f) geser += 1f;
                // warna nyaris abu (grafit/putih): hue tidak berarti, cukup desaturasi
                if (s1 < 0.12f) geser = 0f;
                Livery.SetFloat("_HueGeser", geser);
                Livery.SetFloat("_SatKali", Mathf.Clamp(s1 / Mathf.Max(s0, 0.15f), 0f, 1.6f));
                Livery.SetFloat("_ValKali", Mathf.Clamp(v1 / Mathf.Max(v0, 0.2f), 0.4f, 1.1f));
            }
        }
        public void SetBrake(float brake01)
        {
            if (Tail == null) return;
            Tail.SetColor("_EmissionColor", (WarnaRem ?? CarMaterials.TailIdle) * Mathf.Lerp(1f, 2.5f, Mathf.Clamp01(brake01)));
        }
    }

    public static class CarMaterials
    {
        public static readonly Color HeadHdr = new Color(3.8f, 3.9f, 4.0f);
        public static readonly Color TailIdle = new Color(2.6f, 0.08f, 0.12f);
        public static bool FixGroundQuads = true;
        public const float MinPaintLuminance = 0.14f;

        static Shader lit, complexLit, puddle;
        static Shader Lit
        {
            get
            {
                if (lit != null) return lit;
                lit = MidnightRush.Graphics.DayLookFix.Load("MRCar");
                return lit != null ? lit : (lit = Shader.Find("Universal Render Pipeline/Lit"));
            }
        }
        static Shader ComplexLit => complexLit != null ? complexLit : (complexLit = Shader.Find("Universal Render Pipeline/Complex Lit"));
        static Shader Puddle => puddle != null ? puddle : (puddle = Shader.Find("MidnightRush/NeonPuddleReflection"));

        public static Texture2D FlakeNormal => Resources.Load<Texture2D>("Textures/car_flake_n");

        static Texture2D neutralDetail;
        static Texture2D NeutralDetail
        {
            get
            {
                if (neutralDetail != null) return neutralDetail;
                neutralDetail = new Texture2D(4, 4, TextureFormat.RGBA32, false, false) { name = "DetailNetral" };
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(128, 128, 128, 255);
                neutralDetail.SetPixels32(px);
                neutralDetail.Apply(false, true);
                return neutralDetail;
            }
        }

        // Cat hitam/grafit pekat tidak terbaca di malam hari pada layar HP. Angkat luminans minimal,
        // pertahankan rona (grafit tetap abu kebiruan, merah marun tetap merah).
        public static Color ReadablePaint(Color c)
        {
            float lum = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
            if (lum >= MinPaintLuminance) return c;
            if (lum < 0.005f) return new Color(MinPaintLuminance, MinPaintLuminance, MinPaintLuminance * 1.08f, c.a);
            float k = MinPaintLuminance / lum;
            return new Color(Mathf.Min(1f, c.r * k), Mathf.Min(1f, c.g * k), Mathf.Min(1f, c.b * k), c.a);
        }

        // hero = true: Complex Lit (clearcoat asli). AI: Lit biasa, lebih murah.
        public static Material Paint(Color baseColor, bool hero)
        {
            Shader sh = Lit;   // v0.4.0: satu shader mobil untuk semua platform
            var m = new Material(sh) { name = hero ? "CatMetalik_Hero" : "CatMetalik_AI" };
            m.SetColor("_BaseColor", ReadablePaint(baseColor));
            m.SetFloat("_Metallic", 0.5f);
            if (sh == ComplexLit)
            {
                m.SetFloat("_Smoothness", 0.58f);          // basecoat: kilau metalik lebar
                m.SetFloat("_ClearCoat", 1f);
                m.SetFloat("_ClearCoatMask", 1f);
                m.SetFloat("_ClearCoatSmoothness", 0.93f); // pernis: pantulan tajam softbox/neon
                m.EnableKeyword("_CLEARCOAT");
            }
            else m.SetFloat("_Smoothness", 0.90f);
            m.SetFloat("_EnvironmentReflections", 1f);
            m.SetFloat("_SpecularHighlights", 1f);

            var flake = FlakeNormal;
            if (flake != null)
            {
                m.SetTexture("_DetailAlbedoMap", NeutralDetail);  // pengali albedo = 1.0 tepat
                m.SetTexture("_DetailNormalMap", flake);
                m.SetFloat("_DetailAlbedoMapScale", 1f);
                m.SetFloat("_DetailNormalMapScale", 0.3f);
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(60f, 60f));
                m.EnableKeyword("_DETAIL_MULX2");
            }
            return m;
        }

        public static Material Glass()
        {
            var m = new Material(Lit) { name = "Kaca" };
            m.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.05f, 0.78f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.95f);
            MakeTransparent(m, preserveSpecular: true);
            return m;
        }

        public static Material Tire(Texture2D sidewallNormal = null)
        {
            var m = new Material(Lit) { name = "Ban" };
            m.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.065f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.35f);
            if (sidewallNormal != null) { m.SetTexture("_BumpMap", sidewallNormal); m.EnableKeyword("_NORMALMAP"); }
            return m;
        }

        public static Material Rim(Color c)
        {
            var m = new Material(Lit) { name = "Velg" };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 0.78f);
            return m;
        }

        public static Material Chrome()
        {
            var m = new Material(Lit) { name = "Krom" };
            m.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.92f));
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 0.93f);
            return m;
        }

        public static Material Emissive(string name, Color hdr)
        {
            var m = new Material(Lit) { name = name };
            m.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.06f));
            m.SetFloat("_Smoothness", 0.9f);
            m.SetColor("_EmissionColor", hdr);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }

        // Glow lembut berbentuk elips (pengganti quad putih di bawah mobil). Butuh NeonPuddleReflection v0.2.1.
        public static Material SoftGroundGlow(Color hdrTint)
        {
            if (Puddle == null) return null;
            var m = new Material(Puddle) { name = "GlowBawahMobil" };
            m.SetColor("_Tint", hdrTint);
            m.SetFloat("_Shape", 1f);      // elips
            m.SetFloat("_UseFresnel", 0f);
            m.SetFloat("_RippleAmp", 0f);
            m.SetFloat("_Flicker", 0f);
            m.SetFloat("_MaxBright", 1.2f);
            return m;
        }

        public static void MakeTransparent(Material m, bool preserveSpecular)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_BlendModePreserveSpecular", preserveSpecular ? 1f : 0f);
            m.SetFloat("_SrcBlend", preserveSpecular ? (float)BlendMode.One : (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (preserveSpecular) m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static bool Has(string n, params string[] keys)
        {
            foreach (var k in keys) if (n.Contains(k)) return true;
            return false;
        }

        static string Kind(string matName)
        {
            string n = matName.ToLowerInvariant();
            if (Has(n, "glass", "window", "windshield", "kaca")) return "glass";
            if (Has(n, "tire", "tyre", "rubber", "ban_")) return "tire";
            if (Has(n, "tail", "rear_light", "brakelight", "brake_light", "lampu_belakang")) return "tail";
            if (Has(n, "headlight", "head_light", "front_light", "lampu_depan")) return "head";
            // integrasi: nama material asli GLB (v0.2.0) dipertahankan
            if (Has(n, "signallight", "signal")) return "signal";
            if (Has(n, "rim", "velg", "wheel")) return "rim";
            if (Has(n, "carbon")) return "carbon";
            if (Has(n, "exhaustdark")) return null; // knalpot gelap tetap asli
            if (Has(n, "chrome", "exhaust", "knalpot", "mirror")) return "chrome";
            if (Has(n, "paint 2", "paint2")) return "paint2"; // aksen two-tone grafit
            if (Has(n, "livery")) return "livery"; // tekstur bodi mobil baru: cat garasi via hue shift
            if (Has(n, "paint", "carpaint", "body", "cat_", "bodi")) return "paint";
            return null;
        }

        // Quad/plane datar dekat tanah: bayangan blob, underglow, kolam lampu depan.
        public static bool IsGroundQuad(Renderer r, Transform carRoot)
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) return false;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            Vector3 s = Vector3.Scale(mf.sharedMesh.bounds.size, r.transform.lossyScale);
            s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            Vector3 world = r.bounds.size;
            float flat = Mathf.Min(world.y, Mathf.Min(s.x, Mathf.Min(s.y, s.z)));
            float wide = Mathf.Max(world.x, world.z);
            float height = r.bounds.center.y - carRoot.position.y;
            return world.y < 0.08f && flat < 0.08f && wide > 1.2f && height < 0.35f;
        }

        public static CarLook ApplyToCar(GameObject car, Color paintColor, bool hero, Color? warnaDasar = null)
        {
            var look = new CarLook
            {
                Paint = Paint(paintColor, hero),
                Head = Emissive("LampuDepan", HeadHdr),
                Tail = Emissive("LampuBelakang", TailIdle),
                WarnaDasar = warnaDasar ?? paintColor,
            };
            Material glass = Glass(), tire = Tire(), rim = Rim(new Color(0.32f, 0.33f, 0.36f)), chrome = Chrome();
            // integrasi: aksen two-tone + karbon bertekstur + sein HDR (diturunkan ikut koreksi emisi)
            Material paint2 = Paint(new Color(0.07f, 0.075f, 0.09f), hero: false);
            Material carbon = new Material(Lit) { name = "Carbon" };
            carbon.SetColor("_BaseColor", Color.white);
            carbon.SetTexture("_BaseMap", Res.Tex("carbon"));
            carbon.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
            carbon.SetFloat("_Metallic", 0.55f);
            carbon.SetFloat("_Smoothness", 0.62f);
            Material signal = Emissive("LampuSein", new Color(2.2f, 1.1f, 0.16f));

            var log = new StringBuilder("MR_CARMATS ").Append(car.name).Append(": ");
            bool paintFound = false;
            Renderer biggest = null; float biggestVol = 0f;

            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                if (FixGroundQuads && IsGroundQuad(r, car.transform))
                {
                    // quad tanah bawaan model (sumber kotak putih/terang) dimatikan;
                    // bayangan kolong lembut dipasang oleh CarContactShadow.
                    r.enabled = false;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    log.Append('[').Append(r.name).Append("=quad tanah mati] ");
                    continue;
                }
                if (r is ParticleSystemRenderer) continue;

                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string kind = Kind(mats[i].name);
                    log.Append(mats[i].name).Append('>').Append(kind ?? "-").Append(' ');
                    Material rep = null;
                    switch (kind)
                    {
                        case "paint": rep = look.Paint; paintFound = true; break;
                        case "livery":
                            if (look.Livery == null) look.Livery = Adopt(mats[i]);
                            rep = look.Livery; paintFound = true; break;
                        case "paint2": rep = paint2; break;
                        case "carbon": rep = carbon; break;
                        case "signal": rep = signal; break;
                        case "glass": rep = glass; break;
                        case "tire": rep = tire; break;
                        case "rim": rep = rim; break;
                        case "chrome": rep = chrome; break;
                        case "head": rep = look.Head; break;
                        case "tail": rep = look.Tail; break;
                    }
                    // v0.4.0: bagian yang tidak dikenali (material GLB asli) ikut shader v4 agar tidak hitam
                    if (rep == null && Lit != null && mats[i].shader != Lit && mats[i].renderQueue < 2500)
                        rep = Adopt(mats[i]);
                    if (rep != null)
                    {
                        if (rep == look.Paint) CopyBump(mats[i], rep);
                        mats[i] = rep; changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
                if (r is MeshRenderer mr) mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

                float vol = r.bounds.size.x * r.bounds.size.y * r.bounds.size.z;
                if (vol > biggestVol) { biggestVol = vol; biggest = r; }
            }

            // Fallback: nama material tidak dikenali -> renderer terbesar = bodi.
            if (!paintFound && biggest != null)
            {
                var mats = biggest.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && Kind(mats[i].name) == null) { CopyBump(mats[i], look.Paint); mats[i] = look.Paint; }
                biggest.sharedMaterials = mats;
                log.Append(" | FALLBACK cat -> ").Append(biggest.name);
            }
            look.SetPaint(paintColor);   // setelah Livery terpasang: hue shift ikut terisi
            Debug.Log(log.ToString());
            return look;
        }

        static Material Adopt(Material src)
        {
            var m = new Material(Lit) { name = src.name + "_v4" };
            Color c = Color.white;
            foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" })
                if (src.HasProperty(p)) { c = src.GetColor(p); break; }
            c.a = 1f;
            foreach (var p in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                if (src.HasProperty(p) && src.GetTexture(p) != null)
                {
                    m.SetTexture("_BaseMap", src.GetTexture(p));
                    m.SetTextureScale("_BaseMap", src.GetTextureScale(p));
                    m.SetTextureOffset("_BaseMap", src.GetTextureOffset(p));
                    break;
                }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", 0.2f);
            m.SetFloat("_Smoothness", 0.6f);
            return m;
        }

        static void CopyBump(Material src, Material dst)
        {
            if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null)
            {
                dst.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
                dst.EnableKeyword("_NORMALMAP");
            }
        }
    }
}
