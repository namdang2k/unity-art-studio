using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArtStudio.UI
{
    /// <summary>
    /// Zero-dependency tactile scale punch for uGUI Selectables.
    /// Exposes static OnAnyButtonPressed and per-instance onPressed hooks so any game can wire its own Audio/Haptics.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    [DisallowMultipleComponent]
    public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public static event Action<UIButtonFeedback> OnAnyButtonPressed;

        [Tooltip("Optional target transform to scale; defaults to this RectTransform.")]
        [SerializeField] Transform visualTarget;
        [Tooltip("Override press scale; <= 0 uses UITheme.buttonPressScale.")]
        [SerializeField] float pressScaleOverride;
        [Tooltip("Override punch duration; <= 0 uses UITheme.buttonPunchDuration.")]
        [SerializeField] float durationOverride;
        [SerializeField] UnityEvent onPressed;

        Selectable cachedSelectable;
        Vector3 baseScale = Vector3.one;
        bool hasBaseScale;
        bool isPressed;

        bool animating;
        bool scalingDown;
        float elapsed;
        float animDuration;
        Vector3 fromScale;
        Vector3 toScale;

        Selectable TargetSelectable => cachedSelectable != null ? cachedSelectable : (cachedSelectable = GetComponent<Selectable>());
        Transform Target => visualTarget != null ? visualTarget : transform;

        float PressScale
        {
            get
            {
                if (pressScaleOverride > 0f) return pressScaleOverride;
                var theme = UIThemeContext.Active;
                return theme != null ? theme.buttonPressScale : 0.94f;
            }
        }

        float Duration
        {
            get
            {
                if (durationOverride > 0f) return durationOverride;
                var theme = UIThemeContext.Active;
                return theme != null ? theme.buttonPunchDuration : 0.12f;
            }
        }

        void Awake() => enabled = false;

        void CaptureBaseScale()
        {
            if (hasBaseScale) return;
            baseScale = Target.localScale;
            hasBaseScale = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            var sel = TargetSelectable;
            if (sel != null && !sel.IsInteractable()) return;

            CaptureBaseScale();
            isPressed = true;
            StartScale(baseScale * PressScale, Duration * 0.6f, true);

            OnAnyButtonPressed?.Invoke(this);
            onPressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        public void OnPointerExit(PointerEventData eventData)
        {
            if (isPressed) Release();
        }

        void Release()
        {
            if (!isPressed) return;
            isPressed = false;
            StartScale(baseScale, Duration, false);
        }

        void StartScale(Vector3 destination, float dur, bool down)
        {
            var t = Target;
            if (!Application.isPlaying || dur <= 0f)
            {
                t.localScale = destination;
                animating = false;
                enabled = false;
                return;
            }

            fromScale = t.localScale;
            toScale = destination;
            animDuration = dur;
            elapsed = 0f;
            scalingDown = down;
            animating = true;
            enabled = true;
        }

        void Update()
        {
            if (!animating)
            {
                enabled = false;
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, animDuration));
            float eased = scalingDown ? UIEase.OutQuad(t) : UIEase.OutBack(t);
            Target.localScale = Vector3.LerpUnclamped(fromScale, toScale, eased);

            if (t >= 1f)
            {
                Target.localScale = toScale;
                animating = false;
                enabled = false;
            }
        }

        void OnDisable()
        {
            isPressed = false;
            animating = false;
            enabled = false;
            if (hasBaseScale && Target != null)
                Target.localScale = baseScale;
        }
    }
}
