/*
╔═ DailyTests.cs ═══════════════════════════════════════════════════════════════════════
║  tests · daily rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Linq;
using Driftward.Daily;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests
{
    /*
    ┏━ DailyTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the login gift, daily missions, clock guard and their saves
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class DailyTests
    {
        private static readonly TimeSpan Utc = TimeSpan.Zero;
        private static readonly DateTime Monday = new DateTime(2027, 1, 4, 9, 0, 0, DateTimeKind.Utc);

        private DailySettings settings;

        [SetUp]
        public void SetUp() => settings = DailySettings.CreateDefault();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(settings);

        private DailyRewards MakeDailyAt(DateTime utc)
        {
            DailyRewards daily = new DailyRewards(settings);
            daily.UpdateClock(utc, Utc);
            return daily;
        }

        // ─── login gift ──────────────────────────────────────────────────

        [Test]
        public void The_gift_comes_once_a_day()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            Assert.That(daily.IsGiftReady, Is.True);
            Assert.That(daily.ClaimGift(), Is.EqualTo(3));
            Assert.That(daily.IsGiftReady, Is.False);
            Assert.That(daily.ClaimGift(), Is.Zero);
            daily.UpdateClock(Monday.AddHours(10), Utc);
            Assert.That(daily.IsGiftReady, Is.False, "still Monday");
            daily.UpdateClock(Monday.AddDays(1), Utc);
            Assert.That(daily.IsGiftReady, Is.True);
        }

        [Test]
        public void Day_7_of_a_streak_is_bigger_and_then_the_week_starts_again()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            int[] paid = Enumerable.Range(0, 8).Select(day =>
            {
                daily.UpdateClock(Monday.AddDays(day), Utc);
                return daily.ClaimGift();
            }).ToArray();
            Assert.That(paid, Is.EqualTo(new[] { 3, 3, 4, 4, 5, 5, 15, 3 }));
            Assert.That(paid[6], Is.GreaterThan(paid.Take(6).Max()));
        }

        [Test]
        public void A_missed_day_starts_the_streak_again()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            daily.ClaimGift();
            daily.UpdateClock(Monday.AddDays(1), Utc);
            daily.ClaimGift();
            daily.UpdateClock(Monday.AddDays(3), Utc);
            Assert.That(daily.NextStreakDay, Is.EqualTo(1));
            Assert.That(daily.ClaimGift(), Is.EqualTo(3));
        }

        [Test]
        public void Days_follow_the_local_calendar()
        {
            // 23:30 UTC is already the next day at UTC+2.
            DateTime late = new DateTime(2027, 1, 4, 23, 30, 0, DateTimeKind.Utc);
            Assert.That(DailyRewards.GetDayNumber(late, TimeSpan.FromHours(2)), Is.EqualTo(DailyRewards.GetDayNumber(late, Utc) + 1));
        }

        // ─── clock guard ─────────────────────────────────────────────────

        [Test]
        public void Moving_the_clock_back_gives_nothing_new()
        {
            DailyRewards daily = MakeDailyAt(Monday.AddDays(1));
            daily.ClaimGift();
            int today = daily.Today;
            daily.UpdateClock(Monday, Utc);
            Assert.That(daily.HasClockMovedBack, Is.True);
            Assert.That(daily.Today, Is.EqualTo(today), "the day is held");
            Assert.That(daily.IsGiftReady, Is.False);
            Assert.That(daily.ClaimGift(), Is.Zero);
        }

        [Test]
        public void Forward_and_back_again_cannot_farm_gifts()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            int total = daily.ClaimGift();
            // Jump a day ahead, claim, then set the clock right again.
            daily.UpdateClock(Monday.AddDays(1), Utc);
            total += daily.ClaimGift();
            daily.UpdateClock(Monday.AddHours(1), Utc);
            total += daily.ClaimGift();
            daily.UpdateClock(Monday.AddHours(20), Utc);
            total += daily.ClaimGift();
            Assert.That(total, Is.EqualTo(6), "two gifts, not four");
            // Nothing more until the real clock passes the day jumped to.
            daily.UpdateClock(Monday.AddDays(2), Utc);
            Assert.That(daily.IsGiftReady, Is.True);
        }

        [Test]
        public void A_small_clock_correction_is_not_a_move_back()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            daily.UpdateClock(Monday.AddMinutes(-5), Utc);
            Assert.That(daily.HasClockMovedBack, Is.False);
        }

        [Test]
        public void Moving_the_clock_back_does_not_reset_missions()
        {
            DailyRewards daily = MakeDailyAt(Monday.AddDays(1));
            daily.AddMissionProgress(daily.Missions[0].Definition.kind, 1e9);
            daily.ClaimMission(0);
            daily.UpdateClock(Monday, Utc);
            Assert.That(daily.Missions[0].IsClaimed, Is.True);
        }

        // ─── missions ────────────────────────────────────────────────────

        [Test]
        public void Three_missions_a_day_of_different_kinds()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            Assert.That(daily.Missions.Count, Is.EqualTo(3));
            Assert.That(daily.Missions.Select(m => m.Definition.kind).Distinct().Count(), Is.EqualTo(3));
            Assert.That(daily.Missions.All(m => m.Definition.crystals > 0), Is.True);
        }

        [Test]
        public void The_same_day_draws_the_same_missions_and_a_new_day_draws_again()
        {
            string[] Ids(DateTime time) => MakeDailyAt(time).Missions.Select(m => m.Definition.id).ToArray();
            Assert.That(Ids(Monday.AddHours(5)), Is.EqualTo(Ids(Monday)));
            bool anyDifferent = Enumerable.Range(1, 7).Any(day => !Ids(Monday.AddDays(day)).SequenceEqual(Ids(Monday)));
            Assert.That(anyDifferent, Is.True);
        }

        [Test]
        public void Missions_count_progress_and_pay_once()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            Mission mission = daily.Missions[0];
            daily.AddMissionProgress(mission.Definition.kind, mission.Definition.target - 1);
            Assert.That(mission.IsComplete, Is.False);
            Assert.That(daily.ClaimMission(0), Is.Zero);
            daily.AddMissionProgress(mission.Definition.kind, 5);
            Assert.That(mission.Progress, Is.EqualTo(mission.Definition.target), "capped at the target");
            Assert.That(daily.ClaimMission(0), Is.EqualTo(mission.Definition.crystals));
            Assert.That(daily.ClaimMission(0), Is.Zero);
            Assert.That(daily.ClaimMission(7), Is.Zero);
        }

        [Test]
        public void A_new_day_resets_missions()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            daily.AddMissionProgress(daily.Missions[0].Definition.kind, 1e9);
            daily.UpdateClock(Monday.AddDays(1), Utc);
            Assert.That(daily.Missions.All(m => m.Progress == 0 && !m.IsClaimed), Is.True);
        }

        // ─── saving ──────────────────────────────────────────────────────

        [Test]
        public void Daily_progress_survives_save_and_load()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            daily.ClaimGift();
            daily.UpdateClock(Monday.AddDays(1), Utc);
            daily.ClaimGift();
            daily.AddMissionProgress(daily.Missions[1].Definition.kind, 1);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            daily.WriteTo(data);

            DailyRewards loaded = new DailyRewards(settings);
            loaded.ReadFrom(JsonUtility.FromJson<ColonySaveData>(JsonUtility.ToJson(data)));
            Assert.That(loaded.Streak, Is.EqualTo(2));
            Assert.That(loaded.IsGiftReady, Is.False);
            Assert.That(loaded.LatestSeenUtc, Is.EqualTo(Monday.AddDays(1)));
            Assert.That(loaded.Missions.Select(m => m.Definition.id), Is.EqualTo(daily.Missions.Select(m => m.Definition.id)));
            Assert.That(loaded.Missions[1].Progress, Is.EqualTo(1));
            // Loading then seeing the same day keeps the missions.
            loaded.UpdateClock(Monday.AddDays(1).AddHours(1), Utc);
            Assert.That(loaded.Missions[1].Progress, Is.EqualTo(1));
            // And the clock guard survives too.
            loaded.UpdateClock(Monday, Utc);
            Assert.That(loaded.HasClockMovedBack, Is.True);
        }

        [Test]
        public void A_version_6_save_starts_fresh_with_a_gift_ready()
        {
            ColonySaveData data = JsonUtility.FromJson<ColonySaveData>("{\"version\":6,\"credits\":10,\"crystals\":4}");
            DailyRewards daily = new DailyRewards(settings);
            daily.ReadFrom(data);
            daily.UpdateClock(Monday, Utc);
            Assert.That(daily.IsGiftReady, Is.True);
            Assert.That(daily.NextStreakDay, Is.EqualTo(1));
            Assert.That(daily.Missions.Count, Is.EqualTo(3));
        }

        [Test]
        public void The_save_version_is_at_least_7()
        {
            Assert.That(ColonySaveData.CurrentVersion, Is.GreaterThanOrEqualTo(7));
        }

        // ─── text and the real asset ─────────────────────────────────────

        [Test]
        public void Panel_text()
        {
            DailyRewards daily = MakeDailyAt(Monday);
            Assert.That(DailyPanel.FormatButtonText(daily), Is.EqualTo("Daily: gift ready!"));
            StringAssert.Contains("Day 1 of the week: 3 Crystals", DailyPanel.FormatGiftText(daily));
            daily.ClaimGift();
            Assert.That(DailyPanel.FormatButtonText(daily), Is.EqualTo("Daily: 0/3 missions"));
            StringAssert.Contains("D7:15", DailyPanel.FormatWeekText(daily));
            daily.AddMissionProgress(daily.Missions[0].Definition.kind, 1e9);
            Assert.That(DailyPanel.FormatButtonText(daily), Is.EqualTo("Daily: 1 reward ready!"));
        }

        [Test]
        public void The_real_daily_asset_is_set_up()
        {
            DailySettings asset = AssetDatabase.LoadAssetAtPath<DailySettings>("Assets/Data/DailySettings.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.MissionsPerDay, Is.EqualTo(3));
            Assert.That(asset.GiftByDay.Count, Is.EqualTo(7));
            Assert.That(asset.GetGift(7), Is.GreaterThan(asset.GetGift(6)));
            Assert.That(asset.MissionPool.Select(m => m.kind).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
            Assert.That(asset.MissionPool.Select(m => m.id).Distinct().Count(), Is.EqualTo(asset.MissionPool.Count));
        }
    }
}
