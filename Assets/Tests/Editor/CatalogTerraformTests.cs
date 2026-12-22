/*
╔═ CatalogTerraformTests.cs ════════════════════════════════════════════════════════════
║  tests · terraforming
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;
using Driftward.Tests.Balance;
using NUnit.Framework;
using UnityEditor;

namespace Driftward.Tests
{
    /*
    ┏━ CatalogTerraformTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the real catalog's projects, level gates and balance timeline
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class CatalogTerraformTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";

        private static BuildingRules LoadRules()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, $"No building catalog at {CatalogPath}");
            return catalog.Rules;
        }

        [Test]
        public void The_four_projects_come_in_order()
        {
            Assert.That(LoadRules().Projects.Select(p => p.id),
                Is.EqualTo(new[] { "fresh_air", "first_rain", "living_soil", "blooming_life" }));
        }

        [TestCase("Village", new[] { "fresh_air" })]
        [TestCase("Town", new[] { "first_rain" })]
        [TestCase("Thriving Colony", new[] { "living_soil", "blooming_life" })]
        public void Levels_wait_for_their_projects(string level, string[] projects)
        {
            ColonyLevelDefinition definition = LoadRules().Levels.Single(l => l.displayName == level);
            Assert.That(definition.requiredProjects, Is.EquivalentTo(projects));
        }

        [Test]
        public void Every_project_has_a_cost_a_feed_and_a_bonus()
        {
            foreach (TerraformProjectDefinition project in LoadRules().Projects)
            {
                Assert.That(project.startCost, Is.GreaterThan(0), project.id);
                Assert.That(project.progressNeeded, Is.GreaterThan(0), project.id);
                Assert.That(project.feeds, Is.Not.Empty, project.id);
                bool bonus = project.happinessCapBonus > 0 || project.creditsBonus > 0 || project.outputBonus.Any(b => b.amount > 0);
                Assert.That(bonus, Is.True, $"{project.id} gives nothing when it's done");
            }
        }

        [Test]
        public void The_balance_timeline_finds_the_biggest_gap()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            BalanceSimulator sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings());
            BalanceSimulator.Result result = new BalanceSimulator.Result { Seconds = 7200 };
            result.UnlockedAt["dew_collector"] = 60;
            result.LevelReachedAt[1] = 600;
            result.ProjectStartedAt["fresh_air"] = 1500;
            result.ProjectDoneAt["fresh_air"] = 3000;

            List<BalanceSimulator.NewThing> timeline = sim.BuildTimeline(result);
            Assert.That(timeline.Select(t => t.Seconds), Is.EqualTo(new[] { 60, 600, 1500, 3000 }));
            Assert.That(timeline[2].IsCounted, Is.False, "starting a project isn't something new");
            Assert.That(sim.FindBiggestGap(result), Is.EqualTo((3000, 7200)), "nothing after Fresh Air until the 2 hours are up");

            result.LevelReachedAt[2] = 5000;
            Assert.That(sim.FindBiggestGap(result), Is.EqualTo((600, 3000)));
        }
    }
}
