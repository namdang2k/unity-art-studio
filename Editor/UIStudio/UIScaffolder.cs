using System.IO;
using ArtStudio.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArtStudio.Editor
{
    /// <summary>
    /// Creates standardized uGUI screens, popups, cells, and widgets with
    /// UIKitPanel, UILayerTag, UISafeArea, Theme Binders, and mobile-safe touch target sizes.
    /// </summary>
    public static class UIScaffolder
    {
        public const string DefaultScreensFolder = "Assets/UI/Prefabs/Screens";
        public const string DefaultCellsFolder = "Assets/UI/Prefabs/Cells";
        public const string DefaultSamplesFolder = "Assets/UI/Prefabs/Samples";
        public const string DefaultScriptsFolder = "Assets/Scripts/UI";

        public static GameObject CreateTabScreen(string name, Transform parent, UITheme theme)
        {
            var root = NewRectObject(string.IsNullOrWhiteSpace(name) ? "NewTabScreen" : name.Trim(), parent);
            StretchFull(root);
            root.AddComponent<CanvasGroup>();
            root.AddComponent<UIKitPanel>();
            UILayerSort.Tag(root.transform, UILayerOrder.Shell);

            var safe = NewRectObject("SafeAreaRoot", root.transform);
            StretchFull(safe);
            safe.AddComponent<UISafeArea>();

            var vlg = safe.AddComponent<VerticalLayoutGroup>();
            float spacing = theme != null ? theme.defaultSpacing : 16f;
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(24, 24, 24, 24);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var header = NewRectObject("Header", safe.transform);
            var headerLe = header.AddComponent<LayoutElement>();
            headerLe.preferredHeight = 110f;
            var headerImg = header.AddComponent<Image>();
            headerImg.raycastTarget = false;
            var headerThemed = header.AddComponent<ThemedImage>();
            headerThemed.Configure(UISpriteToken.PanelGreyscale, UIColorToken.Surface);

            var titleGo = CreateLabel("TitleLabel", root.name, UIFontToken.Heading, UIColorToken.TextPrimary, header.transform, theme);
            StretchFull(titleGo);

            var body = NewRectObject("Body", safe.transform);
            var bodyLe = body.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            var bodyVlg = body.AddComponent<VerticalLayoutGroup>();
            bodyVlg.spacing = spacing;
            bodyVlg.childControlWidth = true;
            bodyVlg.childControlHeight = false;
            bodyVlg.childForceExpandWidth = true;
            bodyVlg.childForceExpandHeight = false;

            var footer = NewRectObject("FooterCTA", safe.transform);
            var footerLe = footer.AddComponent<LayoutElement>();
            footerLe.preferredHeight = 120f;
            var footerHlg = footer.AddComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = spacing;
            footerHlg.childAlignment = TextAnchor.MiddleCenter;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = false;
            footerHlg.childForceExpandWidth = true;

            CreateButton("PrimaryActionButton", "CONTINUE", UISpriteToken.BtnGreen, footer.transform, theme, new Vector2(360f, 108f));

            ApplyThemeIfPresent(root, theme);
            return root;
        }

        public static GameObject CreateModalPopup(string name, Transform parent, UITheme theme)
        {
            float minTouch = theme != null ? theme.minTouchTargetPx : 96f;
            float spacing = theme != null ? theme.defaultSpacing : 16f;

            var root = NewRectObject(string.IsNullOrWhiteSpace(name) ? "NewPopup" : name.Trim(), parent);
            StretchFull(root);
            root.AddComponent<CanvasGroup>();
            var panel = root.AddComponent<UIKitPanel>();
            var transition = root.AddComponent<UIPanelTransition>();
            transition.Preset = UIPanelTransitionPreset.PopScale;
            UILayerSort.Tag(root.transform, UILayerOrder.Popup);

            var backdrop = NewRectObject("Backdrop", root.transform);
            StretchFull(backdrop);
            var backdropImg = backdrop.AddComponent<Image>();
            backdropImg.color = new Color(0f, 0f, 0f, 0.62f);
            backdropImg.raycastTarget = true;
            var backdropThemed = backdrop.AddComponent<ThemedImage>();
            backdropThemed.Configure(UISpriteToken.None, UIColorToken.Backdrop);
            var dim = backdrop.AddComponent<UIDimBackdrop>();
            dim.TargetPanel = panel;

            var card = NewRectObject("Card", root.transform);
            var cardRt = (RectTransform)card.transform;
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(860f, 680f);
            cardRt.anchoredPosition = Vector2.zero;

            var cardImg = card.AddComponent<Image>();
            cardImg.raycastTarget = true;
            var cardThemed = card.AddComponent<ThemedImage>();
            cardThemed.Configure(UISpriteToken.PanelWhite, UIColorToken.Surface);

            var cardVlg = card.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(36, 36, 32, 36);
            cardVlg.spacing = spacing;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            transition.ContentRoot = cardRt;

            var header = NewRectObject("Header", card.transform);
            var headerLe = header.AddComponent<LayoutElement>();
            headerLe.preferredHeight = Mathf.Max(minTouch, 100f);
            var headerHlg = header.AddComponent<HorizontalLayoutGroup>();
            headerHlg.spacing = spacing;
            headerHlg.childAlignment = TextAnchor.MiddleCenter;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = false;
            headerHlg.childForceExpandWidth = false;

            var titleGo = CreateLabel("TitleLabel", root.name, UIFontToken.Heading, UIColorToken.TextPrimary, header.transform, theme);
            var titleLe = titleGo.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            titleLe.preferredHeight = 72f;

            var closeBtn = CreateButton("CloseButton", "X", UISpriteToken.BtnRed, header.transform, theme, new Vector2(minTouch, minTouch));
            var closeLe = closeBtn.AddComponent<LayoutElement>();
            closeLe.minWidth = minTouch;
            closeLe.minHeight = minTouch;
            closeLe.preferredWidth = minTouch;
            closeLe.preferredHeight = minTouch;

            var body = NewRectObject("Body", card.transform);
            var bodyLe = body.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            var bodyText = CreateLabel("MessageLabel", "Popup message content goes here.", UIFontToken.Body, UIColorToken.TextPrimary, body.transform, theme);
            StretchFull(bodyText);

            var btnRow = NewRectObject("ButtonRow", card.transform);
            var btnRowLe = btnRow.AddComponent<LayoutElement>();
            btnRowLe.preferredHeight = Mathf.Max(minTouch, 108f);
            var btnRowHlg = btnRow.AddComponent<HorizontalLayoutGroup>();
            btnRowHlg.spacing = spacing;
            btnRowHlg.childAlignment = TextAnchor.MiddleCenter;
            btnRowHlg.childControlWidth = true;
            btnRowHlg.childControlHeight = false;
            btnRowHlg.childForceExpandWidth = true;

            CreateButton("CancelButton", "CANCEL", UISpriteToken.BtnOrange, btnRow.transform, theme, new Vector2(300f, Mathf.Max(minTouch, 104f)));
            CreateButton("ConfirmButton", "CONFIRM", UISpriteToken.BtnGreen, btnRow.transform, theme, new Vector2(300f, Mathf.Max(minTouch, 104f)));

            ApplyThemeIfPresent(root, theme);
            return root;
        }

        public static GameObject CreateListCell(string name, Transform parent, UITheme theme)
        {
            float minTouch = theme != null ? theme.minTouchTargetPx : 96f;
            var root = NewRectObject(string.IsNullOrWhiteSpace(name) ? "NewCell" : name.Trim(), parent);
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(260f, 300f);

            var le = root.AddComponent<LayoutElement>();
            le.preferredWidth = 260f;
            le.preferredHeight = 300f;

            var bg = root.AddComponent<Image>();
            bg.raycastTarget = true;
            var themedBg = root.AddComponent<ThemedImage>();
            themedBg.Configure(UISpriteToken.PanelGreyscale, UIColorToken.Surface);

            root.AddComponent<Button>();
            root.AddComponent<UIButtonFeedback>();

            var vlg = root.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 16, 16);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var icon = NewRectObject("Icon", root.transform);
            ((RectTransform)icon.transform).sizeDelta = new Vector2(140f, 140f);
            var iconImg = icon.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            var iconThemed = icon.AddComponent<ThemedImage>();
            iconThemed.Configure(UISpriteToken.CoinIcon, UIColorToken.None);

            var label = CreateLabel("NameLabel", "Item Name", UIFontToken.BodyMedium, UIColorToken.TextPrimary, root.transform, theme);
            ((RectTransform)label.transform).sizeDelta = new Vector2(220f, Mathf.Max(48f, minTouch * 0.5f));

            ApplyThemeIfPresent(root, theme);
            return root;
        }

        public static GameObject CreateButton(string name, string labelText, UISpriteToken spriteToken, Transform parent, UITheme theme, Vector2? size = null)
        {
            float minTouch = theme != null ? theme.minTouchTargetPx : 96f;
            var finalSize = size ?? new Vector2(320f, Mathf.Max(minTouch, 108f));
            finalSize.x = Mathf.Max(finalSize.x, minTouch);
            finalSize.y = Mathf.Max(finalSize.y, minTouch);

            var go = NewRectObject(name, parent);
            ((RectTransform)go.transform).sizeDelta = finalSize;

            var img = go.AddComponent<Image>();
            img.raycastTarget = true;
            var themedImg = go.AddComponent<ThemedImage>();
            themedImg.Configure(spriteToken, UIColorToken.None);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            go.AddComponent<UIButtonFeedback>();

            var label = CreateLabel("Label", labelText, UIFontToken.ButtonLabel, UIColorToken.TextOnDark, go.transform, theme);
            StretchFull(label, 12f);

            ApplyThemeIfPresent(go, theme);
            return go;
        }

        public static GameObject CreateProgressBar(string name, Transform parent, UITheme theme)
        {
            var root = NewRectObject(string.IsNullOrWhiteSpace(name) ? "ProgressBar" : name.Trim(), parent);
            ((RectTransform)root.transform).sizeDelta = new Vector2(460f, 44f);

            var bgImg = root.AddComponent<Image>();
            bgImg.raycastTarget = false;
            var bgThemed = root.AddComponent<ThemedImage>();
            bgThemed.Configure(UISpriteToken.RoundedRect, UIColorToken.SurfaceDark);

            var fill = NewRectObject("Fill", root.transform);
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0.5f, 1f);
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);

            var fillImg = fill.AddComponent<Image>();
            fillImg.raycastTarget = false;
            var fillThemed = fill.AddComponent<ThemedImage>();
            fillThemed.Configure(UISpriteToken.ProgressFill, UIColorToken.Primary);

            var label = CreateLabel("ProgressLabel", "5 / 10", UIFontToken.Badge, UIColorToken.TextOnDark, root.transform, theme);
            StretchFull(label);

            ApplyThemeIfPresent(root, theme);
            return root;
        }

        public static GameObject CreateBadge(string name, string text, Transform parent, UITheme theme)
        {
            var root = NewRectObject(string.IsNullOrWhiteSpace(name) ? "Badge" : name.Trim(), parent);
            ((RectTransform)root.transform).sizeDelta = new Vector2(120f, 48f);

            var bgImg = root.AddComponent<Image>();
            bgImg.raycastTarget = false;
            var bgThemed = root.AddComponent<ThemedImage>();
            bgThemed.Configure(UISpriteToken.Tag, UIColorToken.Danger);

            var label = CreateLabel("Label", string.IsNullOrEmpty(text) ? "NEW" : text, UIFontToken.Badge, UIColorToken.TextOnDark, root.transform, theme);
            StretchFull(label, 6f);

            ApplyThemeIfPresent(root, theme);
            return root;
        }

        public static GameObject CreateLabel(string name, string text, UIFontToken fontToken, UIColorToken colorToken, Transform parent, UITheme theme)
        {
            var go = NewRectObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            var themed = go.AddComponent<ThemedText>();
            themed.Configure(fontToken, colorToken);
            if (theme != null) themed.ApplyTheme(theme);
            return go;
        }

        public static GameObject SaveAsPrefab(GameObject instance, string folderPath)
        {
            if (instance == null) return null;
            UIThemeBootstrapper.EnsureFolder(folderPath);
            string safeName = string.IsNullOrWhiteSpace(instance.name) ? "NewUI" : instance.name.Trim();
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folderPath.TrimEnd('/')}/{safeName}.prefab");
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        public static string GeneratePanelScriptStub(string className, string folderPath = DefaultScriptsFolder)
        {
            string safeClass = SanitizeIdentifier(className);
            UIThemeBootstrapper.EnsureFolder(folderPath);
            string assetPath = $"{folderPath.TrimEnd('/')}/{safeClass}.cs";
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

            if (!File.Exists(fullPath))
            {
                string code =
$@"using ArtStudio.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scaffolded UIKitPanel controller generated by Unity Art Studio.</summary>
public class {safeClass} : UIKitPanel
{{
    [Header(""References"")]
    [SerializeField] TMP_Text titleLabel;
    [SerializeField] Button primaryButton;
    [SerializeField] Button closeButton;

    UIKitManager ui;

    public void Bind(UIKitManager uiManager)
    {{
        ui = uiManager;
        if (closeButton != null)
            closeButton.onClick.AddListener(() => {{ if (ui != null) ui.Close(this); else Hide(); }});
    }}
}}
";
                File.WriteAllText(fullPath, code);
                AssetDatabase.ImportAsset(assetPath);
            }

            return assetPath;
        }

        static GameObject NewRectObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI") is int l && l >= 0 ? l : 5;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static void StretchFull(GameObject go, float padding = 0f)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        static void ApplyThemeIfPresent(GameObject root, UITheme theme)
        {
            if (theme == null) return;
            var elements = root.GetComponentsInChildren<ThemedElement>(true);
            for (int i = 0; i < elements.Length; i++)
                elements[i].ApplyTheme(theme);
        }

        static string SanitizeIdentifier(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "NewUIPanel";
            var chars = new char[raw.Length];
            int n = 0;
            foreach (char c in raw)
                if (char.IsLetterOrDigit(c) || c == '_') chars[n++] = c;
            if (n == 0 || char.IsDigit(chars[0])) return "UI" + new string(chars, 0, n);
            return new string(chars, 0, n);
        }
    }
}
