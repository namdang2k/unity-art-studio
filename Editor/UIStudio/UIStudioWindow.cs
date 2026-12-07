using System.IO;
using ArtStudio.Editor.Harness;
using ArtStudio.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtStudio.Editor
{
    /// <summary>
    /// Unity Art Studio: unified Unity 6 UI Toolkit EditorWindow for
    /// Theme management, uGUI Prefab Scaffolding, Mobile UX Validation, and AI Art Agent Harnesses.
    /// </summary>
    public sealed class UIStudioWindow : EditorWindow
    {
        const string PrefThemeGuidKey = "ArtStudio.UIStudio.ActiveThemeGuid";
        const string PackageUxmlPath = "Packages/com.namdang.art-studio/Editor/UIStudio/UIStudioWindow.uxml";

        UITheme activeTheme;
        Label activeThemeLabel;
        Label statusBar;

        Button btnTheme;
        Button btnBuilder;
        Button btnValidator;
        Button btnAiArt;

        VisualElement paneTheme;
        VisualElement paneBuilder;
        VisualElement paneValidator;
        VisualElement paneAiArt;

        UIThemeEditorTab themeTab;
        UIBuilderTab builderTab;
        UIValidatorTab validatorTab;
        UIAiArtTab aiArtTab;

        [MenuItem("Tools/Unity Art Studio/Open Studio", priority = 1)]
        public static void Open()
        {
            var win = GetWindow<UIStudioWindow>();
            win.titleContent = new GUIContent("Unity Art Studio");
            win.minSize = new Vector2(460f, 560f);
            win.Show();
        }

        public void CreateGUI()
        {
            var tree = LoadUxmlAsset();
            if (tree == null)
            {
                rootVisualElement.Add(new Label($"Missing UIStudioWindow.uxml (checked '{PackageUxmlPath}' and script-relative path)."));
                return;
            }

            tree.CloneTree(rootVisualElement);

            activeThemeLabel = rootVisualElement.Q<Label>("active-theme-label");
            statusBar = rootVisualElement.Q<Label>("status-bar");

            btnTheme = rootVisualElement.Q<Button>("tab-btn-theme");
            btnBuilder = rootVisualElement.Q<Button>("tab-btn-builder");
            btnValidator = rootVisualElement.Q<Button>("tab-btn-validator");
            btnAiArt = rootVisualElement.Q<Button>("tab-btn-ai-art");

            paneTheme = rootVisualElement.Q<VisualElement>("pane-theme");
            paneBuilder = rootVisualElement.Q<VisualElement>("pane-builder");
            paneValidator = rootVisualElement.Q<VisualElement>("pane-validator");
            paneAiArt = rootVisualElement.Q<VisualElement>("pane-ai-art");

            activeTheme = LoadSavedOrDefaultTheme();
            UpdateHeaderLabel();

            themeTab = new UIThemeEditorTab(paneTheme, () => activeTheme, SetActiveTheme, SetStatus);
            builderTab = new UIBuilderTab(paneBuilder, () => activeTheme, SetStatus);
            validatorTab = new UIValidatorTab(paneValidator, () => activeTheme, SetStatus);
            aiArtTab = new UIAiArtTab(paneAiArt, () => activeTheme, SetStatus);

            btnTheme.clicked += () => SelectTab(0);
            btnBuilder.clicked += () => SelectTab(1);
            btnValidator.clicked += () => SelectTab(2);
            btnAiArt.clicked += () => SelectTab(3);

            SelectTab(0);
        }

        void OnDisable()
        {
            aiArtTab?.CancelActiveRun();
        }

        VisualTreeAsset LoadUxmlAsset()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PackageUxmlPath);
            if (tree != null) return tree;

            // Fallback: resolve relative to this script (works if embedded inside Assets/)
            var script = MonoScript.FromScriptableObject(this);
            if (script != null)
            {
                string scriptDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(script))?.Replace('\\', '/');
                if (!string.IsNullOrEmpty(scriptDir))
                    return AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{scriptDir}/UIStudioWindow.uxml");
            }
            return null;
        }

        void SelectTab(int index)
        {
            SetTabState(btnTheme, paneTheme, index == 0);
            SetTabState(btnBuilder, paneBuilder, index == 1);
            SetTabState(btnValidator, paneValidator, index == 2);
            SetTabState(btnAiArt, paneAiArt, index == 3);
        }

        static void SetTabState(Button btn, VisualElement pane, bool active)
        {
            btn.EnableInClassList("studio-tab-btn--active", active);
            pane.EnableInClassList("studio-hidden", !active);
        }

        void SetActiveTheme(UITheme theme)
        {
            activeTheme = theme;
            UIThemeContext.Active = theme;
            string guid = theme != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(theme)) : string.Empty;
            EditorPrefs.SetString(PrefThemeGuidKey, guid);
            UpdateHeaderLabel();
        }

        void UpdateHeaderLabel()
        {
            if (activeThemeLabel != null)
                activeThemeLabel.text = activeTheme != null ? $"Theme: {activeTheme.name}" : "Theme: None";
        }

        void SetStatus(string message)
        {
            if (statusBar != null) statusBar.text = message;
        }

        static UITheme LoadSavedOrDefaultTheme()
        {
            string guid = EditorPrefs.GetString(PrefThemeGuidKey, string.Empty);
            if (!string.IsNullOrEmpty(guid))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var saved = AssetDatabase.LoadAssetAtPath<UITheme>(path);
                if (saved != null) return saved;
            }
            return AssetDatabase.LoadAssetAtPath<UITheme>(UIThemeBootstrapper.DefaultThemeAssetPath);
        }
    }
}
