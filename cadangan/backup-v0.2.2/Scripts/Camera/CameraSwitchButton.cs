using System;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush.CameraSystem
{
    /// <summary>HUD camera toggle. The icon is drawn into a small texture at runtime.</summary>
    public sealed class CameraSwitchButton : MonoBehaviour
    {
        private Texture2D iconTexture;
        private Sprite iconSprite;
        private Image iconImage;

        public static Button AddToHud(Transform hudRoot, Action onToggle)
        {
            if (hudRoot == null) throw new ArgumentNullException("hudRoot");
            GameObject root = new GameObject("CameraSwitchButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CameraSwitchButton));
            root.transform.SetParent(hudRoot, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            // 110 px visible button + 24 px total touch padding.
            rect.sizeDelta = new Vector2(134f, 134f);
            rect.anchoredPosition = new Vector2(-110f, -110f);
            rect.localScale = Vector3.one;

            Image background = root.GetComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0f);
            background.raycastTarget = true;
            Button button = root.GetComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.8f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.55f, 0.9f, 1f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(() => { if (onToggle != null) onToggle(); });

            GameObject iconObject = new GameObject("CameraIcon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(root.transform, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(110f, 110f);
            iconRect.anchoredPosition = Vector2.zero;
            CameraSwitchButton owner = root.GetComponent<CameraSwitchButton>();
            owner.iconImage = iconObject.GetComponent<Image>();
            owner.iconImage.raycastTarget = false;
            owner.iconImage.preserveAspect = true;

            owner.iconTexture = CreateIconTexture();
            owner.iconSprite = Sprite.Create(owner.iconTexture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f);
            owner.iconImage.sprite = owner.iconSprite;
            return button;
        }

        // Alias matching the HudLayoutFix adapter documented in README-CAMERA.md.
        public static Button AddCameraButton(Transform hudRoot, Action onToggle)
        {
            return AddToHud(hudRoot, onToggle);
        }

        public void SetCockpit(bool cockpit)
        {
            if (iconImage != null) iconImage.color = cockpit ? new Color(1f, 0.45f, 0.8f, 1f) : Color.white;
        }

        private static Texture2D CreateIconTexture()
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            texture.name = "MR_CameraSwitchIcon";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 0);
            DrawCircle(pixels, size, 64, 64, 51, new Color32(4, 17, 28, 235), true);
            DrawCircle(pixels, size, 64, 64, 50, new Color32(25, 205, 225, 255), false);
            DrawRect(pixels, size, 32, 45, 64, 40, new Color32(190, 245, 250, 255));
            DrawRect(pixels, size, 43, 84, 25, 8, new Color32(190, 245, 250, 255));
            DrawRect(pixels, size, 89, 55, 10, 20, new Color32(190, 245, 250, 255));
            DrawCircle(pixels, size, 64, 65, 15, new Color32(4, 17, 28, 255), true);
            DrawCircle(pixels, size, 64, 65, 14, new Color32(235, 45, 175, 255), false);
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static void DrawRect(Color32[] pixels, int size, int x, int y, int width, int height, Color32 color)
        {
            for (int yy = y; yy < y + height; yy++)
            for (int xx = x; xx < x + width; xx++)
                if (xx >= 0 && xx < size && yy >= 0 && yy < size) pixels[yy * size + xx] = color;
        }

        private static void DrawCircle(Color32[] pixels, int size, int cx, int cy, int radius, Color32 color, bool filled)
        {
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                float distance = Mathf.Sqrt(x * x + y * y);
                if ((filled && distance <= radius) || (!filled && Mathf.Abs(distance - radius) < 2.2f))
                    if (cx + x >= 0 && cx + x < size && cy + y >= 0 && cy + y < size)
                        pixels[(cy + y) * size + cx + x] = color;
            }
        }

        private void OnDestroy()
        {
            if (iconSprite != null) DestroyObject(iconSprite);
            if (iconTexture != null) DestroyObject(iconTexture);
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
