/*
╔═ Ease.cs ═════════════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Juice, Tween, PressBounce, UIShell, DailyPanel, DriftPanel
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
        private const float CubicPower = 3f;
        private const float SquarePower = 2f;
        private const float SineHalfDivisor = 2f;
        private const float BackOvershoot = 1.70158f, BackOvershootPlusOne = BackOvershoot + 1f;
        private const float ElasticBase = 2f;
        private const float ElasticDecayRate = 10f;
        private const float ElasticWaveRate = 10f;
        private const float ElasticPhaseShift = 0.75f;
        private const float ElasticFullTurn = 2f;
        private const float ElasticPeriodDivisor = 3f;

        public static float ApplyLinear(float progress) => progress;
        public static float ApplyOutCubic(float progress) => 1f - Mathf.Pow(1f - progress, CubicPower);
        public static float ApplyInCubic(float progress) => progress * progress * progress;
        public static float ApplyInOutSine(float progress) => -(Mathf.Cos(Mathf.PI * progress) - 1f) / SineHalfDivisor;

        public static float ApplyOutBack(float progress)
        {
            return 1f + BackOvershootPlusOne * Mathf.Pow(progress - 1f, CubicPower) + BackOvershoot * Mathf.Pow(progress - 1f, SquarePower);
        }

        public static float ApplyOutElastic(float progress)
        {
            if (progress <= 0f || progress >= 1f)
            {
                return progress;
            }

            return Mathf.Pow(ElasticBase, -ElasticDecayRate * progress) * Mathf.Sin((progress * ElasticWaveRate - ElasticPhaseShift) * (ElasticFullTurn * Mathf.PI / ElasticPeriodDivisor)) + 1f;
        }
    }
}
