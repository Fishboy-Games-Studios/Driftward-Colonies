/*
╔═ BalanceSimTests.cs ══════════════════════════════════════════════════════════════════
║  tests · balance
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode, by hand
║      /balance-sim skill
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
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
    /*
    ┏━ BalanceSimTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  plays three simulated hours with bots and writes a balance report
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CatalogPath       const string   "Assets/Data/BuildingCatalog.asset"
    ┃      AssumedScore      const float    0.6, an average minigame round
    ┃      DriftAfterHours   const int      3, longest stay per colony
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Test Runner, by hand only   [Explicit], report to Console and Temp/balance_report.txt
    */
    [Explicit("Slow. Run by hand after changing the building numbers.")]
    [Category("Balance")]
    public class BalanceSimTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";

        private const float AssumedScore = 0.6f;
        private const int DriftAfterHours = 3;

        // Crystals an average round pays, averaged over every minigame asset.
        private static double GetAverageCrystals()
        {
            double total = 0;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:MinigameDefinition", new[] { "Assets/Data/Minigames" }))
            {
                MinigameDefinition definition = AssetDatabase.LoadAssetAtPath<MinigameDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                total += MinigameReward.GetBaseReward(definition, AssumedScore);
                count++;
            }

            return count > 0 ? total / count : 0;
        }

        [Test]
        public void Report_three_hours_of_play()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, $"No building catalog at {CatalogPath}");

            BalanceSimulator sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings())
            {
                CrystalsPerMinigame = GetAverageCrystals(),
            };
            string report = "";
            foreach (BalanceSimulator.Strategy strategy in BalanceSimulator.AllStrategies)
            {
                report += sim.Describe(sim.Run(strategy, 3 * 3600)) + "\n";
            }

            report += $"Crystal bots assume every pop-up is played, scoring {AssumedScore:0.0#} on average with no ads: {GetAverageCrystals():0.0} Crystals a game.\n";
            File.WriteAllText("Temp/balance_report.txt", report);
            Debug.Log(report);
        }

        [Test]
        public void Report_crystals_per_day()
        {
            DailySettings daily = AssetDatabase.LoadAssetAtPath<DailySettings>("Assets/Data/DailySettings.asset");
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(daily, Is.Not.Null);
            double perGame = GetAverageCrystals();
            double gift = Enumerable.Range(1, daily.GiftByDay.Count).Average(daily.GetGift);
            double perMission = daily.MissionPool.Average(m => m.crystals);
            StringBuilder report = new StringBuilder("Crystals per day\n");
            report.AppendLine($"   Average minigame {perGame:0.0}, average mission {perMission:0.0}, login gift {gift:0.0} a day over a week (day 7: {daily.GetGift(7)})");
            foreach ((string name, int minutesOpen, int missionsDone) in new[] { ("Casual: 2 x 10 min, 2 missions", 20, 2), ("Regular: 4 x 15 min, 3 missions", 60, 3) })
            {
                double games = minutesOpen / 10.0;
                double fromGames = games * perGame, fromMissions = missionsDone * perMission;
                double total = fromGames + fromMissions + gift;
                report.AppendLine($"   {name}: {total:0} Crystals ({fromGames:0} minigames, {fromMissions:0} missions, {gift:0.0} gift) = " +
                                  $"{total / catalog.Rules.Boosts.sunnySpellCost:0.0} Sunny Spells or {total / catalog.Rules.Boosts.timeSkipCost:0.0} Time Skips");
            }

            Debug.Log(report.ToString());
        }

        [Test]
        public void Report_drifting_through_five_colonies()
        {
            StringBuilder report = new StringBuilder();
            RunDriftChain(false, report);
            RunDriftChain(true, report);
            Debug.Log(report.ToString());
        }

        [Test]
        public void Report_whole_loop_through_five_colonies()
        {
            StringBuilder report = new StringBuilder();
            RunDriftChain(true, report, true);
            Debug.Log(report.ToString());
        }

        /*
        ┌─ BalanceSimTests ───────────────────────────────
        │  plays five colonies in a row, drifting between them
        ├─ in ────────────────────────────────────────────
        │      withResearch   bool            research bot plays too
        │      report         StringBuilder   lines appended here
        │      wholeLoop      bool            adds minigames, Sunny Spells, dailies
        ├─ example ───────────────────────────────────────
        │      false, report  →  one line block per colony, no research
        */
        private static void RunDriftChain(bool withResearch, StringBuilder report, bool wholeLoop = false)
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            DriftSettings driftSettings = AssetDatabase.LoadAssetAtPath<DriftSettings>("Assets/Data/DriftSettings.asset");
            ResearchSettings researchSettings = AssetDatabase.LoadAssetAtPath<ResearchSettings>("Assets/Data/ResearchSettings.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(driftSettings, Is.Not.Null);
            Assert.That(researchSettings, Is.Not.Null);

            int top = catalog.Rules.Levels.Length - 1;
            DriftProgress drift = new DriftProgress(driftSettings, 12345);
            DailySettings daily = AssetDatabase.LoadAssetAtPath<DailySettings>("Assets/Data/DailySettings.asset");
            int dailyCrystals = wholeLoop ? (int)Math.Round(Enumerable.Range(1, daily.GiftByDay.Count).Average(daily.GetGift) + 2 * daily.MissionPool.Average(m => m.crystals)) : 0;
            int totalSeconds = 0, totalCrystals = 0, totalBoosts = 0;
            report.AppendLine(wholeLoop
                ? $"Whole loop: Guided bot with research, every minigame played ({GetAverageCrystals():0.0} Crystals each) and spent on Sunny Spells, plus {dailyCrystals} daily Crystals per colony"
                : withResearch
                ? "Drifting with research: Guided bot, five colonies in a row. It studies the cheapest next item when it has twice its cost, and picks the Market Hall"
                : "Drifting: Guided bot, five colonies in a row, no research");
            for (int colony = 1; colony <= 5; colony++)
            {
                BalanceSimulator sim = new BalanceSimulator(catalog.Buildings, catalog.Rules, new EconomySettings()) { Modifiers = drift.GetModifiers() };
                if (wholeLoop)
                {
                    sim.CrystalsPerMinigame = GetAverageCrystals();
                    sim.MinigameEverySeconds = Math.Max(60, (int)Math.Round(600 * drift.GetModifiers().MinigameWaitMultiplier));
                }

                ResearchLab lab = new ResearchLab(researchSettings);
                List<(int seconds, string name)> researchDoneAt = new List<(int seconds, string name)>();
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

                BalanceSimulator.Result result = sim.Run(wholeLoop ? BalanceSimulator.Strategy.GuidedSunny : BalanceSimulator.Strategy.Guided, DriftAfterHours * 3600);
                int driftAt = result.LevelReachedAt.TryGetValue(top, out int t0) ? t0 : result.Seconds;
                int level = result.LevelReachedAt.Where(kv => kv.Value <= driftAt).Select(kv => kv.Key).DefaultIfEmpty(0).Max();
                int projects = result.ProjectDoneAt.Count(kv => kv.Value <= driftAt);
                int research = researchDoneAt.Count(x => x.seconds <= driftAt);
                string Reached(int lvl) => result.LevelReachedAt.TryGetValue(lvl, out int reachedAt) ? BalanceSimulator.FormatDuration(reachedAt) : "never";
                ColonyModifiers modifiers = drift.GetModifiers();
                report.AppendLine($"Colony {colony} on {drift.PlanetName}: credits x{modifiers.CreditsMultiplier:0.00}, terraforming x{modifiers.ProjectSpeedMultiplier:0.00}, " +
                                  $"research x{modifiers.ResearchSpeedMultiplier:0.00}, council {drift.Council.Count}/{drift.Seats} [{string.Join(", ", drift.Council.Select(l => l.Name))}]");
                string levels = string.Join(", ", Enumerable.Range(1, top).Select(i => $"{catalog.Rules.Levels[i].displayName} {Reached(i)}"));
                report.AppendLine($"   {levels}; drifts at {BalanceSimulator.FormatDuration(driftAt)} with level {level}, {projects} projects" +
                                  (withResearch ? $", {research} research" : ""));
                if (wholeLoop)
                {
                    totalSeconds += driftAt;
                    totalCrystals += result.CrystalsEarned + dailyCrystals;
                    totalBoosts += result.BoostsBought;
                    report.AppendLine($"   Crystals: {result.CrystalsEarned} from minigames + {dailyCrystals} daily; {result.BoostsBought} Sunny Spells bought (whole run)");
                }

                if (withResearch)
                {
                    report.AppendLine("   Research done: " + (researchDoneAt.Count == 0 ? "none"
                        : string.Join(", ", researchDoneAt.Select(x => $"{x.name} {BalanceSimulator.FormatDuration(x.seconds)}"))));
                }

                double points = driftSettings.Council.GetProgressPoints(level, driftAt);
                report.AppendLine($"   Next draw: {100 * driftSettings.Council.GetRarityOdds(points)[(int)Rarity.Legendary]:0.0}% Legendary per leader, " +
                                  $"{100 * driftSettings.Council.GetChanceOfLegendaryInDraw(points):0}% chance of at least one in the draw");

                ColonyEconomyModel past = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules);
                past.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, level = level, projectsDone = projects, secondsPlayed = driftAt });
                if (!drift.CanDrift(past))
                {
                    report.AppendLine("   Never reached the drift level: stops here.");
                    break;
                }

                List<Leader> chosen = drift.DrawFor(past).OrderByDescending(l => l.Rarity).ToList();
                Assert.That(drift.TryDrift(past, chosen, research), Is.True);
            }

            if (wholeLoop)
            {
                report.AppendLine($"Total to the last drift: {BalanceSimulator.FormatDuration(totalSeconds)}, {totalCrystals} Crystals earned, {totalBoosts} Sunny Spells");
            }

            report.AppendLine();
        }

        // The research bot: studies the cheapest next item once it has twice its cost, and builds the Market Hall.
        private static void PlayResearch(ResearchLab lab, DriftProgress drift, ColonyEconomyModel model, int second, List<(int, string)> doneAt)
        {
            ResearchItem finished = lab.TickStudy(1, model.Modifiers.ResearchSpeedMultiplier);
            bool changed = finished != null;
            if (finished != null)
            {
                doneAt.Add((second, finished.displayName));
            }

            if (lab.GetCommunityOffer().Count > 0)
            {
                changed |= lab.TryChooseCommunityBuilding("market_hall");
            }

            if (lab.Current == null && lab.IsOpen(model))
            {
                ResearchItem next = new[] { ResearchBranch.Nature, ResearchBranch.Community, ResearchBranch.Discovery }
                    .Select(lab.FindNextInBranch).Where(i => i != null).OrderBy(i => i.cost).FirstOrDefault();
                if (next != null && model.Credits >= 2 * next.cost)
                {
                    lab.TryStart(next, model);
                }
            }

            if (changed)
            {
                model.SetExtraModifiers(ColonyEconomy.GetResearchModifiers(lab, drift));
            }
        }
    }
}
