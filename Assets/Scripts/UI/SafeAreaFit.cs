/*
╔═ SafeAreaFit.cs ══════════════════════════════════════════════════════════════════════
║  ui · shell
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIShell, StoryIntroPanel, ZoomPanel, MinigameRunner  →  full-screen layers
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ SafeAreaFit ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  fits its rect to the safe area and sizes the bar strips
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Simulated               static Rect?    0..1 of the screen, shots and tests
    ┃      TopBleed, BottomBleed   RectTransform   strips outside the safe area
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetNormalizedSafeArea()  →  Rect, 0..1 of the screen
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UIShell, StoryIntroPanel, ZoomPanel, MinigameRunner   lives with its rect
    */
    public sealed class SafeAreaFit : MonoBehaviour
    {
        private const float BarBleedFraction = 0.5f;
        private const float MinSafeFraction = 0.7f;

        public static Rect? Simulated;

        public RectTransform TopBleed;
        public RectTransform BottomBleed;
        private Rect applied = new Rect(-1, -1, -1, -1);

        private void Update()
        {
            Rect safeArea = GetNormalizedSafeArea();
            if (safeArea == applied)
            {
                return;
            }

            applied = safeArea;
            RectTransform fittedRect = (RectTransform)transform;
            fittedRect.anchorMin = safeArea.min;
            fittedRect.anchorMax = safeArea.max;
            fittedRect.offsetMin = fittedRect.offsetMax = Vector2.zero;
            if (TopBleed != null)
            {
                TopBleed.anchorMin = new Vector2(0, safeArea.yMax);
                TopBleed.offsetMin = new Vector2(0, -UIShell.TopBarHeight * BarBleedFraction);
            }

            if (BottomBleed != null)
            {
                BottomBleed.anchorMax = new Vector2(1, safeArea.yMin);
                BottomBleed.offsetMax = new Vector2(0, UIShell.TabBarHeight * BarBleedFraction);
            }
        }

        public static Rect GetNormalizedSafeArea()
        {
            if (Simulated.HasValue)
            {
                return Simulated.Value;
            }

            // The editor's Game view and batch mode don't report a real safe area.
            if (Application.isEditor || Screen.width <= 0 || Screen.height <= 0)
            {
                return new Rect(0, 0, 1, 1);
            }

            Rect screenSafeArea = Screen.safeArea;
            float xMin = Mathf.Clamp01(screenSafeArea.xMin / Screen.width), xMax = Mathf.Clamp01(screenSafeArea.xMax / Screen.width);
            float yMin = Mathf.Clamp01(screenSafeArea.yMin / Screen.height), yMax = Mathf.Clamp01(screenSafeArea.yMax / Screen.height);
            // Ignore anything that would leave less than most of the screen.
            return xMax - xMin < MinSafeFraction || yMax - yMin < MinSafeFraction ? new Rect(0, 0, 1, 1) : Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
