/*
╔═ MinigameScoringTests.cs ═════════════════════════════════════════════════════════════
║  tests · minigames
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      MeteorShowerMinigameTests      class
║      SolarFlareMinigameTests        class
║      GreenhouseBloomMinigameTests   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using Driftward.Minigames;
using NUnit.Framework;

namespace Driftward.Tests.Minigames
{
    // Each minigame's scoring: a perfect, an average and a bad round.
    public class MeteorShowerMinigameTests
    {
        [Test]
        public void Catching_every_meteor_is_perfect() => Assert.That(MeteorShowerRules.Score(MeteorShowerRules.Meteors), Is.EqualTo(1f));

        [Test]
        public void Catching_half_scores_half() => Assert.That(MeteorShowerRules.Score(MeteorShowerRules.Meteors / 2), Is.EqualTo(0.5f).Within(1e-6));

        [Test]
        public void Catching_none_scores_0() => Assert.That(MeteorShowerRules.Score(0), Is.EqualTo(0f));

        [Test]
        public void Every_meteor_lands_within_10_seconds()
        {
            float last = MeteorShowerRules.GetSpawnTime(MeteorShowerRules.Meteors - 1) + MeteorShowerRules.FallSeconds;
            Assert.That(last, Is.LessThanOrEqualTo(10f));
        }
    }

    public class SolarFlareMinigameTests
    {
        [Test]
        public void A_tap_in_the_middle_of_the_zone_scores_1_and_at_its_edge_half()
        {
            Assert.That(SolarFlareRules.ScoreTap(0.3f, 0.3f), Is.EqualTo(1f));
            Assert.That(SolarFlareRules.ScoreTap(0.3f + SolarFlareRules.ZoneHalfWidth, 0.3f), Is.EqualTo(0.5f).Within(1e-5));
            Assert.That(SolarFlareRules.ScoreTap(0.9f, 0.3f), Is.EqualTo(0f), "outside the zone");
        }

        [Test]
        public void Three_perfect_taps_are_perfect() => Assert.That(SolarFlareRules.Score(3f), Is.EqualTo(1f));

        [Test]
        public void Average_taps_score_in_between() => Assert.That(SolarFlareRules.Score(1f + 0.5f + 0f), Is.EqualTo(0.5f).Within(1e-6));

        [Test]
        public void All_misses_score_0() => Assert.That(SolarFlareRules.Score(0f), Is.EqualTo(0f));

        [Test]
        public void The_marker_swings_across_the_whole_track_and_speeds_up()
        {
            float swing = SolarFlareRules.GetSwingSeconds(0);
            Assert.That(SolarFlareRules.GetMarkerPosition(swing / 4, swing), Is.EqualTo(1f).Within(1e-5));
            Assert.That(SolarFlareRules.GetMarkerPosition(swing * 3 / 4, swing), Is.EqualTo(-1f).Within(1e-5));
            Assert.That(SolarFlareRules.GetSwingSeconds(2), Is.LessThan(SolarFlareRules.GetSwingSeconds(0)));
        }
    }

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
