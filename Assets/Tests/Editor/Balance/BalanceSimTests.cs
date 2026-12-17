using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Save;
using Driftward.Minigames;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests.Balance
{
    /*
    ┏━ BalanceSimTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  plays three simulated hours with bots and writes a balance report
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CatalogPath    const string   "Assets/Data/BuildingCatalog.asset"
    ┃      AssumedScore   const float    0.6, an average minigame round
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Test Runner, by hand only   [Explicit], report to Console and Temp/balance_report.txt
    */
    [Explicit("Slow. Run by hand after changing the building numbers.")]
    [Category("Balance")]
    public class BalanceSimTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";

        private const float AssumedScore = 0.6f;

        // Crystals an average round pays, averaged over every minigame asset.
        private static double AverageCrystals()
        {
            double total = 0;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:MinigameDefinition", new[] { "Assets/Data/Minigames" }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<MinigameDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                total += MinigameReward.Base(definition, AssumedScore);
                count++;
            }

            return count > 0 ? total / count : 0;
        }

        [Test]
        public void Report_three_hours_of_play()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, $"No building catalog at {CatalogPath}");

            var sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings())
            {
                CrystalsPerMinigame = AverageCrystals(),
            };
            string report = "";
            foreach (BalanceSimulator.Strategy strategy in BalanceSimulator.AllStrategies)
            {
                report += sim.Describe(sim.Run(strategy, 3 * 3600)) + "\n";
            }

            report += $"Crystal bots assume every pop-up is played, scoring {AssumedScore:0.0#} on average with no ads: {AverageCrystals():0.0} Crystals a game.\n";
            File.WriteAllText("Temp/balance_report.txt", report);
            Debug.Log(report);
        }

        /// <summary>
        /// Plays five colonies in a row with the Guided bot. Each drifts when it
        /// reaches the top level, or after DriftAfterHours if it is at least at
        /// the drift level by then, and takes the rarest leaders on offer.
        /// Shows how much faster each new colony grows.
        /// </summary>
        [Test]
        public void Report_drifting_through_five_colonies()
        {
            const int DriftAfterHours = 3;
            var catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            var driftSettings = AssetDatabase.LoadAssetAtPath<DriftSettings>("Assets/Data/DriftSettings.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(driftSettings, Is.Not.Null);

            int top = catalog.Rules.Levels.Length - 1;
            var drift = new DriftProgress(driftSettings, 12345);
            var report = new StringBuilder("Drifting: Guided bot, five colonies in a row\n");
            for (int colony = 1; colony <= 5; colony++)
            {
                var sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings()) { Modifiers = drift.Modifiers() };
                BalanceSimulator.Result r = sim.Run(BalanceSimulator.Strategy.Guided, DriftAfterHours * 3600);
                int driftAt = r.LevelReachedAt.TryGetValue(top, out int t) ? t : r.Seconds;
                int level = r.LevelReachedAt.Where(kv => kv.Value <= driftAt).Select(kv => kv.Key).DefaultIfEmpty(0).Max();
                int projects = r.ProjectDoneAt.Count(kv => kv.Value <= driftAt);
                string Reached(int lvl) => r.LevelReachedAt.TryGetValue(lvl, out int s) ? BalanceSimulator.Duration(s) : "never";
                report.AppendLine($"Colony {colony} on {drift.PlanetName}: credits x{drift.Modifiers().CreditsMultiplier:0.00}, " +
                                  $"terraforming x{drift.Modifiers().ProjectSpeedMultiplier:0.00}, council {drift.Council.Count}/{drift.Seats} " +
                                  $"[{string.Join(", ", drift.Council.Select(l => l.Name))}]");
                string levels = string.Join(", ", Enumerable.Range(1, top).Select(i => $"{catalog.Rules.Levels[i].displayName} {Reached(i)}"));
                report.AppendLine($"   {levels}; drifts at {BalanceSimulator.Duration(driftAt)} with level {level} and {projects} projects");
                double points = driftSettings.Council.ProgressPoints(level, driftAt);
                report.AppendLine($"   Next draw: {100 * driftSettings.Council.RarityOdds(points)[(int)Rarity.Legendary]:0.0}% Legendary per leader, " +
                                  $"{100 * driftSettings.Council.ChanceOfLegendaryInDraw(points):0}% chance of at least one in the draw");

                var past = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules);
                past.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, level = level, projectsDone = projects, secondsPlayed = driftAt });
                if (!drift.CanDrift(past))
                {
                    report.AppendLine("   Never reached the drift level: stops here.");
                    break;
                }

                List<Leader> chosen = drift.DrawFor(past).OrderByDescending(l => l.Rarity).ToList();
                Assert.That(drift.Drift(past, chosen), Is.True);
            }

            Debug.Log(report.ToString());
        }
    }
}
