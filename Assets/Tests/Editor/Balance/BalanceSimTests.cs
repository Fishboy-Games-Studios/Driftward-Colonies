/*
╔═ BalanceSimTests.cs ══════════════════════════════════════════════════════════════════
║  tests · balance
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode, by hand
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.IO;
using Driftward.Economy;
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
    ┃      CatalogPath   const string   "Assets/Data/BuildingCatalog.asset"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Test Runner, by hand only   [Explicit], report to Console and Temp/balance_report.txt
    */
    [Explicit("Slow. Run by hand after changing the building numbers.")]
    [Category("Balance")]
    public class BalanceSimTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";

        /// <summary>The score an average player gets in a minigame, from 0 to 1.</summary>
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
    }
}
