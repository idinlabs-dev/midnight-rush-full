// Midnight Rush - HudLayoutFix.cs  v0.2.1  (file BARU, tidak mengganti Game.cs)
// Menata ulang HUD balap yang sudah dibuat Game.cs: speedometer tidak terpotong, tombol bulat ala game
// balap mobile (NITRO bulat kecil DI ATAS GAS, REM di kiri GAS), area aman notch/rounded corner.
// Pakai sekali setelah Game.cs membuat HUD:
//   HudLayoutFix.Apply(canvas, hudRoot, speedNumber, speedUnit, speedBar,
//                      btnLeft, btnRight, btnBrake, btnGas, btnNitro);
// Parameter boleh null kalau elemennya tidak ada. Ukuran dalam unit referensi 1920x1080.
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public static class HudLayoutFix
    {
        static Sprite circle;

        public static void Apply(Canvas canvas, RectTransform hudRoot,
            RectTransform speedNumber, RectTransform speedUnit, RectTransform speedBar,
            RectTransform left, RectTransform right, RectTransform brake, RectTransform gas, RectTransform nitro)
        {
            // 1. Skala konsisten di semua HP landscape: cocokkan TINGGI layar.
            if (canvas != null)
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 1f;
                }
            }
            // 2. Area aman (notch / sudut membulat): semua HUD di dalam Screen.safeArea.
            if (hudRoot != null) FitSafeArea(hudRoot);

            // 3. Speedometer: berjangkar di BAWAH-TENGAH dengan pivot bawah -> tidak bisa keluar layar.
            Place(speedUnit,   new Vector2(0.5f, 0f), new Vector2(0f, 26f),  new Vector2(260f, 44f));
            Place(speedNumber, new Vector2(0.5f, 0f), new Vector2(0f, 66f),  new Vector2(360f, 120f));
            Place(speedBar,    new Vector2(0.5f, 0f), new Vector2(0f, 196f), new Vector2(380f, 10f));
            FitText(speedNumber, 104); FitText(speedUnit, 30);

            // 4. Kemudi kiri/kanan: kotak membulat 190, bawah-kiri.
            Button(left,  new Vector2(0f, 0f), new Vector2(150f, 140f), 190f, new Color(0.06f, 0.08f, 0.12f, 0.55f), round: false);
            Button(right, new Vector2(0f, 0f), new Vector2(370f, 140f), 190f, new Color(0.06f, 0.08f, 0.12f, 0.55f), round: false);

            // 5. Kanan bawah: GAS bulat besar, REM bulat di kirinya, NITRO bulat kecil di atas GAS (clean cyan glass).
            Button(gas,   new Vector2(1f, 0f), new Vector2(-180f, 175f), 220f, new Color(0.0f, 0.78f, 0.95f, 0.62f), round: true);
            Button(brake, new Vector2(1f, 0f), new Vector2(-400f, 130f), 155f, new Color(0.04f, 0.07f, 0.12f, 0.62f), round: true);
            Button(nitro, new Vector2(1f, 0f), new Vector2(-180f, 385f), 145f, new Color(0.96f, 0.98f, 1f, 0.58f), round: true);
            FitText(gas, 44); FitText(brake, 36); FitText(nitro, 32);
        }

        // v0.2.1 kamera: adapter tombol ganti kamera (ikon prosedural Lovable).
        public static UnityEngine.UI.Button AddCameraButton(
            UnityEngine.Transform hudRoot, System.Action onToggle)
        {
            return MidnightRush.CameraSystem.CameraSwitchButton.AddToHud(hudRoot, onToggle);
        }

        public static void FitSafeArea(RectTransform rt)
        {
            Rect sa = Screen.safeArea;
            Vector2 min = sa.position, max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // pos = pusat tombol relatif terhadap sudut jangkar
        static void Button(RectTransform rt, Vector2 anchor, Vector2 center, float size, Color col, bool round)
        {
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = center;
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.GetComponent<Image>();
            if (img != null)
            {
                if (round) { img.sprite = Circle(); img.type = Image.Type.Simple; img.preserveAspect = true; }
                img.color = col;
                img.raycastPadding = new Vector4(-24f, -24f, -24f, -24f); // area sentuh lebih besar dari gambarnya
            }
        }

        static void FitText(RectTransform rt, int size)
        {
            if (rt == null) return;
            var t = rt.GetComponentInChildren<Text>(true);
            if (t != null) { t.fontSize = size; t.alignment = TextAnchor.MiddleCenter; t.resizeTextForBestFit = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; }
            // TextMeshPro: set lewat Game.cs (tidak dirujuk di sini agar tidak butuh package TMP)
        }

        static Sprite Circle()
        {
            if (circle != null) return circle;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { name = "LingkaranHUD", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            float r = s * 0.5f - 1f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s * 0.5f, s * 0.5f));
                    float a = Mathf.Clamp01(r - d);                    // tepi anti-alias 1 px
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - (r - 5f)) / 2.5f) * 0.6f; // cincin terang tipis
                    float v = Mathf.Lerp(0.82f, 1f, ring);
                    px[y * s + x] = new Color(v, v, v, a * Mathf.Lerp(0.85f, 1f, ring));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            circle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }
    }
}
