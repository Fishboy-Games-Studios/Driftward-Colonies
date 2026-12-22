/*
╔═ GreenhouseBloomMinigame.cs ══════════════════════════════════════════════════════════
║  minigames · Greenhouse Bloom
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      BloomTap                  enum
║      GreenhouseBloomRules      class
║      GreenhouseBloomMinigame   MinigameBase
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Greenhouse Bloom asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ BloomTap ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names what a tap in Greenhouse Bloom did
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Ignored         buds still showing, or game over
    ┃      Correct
    ┃      RoundComplete   sequence done, a longer one starts
    ┃      Wrong           sequence over, the next starts
    */
    public enum BloomTap
    {
        Ignored,
        Correct,
        RoundComplete,
        Wrong,
    }

    /*
    ┏━ GreenhouseBloomRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks taps against lit bud sequences of 3, 4 and 5
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Buds              const int            6
    ┃      SequenceLengths   int[]                3, 4, 5
    ┃      Round             int                  0-based, Length when done
    ┃      Sequence          IReadOnlyList<int>   bud indexes 0 to Buds-1
    ┃      CorrectTaps       int                  over all sequences
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      OnBudTapped(int)  →  BloomTap
    ┃      TotalTaps         →  int, 12 for a perfect game
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GreenhouseBloomMinigame, tests   one per round
    */
    public sealed class GreenhouseBloomRules
    {
        public const int Buds = 6;

        public static readonly int[] SequenceLengths = { 3, 4, 5 };

        private readonly System.Random random;
        private int position;

        public GreenhouseBloomRules(System.Random random)
        {
            this.random = random;
            MakeSequence();
        }

        public int Round { get; private set; }

        public bool IsOver => Round >= SequenceLengths.Length;

        public IReadOnlyList<int> Sequence => sequence;

        private readonly List<int> sequence = new List<int>();

        public int CorrectTaps { get; private set; }

        public static int TotalTaps
        {
            get
            {
                int total = 0;
                foreach (int length in SequenceLengths)
                {
                    total += length;
                }

                return total;
            }
        }

        public float Score => Mathf.Clamp01(CorrectTaps / (float)TotalTaps);

        public BloomTap ApplyTap(int bud)
        {
            if (IsOver)
            {
                return BloomTap.Ignored;
            }

            if (bud != sequence[position])
            {
                StartNextRound();
                return BloomTap.Wrong;
            }

            CorrectTaps++;
            position++;
            if (position < sequence.Count)
            {
                return BloomTap.Correct;
            }

            StartNextRound();
            return BloomTap.RoundComplete;
        }

        private void StartNextRound()
        {
            Round++;
            MakeSequence();
        }

        // No bud twice in a row, so every step is visible.
        private void MakeSequence()
        {
            position = 0;
            sequence.Clear();
            if (IsOver)
            {
                return;
            }

            for (int i = 0; i < SequenceLengths[Round]; i++)
            {
                int bud;
                do
                {
                    bud = random.Next(Buds);
                }
                while (sequence.Count > 0 && bud == sequence[sequence.Count - 1]);
                sequence.Add(bud);
            }
        }
    }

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
                float x = (i % 3 - 1) * 270f;
                float y = i < 3 ? 150f : -150f;
                RectTransform budRect = UiKit.Box(Area, "Bud", new Vector2(175, 175), new Vector2(x, y));
                Button button = MinigameLook.AddIconButton(budRect, Icon.Flower, Bud, () => OnBudTapped(bud), colorByGame: true);
                buds[i] = (Image)button.targetGraphic;
            }

            StartShow();
        }

        private void StartShow()
        {
            isShowing = true;
            showStarted = Elapsed + 0.4f;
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
            litUntil = Elapsed + 0.25f;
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
