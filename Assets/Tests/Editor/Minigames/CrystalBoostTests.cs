/*
╔═ CrystalBoostTests.cs ════════════════════════════════════════════════════════════════
║  tests · minigames
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Economy;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;

namespace Driftward.Tests.Minigames
{
    // Crystals and what they buy: Sunny Spell and Time Skip.
    public class CrystalBoostTests
    {
        // One building that earns 10 credits a second.
        private static ColonyEconomyModel Model(int crystals = 0)
        {
            List<BuildingDefinition> buildings = new List<BuildingDefinition>
            {
                new BuildingDefinition { id = "pod", displayName = "Landing Pod", purchasable = false, startingCount = 1, creditsPerSecond = 10 },
            };
            BoostSettings boosts = new BoostSettings { sunnySpellCost = 25, sunnySpellMinutes = 10, sunnySpellMultiplier = 2, timeSkipCost = 60, timeSkipMinutes = 30 };
            BuildingRules rules = new BuildingRules(3, new[] { 25 }, null, null, null, boosts);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings { startingCredits = 0 }, buildings, rules);
            model.AddCrystals(crystals);
            return model;
        }

        [Test]
        public void Crystals_add_up_and_can_only_be_spent_if_there_are_enough()
        {
            ColonyEconomyModel model = Model();
            model.AddCrystals(7);
            model.AddCrystals(-5);
            Assert.That(model.Crystals, Is.EqualTo(7));
            Assert.That(model.TrySpendCrystals(8), Is.False);
            Assert.That(model.TrySpendCrystals(7), Is.True);
            Assert.That(model.Crystals, Is.EqualTo(0));
        }

        [Test]
        public void Sunny_Spell_doubles_credits_for_10_minutes()
        {
            ColonyEconomyModel model = Model(30);
            Assert.That(model.TryBuySunnySpell(), Is.True);
            Assert.That(model.Crystals, Is.EqualTo(5));
            Assert.That(model.BoostedCreditsPerSecond, Is.EqualTo(20).Within(1e-9));
            Assert.That(model.CreditsPerSecond, Is.EqualTo(10).Within(1e-9), "the base rate doesn't change");

            // 10 minutes doubled, then 5 at the normal rate, in one step.
            model.Tick(15 * 60);
            Assert.That(model.Credits, Is.EqualTo(600 * 20 + 300 * 10).Within(1e-6));
            Assert.That(model.IsSunny, Is.False);
            Assert.That(model.BoostedCreditsPerSecond, Is.EqualTo(10).Within(1e-9));
        }

        [Test]
        public void A_second_Sunny_Spell_adds_more_time()
        {
            ColonyEconomyModel model = Model(50);
            model.TryBuySunnySpell();
            model.Tick(60);
            Assert.That(model.TryBuySunnySpell(), Is.True);
            Assert.That(model.SunnySecondsLeft, Is.EqualTo(19 * 60).Within(1e-9));
            Assert.That(model.TryBuySunnySpell(), Is.False, "out of Crystals");
        }

        [Test]
        public void Time_Skip_pays_30_minutes_of_credits_now()
        {
            ColonyEconomyModel model = Model(60);
            Assert.That(model.TimeSkipCredits, Is.EqualTo(10 * 1800).Within(1e-9));
            Assert.That(model.TryBuyTimeSkip(), Is.EqualTo(18000).Within(1e-9));
            Assert.That(model.Credits, Is.EqualTo(18000).Within(1e-9));
            Assert.That(model.Crystals, Is.EqualTo(0));
            Assert.That(model.TryBuyTimeSkip(), Is.EqualTo(0), "out of Crystals");
            Assert.That(model.Credits, Is.EqualTo(18000).Within(1e-9));
        }

        [Test]
        public void A_Sunny_Spell_keeps_running_while_away()
        {
            ColonyEconomyModel model = Model(25);
            model.TryBuySunnySpell();
            double earned = model.ApplyOfflineEarnings(TimeSpan.FromMinutes(30));
            Assert.That(earned, Is.EqualTo(600 * 20 + 1200 * 10).Within(1e-6));
            Assert.That(model.IsSunny, Is.False);
        }

        [Test]
        public void Crystals_and_the_Sunny_Spell_are_saved()
        {
            ColonyEconomyModel model = Model(40);
            model.TryBuySunnySpell();
            model.Tick(100);
            ColonySaveData data = model.ToSaveData(DateTime.UtcNow);
            Assert.That(data.version, Is.EqualTo(ColonySaveData.CurrentVersion));
            Assert.That(data.crystals, Is.EqualTo(15));
            Assert.That(data.sunnySecondsLeft, Is.EqualTo(500).Within(1e-9));

            ColonyEconomyModel again = Model();
            again.LoadFrom(data);
            Assert.That(again.Crystals, Is.EqualTo(15));
            Assert.That(again.SunnySecondsLeft, Is.EqualTo(500).Within(1e-9));
        }

        [Test]
        public void An_older_save_starts_with_no_Crystals()
        {
            ColonyEconomyModel model = Model();
            model.LoadFrom(new ColonySaveData { version = 3, credits = 50 });
            Assert.That(model.Crystals, Is.EqualTo(0));
            Assert.That(model.IsSunny, Is.False);
            Assert.That(model.Credits, Is.EqualTo(50));
        }

        [Test]
        public void The_HUD_shows_Crystals_beside_Credits_and_the_Sunny_Spell()
        {
            ColonyEconomyModel model = Model(30);
            StringAssert.Contains("Crystals: 30", ColonyHUD.CreditsLine(model));
            StringAssert.StartsWith("Credits: 0", ColonyHUD.CreditsLine(model));
            Assert.That(ColonyHUD.ProductionLine(model), Is.EqualTo("+10 credits / sec"));
            model.TryBuySunnySpell();
            StringAssert.Contains("+20 credits / sec", ColonyHUD.ProductionLine(model));
            StringAssert.Contains("Sunny Spell x2, 10m left", ColonyHUD.ProductionLine(model));
            StringAssert.Contains("10m left", CrystalBoostBar.SunnyLabel(model));
        }

        [Test]
        public void The_real_catalog_has_boost_prices()
        {
            BuildingCatalog catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            BoostSettings b = catalog.Rules.Boosts;
            Assert.That(b.sunnySpellCost, Is.EqualTo(20));
            Assert.That(b.sunnySpellMinutes, Is.EqualTo(10));
            Assert.That(b.sunnySpellMultiplier, Is.EqualTo(2));
            Assert.That(b.timeSkipCost, Is.EqualTo(45));
            Assert.That(b.timeSkipMinutes, Is.EqualTo(30));
        }
    }
}
