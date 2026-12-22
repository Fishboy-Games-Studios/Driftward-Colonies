/*
╔═ ColonyLevelTests.cs ═════════════════════════════════════════════════════════════════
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

namespace Driftward.Tests
{
    /*
    ┏━ ColonyLevelTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks that colony levels rise by themselves, never drop, open buildings
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class ColonyLevelTests
    {
        private static ResourceAmount MakeAmount(ResourceType resource, double amount) => new ResourceAmount(resource, amount);

        private static List<ResourceAmount> MakeAmounts(params ResourceAmount[] items) => new List<ResourceAmount>(items);

        private static BuildingDefinition MakeBuilding(string id, string name, double cost, List<ResourceAmount> uses, List<ResourceAmount> makes,
            double credits = 0, double cheers = 0, int level = 0) =>
            new BuildingDefinition
            {
                id = id, displayName = name, baseCost = cost, costGrowth = 1.15, uses = uses, makes = makes,
                creditsPerSecond = credits, isIncomeAffectedByHappiness = credits > 0, cheers = cheers, requiredLevel = level,
            };

        // Free water and harvest so homes always run (3 wells unlock the home); levels at 8 and 20 colonists.
        private static List<BuildingDefinition> MakeRoster() => new List<BuildingDefinition>
        {
            MakeBuilding("well", "Well", 1, MakeAmounts(), MakeAmounts(MakeAmount(ResourceType.Water, 100), MakeAmount(ResourceType.Harvest, 100))),
            MakeBuilding("home", "Cozy Home", 10, MakeAmounts(MakeAmount(ResourceType.Water, 1)), MakeAmounts(MakeAmount(ResourceType.Colonists, 4)), 4),
            MakeBuilding("campfire", "Campfire", 10, MakeAmounts(MakeAmount(ResourceType.Harvest, 1)), MakeAmounts(), cheers: 12, level: 1),
            MakeBuilding("quarry", "Pebble Quarry", 10, MakeAmounts(MakeAmount(ResourceType.Colonists, 1)), MakeAmounts(MakeAmount(ResourceType.Ore, 1)), level: 1),
            MakeBuilding("lodge", "Treetop Lodge", 10, MakeAmounts(MakeAmount(ResourceType.Water, 1)), MakeAmounts(MakeAmount(ResourceType.Colonists, 20)), 20, level: 2),
        };

        private static ColonyLevelDefinition[] Levels => new[]
        {
            new ColonyLevelDefinition("Landing Pod", 0, 0),
            new ColonyLevelDefinition("Outpost", 8, 0),
            new ColonyLevelDefinition("Village", 20, 0.6),
        };

        private static ColonyEconomyModel MakeModel(double credits = 1e6, params (string id, int count)[] counts)
        {
            BuildingRules rules = new BuildingRules(3, new[] { 25, 50, 100, 200 }, null, Levels);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings { startingCredits = credits }, MakeRoster(), rules);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits };
            foreach ((string id, int count) in counts)
            {
                data.buildings.Add(new BuildingSaveEntry { id = id, count = count });
            }

            model.LoadFrom(data);
            return model;
        }

        private static int Buy(ColonyEconomyModel model, int index, int times)
        {
            int bought = 0;
            for (int i = 0; i < times; i++)
            {
                bought += model.TryBuy(index) ? 1 : 0;
            }

            return bought;
        }

        [Test]
        public void A_new_colony_starts_at_the_first_level()
        {
            ColonyEconomyModel model = MakeModel();
            Assert.That(model.Level, Is.EqualTo(0));
            Assert.That(model.LevelName, Is.EqualTo("Landing Pod"));
            Assert.That(model.NextLevel.displayName, Is.EqualTo("Outpost"));
        }

        [Test]
        public void Buildings_for_a_later_level_stay_locked_until_the_colony_gets_there()
        {
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3), ("home", 1));
            Assert.That(model.IsUnlocked(2), Is.False);
            Assert.That(model.IsWaitingForLevel(2), Is.True);
            Assert.That(model.TryBuy(2), Is.False);
            Assert.That(BuildingRow.FormatLockedLine(model, 2), Is.EqualTo("Reach Outpost to unlock"));
        }

        [Test]
        public void Enough_colonists_moves_the_colony_up_and_opens_the_next_buildings()
        {
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3), ("home", 1));
            int reached = -1;
            model.LevelReached += level => reached = level;

            Assert.That(model.TryBuy(1), Is.True); // 8 colonists
            Assert.That(model.Level, Is.EqualTo(1));
            Assert.That(reached, Is.EqualTo(1));
            Assert.That(model.IsUnlocked(2), Is.True, "the first Outpost building opens with the level");
            Assert.That(model.IsUnlocked(3), Is.False, "the next one still needs 3 Campfires");
            Assert.That(BuildingRow.FormatLockedLine(model, 3), Is.EqualTo("Own 3 Campfires to unlock"));
        }

        [Test]
        public void A_level_that_needs_happiness_waits_for_it()
        {
            // 20 colonists but only 50% Happiness: still an Outpost.
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3), ("home", 5));
            Assert.That(model.Population, Is.EqualTo(20).Within(1e-9));
            Assert.That(model.Level, Is.EqualTo(1));
            Assert.That(model.HasPopulationForNextLevel, Is.True);
            Assert.That(model.HasHappinessForNextLevel, Is.False);

            // One Campfire cheers 12 of 20: 50% + 30% = 80%.
            Assert.That(model.TryBuy(2), Is.True);
            Assert.That(model.Level, Is.EqualTo(2));
            Assert.That(model.LevelName, Is.EqualTo("Village"));
            Assert.That(model.NextLevel, Is.Null);
        }

        [Test]
        public void The_goal_line_asks_for_a_campfire_when_happiness_is_all_thats_missing()
        {
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3), ("home", 5));
            ColonyGoal goal = ColonyGoals.GetNextGoal(model);
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.LevelUp));
            Assert.That(goal.BuildingIndex, Is.EqualTo(2));
            Assert.That(goal.Text, Is.EqualTo("Goal: raise Happiness to 60% to become a Village. Build a Campfire."));
        }

        [Test]
        public void The_goal_line_counts_colonists_toward_the_next_level()
        {
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3));
            Assert.That(Buy(model, 1, 2), Is.EqualTo(2)); // 8 colonists
            Assert.That(model.Level, Is.EqualTo(1));
            // Build out the Outpost so nothing new is waiting.
            Assert.That(Buy(model, 2, 3), Is.EqualTo(3));
            Assert.That(Buy(model, 3, 1), Is.EqualTo(1));

            ColonyGoal goal = ColonyGoals.GetNextGoal(model);
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.LevelUp));
            Assert.That(goal.Text, Is.EqualTo("Goal: grow to 20 colonists to become a Village (8/20). Build a Cozy Home."));
        }

        [Test]
        public void The_colony_never_moves_back_down()
        {
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3), ("home", 2));
            Assert.That(model.Level, Is.EqualTo(1));
            ColonySaveData data = model.CreateSaveData(System.DateTime.UtcNow);
            Assert.That(data.level, Is.EqualTo(1));

            // The same save with its homes gone still loads as an Outpost.
            data.buildings.RemoveAll(b => b.id == "home");
            ColonyEconomyModel again = MakeModel();
            again.LoadFrom(data);
            Assert.That(again.Level, Is.EqualTo(1));
        }

        [Test]
        public void An_older_save_catches_up_to_its_level_when_loaded()
        {
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3), ("home", 5), ("campfire", 1));
            Assert.That(model.Level, Is.EqualTo(2), "an Outpost save with Village numbers moves up two levels on load");
        }

        [Test]
        public void The_level_line_shows_what_the_next_level_needs()
        {
            ColonyEconomyModel model = MakeModel(1e6, ("well", 3), ("home", 3));
            Assert.That(ColonyHUD.FormatLevelLine(model),
                Is.EqualTo("<b>Outpost</b>   Next: Village needs <color=#C62828>20 colonists (12)</color>, <color=#C62828>60% Happiness</color>"));

            model = MakeModel(1e6, ("well", 3), ("home", 5), ("campfire", 1));
            Assert.That(ColonyHUD.FormatLevelLine(model), Is.EqualTo("<b>Village</b>   Your colony is all grown up!"));
        }

        [Test]
        public void With_no_levels_set_up_everything_works_as_before()
        {
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), MakeRoster());
            Assert.That(model.LevelCount, Is.EqualTo(1));
            Assert.That(model.NextLevel, Is.Null);
            Assert.That(model.IsWaitingForLevel(2), Is.True, "with one level, later-level buildings stay locked");
        }
    }
}
