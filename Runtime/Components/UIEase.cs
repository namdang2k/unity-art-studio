using UnityEngine;

namespace ArtStudio.UI
{
    /// <summary>Lightweight, zero-dependency easing functions for UI animations.</summary>
    public static class UIEase
    {
        const float BackC1 = 1.70158f;
        const float BackC3 = BackC1 + 1f;

        public static float OutQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        public static float InQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float InCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            float x = t - 1f;
            return 1f + BackC3 * x * x * x + BackC1 * x * x;
        }

        public static float InBack(float t)
        {
            t = Mathf.Clamp01(t);
            return BackC3 * t * t * t - BackC1 * t * t;
        }
    }
}
