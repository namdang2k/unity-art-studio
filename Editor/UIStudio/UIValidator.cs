using System;
using System.Collections.Generic;
using ArtStudio.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArtStudio.Editor
{
    public enum UIIssueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2,
    }

    public sealed class UIValidationIssue
    {
        public string RuleId;
        public UIIssueSeverity Severity;
        public string Message;
        public GameObject Target;
        public bool CanAutoFix => AutoFix != null;
        public Action AutoFix;
    }

    /// <summary>
    /// Mobile UX & uGUI hygiene validator (48dp touch targets, UILayerTag, UISafeArea,
    /// contrast >= 4.5:1, raycast hygiene, missing assets/references).
    /// </summary>
    public static class UIValidator
    {
        public static List<UIValidationIssue> ValidateHierarchy(GameObject root, UITheme theme = null)
        {
            var issues = new List<UIValidationIssue>();
            if (root == null) return issues;

            float minTouch = theme != null ? theme.minTouchTargetPx : 96f;

            CheckCanvasLayerTags(root, issues);
            CheckSafeAreaOnShells(root, issues);
            CheckTouchTargets(root, minTouch, issues);
            CheckImages(root, issues);
            CheckTexts(root, theme, issues);
            CheckMissingPanelRefs(root, issues);

            return issues;
        }

        static void CheckCanvasLayerTags(GameObject root, List<UIValidationIssue> issues)
        {
            var canvases = root.GetComponentsInChildren<Canvas>(true);
            foreach (var canvas in canvases)
            {
                if (!canvas.isRootCanvas) continue;
                foreach (Transform child in canvas.transform)
                {
                    if (child.GetComponent<UILayerTag>() != null) continue;
                    var target = child.gameObject;
                    issues.Add(new UIValidationIssue
                    {
                        RuleId = "LayerTagRule",
                        Severity = UIIssueSeverity.Warning,
                        Message = $"'{target.name}' is a direct Canvas child without UILayerTag.",
                        Target = target,
                        AutoFix = () =>
                        {
                            Undo.AddComponent<UILayerTag>(target).Layer = UILayerOrder.Shell;
                            EditorUtility.SetDirty(target);
                        }
                    });
                }
            }
        }

        static void CheckSafeAreaOnShells(GameObject root, List<UIValidationIssue> issues)
        {
            var tags = root.GetComponentsInChildren<UILayerTag>(true);
            foreach (var tag in tags)
            {
                if (tag.Layer != UILayerOrder.Shell) continue;
                if (tag.GetComponentInChildren<UISafeArea>(true) != null) continue;
                var target = tag.gameObject;
                issues.Add(new UIValidationIssue
                {
                    RuleId = "SafeAreaRule",
                    Severity = UIIssueSeverity.Warning,
                    Message = $"Shell screen '{target.name}' has no UISafeArea component inside its hierarchy.",
                    Target = target,
                });
            }
        }

        static void CheckTouchTargets(GameObject root, float minTouch, List<UIValidationIssue> issues)
        {
            var selectables = root.GetComponentsInChildren<Selectable>(true);
            foreach (var sel in selectables)
            {
                if (!sel.interactable) continue;
                if (sel is not Button && sel is not Toggle) continue;
                var rt = sel.transform as RectTransform;
                if (rt == null) continue;

                Vector2 size = rt.rect.size;
                if (size.x <= 0.01f && Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x)) size.x = rt.sizeDelta.x;
                if (size.y <= 0.01f && Mathf.Approximately(rt.anchorMin.y, rt.anchorMax.y)) size.y = rt.sizeDelta.y;
                if (size.x <= 0.01f || size.y <= 0.01f) continue;

                if (size.x < minTouch - 0.5f || size.y < minTouch - 0.5f)
                {
                    var target = sel.gameObject;
                    issues.Add(new UIValidationIssue
                    {
                        RuleId = "TouchTargetRule",
                        Severity = UIIssueSeverity.Warning,
                        Message = $"Interactive '{target.name}' is {size.x:0}x{size.y:0}px (< {minTouch:0}px / 48dp minimum).",
                        Target = target,
                        AutoFix = () =>
                        {
                            Undo.RecordObject(rt, "Clamp Touch Target Size");
                            rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, minTouch), Mathf.Max(rt.sizeDelta.y, minTouch));
                            EditorUtility.SetDirty(rt);
                        }
                    });
                }
            }
        }

        static void CheckImages(GameObject root, List<UIValidationIssue> issues)
        {
            var images = root.GetComponentsInChildren<Image>(true);
            foreach (var img in images)
            {
                var go = img.gameObject;
                bool isBackdrop = go.GetComponent<UIDimBackdrop>() != null;
                bool isInteractive = HasInteractiveRole(go);

                if (img.sprite == null && img.color.a > 0.01f && !isBackdrop)
                {
                    issues.Add(new UIValidationIssue
                    {
                        RuleId = "MissingAssetRule",
                        Severity = UIIssueSeverity.Info,
                        Message = $"Image on '{go.name}' has no Sprite assigned.",
                        Target = go,
                    });
                }

                if (img.raycastTarget && !isInteractive && !isBackdrop)
                {
                    issues.Add(new UIValidationIssue
                    {
                        RuleId = "RaycastHygieneRule",
                        Severity = UIIssueSeverity.Info,
                        Message = $"Decorative Image on '{go.name}' has raycastTarget enabled.",
                        Target = go,
                        AutoFix = () =>
                        {
                            Undo.RecordObject(img, "Disable Decorative RaycastTarget");
                            img.raycastTarget = false;
                            EditorUtility.SetDirty(img);
                        }
                    });
                }
            }
        }

        static void CheckTexts(GameObject root, UITheme theme, List<UIValidationIssue> issues)
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            foreach (var tmp in texts)
            {
                var go = tmp.gameObject;
                if (tmp.font == null)
                {
                    issues.Add(new UIValidationIssue
                    {
                        RuleId = "MissingAssetRule",
                        Severity = UIIssueSeverity.Error,
                        Message = $"TMP_Text on '{go.name}' has no Font Asset assigned.",
                        Target = go,
                    });
                }

                if (tmp.raycastTarget && !HasInteractiveRole(go))
                {
                    issues.Add(new UIValidationIssue
                    {
                        RuleId = "RaycastHygieneRule",
                        Severity = UIIssueSeverity.Info,
                        Message = $"TMP_Text on '{go.name}' has raycastTarget enabled.",
                        Target = go,
                        AutoFix = () =>
                        {
                            Undo.RecordObject(tmp, "Disable Text RaycastTarget");
                            tmp.raycastTarget = false;
                            EditorUtility.SetDirty(tmp);
                        }
                    });
                }

                if (theme != null && go.TryGetComponent(out ThemedText _))
                {
                    var parentThemedImg = go.transform.parent != null ? go.transform.parent.GetComponentInParent<ThemedImage>() : null;
                    if (parentThemedImg != null && parentThemedImg.ColorToken != UIColorToken.None && theme.TryGetColor(parentThemedImg.ColorToken, out var bg) && bg.a >= 0.9f)
                    {
                        float ratio = UITheme.ContrastRatio(tmp.color, bg);
                        if (ratio < 4.5f)
                        {
                            issues.Add(new UIValidationIssue
                            {
                                RuleId = "ContrastRule",
                                Severity = UIIssueSeverity.Warning,
                                Message = $"Low contrast ({ratio:0.0}:1 < 4.5:1) on '{go.name}' against '{parentThemedImg.name}'.",
                                Target = go,
                            });
                        }
                    }
                }
            }
        }

        static void CheckMissingPanelRefs(GameObject root, List<UIValidationIssue> issues)
        {
            var panels = root.GetComponentsInChildren<UIKitPanel>(true);
            foreach (var panel in panels)
            {
                if (panel == null) continue;
                var so = new SerializedObject(panel);
                var prop = so.GetIterator();
                bool enterChildren = true;
                while (prop.NextVisible(enterChildren))
                {
                    enterChildren = false;
                    if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                    {
                        if (prop.name == "m_Script") continue;
                        issues.Add(new UIValidationIssue
                        {
                            RuleId = "MissingAssetRule",
                            Severity = UIIssueSeverity.Warning,
                            Message = $"Unassigned reference '{prop.displayName}' on {panel.GetType().Name} ('{panel.name}').",
                            Target = panel.gameObject,
                        });
                    }
                }
            }
        }

        static bool HasInteractiveRole(GameObject go)
        {
            if (go.GetComponent<Selectable>() != null) return true;
            if (go.GetComponent<Mask>() != null || go.GetComponent<RectMask2D>() != null) return true;
            if (go.GetComponent<ScrollRect>() != null) return true;
            if (go.GetComponent<IPointerClickHandler>() != null || go.GetComponent<IPointerDownHandler>() != null || go.GetComponent<IDragHandler>() != null) return true;
            if (go.transform.parent != null && go.transform.parent.GetComponentInChildren<UIDimBackdrop>(true) != null && go.name == "Card")
                return true;
            return false;
        }
    }
}
