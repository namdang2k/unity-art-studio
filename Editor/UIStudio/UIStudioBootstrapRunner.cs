using UnityEditor;
using UnityEngine;

namespace ArtStudio.Editor
{
    /// <summary>Menu entry point to bootstrap DefaultUITheme and sample prefabs in any project.</summary>
    public static class UIStudioBootstrapRunner
    {
        [MenuItem("Tools/Unity Art Studio/Bootstrap Theme & Sample Prefabs", priority = 20)]
        public static void BootstrapThemeAndSamples()
        {
            var theme = UIThemeBootstrapper.LoadOrCreateDefaultTheme(repopulateAssets: true);
            var popup = UIScaffolder.CreateModalPopup("SamplePopup", null, theme);
            var screen = UIScaffolder.CreateTabScreen("SampleTabScreen", null, theme);
            try
            {
                UIScaffolder.SaveAsPrefab(popup, UIScaffolder.DefaultSamplesFolder);
                UIScaffolder.SaveAsPrefab(screen, UIScaffolder.DefaultSamplesFolder);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[UnityArtStudio] Bootstrapped DefaultUITheme and SamplePopup / SampleTabScreen prefabs.");
            }
            finally
            {
                Object.DestroyImmediate(popup);
                Object.DestroyImmediate(screen);
            }
        }
    }
}
