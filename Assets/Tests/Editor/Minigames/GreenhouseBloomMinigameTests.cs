/*
╔═ GreenhouseBloomMinigameTests.cs ═════════════════════════════════════════════════════
║  tests · minigames
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using Driftward.Minigames;
using NUnit.Framework;

namespace Driftward.Tests.Minigames
{
    /*
    ┏━ GreenhouseBloomMinigameTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks Greenhouse Bloom scoring and that no bud lights twice running
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class GreenhouseBloomMinigameTests
    {
        private static void PlayPerfectSequence(GreenhouseBloomRules rules)
        {
            int[] sequence = new int[rules.Sequence.Count];
            for (int i = 0; i < sequence.Length; i++)
            {
                sequence[i] = rules.Sequence[i];
            }

            foreach (int bud in sequence)
            {
                rules.ApplyTap(bud);
            }
        }

        [Test]
        public void Tapping_every_sequence_back_is_perfect()
        {
            GreenhouseBloomRules rules = new GreenhouseBloomRules(new Random(1));
            for (int round = 0; round < GreenhouseBloomRules.SequenceLengths.Length; round++)
            {
                Assert.That(rules.Sequence.Count, Is.EqualTo(GreenhouseBloomRules.SequenceLengths[round]));
                PlayPerfectSequence(rules);
            }

            Assert.That(rules.IsOver, Is.True);
            Assert.That(rules.Score, Is.EqualTo(1f));
            Assert.That(rules.ApplyTap(0), Is.EqualTo(BloomTap.Ignored));
        }

        [Test]
        public void A_wrong_tap_ends_that_sequence_and_starts_the_next()
        {
            GreenhouseBloomRules rules = new GreenhouseBloomRules(new Random(2));
            int first = rules.Sequence[0];
            Assert.That(rules.ApplyTap(first), Is.EqualTo(BloomTap.Correct));
            int wrong = (rules.Sequence[1] + 1) % GreenhouseBloomRules.Buds;
            Assert.That(rules.ApplyTap(wrong), Is.EqualTo(BloomTap.Wrong));
            Assert.That(rules.Round, Is.EqualTo(1));
            Assert.That(rules.Sequence.Count, Is.EqualTo(4));

            // An average game: the first bud of the first sequence, then the next two perfect.
            PlayPerfectSequence(rules);
            PlayPerfectSequence(rules);
            Assert.That(rules.Score, Is.EqualTo(10f / 12f).Within(1e-6));
        }

        [Test]
        public void Getting_everything_wrong_scores_0()
        {
            GreenhouseBloomRules rules = new GreenhouseBloomRules(new Random(3));
            while (!rules.IsOver)
            {
                rules.ApplyTap((rules.Sequence[0] + 1) % GreenhouseBloomRules.Buds);
            }

            Assert.That(rules.Score, Is.EqualTo(0f));
        }

        [Test]
        public void No_bud_lights_twice_in_a_row()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                GreenhouseBloomRules rules = new GreenhouseBloomRules(new Random(seed));
                while (!rules.IsOver)
                {
                    for (int i = 1; i < rules.Sequence.Count; i++)
                    {
                        Assert.That(rules.Sequence[i], Is.Not.EqualTo(rules.Sequence[i - 1]));
                    }

                    PlayPerfectSequence(rules);
                }
            }
        }
    }
}
