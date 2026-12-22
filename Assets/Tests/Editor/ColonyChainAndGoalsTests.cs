/*
╔═ ColonyChainAndGoalsTests.cs ═════════════════════════════════════════════════════════
║  tests · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Economy;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;
using UnityEditor;

namespace Driftward.Tests
{
    /*
    ┏━ ColonyChainAndGoalsTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks colonist workers, looping chains, the goal line and Needed by
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class ColonyChainAndGoalsTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";

        private static ResourceAmount MakeAmount(ResourceType resource, double amount) => new ResourceAmount(resource, amount);

        private static List<ResourceAmount> MakeAmounts(params ResourceAmount[] items) => new List<ResourceAmount>(items);

        private static BuildingDefinition MakeBuilding(string id, string name, double cost, List<ResourceAmount> uses, List<ResourceAmount> makes, double credits = 0) =>
            new BuildingDefinition { id = id, displayName = name, baseCost = cost, costGrowth = 1.15, uses = uses, makes = makes, creditsPerSecond = credits };

        private static BuildingDefinition MakeHQ(double credits = 3) =>
            new BuildingDefinition { id = "hq", displayName = "Colony HQ", isPurchasable = false, startingCount = 1, creditsPerSecond = credits };

        // HQ, Solar Panel -> Ice Extractor -> Hab Dome (workers + credits) -> Ore Drill (needs workers).
        private static List<BuildingDefinition> MakeRoster() => new List<BuildingDefinition>
        {
            MakeHQ(),
            MakeBuilding("solar", "Solar Panel", 10, MakeAmounts(), MakeAmounts(MakeAmount(ResourceType.Sunlight, 4))),
            MakeBuilding("ice", "Ice Extractor", 20, MakeAmounts(MakeAmount(ResourceType.Sunlight, 2)), MakeAmounts(MakeAmount(ResourceType.Water, 3))),
            MakeBuilding("hab", "Hab Dome", 100, MakeAmounts(MakeAmount(ResourceType.Water, 1)), MakeAmounts(MakeAmount(ResourceType.Colonists, 4)), 4),
            MakeBuilding("drill", "Ore Drill", 3000, MakeAmounts(MakeAmount(ResourceType.Sunlight, 3), MakeAmount(ResourceType.Colonists, 6)), MakeAmounts(MakeAmount(ResourceType.Ore, 5))),
        };

        private static ColonyEconomyModel MakeModel(List<BuildingDefinition> roster, double credits, params (string id, int count)[] counts)
        {
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings { startingCredits = credits }, roster);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits };
            foreach ((string id, int count) in counts)
            {
                data.buildings.Add(new BuildingSaveEntry { id = id, count = count });
            }

            model.LoadFrom(data);
            return model;
        }

        // ---------- Colonists as workers ----------

        [Test]
        public void Too_few_colonists_slow_the_ore_drill()
        {
            // 1 Hab Dome houses 4 colonists; a drill needs a crew of 6.
            ColonyEconomyModel model = MakeModel(MakeRoster(), 0, ("solar", 5), ("ice", 1), ("hab", 1), ("drill", 1));
            Assert.That(model.GetSatisfaction(ResourceType.Colonists), Is.EqualTo(4.0 / 6).Within(1e-9));
            Assert.That(model.GetEfficiency(4), Is.EqualTo(4.0 / 6).Within(1e-9));
            Assert.That(model.GetSupply(ResourceType.Ore), Is.EqualTo(5 * 4.0 / 6).Within(1e-9));
        }

        [Test]
        public void Another_hab_dome_gives_the_drill_its_full_crew()
        {
            ColonyEconomyModel model = MakeModel(MakeRoster(), 0, ("solar", 5), ("ice", 1), ("hab", 2), ("drill", 1));
            Assert.That(model.GetEfficiency(4), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.GetSupply(ResourceType.Ore), Is.EqualTo(5).Within(1e-9));
        }

        // ---------- Chains that loop ----------

        // Reactor turns Ore into Sunlight; the drill needs Sunlight to make Ore.
        private static List<BuildingDefinition> MakeLoopRoster(double reactorPower) => new List<BuildingDefinition>
        {
            MakeBuilding("solar", "Solar Panel", 10, MakeAmounts(), MakeAmounts(MakeAmount(ResourceType.Sunlight, 4))),
            MakeBuilding("drill", "Ore Drill", 10, MakeAmounts(MakeAmount(ResourceType.Sunlight, 3)), MakeAmounts(MakeAmount(ResourceType.Ore, 5))),
            MakeBuilding("reactor", "Fusion Reactor", 10, MakeAmounts(MakeAmount(ResourceType.Ore, 5)), MakeAmounts(MakeAmount(ResourceType.Sunlight, reactorPower))),
        };

        [Test]
        public void A_reactor_and_drill_can_power_each_other()
        {
            ColonyEconomyModel model = MakeModel(MakeLoopRoster(150), 0, ("drill", 1), ("reactor", 1));
            Assert.That(model.GetEfficiency(1), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.GetEfficiency(2), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.GetSupply(ResourceType.Sunlight), Is.EqualTo(150).Within(1e-9));
        }

        [Test]
        public void Too_many_reactors_for_the_ore_run_at_half_speed()
        {
            ColonyEconomyModel model = MakeModel(MakeLoopRoster(150), 0, ("drill", 1), ("reactor", 2));
            Assert.That(model.GetSatisfaction(ResourceType.Ore), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(model.GetEfficiency(2), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(model.GetSupply(ResourceType.Sunlight), Is.EqualTo(150).Within(1e-9));
        }

        [Test]
        public void A_loop_that_cannot_feed_itself_winds_down_to_nothing()
        {
            // The reactor makes 1 Sunlight but the drill needs 3, so each pass loses two thirds.
            ColonyEconomyModel model = MakeModel(MakeLoopRoster(1), 0, ("drill", 1), ("reactor", 1));
            Assert.That(model.GetEfficiency(1), Is.LessThan(1e-6));
            Assert.That(model.GetEfficiency(2), Is.LessThan(1e-6));
        }

        [Test]
        public void Solar_panels_keep_a_weak_loop_going()
        {
            ColonyEconomyModel model = MakeModel(MakeLoopRoster(1), 0, ("solar", 1), ("drill", 1), ("reactor", 1));
            Assert.That(model.GetEfficiency(1), Is.EqualTo(1).Within(1e-9));
            Assert.That(model.GetEfficiency(2), Is.EqualTo(1).Within(1e-9));
        }

        // ---------- The goal line ----------

        [Test]
        public void A_new_game_says_to_build_a_solar_panel()
        {
            ColonyGoal goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 50));
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.BuildFirst));
            Assert.That(goal.BuildingIndex, Is.EqualTo(1));
            Assert.That(goal.Text, Is.EqualTo("Goal: build your first Solar Panel."));
        }

        [Test]
        public void Then_it_counts_toward_the_next_unlock()
        {
            ColonyGoal goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 50, ("solar", 1)));
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.Unlock));
            Assert.That(goal.BuildingIndex, Is.EqualTo(1));
            Assert.That(goal.Text, Is.EqualTo("Goal: own 3 Solar Panels to unlock a new building (1/3)."));
        }

        [Test]
        public void A_new_unlock_is_suggested_next()
        {
            ColonyGoal goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 50, ("solar", 3)));
            Assert.That(goal.Text, Is.EqualTo("Goal: build your first Ice Extractor."));
        }

        [Test]
        public void A_shortage_comes_first_and_names_the_fix()
        {
            // 1 Solar Panel makes 4 Sunlight; 3 Ice Extractors want 6.
            ColonyGoal goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 50, ("solar", 3), ("ice", 3), ("hab", 0)));
            Assert.That(goal.Kind, Is.Not.EqualTo(GoalKind.FixShortage), "3 panels make 12 Sunlight, enough for 3 extractors");

            goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 50, ("solar", 1), ("ice", 3)));
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.FixShortage));
            Assert.That(goal.BuildingIndex, Is.EqualTo(1));
            Assert.That(goal.Text, Is.EqualTo("Goal: Sunlight is running short. Build a Solar Panel."));
        }

        [Test]
        public void Shortage_goal_uses_an_before_a_vowel()
        {
            // 1 Ice Extractor makes 3 Water; 5 Hab Domes want 5.
            ColonyGoal goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 50, ("solar", 3), ("ice", 1), ("hab", 5)));
            Assert.That(goal.Text, Is.EqualTo("Goal: Water is running short. Build an Ice Extractor."));
        }

        [Test]
        public void A_far_off_new_building_waits_while_income_grows()
        {
            // The Ore Drill is unlocked but costs 3000, and income is 3 + 3 x 4 = 15/sec: 200 seconds away.
            ColonyGoal goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 0, ("solar", 3), ("ice", 3), ("hab", 3)));
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.EarnMore));
            Assert.That(goal.Text, Is.EqualTo("Goal: build another Hab Dome to earn more credits."));

            // With the credits in hand, it's time for the drill.
            goal = ColonyGoals.GetNextGoal(MakeModel(MakeRoster(), 3000, ("solar", 3), ("ice", 3), ("hab", 3)));
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.BuildFirst));
            Assert.That(goal.Text, Is.EqualTo("Goal: build your first Ore Drill."));
        }

        [Test]
        public void Near_a_bonus_the_goal_says_so()
        {
            List<BuildingDefinition> roster = MakeRoster();
            roster.RemoveAt(4); // no Ore Drill, so nothing new is left to unlock
            ColonyGoal goal = ColonyGoals.GetNextGoal(MakeModel(roster, 0, ("solar", 4), ("ice", 8), ("hab", 22)));
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.Milestone));
            Assert.That(goal.Text, Is.EqualTo("Goal: get to 25 Hab Domes to double their output (22/25)."));
        }

        [Test]
        public void No_buildings_means_no_goal()
        {
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), null);
            Assert.That(ColonyGoals.GetNextGoal(model).Kind, Is.EqualTo(GoalKind.None));
            Assert.That(ColonyGoals.GetNextGoal(null).Text, Is.EqualTo(""));
        }

        [TestCase("Ice Extractor", "an")]
        [TestCase("Ore Drill", "an")]
        [TestCase("Solar Panel", "a")]
        [TestCase("Hab Dome", "a")]
        public void Picks_a_or_an(string name, string expected)
        {
            Assert.That(ColonyGoals.GetArticle(name), Is.EqualTo(expected));
        }

        // ---------- "Needed by" ----------

        [Test]
        public void Needed_by_keeps_locked_buildings_secret()
        {
            ColonyEconomyModel model = MakeModel(MakeRoster(), 50);
            Assert.That(BuildingRow.FormatNeededByLine(model, 1), Is.EqualTo("Needed by 2 buildings you haven't unlocked yet"));
        }

        [Test]
        public void Needed_by_names_unlocked_buildings()
        {
            ColonyEconomyModel model = MakeModel(MakeRoster(), 50, ("solar", 3));
            Assert.That(BuildingRow.FormatNeededByLine(model, 1), Is.EqualTo("Needed by: Ice Extractor +1 more"));
        }

        [Test]
        public void Credit_earners_say_they_earn_credits()
        {
            ColonyEconomyModel model = MakeModel(MakeRoster(), 50, ("solar", 3), ("ice", 3), ("hab", 1));
            Assert.That(BuildingRow.FormatNeededByLine(model, 0), Is.EqualTo("Earns credits for the colony"));
            Assert.That(BuildingRow.FormatNeededByLine(model, 3), Is.EqualTo("Earns credits. Needed by a building you haven't unlocked yet"));
            Assert.That(BuildingRow.FormatNeededByLine(model, 4), Is.EqualTo(""), "nothing uses Ore in this roster");
        }

        [Test]
        public void Credit_earners_list_two_names_to_fit_the_row()
        {
            // Colonists from the Hab Dome go to three unlocked industry buildings.
            List<BuildingDefinition> roster = MakeRoster();
            roster.Add(MakeBuilding("launcher", "Cargo Launcher", 10, MakeAmounts(MakeAmount(ResourceType.Colonists, 1)), MakeAmounts(), 1));
            roster.Add(MakeBuilding("port", "Spaceport", 10, MakeAmounts(MakeAmount(ResourceType.Colonists, 1)), MakeAmounts(), 1));
            ColonyEconomyModel model = MakeModel(roster, 0, ("solar", 9), ("ice", 3), ("hab", 3), ("drill", 3), ("launcher", 3));
            Assert.That(BuildingRow.FormatNeededByLine(model, 3), Is.EqualTo("Earns credits. Needed by: Ore Drill, Cargo Launcher +1 more"));
        }

        // ---------- The real catalog ----------

        private static BuildingCatalog LoadRealCatalog()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, $"No building catalog at {CatalogPath}");
            return catalog;
        }

        [Test]
        public void Every_resource_a_building_uses_is_made_by_another()
        {
            HashSet<ResourceType> made = new HashSet<ResourceType>();
            foreach (BuildingDefinition building in LoadRealCatalog().Buildings)
            {
                foreach (ResourceAmount output in building.makes)
                {
                    made.Add(output.resource);
                }
            }

            foreach (BuildingDefinition building in LoadRealCatalog().Buildings)
            {
                foreach (ResourceAmount input in building.uses)
                {
                    Assert.That(made, Does.Contain(input.resource), $"{building.displayName} uses {input.resource}, but nothing makes it");
                }
            }
        }

        [Test]
        public void Colony_levels_grow_in_order_and_every_building_can_be_reached()
        {
            BuildingCatalog catalog = LoadRealCatalog();
            ColonyLevelDefinition[] levels = catalog.Rules.Levels;
            Assert.That(levels.Length, Is.GreaterThan(1));
            for (int i = 2; i < levels.Length; i++)
            {
                Assert.That(levels[i].population, Is.GreaterThan(levels[i - 1].population), levels[i].displayName);
                Assert.That(levels[i].happiness, Is.InRange(0, 1), levels[i].displayName);
            }

            int lastLevel = 0;
            foreach (BuildingDefinition building in catalog.Buildings)
            {
                Assert.That(building.requiredLevel, Is.InRange(0, levels.Length - 1), building.displayName);
                Assert.That(building.requiredLevel, Is.GreaterThanOrEqualTo(lastLevel), $"{building.displayName} is listed after a later-level building");
                lastLevel = building.requiredLevel;
            }
        }

        [Test]
        public void Every_building_earns_credits_feeds_another_or_cheers()
        {
            BuildingCatalog catalog = LoadRealCatalog();
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules);
            for (int i = 0; i < model.BuildingCount; i++)
            {
                BuildingDefinition building = model.GetDefinition(i);
                bool feedsAnother = false;
                foreach (ResourceAmount output in building.makes)
                {
                    foreach (BuildingDefinition other in catalog.Buildings)
                    {
                        feedsAnother |= other != building && ColonyGoals.GetTotalAmount(other.uses, output.resource) > 0;
                    }
                }

                Assert.That(building.creditsPerSecond > 0 || feedsAnother || building.cheers > 0, Is.True, $"{building.displayName} does nothing useful");
            }
        }

        [Test]
        public void Building_ids_are_unique_and_every_building_has_a_description()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (BuildingDefinition building in LoadRealCatalog().Buildings)
            {
                Assert.That(ids.Add(building.id), Is.True, $"Two buildings share the id {building.id}");
                Assert.That(building.description, Is.Not.Empty, $"{building.displayName} has no description");
            }
        }
    }
}
