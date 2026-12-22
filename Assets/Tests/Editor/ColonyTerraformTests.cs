/*
╔═ ColonyTerraformTests.cs ═════════════════════════════════════════════════════════════
║  tests · terraforming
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

namespace Driftward.Tests
{
    /*
    ┏━ ColonyTerraformTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks terraforming projects: start cost, feeding, order, bonuses, level holds
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class ColonyTerraformTests
    {
        private static ResourceAmount MakeAmount(ResourceType resource, double amount) => new ResourceAmount(resource, amount);

        private static List<ResourceAmount> MakeAmounts(params ResourceAmount[] items) => new List<ResourceAmount>(items);

        // index 0 makes 10 Sunlight; 1 uses 4 Sunlight and makes Water;
        // 2 is a home that uses Water and earns 10.
        private static List<BuildingDefinition> MakeRoster() => new List<BuildingDefinition>
        {
            new BuildingDefinition { id = "sun", displayName = "Sun Catcher", baseCost = 10, costGrowth = 1, makes = MakeAmounts(MakeAmount(ResourceType.Sunlight, 10)) },
            new BuildingDefinition { id = "dew", displayName = "Dew Collector", baseCost = 10, costGrowth = 1, uses = MakeAmounts(MakeAmount(ResourceType.Sunlight, 4)), makes = MakeAmounts(MakeAmount(ResourceType.Water, 4)) },
            new BuildingDefinition
            {
                id = "home", displayName = "Cozy Home", baseCost = 10, costGrowth = 1, uses = MakeAmounts(MakeAmount(ResourceType.Water, 2)),
                makes = MakeAmounts(MakeAmount(ResourceType.Colonists, 4)), creditsPerSecond = 10, isIncomeAffectedByHappiness = true,
            },
        };

        private static TerraformProjectDefinition[] Projects => new[]
        {
            new TerraformProjectDefinition
            {
                id = "air", displayName = "Fresh Air", startCost = 100, requiredLevel = 0,
                feeds = MakeAmounts(MakeAmount(ResourceType.Sunlight, 1)), progressNeeded = 60, happinessCapBonus = 0.2,
            },
            new TerraformProjectDefinition
            {
                id = "rain", displayName = "First Rain", startCost = 100, requiredLevel = 1,
                feeds = MakeAmounts(MakeAmount(ResourceType.Water, 2)), progressNeeded = 100, outputBonus = MakeAmounts(MakeAmount(ResourceType.Water, 0.5)), creditsBonus = 0.25,
            },
        };

        private static ColonyLevelDefinition[] Levels => new[]
        {
            new ColonyLevelDefinition("Landing Pod", 0, 0),
            new ColonyLevelDefinition("Village", 4, 0, "air"),
        };

        private static ColonyEconomyModel MakeModel(double credits, params (string id, int count)[] counts)
        {
            BuildingRules rules = new BuildingRules(0, new[] { 25 }, new HappinessSettings { cap = 0.8 }, Levels, Projects);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings { startingCredits = credits }, MakeRoster(), rules);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits };
            foreach ((string id, int count) in counts)
            {
                data.buildings.Add(new BuildingSaveEntry { id = id, count = count });
            }

            model.LoadFrom(data);
            return model;
        }

        [Test]
        public void Spare_is_what_is_made_beyond_what_is_used()
        {
            ColonyEconomyModel model = MakeModel(0, ("sun", 1), ("dew", 1));
            Assert.That(model.GetSpare(ResourceType.Sunlight), Is.EqualTo(6).Within(1e-9));
            Assert.That(model.GetSpare(ResourceType.Water), Is.EqualTo(4).Within(1e-9));
            Assert.That(model.GetSpare(ResourceType.Ore), Is.EqualTo(0));
        }

        [Test]
        public void A_project_costs_credits_to_start()
        {
            ColonyEconomyModel model = MakeModel(99, ("sun", 1));
            Assert.That(model.IsProjectAvailable, Is.True);
            Assert.That(model.CanStartProject, Is.False);
            Assert.That(model.TryStartProject(), Is.False);

            model.Tick(0);
            model = MakeModel(150, ("sun", 1));
            Assert.That(model.TryStartProject(), Is.True);
            Assert.That(model.Credits, Is.EqualTo(50).Within(1e-9));
            Assert.That(model.IsProjectRunning, Is.True);
            Assert.That(model.TryStartProject(), Is.False, "it's already running");
        }

        [Test]
        public void Spare_resources_feed_the_running_project()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 1), ("dew", 1)); // 6 spare Sunlight
            Assert.That(model.TryStartProject(), Is.True);
            Assert.That(model.ProjectRate, Is.EqualTo(6).Within(1e-9));
            model.Tick(5);
            Assert.That(model.ProjectProgress, Is.EqualTo(30).Within(1e-9));
            Assert.That(model.ProjectFraction, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(model.ProjectSecondsLeft, Is.EqualTo(5).Within(1e-9));
        }

        [Test]
        public void Nothing_spare_means_no_progress()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 1), ("dew", 3)); // Sunlight: 10 made, 12 used
            Assert.That(model.TryStartProject(), Is.True);
            model.Tick(60);
            Assert.That(model.ProjectProgress, Is.EqualTo(0));
            Assert.That(double.IsPositiveInfinity(model.ProjectSecondsLeft), Is.True);
            StringAssert.Contains("waiting for spare Sunlight", ColonyHUD.FormatProjectLine(model));
        }

        [Test]
        public void A_project_that_isnt_started_doesnt_move()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 1));
            model.Tick(60);
            Assert.That(model.ProjectProgress, Is.EqualTo(0));
            Assert.That(model.ProjectsDone, Is.EqualTo(0));
        }

        [Test]
        public void Finishing_a_project_gives_its_bonus_and_moves_on_to_the_next()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 1)); // 10 spare Sunlight: done in 6 seconds
            TerraformProjectDefinition finished = null;
            model.ProjectFinished += p => finished = p;
            Assert.That(model.HappinessCap, Is.EqualTo(0.8).Within(1e-9));
            Assert.That(model.TryStartProject(), Is.True);

            model.Tick(10);
            Assert.That(finished?.id, Is.EqualTo("air"));
            Assert.That(model.ProjectsDone, Is.EqualTo(1));
            Assert.That(model.IsProjectRunning, Is.False, "the next one needs starting");
            Assert.That(model.ProjectProgress, Is.EqualTo(0), "leftover time doesn't spill into the next project");
            Assert.That(model.HappinessCap, Is.EqualTo(1).Within(1e-9));
            Assert.That(model.CurrentProject.id, Is.EqualTo("rain"));
        }

        [Test]
        public void Output_and_credit_bonuses_apply_once_a_project_is_done()
        {
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = 0, projectsDone = 2, level = 1 };
            data.buildings.Add(new BuildingSaveEntry { id = "sun", count = 1 });
            data.buildings.Add(new BuildingSaveEntry { id = "dew", count = 1 });
            data.buildings.Add(new BuildingSaveEntry { id = "home", count = 1 });
            ColonyEconomyModel model = MakeModel(0);
            model.LoadFrom(data);

            Assert.That(model.GetSupply(ResourceType.Water), Is.EqualTo(6).Within(1e-9), "4 Water +50%");
            Assert.That(model.GetSupply(ResourceType.Sunlight), Is.EqualTo(10).Within(1e-9), "no Sunlight bonus");
            Assert.That(model.CreditsBonus, Is.EqualTo(1.25).Within(1e-9));
            // 4 colonists, nothing cheers them: 50% Happiness, x1 income. 10 x 1.25 = 12.5.
            Assert.That(model.CreditsPerSecond, Is.EqualTo(12.5).Within(1e-9));
            Assert.That(model.CurrentProject, Is.Null);
            Assert.That(ColonyHUD.FormatProjectLine(model), Is.EqualTo("Terraforming complete! The planet is alive."));
        }

        [Test]
        public void A_level_waits_for_its_project()
        {
            ColonyEconomyModel model = MakeModel(1000, ("sun", 1), ("dew", 1), ("home", 1));
            Assert.That(model.Population, Is.EqualTo(4).Within(1e-9));
            Assert.That(model.Level, Is.EqualTo(0), "Village needs Fresh Air first");
            Assert.That(model.HasProjectForNextLevel, Is.False);
            Assert.That(model.ProjectNeededForNextLevel.id, Is.EqualTo("air"));
            StringAssert.Contains("<color=#C62828>Fresh Air</color>", ColonyHUD.FormatLevelLine(model));

            int reached = -1;
            model.LevelReached += level => reached = level;
            Assert.That(model.TryStartProject(), Is.True);
            model.Tick(20);
            Assert.That(model.Level, Is.EqualTo(1));
            Assert.That(reached, Is.EqualTo(1));
        }

        [Test]
        public void A_project_waits_for_its_level()
        {
            ColonyEconomyModel model = MakeModel(1000, ("sun", 1));
            Assert.That(model.TryStartProject(), Is.True);
            model.Tick(10);
            // First Rain needs the Village; this colony has no homes.
            Assert.That(model.CurrentProject.id, Is.EqualTo("rain"));
            Assert.That(model.IsProjectAvailable, Is.False);
            Assert.That(model.TryStartProject(), Is.False);
            Assert.That(ColonyHUD.FormatProjectLine(model), Is.EqualTo("Next project: First Rain. Reach Village to start it."));
        }

        [Test]
        public void Time_away_finishes_a_project_and_earns_with_the_bonus_after()
        {
            // Rain is fed by spare Water x2. Level 1 so Rain can start.
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = 100, projectsDone = 1, level = 1 };
            data.buildings.Add(new BuildingSaveEntry { id = "sun", count = 1 });
            data.buildings.Add(new BuildingSaveEntry { id = "dew", count = 1 });
            data.buildings.Add(new BuildingSaveEntry { id = "home", count = 1 });
            ColonyEconomyModel model = MakeModel(0);
            model.LoadFrom(data);
            Assert.That(model.TryStartProject(), Is.True);
            Assert.That(model.Credits, Is.EqualTo(0).Within(1e-9));

            // 2 spare Water x 2 = 4 progress/sec, so Rain is done after 25 s.
            // Credits: 10/sec for 25 s, then 12.5/sec for 75 s.
            Assert.That(model.ProjectRate, Is.EqualTo(4).Within(1e-9));
            double earned = model.ApplyOfflineEarnings(TimeSpan.FromSeconds(100));
            Assert.That(model.ProjectsDone, Is.EqualTo(2));
            Assert.That(earned, Is.EqualTo(25 * 10 + 75 * 12.5).Within(1e-6));
        }

        [Test]
        public void Project_progress_is_saved_and_loaded()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 1), ("dew", 1));
            model.TryStartProject();
            model.Tick(5);
            ColonySaveData data = model.CreateSaveData(DateTime.UtcNow);
            Assert.That(data.isProjectRunning, Is.True);
            Assert.That(data.projectProgress, Is.EqualTo(30).Within(1e-9));

            ColonyEconomyModel again = MakeModel(0);
            again.LoadFrom(data);
            Assert.That(again.IsProjectRunning, Is.True);
            Assert.That(again.ProjectProgress, Is.EqualTo(30).Within(1e-9));
            Assert.That(again.ProjectsDone, Is.EqualTo(0));
        }

        [Test]
        public void The_goal_line_suggests_starting_a_project_when_affordable()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 3), ("dew", 3), ("home", 3));
            ColonyGoal goal = ColonyGoals.GetNextGoal(model);
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.StartProject));
            Assert.That(goal.Text, Is.EqualTo("Goal: start the Fresh Air project (100 credits)."));
        }

        [Test]
        public void The_project_line_shows_progress_and_time_left()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 1), ("dew", 1));
            Assert.That(ColonyHUD.FormatProjectLine(model), Is.EqualTo("Next project: Fresh Air. Spare Sunlight will feed it. Happiness can go 20% higher."));
            model.TryStartProject();
            model.Tick(5);
            Assert.That(ColonyHUD.FormatProjectLine(model), Is.EqualTo("<b>Fresh Air 50%</b>: spare Sunlight +6/sec, about 5s left"));
        }

        [Test]
        public void Bonus_lines_read_plainly()
        {
            Assert.That(ColonyHUD.FormatBonusLine(Projects[1]), Is.EqualTo("+50% Water, +25% credits."));
            TerraformProjectDefinition life = new TerraformProjectDefinition
            {
                outputBonus = MakeAmounts(MakeAmount(ResourceType.Sunlight, 0.25), MakeAmount(ResourceType.Water, 0.25), MakeAmount(ResourceType.Harvest, 0.25)), creditsBonus = 0.25,
            };
            Assert.That(ColonyHUD.FormatBonusLine(life), Is.EqualTo("Everything grows 25% faster, +25% credits."));
        }

        [Test]
        public void The_goal_line_asks_for_more_of_what_feeds_a_slow_project_holding_up_a_level()
        {
            // 4 colonists (enough for Village) but Air is barely moving: 2 spare Sunlight.
            ColonyEconomyModel model = MakeModel(110, ("sun", 1), ("dew", 2), ("home", 1));
            Assert.That(model.TryStartProject(), Is.True);
            Assert.That(model.ProjectRate, Is.EqualTo(2).Within(1e-9));
            Assert.That(ColonyGoals.IsProjectHoldingUpColony(model), Is.False, "30 seconds left is not slow");

            BuildingRules slow = new BuildingRules(0, new[] { 25 }, null, Levels, new[] { new TerraformProjectDefinition
            {
                id = "air", displayName = "Fresh Air", startCost = 0, feeds = MakeAmounts(MakeAmount(ResourceType.Sunlight, 1)), progressNeeded = 10000,
            } });
            ColonyEconomyModel big = new ColonyEconomyModel(new EconomySettings { startingCredits = 10 }, MakeRoster(), slow);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = 10 };
            data.buildings.Add(new BuildingSaveEntry { id = "sun", count = 1 });
            data.buildings.Add(new BuildingSaveEntry { id = "dew", count = 2 });
            data.buildings.Add(new BuildingSaveEntry { id = "home", count = 1 });
            big.LoadFrom(data);
            Assert.That(big.TryStartProject(), Is.True);
            Assert.That(ColonyGoals.IsProjectHoldingUpColony(big), Is.True);
            ColonyGoal goal = ColonyGoals.GetNextGoal(big);
            Assert.That(goal.Kind, Is.EqualTo(GoalKind.FeedProject));
            Assert.That(goal.Text, Is.EqualTo("Goal: build a Sun Catcher. Spare Sunlight speeds up Fresh Air (0%)."));
        }

        [Test]
        public void A_level_can_wait_for_two_projects()
        {
            ColonyLevelDefinition[] levels = new[]
            {
                new ColonyLevelDefinition("Landing Pod", 0, 0),
                new ColonyLevelDefinition("Thriving Colony", 0, 0, "air", "rain"),
            };
            TerraformProjectDefinition[] projects = new[]
            {
                new TerraformProjectDefinition { id = "air", displayName = "Fresh Air", startCost = 0, feeds = MakeAmounts(MakeAmount(ResourceType.Sunlight, 1)), progressNeeded = 10 },
                new TerraformProjectDefinition { id = "rain", displayName = "First Rain", startCost = 0, feeds = MakeAmounts(MakeAmount(ResourceType.Sunlight, 1)), progressNeeded = 10 },
            };
            BuildingRules rules = new BuildingRules(0, new[] { 25 }, null, levels, projects);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings { startingCredits = 0 }, MakeRoster(), rules);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            data.buildings.Add(new BuildingSaveEntry { id = "sun", count = 1 });
            model.LoadFrom(data);

            Assert.That(model.ProjectsNeededForNextLevel.ConvertAll(p => p.id), Is.EqualTo(new[] { "air", "rain" }));
            StringAssert.Contains("<color=#C62828>Fresh Air</color>, <color=#C62828>First Rain</color>", ColonyHUD.FormatLevelLine(model));

            Assert.That(model.TryStartProject(), Is.True);
            model.Tick(2);
            Assert.That(model.ProjectsDone, Is.EqualTo(1));
            Assert.That(model.Level, Is.EqualTo(0), "First Rain isn't done yet");
            Assert.That(model.ProjectNeededForNextLevel.id, Is.EqualTo("rain"));
            Assert.That(ColonyHUD.FormatLevelLine(model), Does.Not.Contain("Fresh Air"));

            Assert.That(model.TryStartProject(), Is.True);
            model.Tick(2);
            Assert.That(model.Level, Is.EqualTo(1));
            Assert.That(model.ProjectsNeededForNextLevel, Is.Empty);
        }

        [Test]
        public void Project_stage_follows_progress_for_the_visuals()
        {
            ColonyEconomyModel model = MakeModel(100, ("sun", 1), ("dew", 1)); // 6 spare Sunlight, Air needs 60
            Assert.That(model.GetProjectStage("air"), Is.EqualTo(0), "not started");
            model.TryStartProject();
            model.Tick(5);
            Assert.That(model.GetProjectStage("air"), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(model.GetProjectStage("rain"), Is.EqualTo(0), "later projects stay at 0");
            model.Tick(10);
            Assert.That(model.GetProjectStage("air"), Is.EqualTo(1));
            Assert.That(model.GetProjectStage("no_such_project"), Is.EqualTo(0));
        }

        [Test]
        public void The_scenery_shows_what_each_project_changes()
        {
            UnityEngine.GameObject sceneryObject = new UnityEngine.GameObject("Scenery");
            try
            {
                TerraformScenery scenery = sceneryObject.AddComponent<TerraformScenery>();
                scenery.Show(0, false, 0, 0, 0);
                Assert.That(GetActiveCount(sceneryObject, "Pond"), Is.EqualTo(0), "a dry crater before First Rain");
                Assert.That(GetActiveCount(sceneryObject, "Rain"), Is.EqualTo(0));
                Assert.That(GetActiveCount(sceneryObject, "Tree"), Is.EqualTo(0), "no plants before Blooming Life");
                Assert.That(GetActiveCount(sceneryObject, "Furrow"), Is.EqualTo(0), "no tilled soil before Living Soil");
                Assert.That(GetActiveCount(sceneryObject, "Bird"), Is.EqualTo(0));

                scenery.Show(0.5f, true, 0, 0, 0);
                Assert.That(GetActiveCount(sceneryObject, "Rain"), Is.GreaterThan(0), "it rains while First Rain runs");
                Assert.That(GetActiveCount(sceneryObject, "Pond"), Is.EqualTo(1), "and the pond starts filling");

                scenery.Show(1, false, 1, 1, 0);
                Assert.That(GetActiveCount(sceneryObject, "Rain"), Is.EqualTo(0));
                Assert.That(GetActiveCount(sceneryObject, "Furrow"), Is.EqualTo(6));
                Assert.That(GetActiveCount(sceneryObject, "Tree"), Is.EqualTo(14));
                Assert.That(GetActiveCount(sceneryObject, "Bird"), Is.EqualTo(3));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sceneryObject);
            }
        }

        private static int GetActiveCount(UnityEngine.GameObject root, string name)
        {
            int count = 0;
            foreach (UnityEngine.Transform child in root.GetComponentsInChildren<UnityEngine.Transform>(false))
            {
                if (child.name == name)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
