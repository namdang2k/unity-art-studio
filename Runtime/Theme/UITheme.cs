using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArtStudio.UI
{
    /// <summary>
    /// Central design system asset: colour palette, typography, 9-sliced sprites,
    /// mobile touch metrics, and motion timings.
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultUITheme", menuName = "Unity Art Studio/UI Theme")]
    public class UITheme : ScriptableObject
    {
        [Serializable]
        public struct ColorEntry
        {
            public UIColorToken token;
            public Color color;
        }

        [Serializable]
        public struct FontEntry
        {
            public UIFontToken token;
            public TMP_FontAsset font;
            public Material materialPreset;
            public float fontSize;
            public UIColorToken defaultColor;
        }

        [Serializable]
        public struct SpriteEntry
        {
            public UISpriteToken token;
            public Sprite sprite;
            public Image.Type imageType;
            public float pixelsPerUnitMultiplier;
        }

        [Header("Palette")]
        public List<ColorEntry> colors = new();

        [Header("Typography")]
        public List<FontEntry> fonts = new();

        [Header("Sprites")]
        public List<SpriteEntry> sprites = new();

        [Header("Mobile UX Metrics (1080x1920 reference)")]
        [Tooltip("Minimum interactive touch target size in canvas units (~48dp at 1080p).")]
        [Min(32f)] public float minTouchTargetPx = 96f;
        [Tooltip("Simulated ad banner height in canvas units for Editor layout preview.")]
        [Min(0f)] public float bannerInsetPx = 140f;
        [Min(0f)] public float defaultSpacing = 16f;

        [Header("Motion")]
        [Min(0f)] public float popupShowDuration = 0.22f;
        [Min(0f)] public float popupHideDuration = 0.15f;
        [Range(0.75f, 1f)] public float buttonPressScale = 0.94f;
        [Min(0f)] public float buttonPunchDuration = 0.12f;

        Dictionary<UIColorToken, Color> colorMap;
        Dictionary<UIFontToken, FontEntry> fontMap;
        Dictionary<UISpriteToken, SpriteEntry> spriteMap;

        public void InvalidateCache()
        {
            colorMap = null;
            fontMap = null;
            spriteMap = null;
        }

        void OnValidate()
        {
            InvalidateCache();
            UIThemeContext.NotifyThemeChanged(this);
        }

        void EnsureCache()
        {
            if (colorMap == null)
            {
                colorMap = new Dictionary<UIColorToken, Color>(colors.Count);
                for (int i = 0; i < colors.Count; i++)
                    if (colors[i].token != UIColorToken.None)
                        colorMap[colors[i].token] = colors[i].color;
            }

            if (fontMap == null)
            {
                fontMap = new Dictionary<UIFontToken, FontEntry>(fonts.Count);
                for (int i = 0; i < fonts.Count; i++)
                    if (fonts[i].token != UIFontToken.None)
                        fontMap[fonts[i].token] = fonts[i];
            }

            if (spriteMap == null)
            {
                spriteMap = new Dictionary<UISpriteToken, SpriteEntry>(sprites.Count);
                for (int i = 0; i < sprites.Count; i++)
                    if (sprites[i].token != UISpriteToken.None)
                        spriteMap[sprites[i].token] = sprites[i];
            }
        }

        public bool TryGetColor(UIColorToken token, out Color color)
        {
            if (token == UIColorToken.None) { color = default; return false; }
            EnsureCache();
            return colorMap.TryGetValue(token, out color);
        }

        public Color GetColorOrDefault(UIColorToken token, Color fallback)
            => TryGetColor(token, out var c) ? c : fallback;

        public bool TryGetFont(UIFontToken token, out FontEntry entry)
        {
            if (token == UIFontToken.None) { entry = default; return false; }
            EnsureCache();
            return fontMap.TryGetValue(token, out entry);
        }

        public bool TryGetSprite(UISpriteToken token, out SpriteEntry entry)
        {
            if (token == UISpriteToken.None) { entry = default; return false; }
            EnsureCache();
            return spriteMap.TryGetValue(token, out entry);
        }

        public void SetSprite(UISpriteToken token, Sprite sprite, Image.Type imageType = Image.Type.Sliced, float ppu = 1f)
        {
            var entry = new SpriteEntry
            {
                token = token,
                sprite = sprite,
                imageType = imageType,
                pixelsPerUnitMultiplier = ppu > 0f ? ppu : 1f,
            };

            for (int i = 0; i < sprites.Count; i++)
            {
                if (sprites[i].token == token)
                {
                    sprites[i] = entry;
                    InvalidateCache();
                    return;
                }
            }
            sprites.Add(entry);
            InvalidateCache();
        }

        /// <summary>WCAG 2.1 contrast ratio between two opaque colours (1.0 to 21.0).</summary>
        public static float ContrastRatio(Color a, Color b)
        {
            float la = RelativeLuminance(a);
            float lb = RelativeLuminance(b);
            float hi = Mathf.Max(la, lb);
            float lo = Mathf.Min(la, lb);
            return (hi + 0.05f) / (lo + 0.05f);
        }

        static float RelativeLuminance(Color c)
        {
            float r = Linearize(c.r);
            float g = Linearize(c.g);
            float b = Linearize(c.b);
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        static float Linearize(float channel)
            => channel <= 0.03928f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);

        /// <summary>Populates a balanced, high-contrast casual-game default palette if missing.</summary>
        public void EnsureDefaultPalette()
        {
            SetColorIfMissing(UIColorToken.Primary, new Color(0.26f, 0.75f, 0.34f, 1f));
            SetColorIfMissing(UIColorToken.Secondary, new Color(0.98f, 0.60f, 0.16f, 1f));
            SetColorIfMissing(UIColorToken.Accent, new Color(0.18f, 0.68f, 0.72f, 1f));
            SetColorIfMissing(UIColorToken.Surface, new Color(0.99f, 0.97f, 0.93f, 1f));
            SetColorIfMissing(UIColorToken.SurfaceDark, new Color(0.24f, 0.17f, 0.34f, 1f));
            SetColorIfMissing(UIColorToken.TextPrimary, new Color(0.24f, 0.14f, 0.08f, 1f));
            SetColorIfMissing(UIColorToken.TextOnDark, Color.white);
            SetColorIfMissing(UIColorToken.TextMuted, new Color(0.45f, 0.37f, 0.32f, 1f));
            SetColorIfMissing(UIColorToken.Success, new Color(0.22f, 0.72f, 0.32f, 1f));
            SetColorIfMissing(UIColorToken.Danger, new Color(0.88f, 0.27f, 0.25f, 1f));
            SetColorIfMissing(UIColorToken.Warning, new Color(0.95f, 0.68f, 0.14f, 1f));
            SetColorIfMissing(UIColorToken.DisabledTint, new Color(0.55f, 0.55f, 0.55f, 1f));
            SetColorIfMissing(UIColorToken.TabActive, new Color(0.98f, 0.60f, 0.16f, 1f));
            SetColorIfMissing(UIColorToken.TabInactive, new Color(0.36f, 0.24f, 0.52f, 1f));
            SetColorIfMissing(UIColorToken.TabLabelActive, new Color(0.29f, 0.165f, 0.086f, 1f));
            SetColorIfMissing(UIColorToken.TabLabelInactive, Color.white);
            SetColorIfMissing(UIColorToken.Backdrop, new Color(0f, 0f, 0f, 0.62f));
            InvalidateCache();
        }

        void SetColorIfMissing(UIColorToken token, Color color)
        {
            for (int i = 0; i < colors.Count; i++)
                if (colors[i].token == token) return;
            colors.Add(new ColorEntry { token = token, color = color });
        }
    }
}
