using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArtStudio.UI
{
    /// <summary>Base class for UI components that automatically style themselves from a UITheme.</summary>
    [ExecuteAlways]
    public abstract class ThemedElement : MonoBehaviour
    {
        protected virtual void OnEnable()
        {
            UIThemeContext.ThemeChanged += HandleThemeChanged;
            var theme = UIThemeContext.Active;
            if (theme != null) ApplyTheme(theme);
        }

        protected virtual void OnDisable()
        {
            UIThemeContext.ThemeChanged -= HandleThemeChanged;
        }

        protected virtual void OnValidate()
        {
            var theme = UIThemeContext.Active;
            if (theme != null) ApplyTheme(theme);
        }

        void HandleThemeChanged(UITheme theme)
        {
            if (theme != null && this != null) ApplyTheme(theme);
        }

        public abstract void ApplyTheme(UITheme theme);
    }

    /// <summary>Binds a uGUI Image to optional sprite and colour tokens in UITheme.</summary>
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public class ThemedImage : ThemedElement
    {
        [SerializeField] UISpriteToken spriteToken = UISpriteToken.None;
        [SerializeField] UIColorToken colorToken = UIColorToken.None;
        [Tooltip("When true, preserves the Image's current alpha when applying a colour token.")]
        [SerializeField] bool preserveAlpha;

        Image cachedImage;
        Image TargetImage => cachedImage != null ? cachedImage : (cachedImage = GetComponent<Image>());

        public UISpriteToken SpriteToken { get => spriteToken; set { spriteToken = value; Refresh(); } }
        public UIColorToken ColorToken { get => colorToken; set { colorToken = value; Refresh(); } }

        public void Configure(UISpriteToken sprite, UIColorToken color, bool keepAlpha = false)
        {
            spriteToken = sprite;
            colorToken = color;
            preserveAlpha = keepAlpha;
            Refresh();
        }

        void Refresh()
        {
            var theme = UIThemeContext.Active;
            if (theme != null) ApplyTheme(theme);
        }

        public override void ApplyTheme(UITheme theme)
        {
            if (theme == null) return;
            var img = TargetImage;
            if (img == null) return;

            if (spriteToken != UISpriteToken.None && theme.TryGetSprite(spriteToken, out var sEntry))
            {
                if (sEntry.sprite != null) img.sprite = sEntry.sprite;
                img.type = sEntry.imageType;
                if (sEntry.pixelsPerUnitMultiplier > 0f)
                    img.pixelsPerUnitMultiplier = sEntry.pixelsPerUnitMultiplier;
            }

            if (colorToken != UIColorToken.None && theme.TryGetColor(colorToken, out var c))
            {
                if (preserveAlpha) c.a = img.color.a;
                img.color = c;
            }
        }
    }

    /// <summary>Binds a TextMeshPro text component to typography and colour tokens in UITheme.</summary>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public class ThemedText : ThemedElement
    {
        [SerializeField] UIFontToken fontToken = UIFontToken.Body;
        [Tooltip("If None, uses the FontEntry's defaultColor.")]
        [SerializeField] UIColorToken colorTokenOverride = UIColorToken.None;
        [Tooltip("When false, keeps the custom fontSize authored on the TMP_Text.")]
        [SerializeField] bool applyFontSize = true;

        TMP_Text cachedText;
        TMP_Text TargetText => cachedText != null ? cachedText : (cachedText = GetComponent<TMP_Text>());

        public UIFontToken FontToken { get => fontToken; set { fontToken = value; Refresh(); } }
        public UIColorToken ColorTokenOverride { get => colorTokenOverride; set { colorTokenOverride = value; Refresh(); } }

        public void Configure(UIFontToken font, UIColorToken colorOverride = UIColorToken.None, bool useThemeSize = true)
        {
            fontToken = font;
            colorTokenOverride = colorOverride;
            applyFontSize = useThemeSize;
            Refresh();
        }

        void Refresh()
        {
            var theme = UIThemeContext.Active;
            if (theme != null) ApplyTheme(theme);
        }

        public override void ApplyTheme(UITheme theme)
        {
            if (theme == null) return;
            var tmp = TargetText;
            if (tmp == null) return;

            UIColorToken resolvedColor = colorTokenOverride;

            if (fontToken != UIFontToken.None && theme.TryGetFont(fontToken, out var fEntry))
            {
                if (fEntry.font != null) tmp.font = fEntry.font;
                if (fEntry.materialPreset != null) tmp.fontSharedMaterial = fEntry.materialPreset;
                if (applyFontSize && fEntry.fontSize > 0f) tmp.fontSize = fEntry.fontSize;
                if (resolvedColor == UIColorToken.None) resolvedColor = fEntry.defaultColor;
            }

            if (resolvedColor != UIColorToken.None && theme.TryGetColor(resolvedColor, out var c))
                tmp.color = c;
        }
    }
}
