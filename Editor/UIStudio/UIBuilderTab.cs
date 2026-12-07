using System;
using ArtStudio.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtStudio.Editor
{
    /// <summary>UI Builder & Prefab Scaffolder tab inside Unity Art Studio.</summary>
    public sealed class UIBuilderTab
    {
        readonly VisualElement root;
        readonly Func<UITheme> getTheme;
        readonly Action<string> setStatus;

        TextField nameField;
        TextField folderField;
        Toggle savePrefabToggle;
        Toggle generateScriptToggle;

        public UIBuilderTab(VisualElement container, Func<UITheme> getTheme, Action<string> setStatus)
        {
            root = container;
            this.getTheme = getTheme;
            this.setStatus = setStatus;
            BuildUI();
        }

        void BuildUI()
        {
            var configCard = new VisualElement();
            configCard.AddToClassList("studio-card");
            var configTitle = new Label("Scaffold Options");
            configTitle.AddToClassList("studio-section-title");
            configCard.Add(configTitle);

            nameField = new TextField("Object / Prefab Name") { value = "NewPopup" };
            configCard.Add(nameField);

            folderField = new TextField("Prefab Output Folder") { value = UIScaffolder.DefaultScreensFolder };
            configCard.Add(folderField);

            savePrefabToggle = new Toggle("Also Save as Prefab Asset") { value = false };
            configCard.Add(savePrefabToggle);

            generateScriptToggle = new Toggle("Generate UIKitPanel C# Stub") { value = false };
            configCard.Add(generateScriptToggle);

            root.Add(configCard);

            var screenCard = new VisualElement();
            screenCard.AddToClassList("studio-card");
            var screenTitle = new Label("Screens, Popups & Cells");
            screenTitle.AddToClassList("studio-section-title");
            screenCard.Add(screenTitle);

            var screenRow = new VisualElement();
            screenRow.AddToClassList("studio-row");
            screenRow.Add(MakeBtn("Tab Screen", true, () => Spawn(p => UIScaffolder.CreateTabScreen(nameField.value, p, getTheme()), UIScaffolder.DefaultScreensFolder, true)));
            screenRow.Add(MakeBtn("Modal Popup", true, () => Spawn(p => UIScaffolder.CreateModalPopup(nameField.value, p, getTheme()), UIScaffolder.DefaultScreensFolder, true)));
            screenRow.Add(MakeBtn("List / Grid Cell", false, () => Spawn(p => UIScaffolder.CreateListCell(nameField.value, p, getTheme()), UIScaffolder.DefaultCellsFolder, false)));
            screenCard.Add(screenRow);
            root.Add(screenCard);

            var widgetCard = new VisualElement();
            widgetCard.AddToClassList("studio-card");
            var widgetTitle = new Label("Standardized Widgets (48dp+ Touch Safe)");
            widgetTitle.AddToClassList("studio-section-title");
            widgetCard.Add(widgetTitle);

            var btnRow = new VisualElement();
            btnRow.AddToClassList("studio-row");
            btnRow.Add(MakeBtn("Primary Button (Green)", false, () => Spawn(p => UIScaffolder.CreateButton("PrimaryButton", "CONFIRM", UISpriteToken.BtnGreen, p, getTheme()), UIScaffolder.DefaultCellsFolder, false)));
            btnRow.Add(MakeBtn("Secondary Button (Orange)", false, () => Spawn(p => UIScaffolder.CreateButton("SecondaryButton", "ACTION", UISpriteToken.BtnOrange, p, getTheme()), UIScaffolder.DefaultCellsFolder, false)));
            btnRow.Add(MakeBtn("Danger Button (Red)", false, () => Spawn(p => UIScaffolder.CreateButton("DangerButton", "DELETE", UISpriteToken.BtnRed, p, getTheme()), UIScaffolder.DefaultCellsFolder, false)));
            btnRow.Add(MakeBtn("Teal Button", false, () => Spawn(p => UIScaffolder.CreateButton("TealButton", "INFO", UISpriteToken.BtnTeal, p, getTheme()), UIScaffolder.DefaultCellsFolder, false)));
            widgetCard.Add(btnRow);

            var extraRow = new VisualElement();
            extraRow.AddToClassList("studio-row");
            extraRow.Add(MakeBtn("Progress Bar", false, () => Spawn(p => UIScaffolder.CreateProgressBar("ProgressBar", p, getTheme()), UIScaffolder.DefaultCellsFolder, false)));
            extraRow.Add(MakeBtn("Badge / Tag", false, () => Spawn(p => UIScaffolder.CreateBadge("Badge", "NEW", p, getTheme()), UIScaffolder.DefaultCellsFolder, false)));
            widgetCard.Add(extraRow);
            root.Add(widgetCard);

            var sampleCard = new VisualElement();
            sampleCard.AddToClassList("studio-card");
            var sampleTitle = new Label("Sample Prefabs (Quick Verification)");
            sampleTitle.AddToClassList("studio-section-title");
            sampleCard.Add(sampleTitle);
            sampleCard.Add(MakeBtn("Generate SamplePopup & SampleTabScreen Prefabs", false, GenerateSamples));
            root.Add(sampleCard);
        }

        Button MakeBtn(string text, bool primary, Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("studio-btn");
            if (primary) b.AddToClassList("studio-btn--primary");
            return b;
        }

        void Spawn(Func<Transform, GameObject> factory, string fallbackFolder, bool allowScript)
        {
            Transform parent = ResolveTargetParent();
            var go = factory(parent);
            Undo.RegisterCreatedObjectUndo(go, $"Create {go.name}");
            Selection.activeGameObject = go;

            string msg = $"Created '{go.name}'";

            if (savePrefabToggle.value)
            {
                string targetFolder = string.IsNullOrWhiteSpace(folderField.value) ? fallbackFolder : folderField.value.Trim();
                var prefab = UIScaffolder.SaveAsPrefab(go, targetFolder);
                if (prefab != null)
                {
                    EditorGUIUtility.PingObject(prefab);
                    msg += $" + saved prefab to {AssetDatabase.GetAssetPath(prefab)}";
                }
            }

            if (allowScript && generateScriptToggle.value)
            {
                string scriptPath = UIScaffolder.GeneratePanelScriptStub(go.name);
                msg += $" + script {scriptPath}";
            }

            setStatus(msg);
        }

        void GenerateSamples()
        {
            var theme = getTheme() ?? UIThemeBootstrapper.LoadOrCreateDefaultTheme();
            var popup = UIScaffolder.CreateModalPopup("SamplePopup", null, theme);
            var screen = UIScaffolder.CreateTabScreen("SampleTabScreen", null, theme);
            try
            {
                var p1 = UIScaffolder.SaveAsPrefab(popup, UIScaffolder.DefaultSamplesFolder);
                var p2 = UIScaffolder.SaveAsPrefab(screen, UIScaffolder.DefaultSamplesFolder);
                if (p1 != null) EditorGUIUtility.PingObject(p1);
                setStatus($"Generated sample prefabs in {UIScaffolder.DefaultSamplesFolder}: {p1?.name}, {p2?.name}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(popup);
                UnityEngine.Object.DestroyImmediate(screen);
            }
        }

        static Transform ResolveTargetParent()
        {
            if (Selection.activeTransform != null) return Selection.activeTransform;
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            return canvas != null ? canvas.transform : null;
        }
    }
}
