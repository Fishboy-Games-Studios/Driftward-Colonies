/*
╔═ Juice.cs ════════════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      PressBounce, UIShell, every panel  →  button and panel feedback
║      MinigameRunner, PipeLeakMinigame   →  minigame feedback
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using TMPro;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ Juice ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  adds pops, shakes, fades and floating text, built on Tween
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PlayPop(Transform, float, float)             →  void
    ┃      PlayPopIn(Transform, float, float)           →  void
    ┃      PlayShake(RectTransform, float, float)       →  void
    ┃      PlayFade(CanvasGroup, float, float, Action)  →  void
    ┃      ShowFloatingText(RectTransform, Vector3, …)  →  void
    ┃      PlaySlideOut(RectTransform, float, Action)   →  void
    */
    public static class Juice
    {
        private const float PopDecay = 0.3f;
        private const float PopInStartScale = 0.6f;

        private const float ShakeWaveRate = 6f;
        private const float ShakeDegreesPerPixel = 0.12f;
        private const float ShakeSquash = 0.03f;

        private const float VisibleAlphaThreshold = 0.01f;

        private const int FloatTextWidth = 420;
        private const int FloatTextHeight = 80;
        private const float FloatOutlineWidth = 0.18f;
        private const int FloatOutlineRed = 11;
        private const int FloatOutlineGreen = 37;
        private const int FloatOutlineBlue = 45;
        private const int OpaqueAlpha = 255;
        private const float FloatSeconds = 0.95f;
        private const float FloatRisePixels = 150f;
        private const float FloatFadeStart = 0.6f;
        private const float FloatFadeLength = 0.4f;
        private const float FloatGrowEnd = 0.15f;
        private const float FloatShrinkLength = 0.85f;
        private const float FloatStartScale = 0.6f;
        private const float FloatPeakScale = 1.1f;

        private const float SlideOutPixels = 260f;

        public static void PlayPop(Transform target, float amount = 0.12f, float seconds = 0.32f)
        {
            if (target == null)
            {
                return;
            }

            Tween.Run(target, "scale", seconds, k => target.localScale = Vector3.one * (1f + amount * Mathf.Sin(k * Mathf.PI) * (1f - k * PopDecay)),
                Ease.ApplyLinear, () => target.localScale = Vector3.one);
        }

        public static void PlayPopIn(Transform target, float seconds = 0.38f, float delay = 0f)
        {
            if (target == null)
            {
                return;
            }

            target.localScale = Vector3.one * PopInStartScale;
            Tween.Run(target, "scale", seconds, k => target.localScale = Vector3.one * Mathf.LerpUnclamped(PopInStartScale, 1f, k), Ease.ApplyOutBack,
                () => target.localScale = Vector3.one, delay);
        }

        public static void PlayShake(RectTransform rect, float pixels = 16f, float seconds = 0.36f)
        {
            if (rect == null)
            {
                return;
            }

            Transform target = rect;
            // Rotate and squash only, so layout groups never fight the shake.
            Vector3 start = Vector3.zero;
            Tween.Run(target, "shake", seconds, k =>
            {
                float x = Mathf.Sin(k * Mathf.PI * ShakeWaveRate) * pixels * (1f - k);
                target.localRotation = Quaternion.Euler(0, 0, x * ShakeDegreesPerPixel);
                target.localScale = Vector3.one * (1f - ShakeSquash * Mathf.Sin(k * Mathf.PI));
            }, Ease.ApplyLinear, () =>
            {
                target.localRotation = Quaternion.identity;
                target.localScale = Vector3.one;
            });
        }

        /*
        ┌─ Juice ─────────────────────────────────────────
        │  fades a group; taps are off while it's hidden
        */
        public static void PlayFade(CanvasGroup group, float to, float seconds = 0.2f, System.Action done = null)
        {
            if (group == null)
            {
                return;
            }

            float from = group.alpha;
            group.blocksRaycasts = to > VisibleAlphaThreshold;
            Tween.Run(group, "alpha", seconds, k => group.alpha = Mathf.Lerp(from, to, k), Ease.ApplyOutCubic, done);
        }

        public static void ShowFloatingText(RectTransform layer, Vector3 worldPosition, string text, Color color, float size = Theme.Heading)
        {
            if (layer == null)
            {
                return;
            }

            RectTransform floatRect = UIKit.Box(layer, "Float", new Vector2(FloatTextWidth, FloatTextHeight), Vector2.zero);
            floatRect.position = worldPosition;
            Vector2 start = floatRect.anchoredPosition;
            TextMeshProUGUI label = UIKit.Label(floatRect, text, size, color, TextAlignmentOptions.Center, heading: true);
            label.outlineWidth = FloatOutlineWidth;
            label.outlineColor = new Color32(FloatOutlineRed, FloatOutlineGreen, FloatOutlineBlue, OpaqueAlpha);
            Tween.Run(floatRect, "float", FloatSeconds, k =>
            {
                floatRect.anchoredPosition = start + new Vector2(0, FloatRisePixels * k);
                float alpha = k < FloatFadeStart ? 1f : 1f - (k - FloatFadeStart) / FloatFadeLength;
                label.alpha = alpha;
                floatRect.localScale = Vector3.one * (k < FloatGrowEnd ? Mathf.Lerp(FloatStartScale, FloatPeakScale, k / FloatGrowEnd) : Mathf.Lerp(FloatPeakScale, 1f, (k - FloatGrowEnd) / FloatShrinkLength));
            }, Ease.ApplyOutCubic, () => Object.Destroy(floatRect.gameObject));
        }

        /*
        ┌─ Juice ─────────────────────────────────────────
        │  slides a rect sideways while fading, then calls done
        */
        public static void PlaySlideOut(RectTransform rect, float seconds = 0.35f, System.Action done = null)
        {
            if (rect == null)
            {
                return;
            }

            CanvasGroup group = UIKit.GetOrAdd<CanvasGroup>(rect.gameObject);
            group.blocksRaycasts = false;
            Transform body = rect.Find("Body");
            Transform visual = body != null ? body : rect;
            Vector3 start = visual.localPosition;
            Tween.Run(rect, "slide", seconds, k =>
            {
                group.alpha = 1f - k;
                visual.localPosition = start + new Vector3(SlideOutPixels * k, 0, 0);
            }, Ease.ApplyInCubic, done);
        }
    }
}

namespace Driftward.UI
{
}
