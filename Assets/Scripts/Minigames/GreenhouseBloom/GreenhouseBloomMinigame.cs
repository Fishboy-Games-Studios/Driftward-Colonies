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
    ┃      Tap(int)    →  BloomTap
    ┃      TotalTaps   →  int, 12 for a perfect game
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
            NewSequence();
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
                foreach (int n in SequenceLengths)
                {
                    total += n;
                }

                return total;
            }
        }

        public float Score => Mathf.Clamp01(CorrectTaps / (float)TotalTaps);

        public BloomTap Tap(int bud)
        {
            if (IsOver)
            {
                return BloomTap.Ignored;
            }

            if (bud != sequence[position])
            {
                NextRound();
                return BloomTap.Wrong;
            }

            CorrectTaps++;
            position++;
            if (position < sequence.Count)
            {
                return BloomTap.Correct;
            }

            NextRound();
            return BloomTap.RoundComplete;
        }

        private void NextRound()
        {
            Round++;
            NewSequence();
        }

        // No bud twice in a row, so every step is visible.
        private void NewSequence()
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

        private static readonly Color Bud = new Color(0.35f, 0.55f, 0.3f);
        private static readonly Color Bloom = new Color(1f, 0.55f, 0.75f);
        private static readonly Color Miss = new Color(0.8f, 0.3f, 0.25f);

        private readonly Image[] buds = new Image[GreenhouseBloomRules.Buds];
        private GreenhouseBloomRules rules;
        private float showStarted;
        private bool showing;
        private int lit = -1;
        private float litUntil;
        private Color litColor;

        public override string Status =>
            rules == null || rules.IsOver ? "" : showing ? "Watch the buds..." : $"Your turn! Sequence {rules.Round + 1} of {GreenhouseBloomRules.SequenceLengths.Length}";

        protected override void OnBegin()
        {
            rules = new GreenhouseBloomRules(Random);
            UiKit.Panel(UiKit.Fill(Area, "Greenhouse"), new Color(0.85f, 0.95f, 0.85f), false);
            for (int i = 0; i < GreenhouseBloomRules.Buds; i++)
            {
                int bud = i;
                float x = (i % 3 - 1) * 270f;
                float y = i < 3 ? 150f : -150f;
                RectTransform rt = UiKit.Box(Area, "Bud", new Vector2(175, 175), new Vector2(x, y));
                Button button = UiKit.Button(rt, null, 0, Bud, () => Tap(bud));
                buds[i] = (Image)button.targetGraphic;
                rt.localRotation = Quaternion.Euler(0, 0, 45);
            }

            StartShow();
        }

        private void StartShow()
        {
            showing = true;
            showStarted = Elapsed + 0.4f;
        }

        protected override void OnTick(float secondsLeft)
        {
            for (int i = 0; i < buds.Length; i++)
            {
                buds[i].color = Bud;
            }

            if (showing)
            {
                float t = Elapsed - showStarted;
                int step = t < 0 ? -1 : Mathf.FloorToInt(t / (StepSeconds + GapSeconds));
                if (step >= rules.Sequence.Count)
                {
                    showing = false;
                }
                else if (step >= 0 && t - step * (StepSeconds + GapSeconds) < StepSeconds)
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

        private void Tap(int bud)
        {
            if (showing || IsFinished)
            {
                return;
            }

            BloomTap result = rules.Tap(bud);
            if (result == BloomTap.Ignored)
            {
                return;
            }

            lit = bud;
            litUntil = Elapsed + 0.25f;
            litColor = result == BloomTap.Wrong ? Miss : Bloom;
            if (rules.IsOver)
            {
                Finish();
            }
            else if (result != BloomTap.Correct)
            {
                StartShow();
            }
        }

        protected override float Score() => rules?.Score ?? 0f;
    }
}
