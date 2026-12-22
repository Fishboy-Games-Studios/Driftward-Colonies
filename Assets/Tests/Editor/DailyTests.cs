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
    // The daily login gift, daily missions, the clock guard and their save data.
    public class DailyTests
    {
        private static readonly TimeSpan Utc = TimeSpan.Zero;
        private static readonly DateTime Monday = new DateTime(2027, 1, 4, 9, 0, 0, DateTimeKind.Utc);

        private DailySettings settings;

        [SetUp]
        public void SetUp() => settings = DailySettings.CreateDefault();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(settings);

        private DailyRewards At(DateTime utc)
        {
            DailyRewards d = new DailyRewards(settings);
            d.Observe(utc, Utc);
            return d;
        }

        // ─── login gift ──────────────────────────────────────────────────

        [Test]
        public void The_gift_comes_once_a_day()
        {
            DailyRewards d = At(Monday);
            Assert.That(d.GiftReady, Is.True);
            Assert.That(d.ClaimGift(), Is.EqualTo(3));
            Assert.That(d.GiftReady, Is.False);
            Assert.That(d.ClaimGift(), Is.Zero);
            d.Observe(Monday.AddHours(10), Utc);
            Assert.That(d.GiftReady, Is.False, "still Monday");
            d.Observe(Monday.AddDays(1), Utc);
            Assert.That(d.GiftReady, Is.True);
        }

        [Test]
        public void Day_7_of_a_streak_is_bigger_and_then_the_week_starts_again()
        {
            DailyRewards d = At(Monday);
            int[] paid = Enumerable.Range(0, 8).Select(day =>
            {
                d.Observe(Monday.AddDays(day), Utc);
                return d.ClaimGift();
            }).ToArray();
            Assert.That(paid, Is.EqualTo(new[] { 3, 3, 4, 4, 5, 5, 15, 3 }));
            Assert.That(paid[6], Is.GreaterThan(paid.Take(6).Max()));
        }

        [Test]
        public void A_missed_day_starts_the_streak_again()
        {
            DailyRewards d = At(Monday);
            d.ClaimGift();
            d.Observe(Monday.AddDays(1), Utc);
            d.ClaimGift();
            d.Observe(Monday.AddDays(3), Utc);
            Assert.That(d.NextStreakDay, Is.EqualTo(1));
            Assert.That(d.ClaimGift(), Is.EqualTo(3));
        }

        [Test]
        public void Days_follow_the_local_calendar()
        {
            // 23:30 UTC is already the next day at UTC+2.
            DateTime late = new DateTime(2027, 1, 4, 23, 30, 0, DateTimeKind.Utc);
            Assert.That(DailyRewards.DayNumber(late, TimeSpan.FromHours(2)), Is.EqualTo(DailyRewards.DayNumber(late, Utc) + 1));
        }

        // ─── clock guard ─────────────────────────────────────────────────

        [Test]
        public void Moving_the_clock_back_gives_nothing_new()
        {
            DailyRewards d = At(Monday.AddDays(1));
            d.ClaimGift();
            int today = d.Today;
            d.Observe(Monday, Utc);
            Assert.That(d.ClockMovedBack, Is.True);
            Assert.That(d.Today, Is.EqualTo(today), "the day is held");
            Assert.That(d.GiftReady, Is.False);
            Assert.That(d.ClaimGift(), Is.Zero);
        }

        [Test]
        public void Forward_and_back_again_cannot_farm_gifts()
        {
            DailyRewards d = At(Monday);
            int total = d.ClaimGift();
            // Jump a day ahead, claim, then set the clock right again.
            d.Observe(Monday.AddDays(1), Utc);
            total += d.ClaimGift();
            d.Observe(Monday.AddHours(1), Utc);
            total += d.ClaimGift();
            d.Observe(Monday.AddHours(20), Utc);
            total += d.ClaimGift();
            Assert.That(total, Is.EqualTo(6), "two gifts, not four");
            // Nothing more until the real clock passes the day jumped to.
            d.Observe(Monday.AddDays(2), Utc);
            Assert.That(d.GiftReady, Is.True);
        }

        [Test]
        public void A_small_clock_correction_is_not_a_move_back()
        {
            DailyRewards d = At(Monday);
            d.Observe(Monday.AddMinutes(-5), Utc);
            Assert.That(d.ClockMovedBack, Is.False);
        }

        [Test]
        public void Moving_the_clock_back_does_not_reset_missions()
        {
            DailyRewards d = At(Monday.AddDays(1));
            d.Record(d.Missions[0].Definition.kind, 1e9);
            d.ClaimMission(0);
            d.Observe(Monday, Utc);
            Assert.That(d.Missions[0].Claimed, Is.True);
        }

        // ─── missions ────────────────────────────────────────────────────

        [Test]
        public void Three_missions_a_day_of_different_kinds()
        {
            DailyRewards d = At(Monday);
            Assert.That(d.Missions.Count, Is.EqualTo(3));
            Assert.That(d.Missions.Select(m => m.Definition.kind).Distinct().Count(), Is.EqualTo(3));
            Assert.That(d.Missions.All(m => m.Definition.crystals > 0), Is.True);
        }

        [Test]
        public void The_same_day_draws_the_same_missions_and_a_new_day_draws_again()
        {
            string[] Ids(DateTime t) => At(t).Missions.Select(m => m.Definition.id).ToArray();
            Assert.That(Ids(Monday.AddHours(5)), Is.EqualTo(Ids(Monday)));
            bool anyDifferent = Enumerable.Range(1, 7).Any(day => !Ids(Monday.AddDays(day)).SequenceEqual(Ids(Monday)));
            Assert.That(anyDifferent, Is.True);
        }

        [Test]
        public void Missions_count_progress_and_pay_once()
        {
            DailyRewards d = At(Monday);
            Mission m = d.Missions[0];
            d.Record(m.Definition.kind, m.Definition.target - 1);
            Assert.That(m.IsComplete, Is.False);
            Assert.That(d.ClaimMission(0), Is.Zero);
            d.Record(m.Definition.kind, 5);
            Assert.That(m.Progress, Is.EqualTo(m.Definition.target), "capped at the target");
            Assert.That(d.ClaimMission(0), Is.EqualTo(m.Definition.crystals));
            Assert.That(d.ClaimMission(0), Is.Zero);
            Assert.That(d.ClaimMission(7), Is.Zero);
        }

        [Test]
        public void A_new_day_resets_missions()
        {
            DailyRewards d = At(Monday);
            d.Record(d.Missions[0].Definition.kind, 1e9);
            d.Observe(Monday.AddDays(1), Utc);
            Assert.That(d.Missions.All(m => m.Progress == 0 && !m.Claimed), Is.True);
        }

        // ─── saving ──────────────────────────────────────────────────────

        [Test]
        public void Daily_progress_survives_save_and_load()
        {
            DailyRewards d = At(Monday);
            d.ClaimGift();
            d.Observe(Monday.AddDays(1), Utc);
            d.ClaimGift();
            d.Record(d.Missions[1].Definition.kind, 1);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            d.WriteTo(data);

            DailyRewards loaded = new DailyRewards(settings);
            loaded.ReadFrom(JsonUtility.FromJson<ColonySaveData>(JsonUtility.ToJson(data)));
            Assert.That(loaded.Streak, Is.EqualTo(2));
            Assert.That(loaded.GiftReady, Is.False);
            Assert.That(loaded.LatestSeenUtc, Is.EqualTo(Monday.AddDays(1)));
            Assert.That(loaded.Missions.Select(m => m.Definition.id), Is.EqualTo(d.Missions.Select(m => m.Definition.id)));
            Assert.That(loaded.Missions[1].Progress, Is.EqualTo(1));
            // Loading then seeing the same day keeps the missions.
            loaded.Observe(Monday.AddDays(1).AddHours(1), Utc);
            Assert.That(loaded.Missions[1].Progress, Is.EqualTo(1));
            // And the clock guard survives too.
            loaded.Observe(Monday, Utc);
            Assert.That(loaded.ClockMovedBack, Is.True);
        }

        [Test]
        public void A_version_6_save_starts_fresh_with_a_gift_ready()
        {
            ColonySaveData data = JsonUtility.FromJson<ColonySaveData>("{\"version\":6,\"credits\":10,\"crystals\":4}");
            DailyRewards d = new DailyRewards(settings);
            d.ReadFrom(data);
            d.Observe(Monday, Utc);
            Assert.That(d.GiftReady, Is.True);
            Assert.That(d.NextStreakDay, Is.EqualTo(1));
            Assert.That(d.Missions.Count, Is.EqualTo(3));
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
            DailyRewards d = At(Monday);
            Assert.That(DailyPanel.ButtonText(d), Is.EqualTo("Daily: gift ready!"));
            StringAssert.Contains("Day 1 of the week: 3 Crystals", DailyPanel.GiftText(d));
            d.ClaimGift();
            Assert.That(DailyPanel.ButtonText(d), Is.EqualTo("Daily: 0/3 missions"));
            StringAssert.Contains("D7:15", DailyPanel.WeekText(d));
            d.Record(d.Missions[0].Definition.kind, 1e9);
            Assert.That(DailyPanel.ButtonText(d), Is.EqualTo("Daily: 1 reward ready!"));
        }

        [Test]
        public void The_real_daily_asset_is_set_up()
        {
            DailySettings asset = AssetDatabase.LoadAssetAtPath<DailySettings>("Assets/Data/DailySettings.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.MissionsPerDay, Is.EqualTo(3));
            Assert.That(asset.GiftByDay.Count, Is.EqualTo(7));
            Assert.That(asset.GiftFor(7), Is.GreaterThan(asset.GiftFor(6)));
            Assert.That(asset.MissionPool.Select(m => m.kind).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
            Assert.That(asset.MissionPool.Select(m => m.id).Distinct().Count(), Is.EqualTo(asset.MissionPool.Count));
        }
    }
}
