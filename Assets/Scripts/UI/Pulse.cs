/*
╔═ Pulse.cs ════════════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftPanel  →  Legendary leader cards
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.UI
{
    /*
    ┏━ Pulse ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  breathes an image's alpha, for a Legendary card's glow
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Target   Image
    ┃      Speed    float   2.2
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftPanel   on Legendary leader cards
    */
    public sealed class Pulse : UnityEngine.MonoBehaviour
    {
        private const float AlphaMidpoint = 0.55f;
        private const float AlphaSwing = 0.45f;

        public UnityEngine.UI.Image Target;
        public float Speed = 2.2f;
        private float baseAlpha = -1f;

        private void Update()
        {
            if (Target == null)
            {
                return;
            }

            if (baseAlpha < 0)
            {
                baseAlpha = Target.color.a;
            }

            UnityEngine.Color color = Target.color;
            color.a = baseAlpha * (AlphaMidpoint + AlphaSwing * UnityEngine.Mathf.Sin(UnityEngine.Time.unscaledTime * Speed));
            Target.color = color;
        }
    }
}
