using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /// <summary>What a tap in Greenhouse Bloom did.</summary>
    public enum BloomTap
    {
        /// <summary>Not the player's turn (the buds are still showing), or the game is over.</summary>
        Ignored,
        Correct,
        /// <summary>Correct, and the whole sequence is done: the next, longer one starts.</summary>
        RoundComplete,
        /// <summary>The wrong bud: this sequence is over and the next starts.</summary>
        Wrong,
    }

    /// <summary>
    /// The Greenhouse Bloom rules, apart from the screen: buds light up in a
    /// sequence, then the player taps them back in the same order. Three
    /// sequences, of 3, 4 and 5 buds. A wrong tap ends that sequence.
    /// </summary>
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

        /// <summary>Which sequence this is, from 0. Equal to SequenceLengths.Length when all are done.</summary>
        public int Round { get; private set; }

        public bool IsOver => Round >= SequenceLengths.Length;

        /// <summary>The buds to light, in order (indexes 0 to Buds-1).</summary>
        public IReadOnlyList<int> Sequence => sequence;

        private readonly List<int> sequence = new List<int>();

        /// <summary>Correct taps so far, over all sequences.</summary>
        public int CorrectTaps { get; private set; }

        /// <summary>Taps needed for a perfect game.</summary>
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

    /// <summary>
    /// Greenhouse Bloom: buds light up one after another; tap them back in
    /// the same order. Each sequence is one longer than the last.
    /// </summary>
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
