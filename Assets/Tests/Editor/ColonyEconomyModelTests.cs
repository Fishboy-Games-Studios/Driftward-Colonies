/*
╔═ ColonyEconomyModelTests.cs ══════════════════════════════════════════════════════════
║  tests · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.IO;
using Driftward.Economy;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;

namespace Driftward.Tests
{
    /*
    ┏━ ColonyEconomyModelTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the money math, offline pay, saving and number text
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   Window > General > Test Runner > EditMode
    */
    public class ColonyEconomyModelTests
    {
        private static EconomySettings DefaultSettings() => new EconomySettings
        {
            startingCredits = 0,
            baseProductionPerSecond = 1,
            productionPerUpgrade = 1,
            baseUpgradeCost = 10,
            upgradeCostGrowth = 1.15,
            maxOfflineHours = 8,
        };

        [Test]
        public void Earns_production_rate_times_seconds()
        {
            var model = new ColonyEconomyModel(DefaultSettings());
            model.Tick(60);
            Assert.That(model.Credits, Is.EqualTo(60).Within(1e-9));
        }

        [Test]
        public void Upgrade_is_refused_when_player_cannot_afford_it()
        {
            var model = new ColonyEconomyModel(DefaultSettings());
            model.Tick(9);
            Assert.That(model.TryBuyUpgrade(), Is.False);
            Assert.That(model.UpgradeLevel, Is.EqualTo(0));
            Assert.That(model.Credits, Is.EqualTo(9).Within(1e-9));
        }

        [Test]
        public void Upgrade_spends_credits_and_raises_production()
        {
            var model = new ColonyEconomyModel(DefaultSettings());
            model.Tick(10);
            Assert.That(model.TryBuyUpgrade(), Is.True);
            Assert.That(model.Credits, Is.EqualTo(0).Within(1e-9));
            Assert.That(model.UpgradeLevel, Is.EqualTo(1));
            Assert.That(model.ProductionPerSecond, Is.EqualTo(2).Within(1e-9));
        }

        [Test]
        public void Each_upgrade_costs_more_than_the_last()
        {
            var model = new ColonyEconomyModel(DefaultSettings());
            Assert.That(model.UpgradeCost, Is.EqualTo(10).Within(1e-9));
            model.Tick(1000);
            model.TryBuyUpgrade();
            Assert.That(model.UpgradeCost, Is.EqualTo(11.5).Within(1e-9));
            model.TryBuyUpgrade();
            Assert.That(model.UpgradeCost, Is.EqualTo(13.225).Within(1e-9));
        }

        [Test]
        public void Offline_earnings_pay_for_time_away()
        {
            var model = new ColonyEconomyModel(DefaultSettings());
            double earned = model.ApplyOfflineEarnings(TimeSpan.FromMinutes(10));
            Assert.That(earned, Is.EqualTo(600).Within(1e-9));
            Assert.That(model.Credits, Is.EqualTo(600).Within(1e-9));
        }

        [Test]
        public void Offline_earnings_are_capped()
        {
            var model = new ColonyEconomyModel(DefaultSettings());
            double earned = model.ApplyOfflineEarnings(TimeSpan.FromDays(3));
            Assert.That(earned, Is.EqualTo(8 * 3600).Within(1e-9));
        }

        [Test]
        public void Clock_moved_backwards_earns_nothing()
        {
            var model = new ColonyEconomyModel(DefaultSettings());
            Assert.That(model.ApplyOfflineEarnings(TimeSpan.FromHours(-2)), Is.EqualTo(0));
            Assert.That(model.Credits, Is.EqualTo(0));
        }

        [Test]
        public void Save_and_load_round_trip_keeps_progress()
        {
            string path = Path.Combine(Path.GetTempPath(), $"driftward_test_{Guid.NewGuid():N}.json");
            try
            {
                var model = new ColonyEconomyModel(DefaultSettings());
                model.Tick(100);
                model.TryBuyUpgrade();
                var savedAt = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

                SaveSystem.Save(model.ToSaveData(savedAt), path);
                // Save a second time to exercise replacing an existing file.
                SaveSystem.Save(model.ToSaveData(savedAt), path);
                ColonySaveData loaded = SaveSystem.Load(path);

                var restored = new ColonyEconomyModel(DefaultSettings());
                restored.LoadFrom(loaded);
                Assert.That(restored.Credits, Is.EqualTo(model.Credits).Within(1e-9));
                Assert.That(restored.UpgradeLevel, Is.EqualTo(1));
                Assert.That(loaded.SavedAtUtc, Is.EqualTo(savedAt));
                Assert.That(loaded.version, Is.EqualTo(ColonySaveData.CurrentVersion));
            }
            finally
            {
                SaveSystem.Delete(path);
            }
        }

        [Test]
        public void Missing_save_file_loads_as_null()
        {
            string path = Path.Combine(Path.GetTempPath(), $"driftward_missing_{Guid.NewGuid():N}.json");
            Assert.That(SaveSystem.Load(path), Is.Null);
        }

        [TestCase(0, "0")]
        [TestCase(999.9, "999")]
        [TestCase(1234, "1.23K")]
        [TestCase(12345, "12.3K")]
        [TestCase(999999, "999K")]
        [TestCase(3400000, "3.40M")]
        [TestCase(2.5e9, "2.50B")]
        public void Big_numbers_are_shortened(double value, string expected)
        {
            Assert.That(ColonyHUD.FormatNumber(value), Is.EqualTo(expected));
        }

        [TestCase(45, "45s")]
        [TestCase(12 * 60 + 30, "12m")]
        [TestCase(2 * 3600 + 5 * 60, "2h 5m")]
        [TestCase(8 * 3600, "8h")]
        [TestCase(30 * 3600, "30h")]
        public void Time_away_is_shown_briefly(int seconds, string expected)
        {
            Assert.That(ColonyHUD.FormatDuration(TimeSpan.FromSeconds(seconds)), Is.EqualTo(expected));
        }

        [Test]
        public void Welcome_back_message_shows_time_and_earnings()
        {
            string message = ColonyHUD.WelcomeBackMessage(7500, TimeSpan.FromMinutes(125));
            Assert.That(message, Is.EqualTo("Welcome back!\nYou were away 2h 5m\nand earned 7.50K credits."));
        }
    }
}
