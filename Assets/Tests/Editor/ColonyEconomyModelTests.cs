/*
╔═ ColonyEconomyModelTests.cs ══════════════════════════════════════════════════════════
║  tests · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.IO;
using Driftward.Economy;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;
using UnityEngine;

namespace Driftward.Tests
{
    /*
    ┏━ ColonyEconomyModelTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the economy model on small rosters, not the real catalog
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class ColonyEconomyModelTests
    {
        private const string Version1Json =
            "{\"version\":1,\"credits\":50.0,\"upgradeLevel\":3,\"savedAtUtcTicks\":639013248000000000}";

        private static EconomySettings MakeSettings(double startingCredits = 50) => new EconomySettings
        {
            startingCredits = startingCredits,
            maxOfflineHours = 8,
        };

        private static ResourceAmount MakeAmount(ResourceType resource, double amount) => new ResourceAmount(resource, amount);

        private static List<ResourceAmount> MakeAmounts(params ResourceAmount[] items) => new List<ResourceAmount>(items);

        private static BuildingDefinition MakeBuilding(string id, double cost, double growth, List<ResourceAmount> uses, List<ResourceAmount> makes, double credits = 0) =>
            new BuildingDefinition { id = id, displayName = id, baseCost = cost, costGrowth = growth, uses = uses, makes = makes, creditsPerSecond = credits };

        // A small copy of the real chain: HQ, then Solar -> Ice -> Farm -> Hab.
        private static List<BuildingDefinition> MakeRoster() => new List<BuildingDefinition>
        {
            new BuildingDefinition { id = "hq", displayName = "HQ", isPurchasable = false, startingCount = 1, creditsPerSecond = 3 },
            MakeBuilding("solar", 10, 1.12, MakeAmounts(), MakeAmounts(MakeAmount(ResourceType.Sunlight, 4))),
            MakeBuilding("ice", 25, 1.13, MakeAmounts(MakeAmount(ResourceType.Sunlight, 2)), MakeAmounts(MakeAmount(ResourceType.Water, 3))),
            MakeBuilding("farm", 60, 1.13, MakeAmounts(MakeAmount(ResourceType.Sunlight, 2), MakeAmount(ResourceType.Water, 2)), MakeAmounts(MakeAmount(ResourceType.Harvest, 3))),
            MakeBuilding("hab", 150, 1.14, MakeAmounts(MakeAmount(ResourceType.Sunlight, 1), MakeAmount(ResourceType.Water, 1), MakeAmount(ResourceType.Harvest, 2)), MakeAmounts(MakeAmount(ResourceType.Colonists, 5)), 10),
        };

        // A plain chain for checking slowdowns: Gen makes Sunlight, Pump turns it
        // into Water, Grow turns that into Harvest, Eat turns that into credits.
        private static List<BuildingDefinition> MakeChainRoster() => new List<BuildingDefinition>
        {
            MakeBuilding("gen", 1, 1, MakeAmounts(), MakeAmounts(MakeAmount(ResourceType.Sunlight, 2))),
            MakeBuilding("pump", 1, 1, MakeAmounts(MakeAmount(ResourceType.Sunlight, 2)), MakeAmounts(MakeAmount(ResourceType.Water, 2))),
            MakeBuilding("grow", 1, 1, MakeAmounts(MakeAmount(ResourceType.Water, 2)), MakeAmounts(MakeAmount(ResourceType.Harvest, 2))),
            MakeBuilding("eat", 1, 1, MakeAmounts(MakeAmount(ResourceType.Harvest, 2)), MakeAmounts(), 10),
        };

        private static ColonyEconomyModel MakeModel(List<BuildingDefinition> roster = null, double credits = 50) =>
            new ColonyEconomyModel(MakeSettings(credits), roster ?? MakeRoster());

        /*
        ┌─ ColonyEconomyModelTests ───────────────────────
        │  sets building counts through a save record
        ├─ example ───────────────────────────────────────
        │      0 credits, ("solar", 3)  →  3 solar owned, 0 credits
        */
        private static void SetCounts(ColonyEconomyModel model, double credits, params (string id, int count)[] counts)
        {
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits };
            foreach ((string id, int count) in counts)
            {
                data.buildings.Add(new BuildingSaveEntry { id = id, count = count });
            }

            model.LoadFrom(data);
        }

        private static void Buy(ColonyEconomyModel model, int index, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Assert.That(model.TryBuy(index), Is.True, $"buying #{i + 1} of building {index}");
            }
        }

        // ---------- New game ----------

        [Test]
        public void A_new_game_starts_with_50_credits_and_the_HQ()
        {
            ColonyEconomyModel model = MakeModel();
            Assert.That(model.Credits, Is.EqualTo(50).Within(1e-9));
            Assert.That(model.GetOwned(0), Is.EqualTo(1));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(3).Within(1e-9));
            model.Tick(10);
            Assert.That(model.Credits, Is.EqualTo(80).Within(1e-9));
        }

        [Test]
        public void The_HQ_cannot_be_bought()
        {
            ColonyEconomyModel model = MakeModel(credits: 1e9);
            Assert.That(model.IsPurchasable(0), Is.False);
            Assert.That(model.CanAfford(0), Is.False);
            Assert.That(model.TryBuy(0), Is.False);
            Assert.That(model.GetOwned(0), Is.EqualTo(1));
        }

        [Test]
        public void An_empty_catalog_still_works()
        {
            ColonyEconomyModel model = new ColonyEconomyModel(MakeSettings(), null);
            Assert.That(model.BuildingCount, Is.EqualTo(0));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(0));
            Assert.That(model.TryBuy(0), Is.False);
        }

        // ---------- Supply, demand and efficiency ----------

        [Test]
        public void Satisfaction_is_supply_over_demand_capped_at_100_percent()
        {
            ColonyEconomyModel model = MakeModel();
            SetCounts(model, 0, ("solar", 1), ("ice", 4)); // 4 Sunlight made, 8 needed.
            Assert.That(model.GetSupply(ResourceType.Sunlight), Is.EqualTo(4).Within(1e-9));
            Assert.That(model.GetDemand(ResourceType.Sunlight), Is.EqualTo(8).Within(1e-9));
            Assert.That(model.GetSatisfaction(ResourceType.Sunlight), Is.EqualTo(0.5).Within(1e-9));

            SetCounts(model, 0, ("solar", 5), ("ice", 4)); // 20 made, 8 needed.
            Assert.That(model.GetSatisfaction(ResourceType.Sunlight), Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void Something_nobody_uses_counts_as_satisfied()
        {
            ColonyEconomyModel model = MakeModel();
            Assert.That(model.GetDemand(ResourceType.Ore), Is.EqualTo(0));
            Assert.That(model.GetSatisfaction(ResourceType.Ore), Is.EqualTo(1));
        }

        [Test]
        public void A_building_runs_at_its_scarcest_input()
        {
            ColonyEconomyModel model = MakeModel();
            // Sunlight: 8 made, 4 needed (fine). Water: none made, 2 needed (0%).
            SetCounts(model, 0, ("solar", 2), ("farm", 1));
            Assert.That(model.GetEfficiency(3), Is.EqualTo(0).Within(1e-9));

            // Add one Ice Extractor: Water 3 made, 2 needed. Sunlight 8 made, 6 needed.
            SetCounts(model, 0, ("solar", 2), ("ice", 1), ("farm", 1));
            Assert.That(model.GetEfficiency(3), Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void A_power_shortage_slows_water_then_food_then_credits()
        {
            ColonyEconomyModel model = MakeModel(MakeChainRoster());
            SetCounts(model, 0, ("gen", 1), ("pump", 2), ("grow", 2), ("eat", 2));

            // Sunlight: 2 made, 4 needed, so pumps run at 50%.
            Assert.That(model.GetSatisfaction(ResourceType.Sunlight), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(model.GetEfficiency(1), Is.EqualTo(0.5).Within(1e-9));
            // Water: 2 x 2 x 50% = 2 made, 4 needed, so growers run at 50%.
            Assert.That(model.GetSupply(ResourceType.Water), Is.EqualTo(2).Within(1e-9));
            Assert.That(model.GetEfficiency(2), Is.EqualTo(0.5).Within(1e-9));
            // Harvest: 2 made, 4 needed, so eaters run at 50%: 2 x 10 x 50% = 10 credits/sec.
            Assert.That(model.GetSupply(ResourceType.Harvest), Is.EqualTo(2).Within(1e-9));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(10).Within(1e-9));

            // One more generator fixes the whole chain.
            SetCounts(model, 0, ("gen", 2), ("pump", 2), ("grow", 2), ("eat", 2));
            Assert.That(model.GetEfficiency(1), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.GetEfficiency(2), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.GetEfficiency(3), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(20).Within(1e-9));
        }

        [Test]
        public void Rates_are_the_same_whatever_order_the_catalog_is_in()
        {
            List<BuildingDefinition> reversed = MakeChainRoster();
            reversed.Reverse();
            ColonyEconomyModel model = MakeModel(reversed);
            SetCounts(model, 0, ("gen", 1), ("pump", 2), ("grow", 2), ("eat", 2));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(10).Within(1e-9));
        }

        [Test]
        public void A_fed_hab_dome_earns_its_credits()
        {
            ColonyEconomyModel model = MakeModel();
            // Enough of everything for one Hab Dome: Sunlight 4+... made 12, needed 2+2+1 = 5.
            SetCounts(model, 0, ("solar", 3), ("ice", 1), ("farm", 1), ("hab", 1));
            Assert.That(model.GetEfficiency(4), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(3 + 10).Within(1e-9));
            Assert.That(model.GetSupply(ResourceType.Colonists), Is.EqualTo(5).Within(1e-9));
        }

        // ---------- Buying and unlocking ----------

        [Test]
        public void Buying_is_refused_when_player_cannot_afford_it()
        {
            ColonyEconomyModel model = MakeModel(credits: 9);
            Assert.That(model.TryBuy(1), Is.False);
            Assert.That(model.GetOwned(1), Is.EqualTo(0));
            Assert.That(model.Credits, Is.EqualTo(9).Within(1e-9));
        }

        [Test]
        public void A_bad_building_number_buys_nothing()
        {
            ColonyEconomyModel model = MakeModel(credits: 1000);
            Assert.That(model.TryBuy(-1), Is.False);
            Assert.That(model.TryBuy(99), Is.False);
            Assert.That(model.Credits, Is.EqualTo(1000).Within(1e-9));
        }

        [Test]
        public void Each_building_costs_more_than_the_last()
        {
            ColonyEconomyModel model = MakeModel(credits: 1000);
            Assert.That(model.GetCost(1), Is.EqualTo(10).Within(1e-9));
            Buy(model, 1, 1);
            Assert.That(model.GetCost(1), Is.EqualTo(11.2).Within(1e-9));
            Buy(model, 1, 1);
            Assert.That(model.GetCost(1), Is.EqualTo(12.544).Within(1e-9));
            Assert.That(model.Credits, Is.EqualTo(1000 - 10 - 11.2).Within(1e-9));
            // Buying one building doesn't change another's price.
            Assert.That(model.GetCost(2), Is.EqualTo(25).Within(1e-9));
        }

        [Test]
        public void The_first_buyable_building_is_always_unlocked()
        {
            ColonyEconomyModel model = MakeModel();
            Assert.That(model.IsUnlocked(0), Is.True, "the HQ is always shown");
            Assert.That(model.IsUnlocked(1), Is.True);
            Assert.That(model.IsUnlocked(2), Is.False);
        }

        [Test]
        public void The_next_building_unlocks_at_3_of_the_one_before()
        {
            ColonyEconomyModel model = MakeModel(credits: 1e6);
            Buy(model, 1, 2);
            Assert.That(model.IsUnlocked(2), Is.False);
            Assert.That(model.TryBuy(2), Is.False, "a locked building can't be bought");
            Assert.That(model.CanAfford(2), Is.False, "a locked building's button stays grey");

            Buy(model, 1, 1);
            Assert.That(model.IsUnlocked(2), Is.True);
            Assert.That(model.IsUnlocked(3), Is.False);
            Buy(model, 2, 3);
            Assert.That(model.IsUnlocked(3), Is.True);
        }

        [Test]
        public void An_owned_building_stays_unlocked_if_the_rule_changes()
        {
            ColonyEconomyModel model = MakeModel();
            SetCounts(model, 0, ("farm", 2));
            Assert.That(model.IsUnlocked(3), Is.True);
        }

        [Test]
        public void The_unlock_count_comes_from_the_rules()
        {
            ColonyEconomyModel model = new ColonyEconomyModel(MakeSettings(1e6), MakeRoster(), new BuildingRules(1, new[] { 25 }));
            Buy(model, 1, 1);
            Assert.That(model.IsUnlocked(2), Is.True);
        }

        // ---------- Milestones ----------

        [TestCase(1, 1)]
        [TestCase(24, 1)]
        [TestCase(25, 2)]
        [TestCase(49, 2)]
        [TestCase(50, 4)]
        [TestCase(99, 4)]
        [TestCase(100, 8)]
        [TestCase(199, 8)]
        [TestCase(200, 16)]
        [TestCase(300, 16)]
        public void Milestones_at_25_50_100_200_each_double_output(int count, double expectedMultiplier)
        {
            ColonyEconomyModel model = MakeModel(MakeChainRoster());
            SetCounts(model, 0, ("gen", count));

            Assert.That(model.GetMultiplier(0), Is.EqualTo(expectedMultiplier).Within(1e-9));
            Assert.That(model.GetSupply(ResourceType.Sunlight), Is.EqualTo(count * 2 * expectedMultiplier).Within(1e-9));
        }

        [Test]
        public void Milestones_double_credits_too()
        {
            ColonyEconomyModel model = MakeModel(MakeChainRoster());
            SetCounts(model, 0, ("gen", 50), ("pump", 50), ("grow", 50), ("eat", 25));
            // Harvest is plentiful, so all 25 eaters run fully: 25 x 10 x2 bonus.
            Assert.That(model.CreditsPerSecond, Is.EqualTo(25 * 10 * 2).Within(1e-9));
        }

        [TestCase(0, 25, 0f)]
        [TestCase(10, 25, 0.4f)]
        [TestCase(25, 50, 0f)]
        [TestCase(30, 50, 0.2f)]
        [TestCase(75, 100, 0.5f)]
        [TestCase(150, 200, 0.5f)]
        [TestCase(200, -1, 1f)]
        public void Shows_the_next_bonus_and_progress_to_it(int count, int expectedNext, float expectedProgress)
        {
            ColonyEconomyModel model = MakeModel(MakeChainRoster());
            SetCounts(model, 0, ("gen", count));
            Assert.That(model.GetNextMilestone(0), Is.EqualTo(expectedNext));
            Assert.That(model.GetMilestoneProgress(0), Is.EqualTo(expectedProgress).Within(1e-6));
        }

        [Test]
        public void Milestones_in_the_wrong_order_are_sorted()
        {
            BuildingRules rules = new BuildingRules(3, new[] { 50, 0, 25, 25 });
            Assert.That(rules.Milestones, Is.EqualTo(new[] { 25, 50 }));
        }

        // ---------- Offline earnings ----------

        [Test]
        public void Offline_earnings_pay_credits_per_second_for_time_away()
        {
            ColonyEconomyModel model = MakeModel();
            SetCounts(model, 0, ("solar", 3), ("ice", 1), ("farm", 1), ("hab", 1)); // 13 credits/sec
            double earned = model.ApplyOfflineEarnings(TimeSpan.FromMinutes(10));
            Assert.That(earned, Is.EqualTo(13 * 600).Within(1e-6));
            Assert.That(model.Credits, Is.EqualTo(13 * 600).Within(1e-6));
        }

        [Test]
        public void Offline_earnings_are_capped_at_8_hours()
        {
            ColonyEconomyModel model = MakeModel(credits: 0);
            double earned = model.ApplyOfflineEarnings(TimeSpan.FromDays(3));
            Assert.That(earned, Is.EqualTo(3 * 8 * 3600).Within(1e-6));
        }

        [Test]
        public void Clock_moved_backwards_earns_nothing()
        {
            ColonyEconomyModel model = MakeModel(credits: 0);
            Assert.That(model.ApplyOfflineEarnings(TimeSpan.FromHours(-2)), Is.EqualTo(0));
            Assert.That(model.Credits, Is.EqualTo(0));
        }

        // ---------- Saving ----------

        [Test]
        public void Save_and_load_round_trip_keeps_progress()
        {
            string path = Path.Combine(Path.GetTempPath(), $"driftward_test_{Guid.NewGuid():N}.json");
            try
            {
                ColonyEconomyModel model = MakeModel(credits: 500);
                Buy(model, 1, 3);
                Buy(model, 2, 1);
                DateTime savedAt = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

                SaveSystem.Save(model.CreateSaveData(savedAt), path);
                // Save a second time to exercise replacing an existing file.
                SaveSystem.Save(model.CreateSaveData(savedAt), path);
                ColonySaveData loaded = SaveSystem.Load(path);

                ColonyEconomyModel restored = MakeModel();
                restored.LoadFrom(loaded);
                Assert.That(restored.Credits, Is.EqualTo(model.Credits).Within(1e-9));
                Assert.That(restored.GetOwned(1), Is.EqualTo(3));
                Assert.That(restored.GetOwned(2), Is.EqualTo(1));
                Assert.That(restored.CreditsPerSecond, Is.EqualTo(model.CreditsPerSecond).Within(1e-9));
                Assert.That(loaded.SavedAtUtc, Is.EqualTo(savedAt));
                Assert.That(loaded.version, Is.EqualTo(ColonySaveData.CurrentVersion));
            }
            finally
            {
                SaveSystem.RemoveSave(path);
            }
        }

        [Test]
        public void Saves_still_load_after_the_catalog_is_reordered()
        {
            ColonyEconomyModel model = MakeModel(credits: 500);
            Buy(model, 1, 3);
            Buy(model, 2, 1);
            ColonySaveData data = model.CreateSaveData(DateTime.UtcNow);

            List<BuildingDefinition> reordered = MakeRoster();
            reordered.Reverse();
            ColonyEconomyModel restored = MakeModel(reordered);
            restored.LoadFrom(data);

            Assert.That(restored.GetDefinition(3).id, Is.EqualTo("solar"));
            Assert.That(restored.GetOwned(3), Is.EqualTo(3));
            Assert.That(restored.GetOwned(2), Is.EqualTo(1));
        }

        [Test]
        public void Buildings_missing_from_the_catalog_are_skipped_on_load()
        {
            ColonyEconomyModel model = MakeModel();
            SetCounts(model, 5, ("removed_building", 7), ("solar", 3));
            Assert.That(model.GetOwned(1), Is.EqualTo(3));
            Assert.That(model.Credits, Is.EqualTo(5).Within(1e-9));
        }

        [Test]
        public void The_HQ_count_is_never_taken_from_a_save()
        {
            ColonyEconomyModel model = MakeModel();
            SetCounts(model, 0, ("hq", 40));
            Assert.That(model.GetOwned(0), Is.EqualTo(1));
        }

        [Test]
        public void Old_version_1_saves_get_their_upgrade_credits_back()
        {
            // Version 1 had one upgrade costing 10, then 15% more each level.
            ColonySaveData data = JsonUtility.FromJson<ColonySaveData>(Version1Json);

            ColonyEconomyModel model = MakeModel();
            model.LoadFrom(data);

            Assert.That(model.Credits, Is.EqualTo(50 + 10 + 11.5 + 13.225).Within(1e-9));
            Assert.That(model.GetOwned(0), Is.EqualTo(1), "the HQ is there");
            Assert.That(model.GetOwned(1), Is.EqualTo(0), "no buildings are made up");
            Assert.That(model.CreditsPerSecond, Is.EqualTo(3).Within(1e-9));
        }

        [Test]
        public void Missing_save_file_loads_as_null()
        {
            string path = Path.Combine(Path.GetTempPath(), $"driftward_missing_{Guid.NewGuid():N}.json");
            Assert.That(SaveSystem.Load(path), Is.Null);
        }

        // ---------- Text on screen ----------

        [Test]
        public void A_building_row_explains_what_it_uses_and_makes()
        {
            List<BuildingDefinition> colony = MakeRoster();
            Assert.That(BuildingRow.FormatFlowLine(colony[1]), Is.EqualTo("Makes 4 Sunlight /sec each"));
            Assert.That(BuildingRow.FormatFlowLine(colony[3]), Is.EqualTo("Uses 2 Sunlight, 2 Water  ->  Makes 3 Harvest /sec each"));
            Assert.That(BuildingRow.FormatFlowLine(colony[4]),
                Is.EqualTo("Uses 1 Sunlight, 1 Water, 2 Harvest  ->  Makes 5 Colonists, 10 credits /sec each"));
        }

        [Test]
        public void The_resource_bar_is_red_when_short_and_green_when_not()
        {
            ColonyEconomyModel model = MakeModel();
            SetCounts(model, 0, ("solar", 1), ("ice", 4));
            string line = ColonyHUD.FormatResourceLine(model);
            StringAssert.Contains("<color=#C62828>Sunlight 4/8</color>", line);
            StringAssert.Contains("<color=#666666>Water 6</color>", line);

            SetCounts(model, 0, ("solar", 2), ("ice", 4));
            StringAssert.Contains("<color=#1E8A3E>Sunlight 8/8</color>", ColonyHUD.FormatResourceLine(model));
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
            string message = ColonyHUD.FormatWelcomeBackMessage(7500, TimeSpan.FromMinutes(125));
            Assert.That(message, Is.EqualTo("Welcome back!\nYou were away 2h 5m\nand earned 7.50K credits."));
        }
    }
}
