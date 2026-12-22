/*
╔═ MinigameScheduleTests.cs ════════════════════════════════════════════════════════════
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
    ┏━ MinigameScheduleTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks when the optional pop-up bubbles appear and go away
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class MinigameScheduleTests
    {
        [Test]
        public void The_first_bubble_comes_between_8_and_12_minutes()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                MinigameSchedule schedule = new MinigameSchedule(3, seed: seed);
                int offeredAt = -1;
                schedule.Offered += _ => { };
                for (int second = 1; second <= 13 * 60 && offeredAt < 0; second++)
                {
                    schedule.Tick(1);
                    if (schedule.IsOffering)
                    {
                        offeredAt = second;
                    }
                }

                Assert.That(offeredAt, Is.InRange(8 * 60, 12 * 60), $"seed {seed}");
                Assert.That(schedule.OfferedGame, Is.InRange(0, 2));
            }
        }

        [Test]
        public void An_ignored_bubble_goes_away_after_60_seconds_and_the_wait_starts_again()
        {
            MinigameSchedule schedule = new MinigameSchedule(3, seed: 4);
            bool expired = false;
            schedule.Expired += () => expired = true;
            schedule.SkipWait();
            schedule.Tick(0.1f);
            Assert.That(schedule.IsOffering, Is.True);

            schedule.Tick(59);
            Assert.That(schedule.IsOffering, Is.True, "still there at 59 s");
            schedule.Tick(1.5f);
            Assert.That(schedule.IsOffering, Is.False);
            Assert.That(expired, Is.True);
            Assert.That(schedule.SecondsUntilOffer, Is.InRange(8 * 60f, 12 * 60f));
            Assert.That(schedule.StartOfferedGame(), Is.EqualTo(-1), "too late to tap it");
        }

        [Test]
        public void No_bubbles_while_playing_and_the_next_waits_until_the_round_is_over()
        {
            MinigameSchedule schedule = new MinigameSchedule(3, seed: 5);
            schedule.SkipWait();
            schedule.Tick(0.1f);
            int first = schedule.StartOfferedGame();
            Assert.That(first, Is.InRange(0, 2));
            Assert.That(schedule.IsPlaying, Is.True);

            schedule.Tick(3600);
            Assert.That(schedule.IsOffering, Is.False, "the clock stops during a round");

            schedule.StopPlaying();
            Assert.That(schedule.IsPlaying, Is.False);
            Assert.That(schedule.SecondsUntilOffer, Is.InRange(8 * 60f, 12 * 60f));
        }

        [Test]
        public void The_same_minigame_is_never_offered_twice_in_a_row()
        {
            MinigameSchedule schedule = new MinigameSchedule(3, seed: 6);
            int last = -1;
            for (int i = 0; i < 30; i++)
            {
                schedule.SkipWait();
                schedule.Tick(0.1f);
                int game = schedule.StartOfferedGame();
                Assert.That(game, Is.Not.EqualTo(last));
                last = game;
                schedule.StopPlaying();
            }
        }

        [Test]
        public void With_no_minigames_nothing_is_offered()
        {
            MinigameSchedule schedule = new MinigameSchedule(0);
            schedule.Tick(3600);
            Assert.That(schedule.IsOffering, Is.False);
        }
    }
}
