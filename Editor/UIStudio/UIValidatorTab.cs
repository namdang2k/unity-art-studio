using System;
using System.Collections.Generic;
using ArtStudio.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtStudio.Editor
{
    /// <summary>UX Validator & Mobile Banner Preview tab inside Unity Art Studio.</summary>
    public sealed class UIValidatorTab
    {
        readonly VisualElement root;
        readonly Func<UITheme> getTheme;
        readonly Action<string> setStatus;

        VisualElement summaryRow;
        VisualElement issuesContainer;
        Toggle bannerPreviewToggle;
        List<UIValidationIssue> lastIssues = new();

        public static bool BannerPreviewEnabled { get; private set; }
        public static float BannerPreviewHeightPx { get; private set; } = 140f;

        public UIValidatorTab(VisualElement container, Func<UITheme> getTheme, Action<string> setStatus)
        {
            root = container;
            this.getTheme = getTheme;
            this.setStatus = setStatus;
            BuildUI();
        }

        void BuildUI()
        {
            var controlCard = new VisualElement();
            controlCard.AddToClassList("studio-card");
            var title = new Label("Mobile UX & uGUI Hygiene Validator");
            title.AddToClassList("studio-section-title");
            controlCard.Add(title);

            var btnRow = new VisualElement();
            btnRow.AddToClassList("studio-row");

            var scanContextBtn = new Button(ScanCurrentContext) { text = "Scan Scene / Prefab" };
            scanContextBtn.AddToClassList("studio-btn");
            scanContextBtn.AddToClassList("studio-btn--primary");
            btnRow.Add(scanContextBtn);

            var scanSelectionBtn = new Button(ScanSelection) { text = "Scan Selection" };
            scanSelectionBtn.AddToClassList("studio-btn");
            btnRow.Add(scanSelectionBtn);

            var fixAllBtn = new Button(FixAllSafe) { text = "Fix All Safe Issues" };
            fixAllBtn.AddToClassList("studio-btn");
            btnRow.Add(fixAllBtn);

            controlCard.Add(btnRow);

            bannerPreviewToggle = new Toggle("Preview Ad Banner Safe Zone in Scene View") { value = BannerPreviewEnabled };
            bannerPreviewToggle.RegisterValueChangedCallback(evt =>
            {
                BannerPreviewEnabled = evt.newValue;
                var theme = getTheme();
                BannerPreviewHeightPx = theme != null ? theme.bannerInsetPx : 140f;
                SceneView.RepaintAll();
                setStatus(BannerPreviewEnabled ? $"Banner preview ON ({BannerPreviewHeightPx:0}px bottom inset)." : "Banner preview OFF.");
            });
            controlCard.Add(bannerPreviewToggle);

            summaryRow = new VisualElement();
            summaryRow.AddToClassList("studio-row");
            controlCard.Add(summaryRow);

            root.Add(controlCard);

            var resultsCard = new VisualElement();
            resultsCard.AddToClassList("studio-card");
            var resTitle = new Label("Validation Results");
            resTitle.AddToClassList("studio-section-title");
            resultsCard.Add(resTitle);
            issuesContainer = new VisualElement();
            issuesContainer.Add(new Label("Click 'Scan Scene / Prefab' or 'Scan Selection' to run UX checks."));
            resultsCard.Add(issuesContainer);
            root.Add(resultsCard);
        }

        void ScanCurrentContext()
        {
            lastIssues.Clear();
            var theme = getTheme();

            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null && prefabStage.prefabContentsRoot != null)
            {
                lastIssues = UIValidator.ValidateHierarchy(prefabStage.prefabContentsRoot, theme);
                RenderResults($"Prefab '{prefabStage.prefabContentsRoot.name}'");
                return;
            }

            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (!c.isRootCanvas) continue;
                lastIssues.AddRange(UIValidator.ValidateHierarchy(c.gameObject, theme));
            }
            RenderResults("Active Scene Canvases");
        }

        void ScanSelection()
        {
            if (Selection.activeGameObject == null)
            {
                setStatus("Select a GameObject in the Hierarchy first.");
                return;
            }
            lastIssues = UIValidator.ValidateHierarchy(Selection.activeGameObject, getTheme());
            RenderResults($"Selection '{Selection.activeGameObject.name}'");
        }

        void FixAllSafe()
        {
            int fixedCount = 0;
            foreach (var issue in lastIssues)
            {
                if (issue.CanAutoFix)
                {
                    issue.AutoFix();
                    fixedCount++;
                }
            }
            setStatus($"Auto-fixed {fixedCount} safe issue(s). Re-scanning...");
            if (Selection.activeGameObject != null) ScanSelection();
            else ScanCurrentContext();
        }

        void RenderResults(string scopeLabel)
        {
            summaryRow.Clear();
            issuesContainer.Clear();

            int errors = 0, warns = 0, infos = 0;
            foreach (var i in lastIssues)
            {
                if (i.Severity == UIIssueSeverity.Error) errors++;
                else if (i.Severity == UIIssueSeverity.Warning) warns++;
                else infos++;
            }

            AddBadge(summaryRow, $"Errors: {errors}", errors > 0 ? "studio-badge--err" : "studio-badge--ok");
            AddBadge(summaryRow, $"Warnings: {warns}", warns > 0 ? "studio-badge--warn" : "studio-badge--ok");
            AddBadge(summaryRow, $"Info: {infos}", "studio-badge--ok");

            if (lastIssues.Count == 0)
            {
                issuesContainer.Add(new Label($"No issues found in {scopeLabel}."));
                setStatus($"Validation clean ({scopeLabel}).");
                return;
            }

            foreach (var issue in lastIssues)
            {
                var row = new VisualElement();
                row.AddToClassList("studio-issue-row");
                row.AddToClassList(issue.Severity == UIIssueSeverity.Error
                    ? "studio-issue-row--err"
                    : issue.Severity == UIIssueSeverity.Warning ? "studio-issue-row--warn" : "studio-issue-row--info");

                var msg = new Label($"[{issue.RuleId}] {issue.Message}");
                msg.AddToClassList("studio-issue-text");
                row.Add(msg);

                var actions = new VisualElement();
                actions.AddToClassList("studio-row");

                if (issue.Target != null)
                {
                    var pingBtn = new Button(() =>
                    {
                        Selection.activeGameObject = issue.Target;
                        EditorGUIUtility.PingObject(issue.Target);
                    }) { text = "Select" };
                    pingBtn.AddToClassList("studio-btn");
                    actions.Add(pingBtn);
                }

                if (issue.CanAutoFix)
                {
                    var fixBtn = new Button(() =>
                    {
                        issue.AutoFix();
                        setStatus($"Fixed [{issue.RuleId}] on '{issue.Target?.name}'.");
                        ScanCurrentContext();
                    }) { text = "Fix" };
                    fixBtn.AddToClassList("studio-btn");
                    fixBtn.AddToClassList("studio-btn--primary");
                    actions.Add(fixBtn);
                }

                row.Add(actions);
                issuesContainer.Add(row);
            }

            setStatus($"Found {lastIssues.Count} issue(s) in {scopeLabel}.");
        }

        static void AddBadge(VisualElement parent, string text, string styleClass)
        {
            var b = new Label(text);
            b.AddToClassList("studio-badge");
            b.AddToClassList(styleClass);
            parent.Add(b);
        }

        [InitializeOnLoadMethod]
        static void RegisterSceneOverlay()
        {
            SceneView.duringSceneGui += OnSceneGUI;
        }

        static void OnSceneGUI(SceneView view)
        {
            if (!BannerPreviewEnabled) return;
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            var rt = canvas.transform as RectTransform;
            if (rt == null) return;

            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float ratio = rt.rect.height > 0f ? Mathf.Clamp01(BannerPreviewHeightPx / rt.rect.height) : 0.08f;
            Vector3 topLeft = Vector3.Lerp(corners[0], corners[1], ratio);
            Vector3 topRight = Vector3.Lerp(corners[3], corners[2], ratio);

            Handles.DrawSolidRectangleWithOutline(
                new[] { corners[0], topLeft, topRight, corners[3] },
                new Color(0.95f, 0.35f, 0.25f, 0.25f),
                new Color(0.95f, 0.35f, 0.25f, 0.9f));
        }
    }
}
