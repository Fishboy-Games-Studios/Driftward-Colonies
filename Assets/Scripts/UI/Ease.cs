/*
╔═ Ease.cs ═════════════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Juice and the panels
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ Ease ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  eases 0..1 to 0..1; Back and Elastic overshoot
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ApplyLinear(float)      →  float
    ┃      ApplyOutCubic(float)    →  float
    ┃      ApplyInCubic(float)     →  float
    ┃      ApplyInOutSine(float)   →  float
    ┃      ApplyOutBack(float)     →  float
    ┃      ApplyOutElastic(float)  →  float
    */
    public static class Ease
    {
        public static float ApplyLinear(float progress) => progress;
        public static float ApplyOutCubic(float progress) => 1f - Mathf.Pow(1f - progress, 3f);
        public static float ApplyInCubic(float progress) => progress * progress * progress;
        public static float ApplyInOutSine(float progress) => -(Mathf.Cos(Mathf.PI * progress) - 1f) / 2f;

        public static float ApplyOutBack(float progress)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(progress - 1f, 3f) + c1 * Mathf.Pow(progress - 1f, 2f);
        }

        public static float ApplyOutElastic(float progress)
        {
            if (progress <= 0f || progress >= 1f)
            {
                return progress;
            }

            return Mathf.Pow(2f, -10f * progress) * Mathf.Sin((progress * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
        }
    }
}
