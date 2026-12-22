/*
╔═ Juice.cs ════════════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIKit buttons and every panel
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
    ┃      ShowFloatingText(…)                          →  void
    ┃      PlaySlideOut(RectTransform, float, Action)   →  void
    */
    public static class Juice
    {
        public static void PlayPop(Transform target, float amount = 0.12f, float seconds = 0.32f)
        {
            if (target == null)
            {
                return;
            }

            Tween.Run(target, "scale", seconds, k => target.localScale = Vector3.one * (1f + amount * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.3f)),
                Ease.ApplyLinear, () => target.localScale = Vector3.one);
        }

        public static void PlayPopIn(Transform target, float seconds = 0.38f, float delay = 0f)
        {
            if (target == null)
            {
                return;
            }

            target.localScale = Vector3.one * 0.6f;
            Tween.Run(target, "scale", seconds, k => target.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, k), Ease.ApplyOutBack,
                () => target.localScale = Vector3.one, delay);
        }

        public static void PlayShake(RectTransform rect, float pixels = 16f, float seconds = 0.36f)
        {
            if (rect == null)
            {
                return;
            }

            Transform target = rect;
            // Shake the visual child if there is one, so layout groups don't fight it.
            Vector3 start = Vector3.zero;
            Tween.Run(target, "shake", seconds, k =>
            {
                float x = Mathf.Sin(k * Mathf.PI * 6f) * pixels * (1f - k);
                target.localRotation = Quaternion.Euler(0, 0, x * 0.12f);
                target.localScale = Vector3.one * (1f - 0.03f * Mathf.Sin(k * Mathf.PI));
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
            group.blocksRaycasts = to > 0.01f;
            Tween.Run(group, "alpha", seconds, k => group.alpha = Mathf.Lerp(from, to, k), Ease.ApplyOutCubic, done);
        }

        public static void ShowFloatingText(RectTransform layer, Vector3 worldPosition, string text, Color color, float size = Theme.Heading)
        {
            if (layer == null)
            {
                return;
            }

            RectTransform floatRect = UIKit.Box(layer, "Float", new Vector2(420, 80), Vector2.zero);
            floatRect.position = worldPosition;
            Vector2 start = floatRect.anchoredPosition;
            TextMeshProUGUI label = UIKit.Label(floatRect, text, size, color, TextAlignmentOptions.Center, heading: true);
            label.outlineWidth = 0.18f;
            label.outlineColor = new Color32(11, 37, 45, 255);
            Tween.Run(floatRect, "float", 0.95f, k =>
            {
                floatRect.anchoredPosition = start + new Vector2(0, 150f * k);
                float alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                label.alpha = alpha;
                floatRect.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.6f, 1.1f, k / 0.15f) : Mathf.Lerp(1.1f, 1f, (k - 0.15f) / 0.85f));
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
                visual.localPosition = start + new Vector3(260f * k, 0, 0);
            }, Ease.ApplyInCubic, done);
        }
    }
}

namespace Driftward.UI
{
}
