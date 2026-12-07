using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ArtStudio.UI;
using UnityEngine;

namespace ArtStudio.Editor.Harness
{
    /// <summary>
    /// Builds style-aware prompts for Prompt Harnesses (e.g. Claude) and execution briefs for
    /// Image Gen Harnesses (e.g. Antigravity), plus parses saved image paths from agent stdout.
    /// </summary>
    public static class UIPromptTemplates
    {
        static readonly Regex ImagePathRegex = new(
            @"(?:[A-Za-z]:[\\/]|/)[^\r\n""'<>|`*?]+\.(?:png|jpg|jpeg|webp)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string BuildEnhancementSystemPrompt(UIAssetPreset preset, UITheme theme, bool injectThemePalette)
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are a senior mobile game UI art director writing a concise, production-ready English image generation prompt.");
            sb.AppendLine("Art style: polished 2D casual cartoon mobile game UI, crisp outlines, vibrant cel-shaded glossy vector feel, readable at mobile scale.");

            switch (preset)
            {
                case UIAssetPreset.Button9Slice:
                    sb.AppendLine("Asset type: horizontal rounded UI button background suitable for Unity 9-slice.");
                    sb.AppendLine("Constraints: centered horizontally and vertically, symmetrical rounded corners, even border bevel, NO text or letters inside, transparent background (PNG with alpha channel), no background, no backdrop, no outer drop shadow, strictly NO pink/magenta/green/coloured background.");
                    break;
                case UIAssetPreset.PanelFrame9Slice:
                    sb.AppendLine("Asset type: square/rectangular popup panel frame suitable for Unity 9-slice.");
                    sb.AppendLine("Constraints: clean open flat interior for UI text, uniform decorative border, centered with small even margin, NO text inside, transparent background (PNG with alpha channel), no background, no backdrop, no outer glow or drop shadow, strictly NO pink/magenta/green/coloured background.");
                    break;
                case UIAssetPreset.IconBadge:
                    sb.AppendLine("Asset type: centered game UI icon / badge (1:1 aspect ratio).");
                    sb.AppendLine("Constraints: bold silhouette readable at 64x64px, centered with padding, NO text, transparent background (PNG with alpha channel), no background, no backdrop, no cast shadow, strictly NO pink/magenta/green/coloured background.");
                    break;
                case UIAssetPreset.HeroBanner:
                    sb.AppendLine("Asset type: wide promotional game UI banner (16:9 landscape).");
                    sb.AppendLine("Constraints: full-bleed illustration balanced for overlay UI text, rich casual game art, NO baked-in text.");
                    break;
                default:
                    sb.AppendLine("Constraints: clean game UI asset, centered composition, NO baked-in text, transparent background (PNG with alpha channel), no background, no backdrop, strictly NO pink/magenta/green/coloured background.");
                    break;
            }

            if (injectThemePalette && theme != null)
            {
                sb.Append("Project UITheme palette hints: ");
                AppendColorHint(sb, theme, UIColorToken.Primary, "Primary");
                AppendColorHint(sb, theme, UIColorToken.Secondary, "Secondary");
                AppendColorHint(sb, theme, UIColorToken.Accent, "Accent");
                AppendColorHint(sb, theme, UIColorToken.Surface, "Surface");
                sb.AppendLine();
            }

            sb.AppendLine("Output ONLY the final English image generation prompt as a single clean paragraph. Do not include markdown, quotes, explanations, or preambles.");
            return sb.ToString();
        }

        public static string BuildImageGenInstruction(string enhancedPrompt, string absoluteTargetPngPath, UIAssetPreset preset)
        {
            string normalizedTarget = (absoluteTargetPngPath ?? string.Empty).Replace('\\', '/');
            string aspectHint = preset switch
            {
                UIAssetPreset.Button9Slice => "wide horizontal button (approx 3:1 or 16:9)",
                UIAssetPreset.HeroBanner => "16:9 landscape",
                _ => "1:1 square",
            };

            var sb = new StringBuilder();
            sb.AppendLine("Generate a single 2D game UI image using your image generation tool (e.g. image-generator).");
            sb.AppendLine($"Target aspect ratio: {aspectHint}.");
            if (preset != UIAssetPreset.HeroBanner)
                sb.AppendLine("Background rule: generate with a TRANSPARENT background (RGBA PNG with alpha channel, no background, no backdrop, NEVER use pink/magenta/green chroma-key background).");
            sb.AppendLine($"Save or copy the final PNG image directly to this exact file path: {normalizedTarget}");
            sb.AppendLine("After saving, print the exact absolute file path of the saved image on the last line of your response.");
            sb.AppendLine();
            sb.AppendLine("Image prompt:");
            sb.AppendLine(enhancedPrompt?.Trim() ?? string.Empty);
            return sb.ToString();
        }

        public static string ExtractImagePathFromOutput(string stdout, string expectedTargetPath)
        {
            if (!string.IsNullOrWhiteSpace(expectedTargetPath) && File.Exists(expectedTargetPath))
                return expectedTargetPath;

            if (string.IsNullOrWhiteSpace(stdout))
                return null;

            var matches = ImagePathRegex.Matches(stdout);
            for (int i = matches.Count - 1; i >= 0; i--)
            {
                string candidate = matches[i].Value.Trim().TrimEnd('.', ',', ')', ']');
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        static void AppendColorHint(StringBuilder sb, UITheme theme, UIColorToken token, string label)
        {
            if (theme.TryGetColor(token, out var c))
                sb.Append($"{label}=#{ColorUtility.ToHtmlStringRGB(c)} ");
        }
    }
}
