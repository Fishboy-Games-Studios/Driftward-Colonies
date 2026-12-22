/*
╔═ PlanetAndUpgradeTests.cs ════════════════════════════════════════════════════════════
║  tests · planets and upgrades
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;
using UnityEditor;

namespace Driftward.Tests
{
    // Planet types (nights, plots, limits, signature buildings, gift and
    // hardship) and the two-way building upgrades.
    public class PlanetAndUpgradeTests
    {
        private static ResourceAmount A(ResourceType r, double amount) => new ResourceAmount(r, amount);

        private static List<ResourceAmount> L(params ResourceAmount[] items) => new List<ResourceAmount>(items);

        private static BuildingDefinition B(string id, double cost, List<ResourceAmount> uses, List<ResourceAmount> makes, double credits = 0) =>
            new BuildingDefinition { id = id, displayName = id, baseCost = cost, costGrowth = 1.15, uses = uses, makes = makes, creditsPerSecond = credits };

        private static List<BuildingDefinition> Colony()
        {
            BuildingDefinition sun = B("sun", 10, L(), L(A(ResourceType.Sunlight, 4)));
            sun.upgrades = new List<BuildingUpgrade>
            {
                new BuildingUpgrade("mirror", "Mirror Array", "", 100) { outputMultiplier = 1.6 },
                new BuildingUpgrade("battery", "Sun Battery", "", 100) { outputMultiplier = 1.25, glowsAtNight = true },
            };
            BuildingDefinition dew = B("dew", 20, L(A(ResourceType.Sunlight, 2)), L(A(ResourceType.Water, 3)));
            dew.upgrades = new List<BuildingUpgrade>
            {
                new BuildingUpgrade("fog", "Fog Net", "", 50) { useMultiplier = 0 },
                new BuildingUpgrade("sluice", "Sluice", "", 50) { extraMakes = L(A(ResourceType.Harvest, 2)), extraCredits = 1 },
            };
            return new List<BuildingDefinition>
            {
                new BuildingDefinition { id = "pod", displayName = "Landing Pod", purchasable = false, startingCount = 1, creditsPerSecond = 3 },
                sun,
                dew,
                new BuildingDefinition
                {
                    id = "lantern", displayName = "Warm Lantern", baseCost = 5, costGrowth = 1.1, makes = L(A(ResourceType.Sunlight, 1)),
                    onlyOnPlanet = "frost", glowsAtNight = true,
                },
                B("garden", 45, L(A(ResourceType.Sunlight, 2), A(ResourceType.Water, 2)), L(A(ResourceType.Harvest, 3))),
            };
        }

        private static PlanetRules Frost => new PlanetRules("frost", "Frost Moon", "Long nights")
            { dayMinutes = 3, nightMinutes = 2, nightSunlight = 0.2f };

        private static ColonyEconomyModel Model(PlanetRules planet, double credits, params (string id, int count)[] counts)
        {
            BuildingRules rules = new BuildingRules(3, new[] { 1000 }, upgradeAtCount: 10);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings { startingCredits = credits }, Colony(), rules, null, planet);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits };
            foreach ((string id, int count) in counts)
            {
                data.buildings.Add(new BuildingSaveEntry { id = id, count = count });
            }

            model.LoadFrom(data);
            return model;
        }

        private static int Index(ColonyEconomyModel m, string id) =>
            Enumerable.Range(0, m.BuildingCount).First(i => m.GetDefinition(i).id == id);

        // ─── nights ──────────────────────────────────────────────────────

        [Test]
        public void Night_falls_after_the_day_and_dims_sunlight_except_for_glowing_buildings()
        {
            ColonyEconomyModel m = Model(Frost, 0, ("sun", 10), ("lantern", 5));
            Assert.That(m.IsNight, Is.False);
            Assert.That(m.GetSupply(ResourceType.Sunlight), Is.EqualTo(45).Within(1e-6));

            m.Tick(3 * 60 + 1);
            Assert.That(m.IsNight, Is.True);
            Assert.That(m.GetSupply(ResourceType.Sunlight), Is.EqualTo(10 * 4 * 0.2 + 5).Within(1e-6));

            m.Tick(2 * 60);
            Assert.That(m.IsNight, Is.False, "the sun is up again after two minutes of night");
            Assert.That(m.GetSupply(ResourceType.Sunlight), Is.EqualTo(45).Within(1e-6));
        }

        [Test]
        public void A_long_time_away_crosses_many_nights_and_ends_in_the_right_phase()
        {
            ColonyEconomyModel m = Model(Frost, 0, ("sun", 1));
            m.ApplyOfflineEarnings(TimeSpan.FromMinutes(479));
            // 479 minutes is 95 whole 5-minute cycles and 4 minutes more: a minute into the night.
            Assert.That(m.SecondsPlayed, Is.EqualTo(479 * 60).Within(1e-3));
            Assert.That(m.IsNight, Is.True);
            Assert.That(m.Credits, Is.EqualTo(3 * 479 * 60).Within(1e-3), "the Landing Pod earned the whole time");
        }

        [Test]
        public void A_planet_without_nights_is_never_dark()
        {
            ColonyEconomyModel m = Model(null, 0, ("sun", 2));
            m.Tick(10000);
            Assert.That(m.IsNight, Is.False);
            Assert.That(double.IsPositiveInfinity(m.SecondsToDayChange), Is.True);
        }

        // ─── signature buildings ─────────────────────────────────────────

        [Test]
        public void A_signature_building_is_only_for_sale_on_its_own_planet()
        {
            ColonyEconomyModel meadow = Model(null, 1000);
            int lantern = Index(meadow, "lantern");
            Assert.That(meadow.IsAvailableHere(lantern), Is.False);
            Assert.That(meadow.CanAfford(lantern), Is.False);

            ColonyEconomyModel frost = Model(Frost, 1000);
            Assert.That(frost.IsAvailableHere(lantern), Is.True);
            Assert.That(frost.IsUnlocked(lantern), Is.True, "it opens with its level, not the chain");
            Assert.That(frost.TryBuy(lantern), Is.True);
        }

        [Test]
        public void A_signature_building_does_not_block_the_unlock_chain()
        {
            ColonyEconomyModel frost = Model(Frost, 0, ("dew", 3));
            Assert.That(frost.IsUnlocked(Index(frost, "garden")), Is.True, "the garden follows the Dew Collector, skipping the lantern");
        }

        // ─── plots and limits ────────────────────────────────────────────

        [Test]
        public void Plots_limit_how_many_kinds_of_building_fit()
        {
            PlanetRules islands = new PlanetRules("islands", "Archipelago", "") { plots = 2, plotsPerLevel = 1 };
            ColonyEconomyModel m = Model(islands, 100000, ("sun", 3), ("dew", 3));
            Assert.That(m.PlotsUsed, Is.EqualTo(2));
            Assert.That(m.PlotsTotal, Is.EqualTo(2));
            int garden = Index(m, "garden");
            Assert.That(m.IsUnlocked(garden), Is.True);
            Assert.That(m.NeedsFreePlot(garden), Is.True);
            Assert.That(m.TryBuy(garden), Is.False);
            Assert.That(m.TryBuy(Index(m, "sun")), Is.True, "more of a building already placed needs no new plot");
        }

        [Test]
        public void A_building_limit_grows_with_terraforming()
        {
            PlanetRules desert = new PlanetRules("desert", "Desert", "") { limits = new List<BuildingLimit> { new BuildingLimit("dew", 2, 3, "oasis spots") } };
            ColonyEconomyModel m = Model(desert, 100000, ("sun", 5), ("dew", 2));
            int dew = Index(m, "dew");
            Assert.That(m.GetLimit(dew), Is.EqualTo(2));
            Assert.That(m.IsAtLimit(dew), Is.True);
            Assert.That(m.TryBuy(dew), Is.False);
            Assert.That(m.GetLimitName(dew), Is.EqualTo("oasis spots"));
        }

        // ─── upgrades ────────────────────────────────────────────────────

        [Test]
        public void An_upgrade_is_ready_at_the_count_and_changes_every_building()
        {
            ColonyEconomyModel m = Model(null, 1000, ("sun", 9));
            int sun = Index(m, "sun");
            Assert.That(m.IsUpgradeReady(sun), Is.False);
            Assert.That(m.TryChooseUpgrade(sun, 0), Is.False);

            m = Model(null, 1000, ("sun", 10));
            Assert.That(m.IsUpgradeReady(sun), Is.True);
            Assert.That(m.TryChooseUpgrade(sun, 0), Is.True);
            Assert.That(m.Credits, Is.EqualTo(900).Within(1e-6));
            Assert.That(m.GetSupply(ResourceType.Sunlight), Is.EqualTo(10 * 4 * 1.6).Within(1e-6));
            Assert.That(m.IsUpgradeReady(sun), Is.False, "the choice is made once");
            Assert.That(m.TryChooseUpgrade(sun, 1), Is.False);
        }

        [Test]
        public void An_upgrade_needs_enough_credits()
        {
            ColonyEconomyModel m = Model(null, 50, ("sun", 10));
            Assert.That(m.TryChooseUpgrade(Index(m, "sun"), 0), Is.False);
            Assert.That(m.Credits, Is.EqualTo(50));
        }

        [Test]
        public void The_best_sun_upgrade_depends_on_the_planet()
        {
            double Average(PlanetRules planet, int choice)
            {
                ColonyEconomyModel m = Model(planet, 1000, ("sun", 10));
                m.TryChooseUpgrade(Index(m, "sun"), choice);
                double day = m.GetSupply(ResourceType.Sunlight);
                m.Tick(3 * 60 + 1);
                double night = m.GetSupply(ResourceType.Sunlight);
                return planet == null ? day : (3 * day + 2 * night) / 5;
            }

            Assert.That(Average(null, 0), Is.GreaterThan(Average(null, 1)), "with no nights the Mirror Array makes more");
            Assert.That(Average(Frost, 1), Is.GreaterThan(Average(Frost, 0)), "with long nights the Sun Battery makes more");
        }

        [Test]
        public void Upgrades_can_remove_inputs_and_add_outputs()
        {
            ColonyEconomyModel fog = Model(null, 1000, ("dew", 10));
            int dew = Index(fog, "dew");
            fog.TryChooseUpgrade(dew, 0);
            Assert.That(fog.GetUses(dew), Is.Empty);
            Assert.That(fog.GetEfficiency(dew), Is.EqualTo(1), "needs no Sunlight, so it runs with none");

            ColonyEconomyModel sluice = Model(null, 1000, ("sun", 10), ("dew", 10));
            sluice.TryChooseUpgrade(dew, 1);
            Assert.That(sluice.GetSupply(ResourceType.Harvest), Is.EqualTo(20).Within(1e-6));
            Assert.That(sluice.GetBaseCredits(dew), Is.EqualTo(1));
        }

        [Test]
        public void A_chosen_upgrade_is_saved_and_loaded()
        {
            ColonyEconomyModel m = Model(null, 1000, ("sun", 10));
            int sun = Index(m, "sun");
            m.TryChooseUpgrade(sun, 1);
            ColonySaveData data = m.ToSaveData(DateTime.UtcNow);
            Assert.That(data.upgrades.Single().upgradeId, Is.EqualTo("battery"));

            ColonyEconomyModel loaded = new ColonyEconomyModel(new EconomySettings(), Colony(), new BuildingRules(3, new[] { 1000 }));
            loaded.LoadFrom(data);
            Assert.That(loaded.GetChosenUpgrade(sun)?.id, Is.EqualTo("battery"));
            Assert.That(loaded.GetSupply(ResourceType.Sunlight), Is.EqualTo(50).Within(1e-6));
        }

        [Test]
        public void A_save_from_before_upgrades_loads_with_none_chosen()
        {
            ColonySaveData data = new ColonySaveData { version = 8, credits = 5 };
            data.buildings.Add(new BuildingSaveEntry { id = "sun", count = 12 });
            data.upgrades = null;
            ColonyEconomyModel m = new ColonyEconomyModel(new EconomySettings(), Colony(), new BuildingRules(3, new[] { 1000 }));
            m.LoadFrom(data);
            Assert.That(m.GetChosenUpgrade(Index(m, "sun")), Is.Null);
            Assert.That(m.GetOwned(Index(m, "sun")), Is.EqualTo(12));
        }

        [Test]
        public void The_goal_line_points_at_a_ready_upgrade()
        {
            ColonyEconomyModel m = Model(null, 1000, ("sun", 10));
            ColonyGoal goal = ColonyGoals.Next(m);
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.ChooseUpgrade));
            Assert.That(goal.BuildingIndex, Is.EqualTo(Index(m, "sun")));
        }

        [Test]
        public void An_upgrade_summary_names_what_changes()
        {
            Assert.That(UpgradePopup.Summary(new BuildingUpgrade { outputMultiplier = 1.25, glowsAtNight = true }),
                Is.EqualTo("+25% output  ·  glows at night"));
            Assert.That(UpgradePopup.Summary(new BuildingUpgrade { useMultiplier = 0 }), Is.EqualTo("Needs nothing to run"));
        }

        // ─── drifting between planet types ───────────────────────────────

        [Test]
        public void Planet_types_take_turns_along_the_path_and_add_their_gift_and_hardship()
        {
            DriftSettings settings = DriftSettings.Create(2, new[] { "A", "B", "C" }, DriftSettings.DefaultLeaders(), planetTypes: PlanetRules.Defaults());
            Assert.That(settings.PlanetType(0).id, Is.EqualTo("meadow"));
            Assert.That(settings.PlanetType(1).id, Is.EqualTo("frost_moon"));
            Assert.That(settings.PlanetType(4).id, Is.EqualTo("meadow"), "after the last type the path starts round again");

            DriftProgress drift = new DriftProgress(settings, 7);
            drift.JumpToPlanet(2);
            Assert.That(drift.Planet.id, Is.EqualTo("desert"));
            ColonyModifiers m = drift.Modifiers();
            Assert.That(m.Output(ResourceType.Sunlight), Is.EqualTo(0.6).Within(1e-9));
            Assert.That(m.Output(ResourceType.Water), Is.EqualTo(-0.35).Within(1e-9));
        }

        [Test]
        public void With_no_planet_types_every_planet_is_the_plain_meadow()
        {
            DriftSettings settings = DriftSettings.Create(2, new[] { "A" }, DriftSettings.DefaultLeaders());
            Assert.That(settings.PlanetType(3).id, Is.EqualTo("meadow"));
            Assert.That(settings.PlanetType(3).HasNight, Is.False);
        }

        // ─── the real data ───────────────────────────────────────────────

        [Test]
        public void The_real_catalog_and_planets_fit_together()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            DriftSettings drift = AssetDatabase.LoadAssetAtPath<DriftSettings>("Assets/Data/DriftSettings.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(drift, Is.Not.Null);
            Assert.That(drift.PlanetTypes.Count, Is.GreaterThanOrEqualTo(3), "the starter plus at least two kinds of planet");
            Assert.That(drift.PlanetType(0).HasNight || drift.PlanetType(0).plots > 0 || drift.PlanetType(0).limits.Count > 0, Is.False,
                "the first planet is the plain starter");

            HashSet<string> planetIds = new HashSet<string>(drift.PlanetTypes.Select(p => p.id));
            HashSet<string> buildingIds = new HashSet<string>(catalog.Buildings.Select(b => b.id));
            foreach (BuildingDefinition b in catalog.Buildings)
            {
                if (!string.IsNullOrEmpty(b.onlyOnPlanet))
                {
                    Assert.That(planetIds, Does.Contain(b.onlyOnPlanet), $"{b.id} names a planet that doesn't exist");
                }

                if (b.upgrades != null && b.upgrades.Count > 0)
                {
                    Assert.That(b.upgrades.Count, Is.EqualTo(2), $"{b.id} offers a choice of two");
                    Assert.That(b.upgrades.Select(u => u.id).Distinct().Count(), Is.EqualTo(2), $"{b.id} upgrade ids are unique");
                }
            }

            foreach (PlanetRules p in drift.PlanetTypes)
            {
                foreach (BuildingLimit l in p.limits)
                {
                    Assert.That(buildingIds, Does.Contain(l.buildingId), $"{p.id} limits a building that doesn't exist");
                }
            }

            Assert.That(catalog.Buildings.Count(b => b.upgrades != null && b.upgrades.Count == 2), Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void Every_planet_type_can_reach_its_first_level_with_the_real_catalog()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            DriftSettings settings = AssetDatabase.LoadAssetAtPath<DriftSettings>("Assets/Data/DriftSettings.asset");
            for (int t = 0; t < settings.PlanetTypes.Count; t++)
            {
                DriftProgress drift = new DriftProgress(settings, 7);
                drift.JumpToPlanet(t);
                ColonyEconomyModel m = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules, drift.Modifiers(), drift.Planet);
                for (int step = 0; step < 2000 && m.Level < 1; step++)
                {
                    m.Tick(5);
                    ColonyGoal goal = ColonyGoals.Next(m);
                    if (goal.BuildingIndex >= 0 && goal.Kind != GoalKind.ChooseUpgrade)
                    {
                        m.TryBuy(goal.BuildingIndex);
                    }
                }

                Assert.That(m.Level, Is.GreaterThanOrEqualTo(1), $"{drift.Planet.displayName} reaches Outpost following the goal line");
            }
        }
    }
}
