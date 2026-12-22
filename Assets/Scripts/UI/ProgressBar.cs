/*
╔═ ProgressBar.cs ══════════════════════════════════════════════════════════════════════
║  ui · helpers
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIKit.Bar  →  bars in ColonyHUD, BuildingRow, the tab panels, MinigameRunner
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ ProgressBar ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  eases a rounded bar toward its value
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FillRect    RectTransform
    ┃      FillImage   Image
    ┃      Value       float   0..1, eased
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SetValueInstantly(float)  →  void, no easing
    ┃      SetColor(Color)           →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UIKit.Bar   lives with the bar
    */
    public sealed class ProgressBar : MonoBehaviour
    {
        private const float SettledGap = 0.0005f;
        private const float JumpDropFraction = 0.25f;
        private const float GlideSpeed = 12f;
        private const float VisibleFillMin = 0.001f;

        public RectTransform FillRect;
        public Image FillImage;
        private float shown = -1f;
        private float target;

        public float Value
        {
            get => target;
            set
            {
                target = Mathf.Clamp01(value);
                if (shown < 0f || !Application.isPlaying)
                {
                    Show(target);
                }
            }
        }

        public void SetValueInstantly(float value)
        {
            target = Mathf.Clamp01(value);
            Show(target);
        }

        public void SetColor(Color color)
        {
            if (FillImage != null && FillImage.color != color)
            {
                FillImage.color = color;
            }
        }

        private void Update()
        {
            if (Mathf.Abs(shown - target) > SettledGap)
            {
                // Big drops (a reset) jump; growth glides.
                Show(target < shown - JumpDropFraction ? target : Mathf.Lerp(shown, target, 1f - Mathf.Exp(-GlideSpeed * Time.unscaledDeltaTime)));
            }
        }

        private void Show(float fraction)
        {
            shown = fraction;
            if (FillRect != null)
            {
                FillRect.anchorMax = new Vector2(fraction, 1);
                FillImage.enabled = fraction > VisibleFillMin;
            }
        }
    }
}
