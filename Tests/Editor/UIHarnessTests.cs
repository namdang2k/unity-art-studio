using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ArtStudio.Editor.Harness;
using ArtStudio.UI;
using NUnit.Framework;
using UnityEngine;

namespace ArtStudio.Tests.Editor
{
    public class UIHarnessTests
    {
        UITheme theme;
        string tempPngPath;

        [SetUp]
        public void SetUp()
        {
            theme = ScriptableObject.CreateInstance<UITheme>();
            theme.EnsureDefaultPalette();
            tempPngPath = Path.Combine(Path.GetTempPath(), $"art_studio_test_{Guid.NewGuid():N}.png");
            File.WriteAllBytes(tempPngPath, new byte[] { 0x89, 0x50, 0x4E, 0x47 });
        }

        [TearDown]
        public void TearDown()
        {
            if (theme != null) UnityEngine.Object.DestroyImmediate(theme);
            if (!string.IsNullOrEmpty(tempPngPath) && File.Exists(tempPngPath))
                File.Delete(tempPngPath);
        }

        [Test]
        public void PromptTemplates_InjectsThemePaletteAndNineSliceConstraints()
        {
            string sys = UIPromptTemplates.BuildEnhancementSystemPrompt(UIAssetPreset.Button9Slice, theme, injectThemePalette: true);

            StringAssert.Contains("9-slice", sys);
            StringAssert.Contains("Primary=#", sys);
            StringAssert.Contains("NO text", sys);
        }

        [Test]
        public void ExtractImagePathFromOutput_PrefersExistingTargetOrParsesStdout()
        {
            // Direct expected path hit
            Assert.AreEqual(tempPngPath, UIPromptTemplates.ExtractImagePathFromOutput("irrelevant", tempPngPath));

            // Parsed from stdout when expected path does not exist
            string stdout = $"Generated image successfully.\nSaved to: {tempPngPath}\nDone.";
            Assert.AreEqual(tempPngPath, UIPromptTemplates.ExtractImagePathFromOutput(stdout, Path.Combine(Path.GetTempPath(), "missing_file.png")));
        }

        [Test]
        public void CliHarnesses_BuildExpectedArguments()
        {
            var req = new HarnessRunRequest
            {
                Prompt = "generate a golden coin",
                ModelOverride = "claude-sonnet-4-6",
                AutoApproveTools = true,
                LightweightMode = true,
            };

            string claudeArgs = ClaudeCliHarness.BuildArguments(req);
            StringAssert.Contains("-p", claudeArgs);
            StringAssert.Contains("--output-format text", claudeArgs);
            StringAssert.Contains("--disable-slash-commands", claudeArgs);
            StringAssert.Contains("--tools \"\"", claudeArgs);
            StringAssert.Contains("--model \"claude-sonnet-4-6\"", claudeArgs);
            StringAssert.Contains("--dangerously-skip-permissions", claudeArgs);

            string agyArgs = AntigravityCliHarness.BuildArguments(req);
            StringAssert.Contains("--output-format text", agyArgs);
            StringAssert.Contains("--effort low --disable-slash-commands", agyArgs);
            StringAssert.Contains("--dangerously-skip-permissions", agyArgs);
            StringAssert.Contains("-p \"generate a golden coin\"", agyArgs);
        }

        [Test]
        public void Diagnostics_DetectsQuotaExhaustedAndResetTime()
        {
            string sample = "image generation quota exceeded (ResourceExhausted, HTTP 429): Your quota will reset after 3h49m28s.";
            Assert.IsTrue(UIHarnessDiagnostics.TryDetectQuotaError(sample, "", out var msg));
            StringAssert.Contains("3h49m28s", msg);

            Assert.IsFalse(UIHarnessDiagnostics.TryDetectQuotaError("Saved to /tmp/icon.png", "", out _));
        }

