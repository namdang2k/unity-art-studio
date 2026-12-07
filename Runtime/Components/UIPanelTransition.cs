using System;
using UnityEngine;

namespace ArtStudio.UI
{
    public enum UIPanelTransitionPreset
    {
        None = 0,
        Fade = 1,
        PopScale = 2,
        SlideUp = 3,
    }

    /// <summary>
    /// Zero-dependency unscaled-time show/hide transition attached alongside UIKitPanel.
    /// Disables its Update loop automatically when idle (zero per-frame overhead).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    public class UIPanelTransition : MonoBehaviour
    {
        [SerializeField] UIPanelTransitionPreset preset = UIPanelTransitionPreset.PopScale;
        [Tooltip("Optional inner card RectTransform to scale/slide while the root CanvasGroup fades.")]
        [SerializeField] RectTransform contentRoot;
        [Tooltip("Override show duration; <= 0 uses UITheme.popupShowDuration.")]
        [SerializeField] float showDurationOverride;
        [Tooltip("Override hide duration; <= 0 uses UITheme.popupHideDuration.")]
        [SerializeField] float hideDurationOverride;
        [SerializeField] float slideOffsetY = 120f;
        [SerializeField] float popStartScale = 0.85f;

        CanvasGroup cachedGroup;
        Vector2 restingAnchoredPos;
        bool hasRestingPos;

        bool animating;
        bool showing;
        float elapsed;
        float duration;
        Action pendingComplete;

        public UIPanelTransitionPreset Preset { get => preset; set => preset = value; }
        public RectTransform ContentRoot { get => contentRoot; set => contentRoot = value; }

        CanvasGroup Group => cachedGroup != null ? cachedGroup : (cachedGroup = GetComponent<CanvasGroup>());
        RectTransform TargetRect => contentRoot != null ? contentRoot : (transform as RectTransform);

        float ShowDuration
        {
            get
            {
                if (showDurationOverride > 0f) return showDurationOverride;
                var theme = UIThemeContext.Active;
                return theme != null ? theme.popupShowDuration : 0.22f;
            }
        }

        float HideDuration
        {
            get
            {
                if (hideDurationOverride > 0f) return hideDurationOverride;
                var theme = UIThemeContext.Active;
                return theme != null ? theme.popupHideDuration : 0.15f;
            }
        }

        void Awake() => enabled = false;

        void CaptureRestingPos()
        {
            if (hasRestingPos) return;
            var rt = TargetRect;
            if (rt != null)
            {
                restingAnchoredPos = rt.anchoredPosition;
                hasRestingPos = true;
            }
        }

        public void PlayShow(Action onComplete = null)
        {
            StopCurrent();
            CaptureRestingPos();
            float dur = ShowDuration;

            if (!Application.isPlaying || preset == UIPanelTransitionPreset.None || dur <= 0f)
            {
                ApplyNeutralState();
                onComplete?.Invoke();
                return;
            }

            showing = true;
            elapsed = 0f;
            duration = dur;
            pendingComplete = onComplete;
            animating = true;
            enabled = true;
            ApplyFrame(0f);
        }

        public void PlayHide(Action onComplete)
        {
            StopCurrent();
            CaptureRestingPos();
            float dur = HideDuration;

            if (!Application.isPlaying || preset == UIPanelTransitionPreset.None || dur <= 0f)
            {
                onComplete?.Invoke();
                return;
            }

            showing = false;
            elapsed = 0f;
            duration = dur;
            pendingComplete = onComplete;
            animating = true;
            enabled = true;
            ApplyFrame(0f);
        }

        void Update()
        {
            if (!animating)
            {
                enabled = false;
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, duration));
            ApplyFrame(t);

            if (t >= 1f)
            {
                animating = false;
                enabled = false;
                if (!showing) ApplyNeutralState();
                var cb = pendingComplete;
                pendingComplete = null;
                cb?.Invoke();
            }
        }

        void ApplyFrame(float t)
        {
            var group = Group;
            var rt = TargetRect;

            if (group != null)
                group.alpha = showing ? UIEase.OutQuad(t) : 1f - UIEase.InQuad(t);

            if (rt == null) return;

            switch (preset)
            {
                case UIPanelTransitionPreset.PopScale:
                {
                    float s = showing
                        ? Mathf.LerpUnclamped(popStartScale, 1f, UIEase.OutBack(t))
                        : Mathf.LerpUnclamped(1f, popStartScale, UIEase.InBack(t));
                    rt.localScale = Vector3.one * s;
                    break;
                }
                case UIPanelTransitionPreset.SlideUp:
                {
                    Vector2 hiddenPos = restingAnchoredPos - new Vector2(0f, slideOffsetY);
                    rt.anchoredPosition = showing
                        ? Vector2.LerpUnclamped(hiddenPos, restingAnchoredPos, UIEase.OutCubic(t))
                        : Vector2.LerpUnclamped(restingAnchoredPos, hiddenPos, UIEase.InCubic(t));
                    break;
                }
            }
        }

        void ApplyNeutralState()
        {
            var group = Group;
            var rt = TargetRect;
            if (group != null) group.alpha = 1f;
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                if (hasRestingPos) rt.anchoredPosition = restingAnchoredPos;
            }
        }

        void StopCurrent()
        {
            animating = false;
            pendingComplete = null;
            enabled = false;
        }

        void OnDisable() => StopCurrent();
    }
}
