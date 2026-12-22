/*
╔═ GreenhouseBloomRules.cs ═════════════════════════════════════════════════════════════
║  minigames · Greenhouse Bloom
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      GreenhouseBloomMinigame, tests
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.Minigames
{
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
    ┃      ApplyTap(int)   →  BloomTap
    ┃      IsOver          →  bool
    ┃      Score           →  float, 0 to 1
    ┃      TotalTaps       →  int, 12 for a perfect game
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
}
