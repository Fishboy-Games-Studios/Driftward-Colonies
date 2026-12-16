using System.IO;
using Driftward.Economy;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests.Balance
{
    /// <summary>
    /// Plays two simulated hours with bot players, using the real building
    /// catalog, and writes a report. It takes a while, so it's [Explicit]:
    /// it only runs when picked by hand in the Test Runner
    /// (Window > General > Test Runner > EditMode > BalanceSimTests > right-click > Run).
    /// The report goes to the Console and to Temp/balance_report.txt.
    /// </summary>
    [Explicit("Slow. Run by hand after changing the building numbers.")]
    [Category("Balance")]
    public class BalanceSimTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";

        [Test]
        public void Report_two_hours_of_play()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, $"No building catalog at {CatalogPath}");

            var sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings());
            string report = "";
            foreach (BalanceSimulator.Strategy strategy in new[] { BalanceSimulator.Strategy.Greedy, BalanceSimulator.Strategy.Cheapest })
            {
                report += sim.Describe(sim.Run(strategy)) + "\n";
            }

            File.WriteAllText("Temp/balance_report.txt", report);
            Debug.Log(report);
        }
    }
}
