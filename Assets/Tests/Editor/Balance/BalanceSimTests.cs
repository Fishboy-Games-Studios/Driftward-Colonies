/*
╔═ BalanceSimTests.cs ══════════════════════════════════════════════════════════════════
║  tests · balance
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode, by hand
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.IO;
using Driftward.Economy;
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

        [Test]
        public void Report_three_hours_of_play()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, $"No building catalog at {CatalogPath}");

            var sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings());
            string report = "";
            foreach (BalanceSimulator.Strategy strategy in BalanceSimulator.AllStrategies)
            {
                report += sim.Describe(sim.Run(strategy, 3 * 3600)) + "\n";
            }

            File.WriteAllText("Temp/balance_report.txt", report);
            Debug.Log(report);
        }
    }
}
