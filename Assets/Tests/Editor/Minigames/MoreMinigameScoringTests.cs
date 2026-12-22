/*
╔═ MoreMinigameScoringTests.cs ═════════════════════════════════════════════════════════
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
    ┏━ MoreMinigameScoringTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks Ice Vein, Pipe Leak and Stargazing round scoring
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class MoreMinigameScoringTests
    {
        [Test]
        public void Ice_Vein_scores_the_share_of_the_vein_freed()
        {
            int all = IceVeinRules.GetTotalHits();
            Assert.That(all, Is.EqualTo(2 + 2 + 3 + 2 + 2 + 3 + 2 + 2));
            Assert.That(IceVeinRules.Score(all), Is.EqualTo(1f));
            Assert.That(IceVeinRules.Score(all / 2), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(IceVeinRules.Score(0), Is.EqualTo(0f));
            Assert.That(IceVeinRules.Score(all + 5), Is.EqualTo(1f), "clamped");
        }

        [Test]
        public void Ice_Vein_blocks_need_two_or_three_taps()
        {
            for (int i = 0; i < IceVeinRules.Blocks; i++)
            {
                Assert.That(IceVeinRules.GetHitsFor(i), Is.InRange(2, 3));
            }
        }

        [Test]
        public void Pipe_Leak_drains_with_open_leaks_and_scores_the_water_left()
        {
            Assert.That(PipeLeakRules.GetDrainedTank(1f, 0, 5f), Is.EqualTo(1f));
            Assert.That(PipeLeakRules.GetDrainedTank(1f, 2, 1f), Is.EqualTo(1f - 2 * PipeLeakRules.DrainPerSecond).Within(1e-6f));
            Assert.That(PipeLeakRules.GetDrainedTank(0.1f, 5, 10f), Is.EqualTo(0f), "never below empty");
            Assert.That(PipeLeakRules.Score(1f), Is.EqualTo(1f));
            Assert.That(PipeLeakRules.Score(0.5f), Is.EqualTo(0.5f));
            Assert.That(PipeLeakRules.Score(0f), Is.EqualTo(0f));
        }

        [Test]
        public void Pipe_Leak_a_quick_patcher_keeps_most_of_the_tank()
        {
            // Every leak patched after 1 second: 10 leak-seconds of draining.
            float quick = 1f - PipeLeakRules.Leaks * 1f * PipeLeakRules.DrainPerSecond;
            Assert.That(PipeLeakRules.Score(quick), Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(PipeLeakRules.GetSpringTime(PipeLeakRules.Leaks - 1), Is.LessThan(15f), "the last leak springs in time to patch it");
        }

        [Test]
        public void Stargazing_scores_stars_found_less_misses()
        {
            int all = StargazingRules.TotalStars;
            Assert.That(StargazingRules.Score(all, 0), Is.EqualTo(1f));
            Assert.That(StargazingRules.Score(all / 2, 0), Is.EqualTo(0.5f));
            Assert.That(StargazingRules.Score(all / 2, 2), Is.EqualTo((all / 2 - 1f) / all).Within(1e-6f));
            Assert.That(StargazingRules.Score(0, 5), Is.EqualTo(0f), "never below 0");
        }
    }
}
