/*
╔═ GreenhouseBloomMinigame.cs ══════════════════════════════════════════════════════════
║  minigames · Greenhouse Bloom
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Greenhouse Bloom asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ GreenhouseBloomMinigame ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  lights buds in order for the player to tap back
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameBase
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      StepSeconds   const float   0.55 s per lit bud
    ┃      GapSeconds    const float   0.2 s between
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Status   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   from the minigame asset's prefab, one round
    */
    public sealed class GreenhouseBloomMinigame : MinigameBase
    {
        private const float StepSeconds = 0.55f;
        private const float GapSeconds = 0.2f;
        private const float ShowDelaySeconds = 0.4f;
        private const float TapFlashSeconds = 0.25f;

        private const int BudsPerRow = 3;
        private const float BudSpacingX = 270f;
        private const float BudRowY = 150f;
        private const int BudSize = 175;

        private static readonly Color Bud = Theme.Hex("#3f8f6c");
        private static readonly Color Bloom = Theme.Hex("#ff9ec4");
        private static readonly Color Miss = Theme.Rose;

        private readonly Image[] buds = new Image[GreenhouseBloomRules.Buds];
        private GreenhouseBloomRules rules;
        private float showStarted;
        private bool isShowing;
        private int lit = -1;
        private float litUntil;
        private Color litColor;

        public override string Status =>
            rules == null || rules.IsOver ? "" : isShowing ? "Watch the buds..." : $"Your turn! Sequence {rules.Round + 1} of {GreenhouseBloomRules.SequenceLengths.Length}";

        protected override void OnBegin()
        {
            rules = new GreenhouseBloomRules(Random);
            MinigameLook.AddBackdrop(Area, "Greenhouse", Theme.Hex("#1f5a4d"));
            for (int i = 0; i < GreenhouseBloomRules.Buds; i++)
            {
                int bud = i;
                float x = (i % BudsPerRow - 1) * BudSpacingX;
                float y = i < BudsPerRow ? BudRowY : -BudRowY;
                RectTransform budRect = UIKit.Box(Area, "Bud", new Vector2(BudSize, BudSize), new Vector2(x, y));
                Button button = MinigameLook.AddIconButton(budRect, Icon.Flower, Bud, () => OnBudTapped(bud), colorByGame: true);
                buds[i] = (Image)button.targetGraphic;
            }

            StartShow();
        }

        private void StartShow()
        {
            isShowing = true;
            showStarted = Elapsed + ShowDelaySeconds;
        }

        protected override void OnTick(float secondsLeft)
        {
            for (int i = 0; i < buds.Length; i++)
            {
                buds[i].color = Bud;
            }

            if (isShowing)
            {
                float showSeconds = Elapsed - showStarted;
                int step = showSeconds < 0 ? -1 : Mathf.FloorToInt(showSeconds / (StepSeconds + GapSeconds));
                if (step >= rules.Sequence.Count)
                {
                    isShowing = false;
                }
                else if (step >= 0 && showSeconds - step * (StepSeconds + GapSeconds) < StepSeconds)
                {
                    buds[rules.Sequence[step]].color = Bloom;
                }

                return;
            }

            if (lit >= 0 && Elapsed < litUntil)
            {
                buds[lit].color = litColor;
            }
        }

        private void OnBudTapped(int bud)
        {
            if (isShowing || IsFinished)
            {
                return;
            }

            BloomTap result = rules.ApplyTap(bud);
            if (result == BloomTap.Ignored)
            {
                return;
            }

            lit = bud;
            litUntil = Elapsed + TapFlashSeconds;
            litColor = result == BloomTap.Wrong ? Miss : Bloom;
            if (rules.IsOver)
            {
                StopRound();
            }
            else if (result != BloomTap.Correct)
            {
                StartShow();
            }
        }

        protected override float Score() => rules?.Score ?? 0f;
    }
}