        [Test]
        public void NoneHarness_PassesThroughPromptUnchanged()
        {
            var harness = UIHarnessRegistry.Get(HarnessProvider.None);
            var task = harness.RunAsync(new HarnessRunRequest { Prompt = "golden coin icon" }, null, CancellationToken.None);
            task.Wait();

            Assert.IsTrue(task.Result.Success);
            Assert.AreEqual("golden coin icon", task.Result.Stdout);
        }

        [Test]
        public void MockTwoStepPipeline_EnhancesThenGenerates()
        {
            var mockPrompt = new FakeHarness(HarnessProvider.ClaudeCli, req => new HarnessRunResult
            {
                Success = true,
                Stdout = $"Enhanced: {req.Prompt}, cartoon UI 9-slice",
            });

            var mockImage = new FakeHarness(HarnessProvider.AntigravityCli, req => new HarnessRunResult
            {
                Success = true,
                Stdout = $"Saved image to {tempPngPath}",
                ResolvedImagePath = tempPngPath,
            });

            var step1 = mockPrompt.RunAsync(new HarnessRunRequest { Prompt = "orange button" }, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsTrue(step1.Success);
            StringAssert.Contains("Enhanced: orange button", step1.Stdout);

            var step2 = mockImage.RunAsync(new HarnessRunRequest { Prompt = step1.Stdout, TargetOutputPath = tempPngPath }, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsTrue(step2.Success);
            Assert.AreEqual(tempPngPath, step2.ResolvedImagePath);
        }

        [Test]
        public void SkillInstaller_FindsAllBundledSkills()
        {
            var skillDirs = UISkillInstaller.FindBundledSkillDirectories();
            Assert.GreaterOrEqual(skillDirs.Count, 3, "Expected ui-art-sprite-gen, ui-sprite-atlas, and ui-prompt-harness bundled in Skills~/");

            bool hasArtSkill = false;
            bool hasAtlasSkill = false;
            bool hasPromptSkill = false;
            foreach (string dir in skillDirs)
            {
                string name = Path.GetFileName(dir);
                Assert.IsTrue(File.Exists(Path.Combine(dir, "SKILL.md")), $"Missing SKILL.md in {dir}");
                if (name == UISkillInstaller.SkillFolderName) hasArtSkill = true;
                if (name == UISkillInstaller.AtlasSkillFolderName) hasAtlasSkill = true;
                if (name == UISkillInstaller.PromptSkillFolderName) hasPromptSkill = true;
            }

            Assert.IsTrue(hasArtSkill, $"Bundled skill '{UISkillInstaller.SkillFolderName}' not found.");
            Assert.IsTrue(hasAtlasSkill, $"Bundled skill '{UISkillInstaller.AtlasSkillFolderName}' not found.");
            Assert.IsTrue(hasPromptSkill, $"Bundled skill '{UISkillInstaller.PromptSkillFolderName}' not found.");
        }

        [Test]
        public void PromptTemplates_SanitizeEnhancedPrompt_StripsMarkdownAndPreamble()
        {
            string raw = "```text\nEnhanced Prompt: \"A glossy orange 9-slice button.\nTransparent background.\"\n```";
            string cleaned = UIPromptTemplates.SanitizeEnhancedPrompt(raw);
            Assert.AreEqual("A glossy orange 9-slice button. Transparent background.", cleaned);

            Assert.AreEqual(string.Empty, UIPromptTemplates.SanitizeEnhancedPrompt("   \r\n  "));
        }

        sealed class FakeHarness : IAgentHarness
        {
            readonly Func<HarnessRunRequest, HarnessRunResult> handler;
            public HarnessProvider Provider { get; }
            public string DisplayName => Provider.ToString();
            public FakeHarness(HarnessProvider provider, Func<HarnessRunRequest, HarnessRunResult> handler)
            {
                Provider = provider;
                this.handler = handler;
            }
            public bool IsAvailable(string executableOverride, out string resolvedPath) { resolvedPath = "mock"; return true; }
            public Task<HarnessRunResult> RunAsync(HarnessRunRequest request, Action<string> onLogLine, CancellationToken ct)
            {
                ct.ThrowIfCancellationRequested();
                return Task.FromResult(handler(request));
            }
        }
    }
}
