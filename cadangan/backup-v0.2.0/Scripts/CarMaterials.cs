// Midnight Rush - CarMaterials.cs
// Material PBR mobil untuk URP: cat metalik + clearcoat + flake, kaca, ban, velg, krom, lampu HDR.
// Pakai:
//   var look = CarMaterials.ApplyToCar(carGO, paintColor, hero: true);   // mobil pemain/showroom
//   look.SetPaint(warnaSwatch);                                        // garasi: ganti warna live
//   look.SetBrake(brake01);                                            // lampu rem
// Nama material model dicocokkan lewat kata kunci (lihat Kind()). Jalankan CheckCar.Run()
// di BuildSetup untuk melihat nama material asli model, lalu sesuaikan kata kuncinya.
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public class CarLook
    {
        public Material Paint, Head, Tail;
        public void SetPaint(Color c, float metallic = -1f)
        {
            if (Paint == null) return;
            Paint.SetColor("_BaseColor", c);
            // putih/perak murni + metallic tinggi = krom. Turunkan metallic untuk warna sangat terang.
            float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            float m = metallic >= 0f ? metallic : (lum > 0.8f ? 0.35f : 0.75f);
            Paint.SetFloat("_Metallic", m);
        }
        public void SetBrake(float brake01)
        {
            if (Tail == null) return;
            Tail.SetColor("_EmissionColor", CarMaterials.TailIdle * Mathf.Lerp(1f, 3.2f, Mathf.Clamp01(brake01)));
        }
    }

    public static class CarMaterials
    {
        public static readonly Color HeadHdr = new Color(7f, 6.8f, 6.2f);
        public static readonly Color TailIdle = new Color(3.2f, 0.08f, 0.14f);

        static Shader lit, complexLit;
        static Shader Lit => lit != null ? lit : (lit = Shader.Find("Universal Render Pipeline/Lit"));
        static Shader ComplexLit => complexLit != null ? complexLit : (complexLit = Shader.Find("Universal Render Pipeline/Complex Lit"));

        // Flake normal map dibuat oleh Editor/ShaderKeeper.cs (diimpor sebagai Normal Map).
        public static Texture2D FlakeNormal => Resources.Load<Texture2D>("Textures/car_flake_n");

        // hero = true: Complex Lit (clearcoat asli, 2 lapis spekular). AI: Lit biasa, lebih murah.
        public static Material Paint(Color baseColor, bool hero)
        {
            Shader sh = hero && ComplexLit != null ? ComplexLit : Lit;
            var m = new Material(sh) { name = hero ? "CatMetalik_Hero" : "CatMetalik_AI" };
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Metallic", 0.75f);
            if (sh == ComplexLit)
            {
                m.SetFloat("_Smoothness", 0.6f);          // lapisan cat (base) agak kasar = kilau metalik lebar
                m.SetFloat("_ClearCoat", 1f);
                m.SetFloat("_ClearCoatMask", 1f);
                m.SetFloat("_ClearCoatSmoothness", 0.96f); // lapisan pernis = pantulan tajam
                m.EnableKeyword("_CLEARCOAT");
            }
            else m.SetFloat("_Smoothness", 0.86f);

            var flake = FlakeNormal;
            if (flake != null)
            {
                // detail normal ber-tiling tinggi = butiran metal flake yang berkilau saat mobil berputar
                m.SetTexture("_DetailNormalMap", flake);
                m.SetFloat("_DetailNormalMapScale", 0.35f);
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(60f, 60f)); // UV detail ikut _DetailAlbedoMap_ST
                m.EnableKeyword("_DETAIL_MULX2");
            }
            return m;
        }

        public static Material Glass()
        {
            var m = new Material(Lit) { name = "Kaca" };
            m.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.04f, 0.55f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.97f);
            MakeTransparent(m, preserveSpecular: true);
            return m;
        }

        public static Material Tire(Texture2D sidewallNormal = null)
        {
            var m = new Material(Lit) { name = "Ban" };
            m.SetColor("_BaseColor", new Color(0.045f, 0.045f, 0.05f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.32f); // karet basah
            if (sidewallNormal != null) { m.SetTexture("_BumpMap", sidewallNormal); m.EnableKeyword("_NORMALMAP"); }
            return m;
        }

        public static Material Rim(Color c)
        {
            var m = new Material(Lit) { name = "Velg" };
            m.SetColor("_BaseColor", c);           // gunmetal (0.18,0.19,0.21) atau perak (0.75,0.76,0.78)
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 0.8f);
            return m;
        }

        public static Material Chrome()
        {
            var m = new Material(Lit) { name = "Krom" };
            m.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.92f));
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 0.95f);
            return m;
        }

        public static Material Emissive(string name, Color hdr)
        {
            var m = new Material(Lit) { name = name };
            m.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.06f));
            m.SetFloat("_Smoothness", 0.92f);
            m.SetColor("_EmissionColor", hdr);   // > 1 supaya kena bloom
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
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
            // Integrasi v0.2.0: dicocokkan dengan nama material asli CarPlayer/CarAI
            // (dari GLB): Paint 1/2 Carmine|Pearl|Graphite, Glass, Headlight,
            // Brakelight, Signallight, Tireside, Tiretread, Rim1, Rim2, Disc,
            // Brake, Carbon, ChromeExhaust, ExhaustDark, Mirror, Interior*,
            // Dashboard, Floormat, Mechanical, Hardware, Panel Sides, Material_2.
            if (Has(n, "glass", "window", "windshield", "kaca")) return "glass";
            if (Has(n, "tire", "tyre", "rubber", "ban_")) return "tire";
            if (Has(n, "tail", "rear_light", "brakelight", "brake_light", "lampu_belakang")) return "tail";
            if (Has(n, "headlight", "head_light", "front_light", "lampu_depan")) return "head";
            if (Has(n, "signallight", "signal")) return "signal";
            if (Has(n, "rim", "velg", "wheel")) return "rim";
            if (Has(n, "carbon")) return "carbon";
            if (Has(n, "exhaustdark")) return null; // knalpot gelap: biarkan asli, jangan jadi krom
            if (Has(n, "chrome", "exhaust", "knalpot", "mirror")) return "chrome";
            if (Has(n, "paint 2", "paint2")) return "paint2"; // two-tone: aksen grafit, bukan cat utama
            if (Has(n, "paint", "carpaint", "body", "cat_")) return "paint";
            return null; // material lain (interior, cakram/kaliper, plat nomor) dibiarkan
        }

        public static CarLook ApplyToCar(GameObject car, Color paintColor, bool hero)
        {
            var look = new CarLook
            {
                Paint = Paint(paintColor, hero),
                Head = Emissive("LampuDepan", HeadHdr),
                Tail = Emissive("LampuBelakang", TailIdle),
            };
            look.SetPaint(paintColor);
            Material glass = Glass(), tire = Tire(), rim = Rim(new Color(0.18f, 0.19f, 0.21f)), chrome = Chrome();
            // integrasi v0.2.0: aksen two-tone grafit + karbon bertekstur + lampu sein HDR
            Material paint2 = Paint(new Color(0.07f, 0.075f, 0.09f), hero: false);
            Material carbon = new Material(Lit) { name = "Carbon" };
            carbon.SetColor("_BaseColor", Color.white);
            carbon.SetTexture("_BaseMap", Res.Tex("carbon"));
            carbon.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
            carbon.SetFloat("_Metallic", 0.55f);
            carbon.SetFloat("_Smoothness", 0.62f);
            Material signal = Emissive("LampuSein", new Color(3.4f, 1.7f, 0.25f));

            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    Material rep = null;
                    switch (Kind(mats[i].name))
                    {
                        case "paint": rep = look.Paint; break;
                        case "paint2": rep = paint2; break;
                        case "glass": rep = glass; break;
                        case "tire": rep = tire; break;
                        case "rim": rep = rim; break;
                        case "chrome": rep = chrome; break;
                        case "carbon": rep = carbon; break;
                        case "signal": rep = signal; break;
                        case "head": rep = look.Head; break;
                        case "tail": rep = look.Tail; break;
                    }
                    if (rep != null)
                    {
                        // pertahankan tekstur livery/normal asli bila ada
                        if (rep == look.Paint && mats[i].HasProperty("_BumpMap") && mats[i].GetTexture("_BumpMap") != null)
                        {
                            rep.SetTexture("_BumpMap", mats[i].GetTexture("_BumpMap"));
                            rep.EnableKeyword("_NORMALMAP");
                        }
                        mats[i] = rep; changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
                if (r is MeshRenderer mr) mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }
            return look;
        }
    }
}
