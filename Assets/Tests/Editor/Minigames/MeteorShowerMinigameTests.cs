/*
╔═ MeteorShowerMinigameTests.cs ════════════════════════════════════════════════════════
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
    ┏━ MeteorShowerMinigameTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks Meteor Shower scoring and that every meteor lands in time
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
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
}
