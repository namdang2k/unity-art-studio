using System;
using System.IO;
using ArtStudio.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArtStudio.Editor.Harness
{
    /// <summary>
    /// Copies/imports generated images into the Unity project as Sprite (2D & UI),
    /// configures 9-slice borders for buttons/panels, and binds to selected Image or UITheme.
    /// </summary>
    public static class UIGeneratedAssetImporter
    {
        public const string DefaultOutputFolder = "Assets/Art/Generated";

        public static Sprite ImportAsSprite(string sourceImagePath, string targetAssetFolder, string desiredFileName, UIAssetPreset preset, out string finalAssetPath)
        {
            finalAssetPath = null;
            if (string.IsNullOrWhiteSpace(sourceImagePath) || !File.Exists(sourceImagePath))
                return null;

            string folder = string.IsNullOrWhiteSpace(targetAssetFolder) ? DefaultOutputFolder : targetAssetFolder.Trim().Replace('\\', '/');
            if (!folder.StartsWith("Assets", StringComparison.Ordinal))
                folder = DefaultOutputFolder;
            UIThemeBootstrapper.EnsureFolder(folder);

            string ext = Path.GetExtension(sourceImagePath);
            if (string.IsNullOrEmpty(ext)) ext = ".png";
            string safeBase = SanitizeFileName(string.IsNullOrWhiteSpace(desiredFileName) ? Path.GetFileNameWithoutExtension(sourceImagePath) : desiredFileName);
            string assetPath = $"{folder.TrimEnd('/')}/{safeBase}{ext}";
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string destFullPath = Path.GetFullPath(Path.Combine(projectRoot, assetPath));

            if (!string.Equals(Path.GetFullPath(sourceImagePath), destFullPath, StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destFullPath));
                File.Copy(sourceImagePath, destFullPath, overwrite: true);
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;

                if (preset == UIAssetPreset.Button9Slice || preset == UIAssetPreset.PanelFrame9Slice)
                {
                    importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                    float bx = Mathf.Max(16f, Mathf.Round(w * 0.18f));
                    float by = Mathf.Max(16f, Mathf.Round(h * 0.18f));
                    importer.spriteBorder = new Vector4(bx, by, bx, by);
                }

                importer.SaveAndReimport();
            }

            finalAssetPath = assetPath;
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        public static bool AssignToSelectedImage(Sprite sprite, bool sliced)
        {
            if (sprite == null || Selection.activeGameObject == null) return false;
            var img = Selection.activeGameObject.GetComponent<Image>();
            if (img == null) return false;

            Undo.RecordObject(img, "Assign Generated Sprite");
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            EditorUtility.SetDirty(img);
            return true;
        }

        public static int BindToThemeAndApply(UITheme theme, UISpriteToken token, Sprite sprite, bool sliced)
        {
            if (theme == null || token == UISpriteToken.None || sprite == null) return 0;
            Undo.RecordObject(theme, "Bind Generated Sprite to UITheme");
            theme.SetSprite(token, sprite, sliced ? Image.Type.Sliced : Image.Type.Simple);
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return UIThemeBootstrapper.ApplyThemeToCurrentContext(theme);
        }

        public static string BuildAbsoluteTargetPath(string assetFolder, string fileName)
        {
            string folder = string.IsNullOrWhiteSpace(assetFolder) ? DefaultOutputFolder : assetFolder.Trim().Replace('\\', '/');
            if (!folder.StartsWith("Assets", StringComparison.Ordinal))
                folder = DefaultOutputFolder;
            string safeBase = SanitizeFileName(string.IsNullOrWhiteSpace(fileName) ? $"ui_art_{DateTime.Now:yyyyMMdd_HHmmss}" : fileName);
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.GetFullPath(Path.Combine(projectRoot, folder, safeBase + ".png"));
        }

        static string SanitizeFileName(string raw)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = raw.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0 || char.IsWhiteSpace(chars[i]))
                    chars[i] = '_';
            }
            string cleaned = new string(chars).Trim('_');
            return string.IsNullOrEmpty(cleaned) ? "generated_ui" : cleaned;
        }
    }
}
