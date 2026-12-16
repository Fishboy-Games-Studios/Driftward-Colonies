using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Driftward.Drift;
using Driftward.Daily;
using Driftward.Economy;
using Driftward.Save;
using Driftward.Minigames;
using Driftward.Research;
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

        /// <summary>
        /// Crystals a day from every source, for a casual and a regular player,
        /// and what they buy. Minigames pop up every 8 to 12 minutes while the
        /// game is open (10 on average); the player plays each one, scoring
        /// AssumedScore with no ads.
        /// </summary>
        [Test]
        public void Report_crystals_per_day()
        {
            var daily = AssetDatabase.LoadAssetAtPath<DailySettings>("Assets/Data/DailySettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(daily, Is.Not.Null);
            double perGame = AverageCrystals();
            double gift = Enumerable.Range(1, daily.GiftByDay.Count).Average(daily.GiftFor);
            double perMission = daily.MissionPool.Average(m => m.crystals);
            var report = new StringBuilder("Crystals per day\n");
            report.AppendLine($"   Average minigame {perGame:0.0}, average mission {perMission:0.0}, login gift {gift:0.0} a day over a week (day 7: {daily.GiftFor(7)})");
            foreach (var (name, minutesOpen, missionsDone) in new[] { ("Casual: 2 x 10 min, 2 missions", 20, 2), ("Regular: 4 x 15 min, 3 missions", 60, 3) })
            {
                double games = minutesOpen / 10.0;
                double fromGames = games * perGame, fromMissions = missionsDone * perMission;
                double total = fromGames + fromMissions + gift;
                report.AppendLine($"   {name}: {total:0} Crystals ({fromGames:0} minigames, {fromMissions:0} missions, {gift:0.0} gift) = " +
                                  $"{total / catalog.Rules.Boosts.sunnySpellCost:0.0} Sunny Spells or {total / catalog.Rules.Boosts.timeSkipCost:0.0} Time Skips");
            }

            Debug.Log(report.ToString());
        }

        /// <summary>
        /// Plays five colonies in a row with the Guided bot, first without and
        /// then with the Research Lab. Each colony drifts when it reaches the
        /// top level, or after DriftAfterHours if it is at least at the drift
        /// level by then, and takes the rarest leaders on offer. Shows how much
        /// faster each new colony grows, and what research adds.
        /// </summary>
        [Test]
        public void Report_drifting_through_five_colonies()
        {
            var report = new StringBuilder();
            DriftChain(false, report);
            DriftChain(true, report);
            Debug.Log(report.ToString());
        }

        /// <summary>
        /// The whole loop, as the full game scene plays it: five colonies in a
        /// row with research, every pop-up minigame played (scoring AssumedScore,
        /// no ads) and its Crystals spent on Sunny Spells, plus one day's login
        /// gift and two missions per colony. Compare with the research-only chain.
        /// </summary>
        [Test]
        public void Report_whole_loop_through_five_colonies()
        {
            var report = new StringBuilder();
            DriftChain(true, report, true);
            Debug.Log(report.ToString());
        }

        private static void DriftChain(bool withResearch, StringBuilder report, bool wholeLoop = false)
        {
            const int DriftAfterHours = 3;
            var catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            var driftSettings = AssetDatabase.LoadAssetAtPath<DriftSettings>("Assets/Data/DriftSettings.asset");
            var researchSettings = AssetDatabase.LoadAssetAtPath<ResearchSettings>("Assets/Data/ResearchSettings.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(driftSettings, Is.Not.Null);
            Assert.That(researchSettings, Is.Not.Null);

            int top = catalog.Rules.Levels.Length - 1;
            var drift = new DriftProgress(driftSettings, 12345);
            var daily = AssetDatabase.LoadAssetAtPath<DailySettings>("Assets/Data/DailySettings.asset");
            int dailyCrystals = wholeLoop ? (int)Math.Round(Enumerable.Range(1, daily.GiftByDay.Count).Average(daily.GiftFor) + 2 * daily.MissionPool.Average(m => m.crystals)) : 0;
            int totalSeconds = 0, totalCrystals = 0, totalBoosts = 0;
            report.AppendLine(wholeLoop
                ? $"Whole loop: Guided bot with research, every minigame played ({AverageCrystals():0.0} Crystals each) and spent on Sunny Spells, plus {dailyCrystals} daily Crystals per colony"
                : withResearch
                ? "Drifting with research: Guided bot, five colonies in a row. It studies the cheapest next item when it has twice its cost, and picks the Market Hall"
                : "Drifting: Guided bot, five colonies in a row, no research");
            for (int colony = 1; colony <= 5; colony++)
            {
                var sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings()) { Modifiers = drift.Modifiers() };
                if (wholeLoop)
                {
                    sim.CrystalsPerMinigame = AverageCrystals();
                    sim.MinigameEverySeconds = Math.Max(60, (int)Math.Round(600 * drift.Modifiers().MinigameWaitMultiplier));
                }

                var lab = new ResearchLab(researchSettings);
                var researchDoneAt = new List<(int seconds, string name)>();
                if (withResearch)
                {
                    sim.EverySecond = (model, t) =>
                    {
                        PlayResearch(lab, drift, model, t, researchDoneAt);
                        if (t == 60 && dailyCrystals > 0)
                        {
                            model.AddCrystals(dailyCrystals);
                        }
                    };
                }

                BalanceSimulator.Result r = sim.Run(wholeLoop ? BalanceSimulator.Strategy.GuidedSunny : BalanceSimulator.Strategy.Guided, DriftAfterHours * 3600);
                int driftAt = r.LevelReachedAt.TryGetValue(top, out int t0) ? t0 : r.Seconds;
                int level = r.LevelReachedAt.Where(kv => kv.Value <= driftAt).Select(kv => kv.Key).DefaultIfEmpty(0).Max();
                int projects = r.ProjectDoneAt.Count(kv => kv.Value <= driftAt);
                int research = researchDoneAt.Count(x => x.seconds <= driftAt);
                string Reached(int lvl) => r.LevelReachedAt.TryGetValue(lvl, out int s) ? BalanceSimulator.Duration(s) : "never";
                ColonyModifiers m = drift.Modifiers();
                report.AppendLine($"Colony {colony} on {drift.PlanetName}: credits x{m.CreditsMultiplier:0.00}, terraforming x{m.ProjectSpeedMultiplier:0.00}, " +
                                  $"research x{m.ResearchSpeedMultiplier:0.00}, council {drift.Council.Count}/{drift.Seats} [{string.Join(", ", drift.Council.Select(l => l.Name))}]");
                string levels = string.Join(", ", Enumerable.Range(1, top).Select(i => $"{catalog.Rules.Levels[i].displayName} {Reached(i)}"));
                report.AppendLine($"   {levels}; drifts at {BalanceSimulator.Duration(driftAt)} with level {level}, {projects} projects" +
                                  (withResearch ? $", {research} research" : ""));
                if (wholeLoop)
                {
                    totalSeconds += driftAt;
                    totalCrystals += r.CrystalsEarned + dailyCrystals;
                    totalBoosts += r.BoostsBought;
                    report.AppendLine($"   Crystals: {r.CrystalsEarned} from minigames + {dailyCrystals} daily; {r.BoostsBought} Sunny Spells bought (whole run)");
                }

                if (withResearch)
                {
                    report.AppendLine("   Research done: " + (researchDoneAt.Count == 0 ? "none"
                        : string.Join(", ", researchDoneAt.Select(x => $"{x.name} {BalanceSimulator.Duration(x.seconds)}"))));
                }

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
                Assert.That(drift.Drift(past, chosen, research), Is.True);
            }

            if (wholeLoop)
            {
                report.AppendLine($"Total to the last drift: {BalanceSimulator.Duration(totalSeconds)}, {totalCrystals} Crystals earned, {totalBoosts} Sunny Spells");
            }

            report.AppendLine();
        }

        // The research bot: studies the cheapest next item once it has twice its cost, and builds the Market Hall.
        private static void PlayResearch(ResearchLab lab, DriftProgress drift, ColonyEconomyModel model, int t, List<(int, string)> doneAt)
        {
            ResearchItem finished = lab.Advance(1, model.Modifiers.ResearchSpeedMultiplier);
            bool changed = finished != null;
            if (finished != null)
            {
                doneAt.Add((t, finished.displayName));
            }

            if (lab.CommunityOffer().Count > 0)
            {
                changed |= lab.TryChooseCommunityBuilding("market_hall");
            }

            if (lab.Current == null && lab.IsOpen(model))
            {
                ResearchItem next = new[] { ResearchBranch.Nature, ResearchBranch.Community, ResearchBranch.Discovery }
                    .Select(lab.NextIn).Where(i => i != null).OrderBy(i => i.cost).FirstOrDefault();
                if (next != null && model.Credits >= 2 * next.cost)
                {
                    lab.TryStart(next, model);
                }
            }

            if (changed)
            {
                model.SetExtraModifiers(ColonyEconomy.ResearchModifiers(lab, drift));
            }
        }
    }
}
