using System;
using System.IO;
using ArtStudio.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ArtStudio.Editor
{
    /// <summary>
    /// Project-agnostic UITheme bootstrapper: creates Assets/Resources/UI/DefaultUITheme.asset,
    /// discovers project TMP fonts and UI sprites by name patterns, and applies themes with Undo support.
    /// </summary>
    public static class UIThemeBootstrapper
    {
        public const string DefaultThemeAssetPath = "Assets/Resources/UI/DefaultUITheme.asset";

        public static UITheme LoadOrCreateDefaultTheme(bool repopulateAssets = false, string searchRoot = "Assets")
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(DefaultThemeAssetPath);
            if (theme == null)
            {
                EnsureFolder(Path.GetDirectoryName(DefaultThemeAssetPath));
                theme = ScriptableObject.CreateInstance<UITheme>();
                AssetDatabase.CreateAsset(theme, DefaultThemeAssetPath);
                repopulateAssets = true;
            }

            if (repopulateAssets)
                PopulateFromProjectAssets(theme, searchRoot);

            UIThemeContext.Active = theme;
            return theme;
        }

        public static void PopulateFromProjectAssets(UITheme theme, string searchRoot = "Assets")
        {
            if (theme == null) return;
            Undo.RecordObject(theme, "Bootstrap UITheme");

            theme.EnsureDefaultPalette();
            string[] roots = string.IsNullOrWhiteSpace(searchRoot) || !AssetDatabase.IsValidFolder(searchRoot)
                ? new[] { "Assets" }
                : new[] { searchRoot };

            // Auto-discover TMP FontAssets
            var primaryFont = FindBestAsset<TMP_FontAsset>(roots, "t:TMP_FontAsset", "Lilita", "Bold", "Display", "Heading");
            var bodyFont = FindBestAsset<TMP_FontAsset>(roots, "t:TMP_FontAsset", "Noto", "Roboto", "Inter", "Regular", "Medium") ?? primaryFont;
            var badgeFont = FindBestAsset<TMP_FontAsset>(roots, "t:TMP_FontAsset", "Janda", "Badge", "Solid") ?? primaryFont;

            SetFont(theme, UIFontToken.Display, primaryFont, null, 56f, UIColorToken.TextOnDark);
            SetFont(theme, UIFontToken.Heading, primaryFont, null, 42f, UIColorToken.TextPrimary);
            SetFont(theme, UIFontToken.Body, bodyFont, null, 30f, UIColorToken.TextPrimary);
            SetFont(theme, UIFontToken.BodyMedium, bodyFont, null, 32f, UIColorToken.TextPrimary);
            SetFont(theme, UIFontToken.ButtonLabel, primaryFont, null, 36f, UIColorToken.TextOnDark);
            SetFont(theme, UIFontToken.Badge, badgeFont, null, 24f, UIColorToken.TextOnDark);

            // Auto-discover common UI Sprites
            TryAssignSprite(theme, UISpriteToken.BtnGreen, roots, Image.Type.Sliced, "btn_rectangle_green", "btn_green", "button_green");
            TryAssignSprite(theme, UISpriteToken.BtnOrange, roots, Image.Type.Sliced, "btn_rectangle_orange", "btn_orange", "button_orange");
            TryAssignSprite(theme, UISpriteToken.BtnRed, roots, Image.Type.Sliced, "btn_rectangle_red", "btn_red", "button_red");
            TryAssignSprite(theme, UISpriteToken.BtnTeal, roots, Image.Type.Sliced, "btn_teal", "btn_blue", "button_blue");
            TryAssignSprite(theme, UISpriteToken.BtnRoundBlue, roots, Image.Type.Simple, "btn_round", "round_btn");
            TryAssignSprite(theme, UISpriteToken.PanelWhite, roots, Image.Type.Sliced, "popup_white", "panel_white", "popup_bg");
            TryAssignSprite(theme, UISpriteToken.PanelGreen, roots, Image.Type.Sliced, "panel_frame_green", "panel_green");
            TryAssignSprite(theme, UISpriteToken.PanelGreyscale, roots, Image.Type.Sliced, "panel_frame_greyscale", "panel_grey", "panel_gray");
            TryAssignSprite(theme, UISpriteToken.PanelGradientYellow, roots, Image.Type.Sliced, "panel_gradient_yellow", "panel_yellow");
            TryAssignSprite(theme, UISpriteToken.ProgressFill, roots, Image.Type.Sliced, "progress", "bar_fill");
            TryAssignSprite(theme, UISpriteToken.Tag, roots, Image.Type.Sliced, "tag", "badge");
            TryAssignSprite(theme, UISpriteToken.CoinIcon, roots, Image.Type.Simple, "coin", "currency");
            TryAssignSprite(theme, UISpriteToken.AdsIcon, roots, Image.Type.Simple, "icon_ads", "ads");
            TryAssignSprite(theme, UISpriteToken.RoundedRect, roots, Image.Type.Sliced, "rounded rectangle", "rounded_rect");

            theme.InvalidateCache();
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        public static int ApplyThemeToCurrentContext(UITheme theme)
        {
            if (theme == null) return 0;
            UIThemeContext.Active = theme;

            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null && prefabStage.prefabContentsRoot != null)
                return ApplyThemeToHierarchy(prefabStage.prefabContentsRoot, theme);

            var elements = UnityEngine.Object.FindObjectsByType<ThemedElement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            return ApplyToElements(elements, theme);
        }

        public static int ApplyThemeToHierarchy(GameObject root, UITheme theme)
        {
            if (root == null || theme == null) return 0;
            var elements = root.GetComponentsInChildren<ThemedElement>(true);
            return ApplyToElements(elements, theme);
        }

        static int ApplyToElements(ThemedElement[] elements, UITheme theme)
        {
            int count = 0;
            foreach (var el in elements)
            {
                if (el == null) continue;
                var img = el.GetComponent<Image>();
                if (img != null) Undo.RecordObject(img, "Apply UITheme");
                var tmp = el.GetComponent<TMP_Text>();
                if (tmp != null) Undo.RecordObject(tmp, "Apply UITheme");

                el.ApplyTheme(theme);
                EditorUtility.SetDirty(el);
                if (img != null) EditorUtility.SetDirty(img);
                if (tmp != null) EditorUtility.SetDirty(tmp);
                count++;
            }
            return count;
        }

        static void SetFont(UITheme theme, UIFontToken token, TMP_FontAsset font, Material mat, float size, UIColorToken defaultColor)
        {
            var entry = new UITheme.FontEntry
            {
                token = token,
                font = font,
                materialPreset = mat,
                fontSize = size,
                defaultColor = defaultColor,
            };

            for (int i = 0; i < theme.fonts.Count; i++)
            {
                if (theme.fonts[i].token == token)
                {
                    theme.fonts[i] = entry;
                    return;
                }
            }
            theme.fonts.Add(entry);
        }

        static void TryAssignSprite(UITheme theme, UISpriteToken token, string[] roots, Image.Type imageType, params string[] keywords)
        {
            var sprite = FindBestAsset<Sprite>(roots, "t:Sprite", keywords);
            if (sprite != null)
                theme.SetSprite(token, sprite, imageType);
        }

        static T FindBestAsset<T>(string[] roots, string typeFilter, params string[] preferredNameSubstrings) where T : UnityEngine.Object
        {
            var guids = AssetDatabase.FindAssets(typeFilter, roots);
            if (guids == null || guids.Length == 0) return null;

            foreach (var keyword in preferredNameSubstrings)
            {
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string file = Path.GetFileNameWithoutExtension(path);
                    if (file.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                        if (asset != null) return asset;
                    }
                }
            }

            // Fallback to first matching asset of type (for fonts)
            if (typeof(T) == typeof(TMP_FontAsset))
                return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));

            return null;
        }

        public static void EnsureFolder(string assetDir)
        {
            if (string.IsNullOrEmpty(assetDir)) return;
            assetDir = assetDir.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(assetDir)) return;

            var parts = assetDir.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
