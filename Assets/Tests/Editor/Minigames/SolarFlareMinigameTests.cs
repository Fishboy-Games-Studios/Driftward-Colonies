/*
╔═ SolarFlareMinigameTests.cs ══════════════════════════════════════════════════════════
║  tests · minigames
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Minigames;
using NUnit.Framework;

namespace Driftward.Tests.Minigames
{
    /*
    ┏━ SolarFlareMinigameTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks Solar Flare tap scoring and the marker's swing
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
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
}
