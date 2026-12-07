using System.Linq;
using ArtStudio.Editor;
using ArtStudio.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArtStudio.Tests.Editor
{
    public class UIArtStudioTests
    {
        GameObject root;
        UITheme theme;

        [SetUp]
        public void SetUp()
        {
            UIThemeContext.Reset();
            root = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            theme = ScriptableObject.CreateInstance<UITheme>();
            theme.EnsureDefaultPalette();
            UIThemeContext.Active = theme;
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            if (theme != null) Object.DestroyImmediate(theme);
            UIThemeContext.Reset();
        }

        [Test]
        public void UITheme_DefaultPalette_MeetsWcagContrast()
        {
            Assert.IsTrue(theme.TryGetColor(UIColorToken.TextPrimary, out var fg));
            Assert.IsTrue(theme.TryGetColor(UIColorToken.Surface, out var bg));
            Assert.GreaterOrEqual(UITheme.ContrastRatio(fg, bg), 4.5f);
        }

        [Test]
        public void UIEase_EndpointsMatchZeroAndOne()
        {
            Assert.AreEqual(0f, UIEase.OutQuad(0f), 1e-4f);
            Assert.AreEqual(1f, UIEase.OutQuad(1f), 1e-4f);
            Assert.AreEqual(0f, UIEase.OutBack(0f), 1e-4f);
            Assert.AreEqual(1f, UIEase.OutBack(1f), 1e-4f);
            Assert.AreEqual(0f, UIEase.OutCubic(0f), 1e-4f);
            Assert.AreEqual(1f, UIEase.OutCubic(1f), 1e-4f);
        }

        [Test]
        public void ThemedImage_And_ThemedText_ApplyThemeTokens()
        {
            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(ThemedImage));
            panelGo.transform.SetParent(root.transform, false);
            var themedImg = panelGo.GetComponent<ThemedImage>();
            themedImg.Configure(UISpriteToken.None, UIColorToken.Primary);
            themedImg.ApplyTheme(theme);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ThemedText));
            labelGo.transform.SetParent(panelGo.transform, false);
            var themedTxt = labelGo.GetComponent<ThemedText>();
            themedTxt.Configure(UIFontToken.None, UIColorToken.Danger);
            themedTxt.ApplyTheme(theme);

            Assert.IsTrue(theme.TryGetColor(UIColorToken.Primary, out var pColor));
            Assert.IsTrue(theme.TryGetColor(UIColorToken.Danger, out var dColor));
            Assert.AreEqual(pColor, panelGo.GetComponent<Image>().color);
            Assert.AreEqual(dColor, labelGo.GetComponent<TextMeshProUGUI>().color);
        }

        [Test]
        public void UIKitManager_OpensAndClosesScaffoldedPopup()
        {
            var mgr = root.AddComponent<UIKitManager>();
            var popup = UIScaffolder.CreateModalPopup("TestPopup", root.transform, theme);
            popup.SetActive(false);
            var panel = popup.GetComponent<UIKitPanel>();

            mgr.Open(panel);
            Assert.IsTrue(popup.activeSelf);
            Assert.AreSame(panel, mgr.Top);

            Assert.IsTrue(mgr.CloseTop());
            Assert.IsFalse(popup.activeSelf);
            Assert.IsFalse(mgr.HasPopup);
        }

        [Test]
        public void UIScaffolder_ModalPopup_And_TabScreen_HaveRequiredComponents()
        {
            var popup = UIScaffolder.CreateModalPopup("ConfirmDialog", root.transform, theme);
            Assert.AreEqual(UILayerOrder.Popup, popup.GetComponent<UILayerTag>().Layer);
            Assert.IsNotNull(popup.GetComponent<UIPanelTransition>());
            Assert.IsNotNull(popup.GetComponentInChildren<UIDimBackdrop>(true));

            var buttons = popup.GetComponentsInChildren<Button>(true);
            Assert.GreaterOrEqual(buttons.Length, 3);
            foreach (var btn in buttons)
            {
                Assert.IsNotNull(btn.GetComponent<UIButtonFeedback>());
                var rt = (RectTransform)btn.transform;
                Assert.GreaterOrEqual(rt.sizeDelta.x, theme.minTouchTargetPx);
                Assert.GreaterOrEqual(rt.sizeDelta.y, theme.minTouchTargetPx);
            }

            var screen = UIScaffolder.CreateTabScreen("HomeScreen", root.transform, theme);
            Assert.AreEqual(UILayerOrder.Shell, screen.GetComponent<UILayerTag>().Layer);
            Assert.IsNotNull(screen.GetComponentInChildren<UISafeArea>(true));
        }

        [Test]
        public void UIValidator_DetectsAndAutoFixesViolations()
        {
            var child = new GameObject("UntaggedChild", typeof(RectTransform));
            child.transform.SetParent(root.transform, false);

            var smallBtn = new GameObject("TinyBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            smallBtn.transform.SetParent(child.transform, false);
            ((RectTransform)smallBtn.transform).sizeDelta = new Vector2(40f, 40f);

            var deco = new GameObject("DecoIcon", typeof(RectTransform), typeof(Image));
            deco.transform.SetParent(child.transform, false);
            deco.GetComponent<Image>().raycastTarget = true;

            var issues = UIValidator.ValidateHierarchy(root, theme);
            Assert.IsTrue(issues.Any(i => i.RuleId == "LayerTagRule" && i.Target == child));
            Assert.IsTrue(issues.Any(i => i.RuleId == "TouchTargetRule" && i.Target == smallBtn));
            Assert.IsTrue(issues.Any(i => i.RuleId == "RaycastHygieneRule" && i.Target == deco));

            foreach (var issue in issues.Where(i => i.CanAutoFix))
                issue.AutoFix();

            Assert.IsNotNull(child.GetComponent<UILayerTag>());
            Assert.GreaterOrEqual(((RectTransform)smallBtn.transform).sizeDelta.x, theme.minTouchTargetPx);
            Assert.IsFalse(deco.GetComponent<Image>().raycastTarget);
        }
    }
}
