// Midnight Rush v0.4.0 - komponen UI gaya konsep (kaca gelap + neon cyan), semua sprite prosedural.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    // memiringkan tombol menjadi jajaran genjang
    public class UiSkew : BaseMeshEffect
    {
        public float amount = 0.22f;
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var r = graphic.rectTransform.rect;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.x += (v.position.y - r.center.y) * amount;
                vh.SetUIVertex(v, i);
            }
        }
    }

    public static class UiKit
    {
        public static readonly Color Cyan = new Color(0f, 0.90f, 1f, 1f);
        public static readonly Color Glass = new Color(0.02f, 0.05f, 0.11f, 0.68f);
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        delegate float Shape(float x, float y);   // alpha 0..1 pada koordinat piksel

        static Sprite Make(string key, int s, Shape f, float border = 0f)
        {
            Sprite sp;
            if (cache.TryGetValue(key, out sp) && sp != null) return sp;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { name = key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(x + 0.5f, y + 0.5f)) * 255f));
            tex.SetPixels32(px); tex.Apply(false, true);
            sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            cache[key] = sp;
            return sp;
        }

        static float RoundDist(float x, float y, int s, float rad)
        {
            float qx = Mathf.Abs(x - s * 0.5f) - (s * 0.5f - rad), qy = Mathf.Abs(y - s * 0.5f) - (s * 0.5f - rad);
            return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - rad;
        }

        public static Sprite Round(int rad) { return Make("round" + rad, 96, (x, y) => -RoundDist(x, y, 96, rad), rad + 2); }
        public static Sprite RoundLine(int rad, float width)
        {
            return Make("line" + rad + "_" + width, 96, (x, y) => { float d = RoundDist(x, y, 96, rad); return Mathf.Clamp01(-d) * Mathf.Clamp01(d + width + 1f); }, rad + 2);
        }
        public static Sprite Circle { get { return Make("circle", 192, (x, y) => 95f - Vector2.Distance(new Vector2(x, y), new Vector2(96, 96))); } }
        public static Sprite Ring
        {
            get
            {
                return Make("ring", 192, (x, y) =>
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(96, 96));
                    float core = Mathf.Clamp01(4.5f - Mathf.Abs(d - 88f));
                    float soft = Mathf.Clamp01(1f - Mathf.Abs(d - 88f) / 16f); soft *= soft * 0.55f;
                    return Mathf.Max(core, d < 96f ? soft : 0f);
                });
            }
        }
        public static Sprite FadeRight { get { return Make("fade", 64, (x, y) => Mathf.SmoothStep(1f, 0f, x / 64f)); } }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static Sprite Lines(string key, float width, params float[] c)
        {
            return Make(key, 128, (x, y) =>
            {
                var p = new Vector2(x, y); float d = 999f;
                for (int i = 0; i + 3 < c.Length; i += 4) d = Mathf.Min(d, SegDist(p, new Vector2(c[i], c[i + 1]), new Vector2(c[i + 2], c[i + 3])));
                return width * 0.5f - d + 0.5f;
            });
        }

        public static Sprite Left { get { return Lines("left", 14, 80, 100, 44, 64, 44, 64, 80, 28); } }
        public static Sprite Right { get { return Lines("right", 14, 48, 100, 84, 64, 84, 64, 48, 28); } }
        public static Sprite Pause { get { return Lines("pause", 16, 46, 36, 46, 92, 82, 36, 82, 92); } }
        public static Sprite Gas { get { return Lines("gas", 17, 30, 26, 46, 62, 56, 26, 82, 84, 82, 26, 108, 104); } }
        public static Sprite Bolt { get { return Lines("bolt", 13, 76, 116, 42, 62, 42, 62, 72, 66, 72, 66, 50, 14); } }
        public static Sprite Brake
        {
            get
            {
                return Make("brake", 128, (x, y) =>
                {
                    float dx = x - 64, dy = y - 64, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01(4.5f - Mathf.Abs(d - 34f));
                    float side = (d > 46f && d < 55f && Mathf.Abs(dy) < Mathf.Abs(dx) * 0.8f) ? 1f : 0f;
                    float mark = (Mathf.Abs(dx) < 5f && (Mathf.Abs(dy - 6) < 14f || Mathf.Abs(dy + 17) < 5f)) ? 1f : 0f;
                    return Mathf.Max(ring, Mathf.Max(side, mark));
                });
            }
        }
        public static Sprite Arrow
        {
            get
            {
                return Make("arrow", 64, (x, y) =>
                {
                    float h = (60f - y) / 54f;           // ujung di atas
                    float w = h * 26f;
                    float notch = y < 22f ? (22f - y) * 1.4f : 0f;
                    float ax = Mathf.Abs(x - 32f);
                    return (y > 6f && y < 60f) ? Mathf.Min(w - ax, ax - notch + 1f) : 0f;
                });
            }
        }

        static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<RectTransform>();
        }

        // gambar hiasan yang mengisi parent (tidak menangkap sentuhan)
        public static Image Fill(Transform parent, Sprite s, Color c, float inset = 0f, bool sliced = false)
        {
            var rt = Child(parent, "Deco");
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = s; im.color = c; im.raycastTarget = false;
            im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            return im;
        }

        public static Image Icon(Transform parent, Sprite s, Color c, float size, Vector2 offset)
        {
            var rt = Child(parent, "Ikon");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size); rt.anchoredPosition = offset;
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = s; im.color = c; im.raycastTarget = false;
            return im;
        }

        public static void Style(Image im, Sprite s, Color c)
        {
            im.sprite = s; im.color = c;
            im.type = s.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        }

        public static void Skew(Graphic g, float amount = 0.22f)
        {
            var k = g.gameObject.AddComponent<UiSkew>();
            k.amount = amount;
        }

        public static void Pin(RectTransform rt, Vector2 anchor, Vector2 center, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = center; rt.sizeDelta = size;
        }
    }
}
