using System;
using ArtStudio.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtStudio.Editor
{
    /// <summary>Theme Editor tab inside Unity Art Studio.</summary>
    public sealed class UIThemeEditorTab
    {
        static readonly (string Label, UIColorToken Fg, UIColorToken Bg)[] ContrastPairs =
        {
            ("TextPrimary on Surface", UIColorToken.TextPrimary, UIColorToken.Surface),
            ("TextMuted on Surface", UIColorToken.TextMuted, UIColorToken.Surface),
            ("TextOnDark on SurfaceDark", UIColorToken.TextOnDark, UIColorToken.SurfaceDark),
            ("TextOnDark on Primary", UIColorToken.TextOnDark, UIColorToken.Primary),
            ("TabLabelActive on TabActive", UIColorToken.TabLabelActive, UIColorToken.TabActive),
            ("TabLabelInactive on TabInactive", UIColorToken.TabLabelInactive, UIColorToken.TabInactive),
        };

        readonly VisualElement root;
        readonly Func<UITheme> getTheme;
        readonly Action<UITheme> setTheme;
        readonly Action<string> setStatus;

        ObjectField themeField;
        TextField searchRootField;
        VisualElement contrastContainer;
        VisualElement inspectorContainer;

        public UIThemeEditorTab(VisualElement container, Func<UITheme> getTheme, Action<UITheme> setTheme, Action<string> setStatus)
        {
            root = container;
            this.getTheme = getTheme;
            this.setTheme = setTheme;
            this.setStatus = setStatus;
            BuildUI();
            Refresh();
        }

        void BuildUI()
        {
            var topCard = new VisualElement();
            topCard.AddToClassList("studio-card");

            var title = new Label("Active UITheme Asset");
            title.AddToClassList("studio-section-title");
            topCard.Add(title);

            themeField = new ObjectField("Theme") { objectType = typeof(UITheme), allowSceneObjects = false };
            themeField.RegisterValueChangedCallback(evt =>
            {
                var next = evt.newValue as UITheme;
                setTheme(next);
                Refresh();
            });
            topCard.Add(themeField);

            searchRootField = new TextField("Auto-Discover Folder") { value = "Assets" };
            topCard.Add(searchRootField);

            var actionRow = new VisualElement();
            actionRow.AddToClassList("studio-row");

            var bootstrapBtn = new Button(() =>
            {
                var theme = UIThemeBootstrapper.LoadOrCreateDefaultTheme(repopulateAssets: true, searchRoot: searchRootField.value);
                setTheme(theme);
                Refresh();
                setStatus($"Bootstrapped {UIThemeBootstrapper.DefaultThemeAssetPath}");
            }) { text = "Bootstrap Default Theme" };
            bootstrapBtn.AddToClassList("studio-btn");
            bootstrapBtn.AddToClassList("studio-btn--primary");
            actionRow.Add(bootstrapBtn);

            var applySceneBtn = new Button(() =>
            {
                var t = getTheme();
                int count = UIThemeBootstrapper.ApplyThemeToCurrentContext(t);
                setStatus(t == null ? "Assign a UITheme first." : $"Applied theme to {count} themed element(s) in current scene/prefab.");
            }) { text = "Apply to Scene / Prefab" };
            applySceneBtn.AddToClassList("studio-btn");
            actionRow.Add(applySceneBtn);

            var applySelBtn = new Button(() =>
            {
                var t = getTheme();
                if (t == null || Selection.activeGameObject == null)
                {
                    setStatus("Select a GameObject and assign a UITheme first.");
                    return;
                }
                int count = UIThemeBootstrapper.ApplyThemeToHierarchy(Selection.activeGameObject, t);
                setStatus($"Applied theme to {count} element(s) under '{Selection.activeGameObject.name}'.");
            }) { text = "Apply to Selection" };
            applySelBtn.AddToClassList("studio-btn");
            actionRow.Add(applySelBtn);

            topCard.Add(actionRow);
            root.Add(topCard);

            // Contrast Card
            var contrastCard = new VisualElement();
            contrastCard.AddToClassList("studio-card");
            var contrastTitle = new Label("WCAG Contrast Check (Target >= 4.5:1)");
            contrastTitle.AddToClassList("studio-section-title");
            contrastCard.Add(contrastTitle);
            contrastContainer = new VisualElement();
            contrastCard.Add(contrastContainer);
            root.Add(contrastCard);

            // Serialized Inspector Card
            var editCard = new VisualElement();
            editCard.AddToClassList("studio-card");
            var editTitle = new Label("Theme Tokens & Metrics");
            editTitle.AddToClassList("studio-section-title");
            editCard.Add(editTitle);
            inspectorContainer = new VisualElement();
            editCard.Add(inspectorContainer);
            root.Add(editCard);
        }

        public void Refresh()
        {
            var theme = getTheme();
            themeField.SetValueWithoutNotify(theme);
            RebuildContrastList(theme);
            RebuildInspector(theme);
        }

        void RebuildContrastList(UITheme theme)
        {
            contrastContainer.Clear();
            if (theme == null)
            {
                contrastContainer.Add(new Label("No UITheme assigned. Click 'Bootstrap Default Theme' to create one."));
                return;
            }

            foreach (var (label, fgToken, bgToken) in ContrastPairs)
            {
                if (!theme.TryGetColor(fgToken, out var fg) || !theme.TryGetColor(bgToken, out var bg))
                    continue;

                float ratio = UITheme.ContrastRatio(fg, bg);
                bool pass = ratio >= 4.5f;

                var row = new VisualElement();
                row.AddToClassList("studio-contrast-row");

                var left = new VisualElement();
                left.AddToClassList("studio-row");
                var swFg = new VisualElement();
                swFg.AddToClassList("studio-swatch");
                swFg.style.backgroundColor = fg;
                var swBg = new VisualElement();
                swBg.AddToClassList("studio-swatch");
                swBg.style.backgroundColor = bg;
                left.Add(swFg);
                left.Add(swBg);
                left.Add(new Label(label));
                row.Add(left);

                var badge = new Label($"{ratio:0.0}:1 {(pass ? "PASS" : "LOW")}");
                badge.AddToClassList("studio-badge");
                badge.AddToClassList(pass ? "studio-badge--ok" : "studio-badge--warn");
                row.Add(badge);

                contrastContainer.Add(row);
            }
        }

        void RebuildInspector(UITheme theme)
        {
            inspectorContainer.Clear();
            if (theme == null) return;

            var so = new SerializedObject(theme);
            var inspector = new InspectorElement(so);
            inspector.TrackSerializedObjectValue(so, _ => RebuildContrastList(theme));
            inspectorContainer.Add(inspector);
        }
    }
}
