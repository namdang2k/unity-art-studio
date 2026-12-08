using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ArtStudio.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtStudio.Editor.Harness
{
    /// <summary>
    /// Tab 4 (AI Art) inside Unity Art Studio: pluggable Prompt Harness (default Claude CLI)
    /// + Image Gen Harness (default Antigravity CLI) with 2-step & 1-click pipelines,
    /// live Sprite preview, and 1-click bind to selected Image or UITheme token.
    /// </summary>
    public sealed class UIAiArtTab
    {
        const string PrefPromptHarness = "ArtStudio.AiArt.PromptHarness";
        const string PrefImageHarness = "ArtStudio.AiArt.ImageHarness";
        const string PrefPromptExe = "ArtStudio.AiArt.PromptExeOverride";
        const string PrefImageExe = "ArtStudio.AiArt.ImageExeOverride";
        const string PrefPromptModel = "ArtStudio.AiArt.PromptModel";
        const string PrefImageModel = "ArtStudio.AiArt.ImageModel";
        const string PrefAutoApprove = "ArtStudio.AiArt.AutoApprove";
        const string PrefOutputFolder = "ArtStudio.AiArt.OutputFolder";
        const string PrefCustomArgs = "ArtStudio.AiArt.CustomArgs";
        const string PrefAutoPostProcess = "ArtStudio.AiArt.AutoPostProcess";
        const string PrefLightweightMode = "ArtStudio.AiArt.LightweightMode";

        readonly VisualElement root;
        readonly Func<UITheme> getTheme;
        readonly Action<string> setStatus;

        EnumField promptHarnessField;
        EnumField imageHarnessField;
        VisualElement promptStatusDot;
        VisualElement imageStatusDot;
        Label promptPathLabel;
        Label imagePathLabel;

        TextField promptExeField;
        TextField imageExeField;
        TextField promptModelField;
        TextField imageModelField;
        TextField customArgsField;
        IntegerField timeoutField;
        Toggle autoApproveToggle;
        Toggle lightweightModeToggle;

        EnumField presetField;
        TextField outputNameField;
        TextField outputFolderField;
        Toggle injectThemeToggle;
        Toggle autoPostProcessToggle;
        TextField userPromptField;
        TextField enhancedPromptField;

        Button enhanceBtn;
        Button generateBtn;
        Button oneClickBtn;
        Button cancelBtn;

        VisualElement previewImageElement;
        Label previewMetaLabel;
        EnumField themeTokenField;
        Button assignSelectedBtn;
        Button bindThemeBtn;
        Button pingAssetBtn;

        Label logLabel;
        readonly StringBuilder logBuffer = new();

        Sprite lastGeneratedSprite;
        string lastGeneratedAssetPath;
        CancellationTokenSource activeCts;
        bool isRunning;

        public UIAiArtTab(VisualElement container, Func<UITheme> getTheme, Action<string> setStatus)
        {
            root = container;
            this.getTheme = getTheme;
            this.setStatus = setStatus;
            BuildUI();
            RefreshAvailabilityIndicators();
        }

        public void CancelActiveRun()
        {
            if (activeCts != null && !activeCts.IsCancellationRequested)
                activeCts.Cancel();
        }

        void BuildUI()
        {
            // Card 1: Harness Configuration
            var harnessCard = new VisualElement();
            harnessCard.AddToClassList("studio-card");
            var hTitle = new Label("Agent Harness Configuration");
            hTitle.AddToClassList("studio-section-title");
            harnessCard.Add(hTitle);

            var savedPrompt = (HarnessProvider)EditorPrefs.GetInt(PrefPromptHarness, (int)HarnessProvider.ClaudeCli);
            var savedImage = (HarnessProvider)EditorPrefs.GetInt(PrefImageHarness, (int)HarnessProvider.AntigravityCli);

            var promptRow = new VisualElement();
            promptRow.AddToClassList("studio-row");
            promptHarnessField = new EnumField("Prompt Harness", savedPrompt);
            promptHarnessField.style.flexGrow = 1;
            promptHarnessField.RegisterValueChangedCallback(evt =>
            {
                EditorPrefs.SetInt(PrefPromptHarness, (int)(HarnessProvider)evt.newValue);
                RefreshAvailabilityIndicators();
            });
            promptStatusDot = new VisualElement();
            promptStatusDot.AddToClassList("studio-dot");
            promptRow.Add(promptHarnessField);
            promptRow.Add(promptStatusDot);
            harnessCard.Add(promptRow);

            promptPathLabel = new Label();
            promptPathLabel.AddToClassList("studio-subtitle");
            harnessCard.Add(promptPathLabel);

            var imageRow = new VisualElement();
            imageRow.AddToClassList("studio-row");
            imageHarnessField = new EnumField("Image Gen Harness", savedImage);
            imageHarnessField.style.flexGrow = 1;
            imageHarnessField.RegisterValueChangedCallback(evt =>
            {
                EditorPrefs.SetInt(PrefImageHarness, (int)(HarnessProvider)evt.newValue);
                RefreshAvailabilityIndicators();
            });
            imageStatusDot = new VisualElement();
            imageStatusDot.AddToClassList("studio-dot");
            imageRow.Add(imageHarnessField);
            imageRow.Add(imageStatusDot);
            harnessCard.Add(imageRow);

            imagePathLabel = new Label();
            imagePathLabel.AddToClassList("studio-subtitle");
            harnessCard.Add(imagePathLabel);

            var advFoldout = new Foldout { text = "Advanced Harness Settings", value = false };
            promptExeField = new TextField("Prompt CLI Override") { value = EditorPrefs.GetString(PrefPromptExe, string.Empty) };
            promptExeField.RegisterValueChangedCallback(e => { EditorPrefs.SetString(PrefPromptExe, e.newValue); RefreshAvailabilityIndicators(); });
            imageExeField = new TextField("Image CLI Override") { value = EditorPrefs.GetString(PrefImageExe, string.Empty) };
            imageExeField.RegisterValueChangedCallback(e => { EditorPrefs.SetString(PrefImageExe, e.newValue); RefreshAvailabilityIndicators(); });
            promptModelField = new TextField("Prompt Model Override") { value = EditorPrefs.GetString(PrefPromptModel, string.Empty) };
            promptModelField.RegisterValueChangedCallback(e => EditorPrefs.SetString(PrefPromptModel, e.newValue));
            imageModelField = new TextField("Image Model Override") { value = EditorPrefs.GetString(PrefImageModel, string.Empty) };
            imageModelField.RegisterValueChangedCallback(e => EditorPrefs.SetString(PrefImageModel, e.newValue));
            customArgsField = new TextField("Custom Args ({prompt}, {output})") { value = EditorPrefs.GetString(PrefCustomArgs, "{prompt} --out {output}") };
            customArgsField.RegisterValueChangedCallback(e => EditorPrefs.SetString(PrefCustomArgs, e.newValue));
            timeoutField = new IntegerField("Timeout (seconds)") { value = 180 };
            autoApproveToggle = new Toggle("Auto-approve CLI tool permissions (--dangerously-skip-permissions)") { value = EditorPrefs.GetBool(PrefAutoApprove, true) };
            autoApproveToggle.RegisterValueChangedCallback(e => EditorPrefs.SetBool(PrefAutoApprove, e.newValue));
            lightweightModeToggle = new Toggle("Lightweight / Low-Usage Mode (skip project skills, low effort)") { value = EditorPrefs.GetBool(PrefLightweightMode, true) };
            lightweightModeToggle.RegisterValueChangedCallback(e => EditorPrefs.SetBool(PrefLightweightMode, e.newValue));

            advFoldout.Add(promptExeField);
            advFoldout.Add(imageExeField);
            advFoldout.Add(promptModelField);
            advFoldout.Add(imageModelField);
            advFoldout.Add(customArgsField);
            advFoldout.Add(timeoutField);
            advFoldout.Add(autoApproveToggle);
            advFoldout.Add(lightweightModeToggle);

            var skillRow = new VisualElement();
            skillRow.AddToClassList("studio-row");
            var installGlobalBtn = new Button(() =>
            {
                UISkillInstaller.InstallGlobal(out var msg);
                setStatus(msg.Replace("\n", " "));
            }) { text = "Install Bundled Skills (Global)" };
            installGlobalBtn.AddToClassList("studio-btn");
            var installProjBtn = new Button(() =>
            {
                UISkillInstaller.InstallToCurrentProject(out var msg);
                setStatus(msg);
            }) { text = "Install Skills (This Project)" };
            installProjBtn.AddToClassList("studio-btn");
            skillRow.Add(installGlobalBtn);
            skillRow.Add(installProjBtn);
            advFoldout.Add(skillRow);

            harnessCard.Add(advFoldout);
            root.Add(harnessCard);

            // Card 2: Prompt & Asset Settings
            var promptCard = new VisualElement();
            promptCard.AddToClassList("studio-card");
            var pTitle = new Label("Prompt & Asset Pipeline");
            pTitle.AddToClassList("studio-section-title");
            promptCard.Add(pTitle);

            presetField = new EnumField("Asset Preset", UIAssetPreset.Button9Slice);
            promptCard.Add(presetField);

            outputNameField = new TextField("Output File Name") { value = "ui_generated_button" };
            promptCard.Add(outputNameField);

            outputFolderField = new TextField("Output Folder") { value = EditorPrefs.GetString(PrefOutputFolder, UIGeneratedAssetImporter.DefaultOutputFolder) };
            outputFolderField.RegisterValueChangedCallback(e => EditorPrefs.SetString(PrefOutputFolder, e.newValue));
            promptCard.Add(outputFolderField);

            injectThemeToggle = new Toggle("Inject Active UITheme Style & Colors") { value = true };
            promptCard.Add(injectThemeToggle);

            autoPostProcessToggle = new Toggle("Auto Post-Process: Remove BG + Trim + 9-Slice (Python)") { value = EditorPrefs.GetBool(PrefAutoPostProcess, true) };
            autoPostProcessToggle.RegisterValueChangedCallback(e => EditorPrefs.SetBool(PrefAutoPostProcess, e.newValue));
            promptCard.Add(autoPostProcessToggle);

            promptCard.Add(new Label("Prompt (Vietnamese or English)"));
            userPromptField = new TextField { multiline = true, value = "" };
            userPromptField.AddToClassList("studio-prompt-input");
            promptCard.Add(userPromptField);

            var actionRow = new VisualElement();
            actionRow.AddToClassList("studio-row");

            enhanceBtn = new Button(() => _ = RunEnhanceOnlyAsync()) { text = "1. Enhance Prompt" };
            enhanceBtn.AddToClassList("studio-btn");
            actionRow.Add(enhanceBtn);

            generateBtn = new Button(() => _ = RunGenerateOnlyAsync()) { text = "2. Generate Image" };
            generateBtn.AddToClassList("studio-btn");
            actionRow.Add(generateBtn);

            oneClickBtn = new Button(() => _ = RunOneClickPipelineAsync()) { text = "Enhance & Generate (1-Click)" };
            oneClickBtn.AddToClassList("studio-btn");
            oneClickBtn.AddToClassList("studio-btn--primary");
            actionRow.Add(oneClickBtn);

            var nativeChromeBtn = new Button(RunNativeChromeRender) { text = "Render Native RGBA (0 BG)" };
            nativeChromeBtn.AddToClassList("studio-btn");
            actionRow.Add(nativeChromeBtn);

            cancelBtn = new Button(CancelActiveRun) { text = "Cancel" };
            cancelBtn.AddToClassList("studio-btn");
            cancelBtn.AddToClassList("studio-btn--danger");
            cancelBtn.SetEnabled(false);
            actionRow.Add(cancelBtn);

            promptCard.Add(actionRow);

            promptCard.Add(new Label("Enhanced Prompt (Editable before Generate)"));
            enhancedPromptField = new TextField { multiline = true, value = "" };
            enhancedPromptField.AddToClassList("studio-prompt-input");
            promptCard.Add(enhancedPromptField);

            root.Add(promptCard);

            // Card 3: Preview & Quick Apply
            var previewCard = new VisualElement();
            previewCard.AddToClassList("studio-card");
            var prTitle = new Label("Generated Sprite Preview & Quick Apply");
            prTitle.AddToClassList("studio-section-title");
            previewCard.Add(prTitle);

            var previewBox = new VisualElement();
            previewBox.AddToClassList("studio-preview-box");
            previewImageElement = new VisualElement();
            previewImageElement.AddToClassList("studio-preview-image");
            previewBox.Add(previewImageElement);
            previewMetaLabel = new Label("No image generated yet.");
            previewMetaLabel.AddToClassList("studio-subtitle");
            previewBox.Add(previewMetaLabel);
            previewCard.Add(previewBox);

            var applyRow = new VisualElement();
            applyRow.AddToClassList("studio-row");

            assignSelectedBtn = new Button(() =>
            {
                bool sliced = IsSlicedPreset();
                bool ok = UIGeneratedAssetImporter.AssignToSelectedImage(lastGeneratedSprite, sliced);
                setStatus(ok
                    ? $"Assigned '{lastGeneratedSprite.name}' to '{Selection.activeGameObject.name}'."
                    : "Select a GameObject with a uGUI Image component first.");
            }) { text = "Assign to Selected Image" };
            assignSelectedBtn.AddToClassList("studio-btn");
            assignSelectedBtn.SetEnabled(false);
            applyRow.Add(assignSelectedBtn);

            pingAssetBtn = new Button(() =>
            {
                if (lastGeneratedSprite != null) EditorGUIUtility.PingObject(lastGeneratedSprite);
            }) { text = "Ping Asset" };
            pingAssetBtn.AddToClassList("studio-btn");
            pingAssetBtn.SetEnabled(false);
            applyRow.Add(pingAssetBtn);
            previewCard.Add(applyRow);

            var themeBindRow = new VisualElement();
            themeBindRow.AddToClassList("studio-row");
            themeTokenField = new EnumField("Theme Token", UISpriteToken.BtnOrange);
            themeTokenField.style.flexGrow = 1;
            bindThemeBtn = new Button(() =>
            {
                var theme = getTheme();
                var token = (UISpriteToken)themeTokenField.value;
                int updated = UIGeneratedAssetImporter.BindToThemeAndApply(theme, token, lastGeneratedSprite, IsSlicedPreset());
                setStatus(theme == null
                    ? "Assign a UITheme in the Theme tab first."
                    : $"Bound '{lastGeneratedSprite.name}' to {token} and updated {updated} element(s).");
            }) { text = "Bind to UITheme & Apply" };
            bindThemeBtn.AddToClassList("studio-btn");
            bindThemeBtn.AddToClassList("studio-btn--primary");
            bindThemeBtn.SetEnabled(false);
            themeBindRow.Add(themeTokenField);
            themeBindRow.Add(bindThemeBtn);
            previewCard.Add(themeBindRow);

            root.Add(previewCard);

            // Card 4: Live Log
            var logFoldout = new Foldout { text = "Live Harness Log", value = false };
            var logScroll = new ScrollView();
            logScroll.AddToClassList("studio-log-box");
            logLabel = new Label("Idle.");
            logLabel.style.whiteSpace = WhiteSpace.Normal;
            logScroll.Add(logLabel);
            logFoldout.Add(logScroll);
            root.Add(logFoldout);
        }

        void RefreshAvailabilityIndicators()
        {
            var pHarness = UIHarnessRegistry.Get((HarnessProvider)promptHarnessField.value);
            bool pOk = pHarness.IsAvailable(promptExeField.value, out var pPath);
            promptStatusDot.EnableInClassList("studio-dot--ok", pOk);
            promptStatusDot.EnableInClassList("studio-dot--err", !pOk);
            promptPathLabel.text = pOk ? $"Ready: {pPath}" : $"Not found: {pHarness.DisplayName}";

            var iHarness = UIHarnessRegistry.Get((HarnessProvider)imageHarnessField.value);
            bool iOk = iHarness.IsAvailable(imageExeField.value, out var iPath);
            imageStatusDot.EnableInClassList("studio-dot--ok", iOk);
            imageStatusDot.EnableInClassList("studio-dot--err", !iOk);
            imagePathLabel.text = iOk ? $"Ready: {iPath}" : $"Not found: {iHarness.DisplayName}";
        }

        void RunNativeChromeRender()
        {
            if (isRunning) return;
            var preset = (UIAssetPreset)presetField.value;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (UIGeneratedAssetImporter.TryRenderNativeChrome(preset, getTheme(), outputFolderField.value, outputNameField.value, AppendLog, out var sprite, out var assetPath))
            {
                lastGeneratedSprite = sprite;
                lastGeneratedAssetPath = assetPath;
                UpdatePreview(sprite, assetPath, sw.Elapsed.TotalSeconds);
                setStatus($"Rendered 0-BG native RGBA '{sprite.name}' ({assetPath}) in {sw.Elapsed.TotalSeconds:0.2}s.");
            }
            else
            {
                setStatus("Native RGBA render failed. Check Live Harness Log (requires Python 3 + Pillow).");
            }
        }

        async Task RunEnhanceOnlyAsync()
        {
            if (isRunning) return;
            if (string.IsNullOrWhiteSpace(userPromptField.value))
            {
                setStatus("Enter a prompt first.");
                return;
            }

            BeginRun("Enhancing prompt...");
            try
            {
                var enhanced = await ExecuteEnhanceStepAsync(activeCts.Token);
                if (!string.IsNullOrWhiteSpace(enhanced))
                {
                    enhancedPromptField.value = enhanced;
                    setStatus("Prompt enhanced. Review/edit and click '2. Generate Image'.");
                }
            }
            finally
            {
                EndRun();
            }
        }

        async Task RunGenerateOnlyAsync()
        {
            if (isRunning) return;
            string promptToUse = !string.IsNullOrWhiteSpace(enhancedPromptField.value)
                ? enhancedPromptField.value
                : userPromptField.value;

            if (string.IsNullOrWhiteSpace(promptToUse))
            {
                setStatus("Enter a prompt or run '1. Enhance Prompt' first.");
                return;
            }

            BeginRun("Generating image...");
            try
            {
                await ExecuteGenerateStepAsync(promptToUse, activeCts.Token);
            }
            finally
            {
                EndRun();
            }
        }

        async Task RunOneClickPipelineAsync()
        {
            if (isRunning) return;
            if (string.IsNullOrWhiteSpace(userPromptField.value))
            {
                setStatus("Enter a prompt first.");
                return;
            }

            BeginRun("Step 1/2: Enhancing prompt...");
            try
            {
                var enhanced = await ExecuteEnhanceStepAsync(activeCts.Token);
                if (string.IsNullOrWhiteSpace(enhanced) || activeCts.IsCancellationRequested)
                    return;

                enhancedPromptField.value = enhanced;
                setStatus("Step 2/2: Generating image...");
                await ExecuteGenerateStepAsync(enhanced, activeCts.Token);
            }
            finally
            {
                EndRun();
            }
        }

        async Task<string> ExecuteEnhanceStepAsync(CancellationToken ct)
        {
            var provider = (HarnessProvider)promptHarnessField.value;
            var harness = UIHarnessRegistry.Get(provider);
            var preset = (UIAssetPreset)presetField.value;
            string sysPrompt = UIPromptTemplates.BuildEnhancementSystemPrompt(preset, getTheme(), injectThemeToggle.value);
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

            var req = new HarnessRunRequest
            {
                Prompt = userPromptField.value.Trim(),
                SystemInstruction = sysPrompt,
                WorkingDirectory = projectRoot,
                TimeoutSeconds = Mathf.Max(30, timeoutField.value),
                ModelOverride = promptModelField.value,
                AutoApproveTools = false,
                LightweightMode = lightweightModeToggle.value,
                ExecutableOverride = promptExeField.value,
                CustomArgsTemplate = customArgsField.value,
            };

            AppendLog($"=== Prompt Harness: {harness.DisplayName} ===");
            var result = await Task.Run(() => harness.RunAsync(req, AppendLogThreadSafe, ct), ct);

            if (!result.Success)
            {
                setStatus($"Prompt Harness failed: {result.ErrorMessage}");
                AppendLog($"[ERROR] {result.ErrorMessage}");
                return null;
            }

            AppendLog($"Prompt enhanced in {result.ElapsedSeconds:0.1}s.");
            return UIPromptTemplates.SanitizeEnhancedPrompt(result.Stdout);
        }

        async Task ExecuteGenerateStepAsync(string finalPrompt, CancellationToken ct)
        {
            var provider = (HarnessProvider)imageHarnessField.value;
            var harness = UIHarnessRegistry.Get(provider);
            var preset = (UIAssetPreset)presetField.value;
            string targetFullPath = UIGeneratedAssetImporter.BuildAbsoluteTargetPath(outputFolderField.value, outputNameField.value);
            Directory.CreateDirectory(Path.GetDirectoryName(targetFullPath));

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string instruction = UIPromptTemplates.BuildImageGenInstruction(finalPrompt, targetFullPath, preset);

            var req = new HarnessRunRequest
            {
                Prompt = instruction,
                WorkingDirectory = projectRoot,
                TargetOutputPath = targetFullPath,
                TimeoutSeconds = Mathf.Max(60, timeoutField.value),
                ModelOverride = imageModelField.value,
                AutoApproveTools = autoApproveToggle.value,
                LightweightMode = lightweightModeToggle.value,
                ExecutableOverride = imageExeField.value,
                CustomArgsTemplate = customArgsField.value,
            };

            AppendLog($"=== Image Harness: {harness.DisplayName} ===");
            var result = await Task.Run(() => harness.RunAsync(req, AppendLogThreadSafe, ct), ct);

            if (!result.Success)
            {
                setStatus($"Image Harness failed: {result.ErrorMessage}");
                AppendLog($"[ERROR] {result.ErrorMessage}");
                return;
            }

            string resolvedPath = result.ResolvedImagePath;
            if (string.IsNullOrEmpty(resolvedPath) || !File.Exists(resolvedPath))
            {
                setStatus("Image Harness finished, but no output PNG file was found. Check Live Harness Log.");
                AppendLog("[WARN] Could not locate generated image file from target path or stdout.");
                return;
            }

            var sprite = UIGeneratedAssetImporter.ImportAsSprite(
                resolvedPath,
                outputFolderField.value,
                outputNameField.value,
                preset,
                out var assetPath,
                autoPostProcessToggle.value,
                AppendLog);
            if (sprite == null)
            {
                setStatus($"Failed to import Sprite from '{resolvedPath}'.");
                return;
            }

            lastGeneratedSprite = sprite;
            lastGeneratedAssetPath = assetPath;
            UpdatePreview(sprite, assetPath, result.ElapsedSeconds);
            setStatus($"Generated & imported '{sprite.name}' ({assetPath}) in {result.ElapsedSeconds:0.1}s.");
        }

        void UpdatePreview(Sprite sprite, string assetPath, double elapsedSeconds)
        {
            previewImageElement.style.backgroundImage = new StyleBackground(sprite);
            previewImageElement.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            previewMetaLabel.text = $"{sprite.name} ({sprite.texture.width}x{sprite.texture.height}px) • {assetPath} • {elapsedSeconds:0.1}s";

            assignSelectedBtn.SetEnabled(true);
            bindThemeBtn.SetEnabled(true);
            pingAssetBtn.SetEnabled(true);
        }

        bool IsSlicedPreset()
        {
            var p = (UIAssetPreset)presetField.value;
            return p == UIAssetPreset.Button9Slice || p == UIAssetPreset.PanelFrame9Slice;
        }

        void BeginRun(string status)
        {
            isRunning = true;
            activeCts = new CancellationTokenSource();
            logBuffer.Clear();
            logLabel.text = string.Empty;
            SetButtonsEnabled(false);
            cancelBtn.SetEnabled(true);
            setStatus(status);
        }

        void EndRun()
        {
            isRunning = false;
            activeCts?.Dispose();
            activeCts = null;
            SetButtonsEnabled(true);
            cancelBtn.SetEnabled(false);
        }

        void SetButtonsEnabled(bool enabled)
        {
            enhanceBtn.SetEnabled(enabled);
            generateBtn.SetEnabled(enabled);
            oneClickBtn.SetEnabled(enabled);
        }

        void AppendLogThreadSafe(string line)
        {
            EditorApplication.delayCall += () => AppendLog(line);
        }

        void AppendLog(string line)
        {
            logBuffer.AppendLine(line);
            if (logBuffer.Length > 12000)
                logBuffer.Remove(0, logBuffer.Length - 10000);
            logLabel.text = logBuffer.ToString();
        }
    }
}
