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

        static readonly Regex CodeFenceRegex = new(
            @"^```[a-zA-Z0-9_-]*\s*\r?\n?(.*?)\r?\n?```$",
            RegexOptions.Singleline | RegexOptions.Compiled);

        static readonly Regex LeadingPreambleRegex = new(
            @"^(?:(?:final|enhanced|image|output)\s+)?prompt\s*:\s*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        static readonly Regex WhitespaceCollapseRegex = new(
            @"\s+",
            RegexOptions.Compiled);

        public static string BuildEnhancementSystemPrompt(UIAssetPreset preset, UITheme theme, bool injectThemePalette)
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are a senior mobile game UI art director acting as the Prompt Harness for Unity Art Studio.");
            sb.AppendLine("Transform the user's request (Vietnamese or English) into a concise, production-ready English image generation prompt (60-110 words).");
            sb.AppendLine("Art style: polished 2D casual cartoon mobile game UI, crisp outlines, vibrant cel-shaded glossy vector feel, readable at mobile scale.");

            switch (preset)
            {
                case UIAssetPreset.Button9Slice:
                    sb.AppendLine("Asset type: horizontal rounded UI button background suitable for Unity 9-slice (target 512x192).");
                    sb.AppendLine("Constraints: strictly front-facing flat orthographic (no 3D perspective tilt), centered horizontally and vertically, symmetrical rounded corners, even border bevel, flat stretchable center band, NO text or letters or icons inside, transparent background (PNG with alpha channel), no background, no backdrop, no outer drop shadow, strictly NO pink/magenta/green/coloured background.");
                    break;
                case UIAssetPreset.PanelFrame9Slice:
                    sb.AppendLine("Asset type: square/rectangular popup panel frame suitable for Unity 9-slice (target 512x512).");
                    sb.AppendLine("Constraints: strictly front-facing flat orthographic (no perspective tilt), clean open flat interior for UI text, uniform decorative border on all four sides with ornaments confined to corners only, centered with small even margin, NO text or buttons inside, transparent background (PNG with alpha channel), no background, no backdrop, no outer glow or drop shadow, strictly NO pink/magenta/green/coloured background.");
                    break;
                case UIAssetPreset.IconBadge:
                    sb.AppendLine("Asset type: centered game UI icon / badge (1:1 aspect ratio, target 256x256).");
                    sb.AppendLine("Constraints: bold silhouette readable at 48dp mobile scale, centered with ~15% even padding on all sides, NO text or numbers or frame, transparent background (PNG with alpha channel), no background, no backdrop, no cast shadow, strictly NO pink/magenta/green/coloured background.");
                    break;
                case UIAssetPreset.HeroBanner:
                    sb.AppendLine("Asset type: wide promotional game UI banner (16:9 landscape, full-bleed).");
                    sb.AppendLine("Constraints: focal illustration balanced to one side leaving clean negative space for overlay UI text, rich casual game art, NO baked-in text, NO logos, NO UI buttons.");
                    break;
                default:
                    sb.AppendLine("Constraints: clean isolated game UI asset, centered composition with even margin, NO baked-in text, transparent background (PNG with alpha channel), no background, no backdrop, no outer drop shadow, strictly NO pink/magenta/green/coloured background.");
                    break;
            }

            if (injectThemePalette && theme != null)
            {
                sb.Append("Project UITheme palette hints (weave these hex colors naturally into material/shading descriptions; do NOT echo raw token labels like 'Primary='): ");
                AppendColorHint(sb, theme, UIColorToken.Primary, "Primary");
                AppendColorHint(sb, theme, UIColorToken.Secondary, "Secondary");
                AppendColorHint(sb, theme, UIColorToken.Accent, "Accent");
                AppendColorHint(sb, theme, UIColorToken.Surface, "Surface");
                sb.AppendLine();
            }

            sb.AppendLine("Output ONLY the final English image generation prompt as a single clean paragraph (60-110 words). Do not include markdown fences, quotes, labels, bullet lists, explanations, or preambles.");
            return sb.ToString();
        }

        /// <summary>
        /// Strips accidental markdown code fences, "Prompt:" preambles, surrounding quotes,
        /// and extra line breaks from Prompt Harness stdout so it is safe for downstream image generation.
        /// </summary>
        public static string SanitizeEnhancedPrompt(string rawOutput)
        {
            if (string.IsNullOrWhiteSpace(rawOutput))
                return string.Empty;

            string text = rawOutput.Trim();

            var fenceMatch = CodeFenceRegex.Match(text);
            if (fenceMatch.Success)
                text = fenceMatch.Groups[1].Value.Trim();

            text = LeadingPreambleRegex.Replace(text, string.Empty).Trim();
            text = WhitespaceCollapseRegex.Replace(text, " ").Trim();

            if (text.Length >= 2)
            {
                char first = text[0];
                char last = text[text.Length - 1];
                bool wrapped = (first == '"' && last == '"')
                    || (first == '\'' && last == '\'')
                    || (first == '\u201C' && last == '\u201D');
                if (wrapped)
                    text = text.Substring(1, text.Length - 2).Trim();
            }

            return text;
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
