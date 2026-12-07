using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ArtStudio.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArtStudio.Editor.Harness
{
    /// <summary>
    /// Copies/imports generated images into the Unity project as Sprite (2D & UI),
    /// optionally runs process_ui_sprite.py for alpha background removal & 9-slice border calculation,
    /// and binds to selected Image or UITheme.
    /// </summary>
    public static class UIGeneratedAssetImporter
    {
        public const string DefaultOutputFolder = "Assets/Art/Generated";

        static readonly Regex BorderRegex = new(
            "\"spriteBorder\"\\s*:\\s*\\{[^\\}]*\"left\"\\s*:\\s*(\\d+)[^\\}]*\"bottom\"\\s*:\\s*(\\d+)[^\\}]*\"right\"\\s*:\\s*(\\d+)[^\\}]*\"top\"\\s*:\\s*(\\d+)",
            RegexOptions.Singleline | RegexOptions.Compiled);

        public static Sprite ImportAsSprite(
            string sourceImagePath,
            string targetAssetFolder,
            string desiredFileName,
            UIAssetPreset preset,
            out string finalAssetPath,
            bool autoPostProcess = false,
            Action<string> onLog = null)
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

            Directory.CreateDirectory(Path.GetDirectoryName(destFullPath));
            Vector4? computedBorder = null;

            bool ranPython = autoPostProcess
                && preset != UIAssetPreset.HeroBanner
                && TryPostProcessWithPython(sourceImagePath, destFullPath, preset, onLog, out computedBorder);

            if (!ranPython && !string.Equals(Path.GetFullPath(sourceImagePath), destFullPath, StringComparison.OrdinalIgnoreCase))
                File.Copy(sourceImagePath, destFullPath, overwrite: true);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;

                if (preset == UIAssetPreset.Button9Slice || preset == UIAssetPreset.PanelFrame9Slice)
                {
                    if (computedBorder.HasValue)
                    {
                        importer.spriteBorder = computedBorder.Value;
                    }
                    else
                    {
                        importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                        float bx = Mathf.Max(16f, Mathf.Round(w * 0.18f));
                        float by = Mathf.Max(16f, Mathf.Round(h * 0.18f));
                        importer.spriteBorder = new Vector4(bx, by, bx, by);
                    }
                }

                importer.SaveAndReimport();
            }

            finalAssetPath = assetPath;
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        public static bool TryPostProcessWithPython(
            string sourcePath,
            string destPath,
            UIAssetPreset preset,
            Action<string> onLog,
            out Vector4? spriteBorder)
        {
            spriteBorder = null;
            string scriptPath = UISkillInstaller.FindPostProcessScriptPath();
            if (string.IsNullOrEmpty(scriptPath))
                return false;

            if (!CliProcessRunner.TryResolveExecutable(null, "python", null, out string pythonExe)
                && !CliProcessRunner.TryResolveExecutable(null, "python3", null, out pythonExe))
                return false;

            string resizeArg = preset switch
            {
                UIAssetPreset.Button9Slice => "--resize 512x192",
                UIAssetPreset.PanelFrame9Slice => "--resize 512x512",
                UIAssetPreset.IconBadge => "--resize 256x256",
                _ => string.Empty,
            };
            bool want9Slice = preset == UIAssetPreset.Button9Slice || preset == UIAssetPreset.PanelFrame9Slice;

            var args = new StringBuilder();
            args.Append(CliProcessRunner.QuoteArg(scriptPath))
                .Append(" --input ").Append(CliProcessRunner.QuoteArg(sourcePath))
                .Append(" --output ").Append(CliProcessRunner.QuoteArg(destPath))
                .Append(" --remove-bg --bg-mode auto --tolerance 32 --feather 12 --defringe 1 --trim --pad 16");
            if (!string.IsNullOrEmpty(resizeArg)) args.Append(' ').Append(resizeArg);
            if (want9Slice) args.Append(" --estimate-9slice");
            args.Append(" --json-report");

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = pythonExe,
                    Arguments = args.ToString(),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                };
                using var proc = Process.Start(psi);
                if (proc == null) return false;
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                if (!proc.WaitForExit(30000) || proc.ExitCode != 0)
                {
                    onLog?.Invoke($"[PostProcess] Skipped (exit {proc.ExitCode}): {stderr}");
                    return false;
                }

                onLog?.Invoke($"[PostProcess] Cleaned alpha & resized via process_ui_sprite.py");
                var m = BorderRegex.Match(stdout ?? string.Empty);
                if (m.Success)
                {
                    spriteBorder = new Vector4(
                        float.Parse(m.Groups[1].Value),
                        float.Parse(m.Groups[2].Value),
                        float.Parse(m.Groups[3].Value),
                        float.Parse(m.Groups[4].Value));
                    onLog?.Invoke($"[PostProcess] Computed 9-slice border (L,B,R,T): {spriteBorder.Value}");
                }
                return File.Exists(destPath);
            }
            catch (Exception ex)
            {
                onLog?.Invoke($"[PostProcess] Python post-process skipped: {ex.Message}");
                return false;
            }
        }

        public static bool TryRenderNativeChrome(
            UIAssetPreset preset,
            UITheme theme,
            string targetAssetFolder,
            string desiredFileName,
            Action<string> onLog,
            out Sprite sprite,
            out string finalAssetPath)
        {
            sprite = null;
            finalAssetPath = null;

            string scriptPath = UISkillInstaller.FindRenderChromeScriptPath();
            if (string.IsNullOrEmpty(scriptPath))
            {
                onLog?.Invoke("[NativeChrome] render_ui_chrome.py not found in bundled Skills~.");
                return false;
            }

            if (!CliProcessRunner.TryResolveExecutable(null, "python", null, out string pythonExe)
                && !CliProcessRunner.TryResolveExecutable(null, "python3", null, out pythonExe))
            {
                onLog?.Invoke("[NativeChrome] Python 3 not found on PATH.");
                return false;
            }

            string kind = preset switch
            {
                UIAssetPreset.Button9Slice => "button",
                UIAssetPreset.PanelFrame9Slice => "panel",
                UIAssetPreset.IconBadge => "badge",
                _ => "button",
            };

            string folder = string.IsNullOrWhiteSpace(targetAssetFolder) ? DefaultOutputFolder : targetAssetFolder.Trim().Replace('\\', '/');
            if (!folder.StartsWith("Assets", StringComparison.Ordinal)) folder = DefaultOutputFolder;
            UIThemeBootstrapper.EnsureFolder(folder);

            string safeBase = SanitizeFileName(string.IsNullOrWhiteSpace(desiredFileName) ? $"ui_{kind}" : desiredFileName);
            string assetPath = $"{folder.TrimEnd('/')}/{safeBase}.png";
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string destFullPath = Path.GetFullPath(Path.Combine(projectRoot, assetPath));
            Directory.CreateDirectory(Path.GetDirectoryName(destFullPath));

            string fillHex = theme != null && theme.TryGetColor(UIColorToken.Primary, out var pc) ? "#" + ColorUtility.ToHtmlStringRGB(pc) : "#42BF57";
            string surfaceHex = theme != null && theme.TryGetColor(UIColorToken.Surface, out var sc) ? "#" + ColorUtility.ToHtmlStringRGB(sc) : "#FCF7ED";
            string highlightHex = theme != null && theme.TryGetColor(UIColorToken.Secondary, out var hc) && kind == "panel" ? "#" + ColorUtility.ToHtmlStringRGB(hc) : "#FFFFFF";

            var args = new StringBuilder();
            args.Append(CliProcessRunner.QuoteArg(scriptPath))
                .Append(" --kind ").Append(kind)
                .Append(" --fill ").Append(fillHex)
                .Append(" --surface ").Append(surfaceHex)
                .Append(" --highlight ").Append(highlightHex)
                .Append(" --output ").Append(CliProcessRunner.QuoteArg(destFullPath))
                .Append(" --json-report");

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = pythonExe,
                    Arguments = args.ToString(),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                };
                using var proc = Process.Start(psi);
                if (proc == null) return false;
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                if (!proc.WaitForExit(30000) || proc.ExitCode != 0)
                {
                    onLog?.Invoke($"[NativeChrome] Failed (exit {proc.ExitCode}): {stderr}");
                    return false;
                }

                Vector4? computedBorder = null;
                var m = BorderRegex.Match(stdout ?? string.Empty);
                if (m.Success)
                {
                    computedBorder = new Vector4(
                        float.Parse(m.Groups[1].Value),
                        float.Parse(m.Groups[2].Value),
                        float.Parse(m.Groups[3].Value),
                        float.Parse(m.Groups[4].Value));
                }

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    if (computedBorder.HasValue) importer.spriteBorder = computedBorder.Value;
                    importer.SaveAndReimport();
                }

                finalAssetPath = assetPath;
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                onLog?.Invoke($"[NativeChrome] Rendered 0-BG RGBA '{kind}' -> {assetPath} (border: {computedBorder})");
                return sprite != null;
            }
            catch (Exception ex)
            {
                onLog?.Invoke($"[NativeChrome] Error: {ex.Message}");
                return false;
            }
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
