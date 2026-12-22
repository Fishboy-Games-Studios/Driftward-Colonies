/*
╔═ BalanceSimulator.cs ═════════════════════════════════════════════════════════════════
║  tests · balance
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BalanceSimTests  →  one simulator per run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Driftward.Economy;
using Driftward.Save;

namespace Driftward.Tests.Balance
{
    /*
    ┏━ BalanceSimulator ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  plays the real economy model with a bot, deterministically
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      AllStrategies          Strategy[]                        all five, in report order
    ┃      ReportMinutes          int[]                             1, 3, 5, 15, 30, 60, 120, 180
    ┃      Resources              ResourceType[]                    every ResourceType
    ┃      buildings              IReadOnlyList<BuildingDefinition>
    ┃      rules                  BuildingRules
    ┃      settings               EconomySettings
    ┃      TimelineMinutes        const int                         120, where pacing matters most
    ┃      CrystalsPerMinigame    double                            5, set from the minigame assets
    ┃      MinigameEverySeconds   int                               600
    ┃      Modifiers              ColonyModifiers                   null for none, simulates a drifted colony
    ┃      EverySecond            Action<ColonyEconomyModel, int>   hook for systems bots skip, like research
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(Strategy, int)      →  Result
    ┃      Describe(Result)        →  string
    ┃      BuildTimeline(Result)   →  List<NewThing>
    ┃      FindBiggestGap(Result)  →  (int from, int to)
    ┃      FormatDuration(int)     →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BalanceSimTests   one per test run
    */
    public class BalanceSimulator
    {
        public const int TimelineMinutes = 120;

        /*
        ┏━ Strategy ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  names how the bot chooses what to buy
        ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Greedy           best credits/sec per credit, support included
        ┃      Cheapest         cheapest affordable, right away
        ┃      Guided           follows the goal line, else cheapest
        ┃      GuidedTimeSkip   Guided, plays minigames, buys Time Skips
        ┃      GuidedSunny      Guided, plays minigames, buys Sunny Spells
        */
        public enum Strategy
        {
            Greedy,
            Cheapest,
            Guided,
            GuidedTimeSkip,
            GuidedSunny,
        }

        public static readonly Strategy[] AllStrategies =
            { Strategy.Greedy, Strategy.Guided, Strategy.Cheapest, Strategy.GuidedTimeSkip, Strategy.GuidedSunny };

        public double CrystalsPerMinigame { get; set; } = 5;

        public ColonyModifiers Modifiers { get; set; }

        public Action<ColonyEconomyModel, int> EverySecond { get; set; }

        public int MinigameEverySeconds { get; set; } = 600;

        private static bool IsGuided(Strategy strategy) => strategy == Strategy.Guided || strategy == Strategy.GuidedTimeSkip || strategy == Strategy.GuidedSunny;

        private static bool ShouldPlayMinigames(Strategy strategy) => strategy == Strategy.GuidedTimeSkip || strategy == Strategy.GuidedSunny;

        private static readonly int[] ReportMinutes = { 1, 3, 5, 15, 30, 60, 120, 180 };
        private static readonly ResourceType[] Resources = (ResourceType[])Enum.GetValues(typeof(ResourceType));

        private readonly IReadOnlyList<BuildingDefinition> buildings;
        private readonly BuildingRules rules;
        private readonly EconomySettings settings;

        public BalanceSimulator(IReadOnlyList<BuildingDefinition> buildings, BuildingRules rules, EconomySettings settings)
        {
            this.buildings = buildings;
            this.rules = rules;
            this.settings = settings;
        }

        /*
        ┏━ Result ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  records one simulated run for the report
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Strategy                                 Strategy
        ┃      Seconds                                  int                                run length
        ┃      UnlockedAt, FirstBoughtAt                Dictionary<string, int>            seconds, by building id
        ┃      CreditsPerSecondAtMinute                 SortedDictionary<int, double>
        ┃      PopulationAtMinute                       SortedDictionary<int, double>
        ┃      HappinessAtMinute                        SortedDictionary<int, double>
        ┃      ShortSeconds, ShortSpells                Dictionary<ResourceType, int>
        ┃      LongestShortSpell                        Dictionary<ResourceType, int>      seconds
        ┃      LowestSatisfaction                       Dictionary<ResourceType, double>   after minute 1
        ┃      BadShortSeconds                          Dictionary<ResourceType, int>      below 80%
        ┃      FirstMilestoneAt                         Dictionary<int, int>
        ┃      FinalCounts                              Dictionary<string, int>
        ┃      LevelReachedAt                           SortedDictionary<int, int>         by level number
        ┃      ProjectStartedAt, ProjectDoneAt          Dictionary<string, int>            seconds, by project id
        ┃      CrystalsEarned, BoostsBought             int
        ┃      BoostCredits                             double                             Time Skip pay, or Sunny Spell's extra
        ┃      TotalCredits                             double                             boosts included
        ┃      Purchases                                int
        ┃      LongestWaitSeconds, LongestWaitEndedAt   int
        ┃      LongestWaitFirstHour                     int
        ┃      FinalCreditsPerSecond                    double
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      BalanceSimulator.Run   one per run
        */
        public class Result
        {
            public Strategy Strategy;
            public int Seconds;
            public readonly Dictionary<string, int> UnlockedAt = new Dictionary<string, int>();
            public readonly Dictionary<string, int> FirstBoughtAt = new Dictionary<string, int>();
            public readonly SortedDictionary<int, double> CreditsPerSecondAtMinute = new SortedDictionary<int, double>();
            public readonly SortedDictionary<int, double> PopulationAtMinute = new SortedDictionary<int, double>();
            public readonly SortedDictionary<int, double> HappinessAtMinute = new SortedDictionary<int, double>();
            public readonly Dictionary<ResourceType, int> ShortSeconds = new Dictionary<ResourceType, int>();
            public readonly Dictionary<ResourceType, int> ShortSpells = new Dictionary<ResourceType, int>();
            public readonly Dictionary<ResourceType, int> LongestShortSpell = new Dictionary<ResourceType, int>();
            public readonly Dictionary<ResourceType, double> LowestSatisfaction = new Dictionary<ResourceType, double>();
            public readonly Dictionary<ResourceType, int> BadShortSeconds = new Dictionary<ResourceType, int>();
            public readonly Dictionary<int, int> FirstMilestoneAt = new Dictionary<int, int>();
            public readonly Dictionary<string, int> FinalCounts = new Dictionary<string, int>();
            public readonly SortedDictionary<int, int> LevelReachedAt = new SortedDictionary<int, int>();
            public readonly Dictionary<string, int> ProjectStartedAt = new Dictionary<string, int>();
            public readonly Dictionary<string, int> ProjectDoneAt = new Dictionary<string, int>();
            public int Purchases;
            public int LongestWaitSeconds;
            public int LongestWaitEndedAt;
            public int LongestWaitFirstHour;
            public double FinalCreditsPerSecond;
            public int CrystalsEarned;
            public int BoostsBought;
            public double BoostCredits;
            public double TotalCredits;
        }

        public Result Run(Strategy strategy, int seconds = 7200)
        {
            ColonyEconomyModel model = new ColonyEconomyModel(settings, buildings, rules, Modifiers);
            Result result = new Result { Strategy = strategy, Seconds = seconds };
            Dictionary<ResourceType, int> shortRun = new Dictionary<ResourceType, int>();
            foreach (ResourceType resource in Resources)
            {
                result.ShortSeconds[resource] = 0;
                result.ShortSpells[resource] = 0;
                result.LongestShortSpell[resource] = 0;
                result.LowestSatisfaction[resource] = 1;
                result.BadShortSeconds[resource] = 0;
                shortRun[resource] = 0;
            }

            int lastPurchase = 0;
            UpdateFirstTimes(model, result, 0);

            double crystalPart = 0;
            for (int second = 1; second <= seconds; second++)
            {
                double earning = model.BoostedCreditsPerSecond;
                result.TotalCredits += earning;
                if (model.IsSunny)
                {
                    result.BoostCredits += earning - model.CreditsPerSecond;
                }

                model.Tick(1);
                EverySecond?.Invoke(model, second);

                if (ShouldPlayMinigames(strategy))
                {
                    if (second % MinigameEverySeconds == 0)
                    {
                        // Fractions carry over, so 5.5 a game pays 5, 6, 5, 6...
                        crystalPart += CrystalsPerMinigame;
                        int whole = (int)Math.Floor(crystalPart);
                        crystalPart -= whole;
                        model.AddCrystals(whole);
                        result.CrystalsEarned += whole;
                    }

                    BuyBoost(model, result, strategy);
                }

                // Every strategy starts the next project as soon as it can
                // pay; the guided player waits until the goal line says so.
                if (model.CanStartProject &&
                    (!IsGuided(strategy) || ColonyGoals.GetNextGoal(model).Kind == GoalKind.StartProject) &&
                    model.TryStartProject())
                {
                    result.ProjectStartedAt[model.CurrentProject.id] = second;
                    lastPurchase = UpdateLongestWait(result, second, lastPurchase);
                }

                int guard = 0;
                int pick;
                while (guard++ < 50 && (pick = FindNextPurchase(model, strategy)) >= 0 && model.TryBuy(pick))
                {
                    result.Purchases++;
                    string id = buildings[pick].id;
                    if (!result.FirstBoughtAt.ContainsKey(id))
                    {
                        result.FirstBoughtAt[id] = second;
                    }

                    lastPurchase = UpdateLongestWait(result, second, lastPurchase);
                }

                UpdateFirstTimes(model, result, second);

                foreach (ResourceType resource in Resources)
                {
                    UpdateShortage(model, result, resource, second, shortRun);
                }

                if (second % 60 == 0 && ReportMinutes.Contains(second / 60))
                {
                    result.CreditsPerSecondAtMinute[second / 60] = model.CreditsPerSecond;
                    result.PopulationAtMinute[second / 60] = model.Population;
                    result.HappinessAtMinute[second / 60] = model.Happiness;
                }
            }

            int tailWait = seconds - lastPurchase;
            if (tailWait > result.LongestWaitSeconds)
            {
                result.LongestWaitSeconds = tailWait;
                result.LongestWaitEndedAt = seconds;
            }

            for (int i = 0; i < buildings.Count; i++)
            {
                result.FinalCounts[buildings[i].id] = model.GetOwned(i);
            }

            result.FinalCreditsPerSecond = model.CreditsPerSecond;
            return result;
        }

        // The guided time-skip player buys a Time Skip; the others a Sunny Spell.
        private static void BuyBoost(ColonyEconomyModel model, Result result, Strategy strategy)
        {
            if (strategy == Strategy.GuidedTimeSkip)
            {
                double paid = model.TryBuyTimeSkip();
                if (paid > 0)
                {
                    result.BoostsBought++;
                    result.BoostCredits += paid;
                    result.TotalCredits += paid;
                }
            }
            else if (!model.IsSunny && model.TryBuySunnySpell())
            {
                result.BoostsBought++;
            }
        }

        // Counts one second of a resource's shortage, or ends its short spell.
        private static void UpdateShortage(ColonyEconomyModel model, Result result, ResourceType resource, int second, Dictionary<ResourceType, int> shortRun)
        {
            bool isShort = model.GetDemand(resource) > 0 && model.GetSatisfaction(resource) < 0.999;
            if (!isShort)
            {
                shortRun[resource] = 0;
                return;
            }

            if (second > 60)
            {
                result.LowestSatisfaction[resource] = Math.Min(result.LowestSatisfaction[resource], model.GetSatisfaction(resource));
            }

            if (model.GetSatisfaction(resource) < 0.8)
            {
                result.BadShortSeconds[resource]++;
            }

            result.ShortSeconds[resource]++;
            if (shortRun[resource] == 0)
            {
                result.ShortSpells[resource]++;
            }

            shortRun[resource]++;
            result.LongestShortSpell[resource] = Math.Max(result.LongestShortSpell[resource], shortRun[resource]);
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  records the wait since the last purchase or project start
        ├─ out ───────────────────────────────────────────
        │      int   second, the new last action
        ├─ example ───────────────────────────────────────
        │      second 900, lastAction 300  →  900, wait 600
        */
        private static int UpdateLongestWait(Result result, int second, int lastAction)
        {
            int wait = second - lastAction;
            if (second <= 3600 && wait > result.LongestWaitFirstHour)
            {
                result.LongestWaitFirstHour = wait;
            }

            if (wait > result.LongestWaitSeconds)
            {
                result.LongestWaitSeconds = wait;
                result.LongestWaitEndedAt = second;
            }

            return second;
        }

        private void UpdateFirstTimes(ColonyEconomyModel model, Result result, int second)
        {
            for (int projectIndex = 0; projectIndex < model.ProjectsDone; projectIndex++)
            {
                string id = model.GetProject(projectIndex).id;
                if (!result.ProjectDoneAt.ContainsKey(id))
                {
                    result.ProjectDoneAt[id] = second;
                }
            }

            for (int level = 1; level <= model.Level; level++)
            {
                if (!result.LevelReachedAt.ContainsKey(level))
                {
                    result.LevelReachedAt[level] = second;
                }
            }

            for (int i = 0; i < buildings.Count; i++)
            {
                string id = buildings[i].id;
                if (model.IsPurchasable(i) && model.IsUnlocked(i) && !result.UnlockedAt.ContainsKey(id))
                {
                    result.UnlockedAt[id] = second;
                }

                foreach (int milestone in rules.Milestones)
                {
                    if (model.GetOwned(i) >= milestone && !result.FirstMilestoneAt.ContainsKey(milestone))
                    {
                        result.FirstMilestoneAt[milestone] = second;
                    }
                }
            }
        }

        // ─── strategies ──────────────────────────────────────────────────

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  picks the building to buy now
        ├─ example ───────────────────────────────────────
        │      Cheapest, nothing affordable  →  -1 (wait)
        */
        private int FindNextPurchase(ColonyEconomyModel model, Strategy strategy)
        {
            switch (strategy)
            {
                case Strategy.Cheapest:
                    return FindCheapestPurchase(model);
                case Strategy.Guided:
                case Strategy.GuidedTimeSkip:
                case Strategy.GuidedSunny:
                    return FindGuidedPurchase(model);
                default:
                    return FindGreedyPurchase(model);
            }
        }

        private static int FindGuidedPurchase(ColonyEconomyModel model)
        {
            ColonyGoal goal = ColonyGoals.GetNextGoal(model);
            if (goal.Kind == GoalKind.StartProject)
            {
                return -1; // Saving up for the project.
            }

            if (goal.Kind == GoalKind.ChooseUpgrade)
            {
                // A new player takes the first upgrade they can pay for.
                for (int choice = 0; choice < model.GetUpgradeCount(goal.BuildingIndex); choice++)
                {
                    if (model.TryChooseUpgrade(goal.BuildingIndex, choice))
                    {
                        break;
                    }
                }

                return -1;
            }

            if (goal.BuildingIndex < 0)
            {
                return FindCheapestPurchase(model);
            }

            return model.CanAfford(goal.BuildingIndex) ? goal.BuildingIndex : -1;
        }

        private static int FindCheapestPurchase(ColonyEconomyModel model)
        {
            int best = -1;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.CanAfford(i) && (best < 0 || model.GetCost(i) < model.GetCost(best)))
                {
                    best = i;
                }
            }

            return best;
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  picks the first item of the best building-plus-support bundle
        ├─ example ───────────────────────────────────────
        │      no bundle earns yet  →  next unlock step
        */
        private int FindGreedyPurchase(ColonyEconomyModel model)
        {
            double baseRate = model.CreditsPerSecond;
            int bestFirst = -1;
            double bestScore = 0;
            double bestCost = 0;

            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.IsPurchasable(i) || !model.IsUnlocked(i))
                {
                    continue;
                }

                ScoreBundle(model, i, out int first, out double cost, out double gain);
                if (first < 0 || cost <= 0 || gain <= baseRate * 1e-9)
                {
                    continue;
                }

                double score = gain / cost;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestFirst = first;
                    bestCost = cost;
                }
            }

            // Working toward the next unlock is worth it when it's cheap next
            // to the best bundle, or when nothing else earns anything.
            int unlockStep = FindNextUnlockStep(model);
            if (unlockStep >= 0 && (bestFirst < 0 || model.GetCost(unlockStep) * 2 < bestCost))
            {
                return model.CanAfford(unlockStep) ? unlockStep : -1;
            }

            // A slow project the next level needs: buy what feeds it when
            // that's cheap next to the best bundle.
            if (ColonyGoals.IsProjectHoldingUpColony(model))
            {
                int feeder = ColonyGoals.FindBestFeeder(model, model.CurrentProject);
                if (feeder >= 0 && (bestFirst < 0 || model.GetCost(feeder) * 2 < bestCost))
                {
                    return model.CanAfford(feeder) ? feeder : -1;
                }
            }

            // Saving up to start the next project comes before a pricey bundle.
            if (model.IsProjectAvailable && !model.CanStartProject && model.CurrentProject.startCost < bestCost)
            {
                return -1;
            }

            if (bestFirst < 0)
            {
                return -1;
            }

            return model.CanAfford(bestFirst) ? bestFirst : -1;
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  plans target plus supports on a copy, up to 12 steps
        ├─ in ────────────────────────────────────────────
        │      model    ColonyEconomyModel   copied, not changed
        │      target   int                  building index
        ├─ out ───────────────────────────────────────────
        │      first   int      item to buy first
        │      cost    double   whole bundle
        │      gain    double   credits/sec gained
        */
        private void ScoreBundle(ColonyEconomyModel model, int target, out int first, out double cost, out double gain)
        {
            ColonyEconomyModel copy = MakeCopy(model, double.MaxValue / 4);
            double startRate = copy.CreditsPerSecond;
            first = -1;
            cost = 0;

            int next = target;
            for (int step = 0; step < 12 && next >= 0; step++)
            {
                double price = copy.GetCost(next);
                if (!copy.TryBuy(next))
                {
                    break;
                }

                if (first < 0)
                {
                    first = next;
                }

                cost += price;
                next = FindSupplierForWorstShortage(copy);
            }

            gain = copy.CreditsPerSecond - startRate;
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  finds the cheapest-per-unit maker of the scarcest resource
        ├─ example ───────────────────────────────────────
        │      nothing short  →  -1
        */
        private static int FindSupplierForWorstShortage(ColonyEconomyModel model)
        {
            ResourceType? worst = null;
            double lowest = 0.999;
            foreach (ResourceType resource in Resources)
            {
                if (model.GetDemand(resource) > 0 && model.GetSatisfaction(resource) < lowest)
                {
                    lowest = model.GetSatisfaction(resource);
                    worst = resource;
                }
            }

            return worst == null ? -1 : ColonyGoals.FindBestMaker(model, worst.Value);
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  finds the buyable building that brings the next unlock closer
        ├─ example ───────────────────────────────────────
        │      everything unlocked  →  -1
        */
        private static int FindNextUnlockStep(ColonyEconomyModel model)
        {
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && !model.IsUnlocked(i) && !model.IsWaitingForLevel(i))
                {
                    return model.FindPreviousPurchasable(i);
                }
            }

            return -1;
        }

        private ColonyEconomyModel MakeCopy(ColonyEconomyModel model, double credits)
        {
            ColonySaveData data = model.CreateSaveData(DateTime.UtcNow);
            data.credits = credits;
            ColonyEconomyModel copy = new ColonyEconomyModel(settings, buildings, rules, Modifiers);
            copy.LoadFrom(data);
            return copy;
        }

        // ─── report ──────────────────────────────────────────────────────

        public string Describe(Result result)
        {
            StringBuilder report = new StringBuilder();
            report.AppendLine($"Strategy: {result.Strategy} ({result.Seconds / 60} simulated minutes, {result.Purchases} purchases)");
            report.AppendLine("  Building           unlocked   first bought   owned at end");
            foreach (BuildingDefinition building in buildings)
            {
                if (!building.isPurchasable)
                {
                    continue;
                }

                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-18} {1,8}   {2,12}   {3,6}",
                    building.displayName, FormatTime(result.UnlockedAt, building.id), FormatTime(result.FirstBoughtAt, building.id),
                    result.FinalCounts.TryGetValue(building.id, out int owned) ? owned : 0));
            }

            report.Append("  Credits/sec:");
            foreach (KeyValuePair<int, double> kv in result.CreditsPerSecondAtMinute)
            {
                report.Append(string.Format(CultureInfo.InvariantCulture, "  {0}m={1:0.#}", kv.Key, kv.Value));
            }

            report.AppendLine();
            if (rules.Levels.Length > 1)
            {
                report.Append("  Colony level reached:");
                for (int level = 1; level < rules.Levels.Length; level++)
                {
                    report.Append(string.Format(CultureInfo.InvariantCulture, "  {0}={1}", rules.Levels[level].displayName,
                        result.LevelReachedAt.TryGetValue(level, out int at) ? FormatDuration(at) : "never"));
                }

                report.AppendLine();
            }

            if (rules.Projects.Length > 0)
            {
                report.Append("  Projects (started / done):");
                foreach (TerraformProjectDefinition project in rules.Projects)
                {
                    report.Append($"  {project.displayName} {FormatTime(result.ProjectStartedAt, project.id)} / {FormatTime(result.ProjectDoneAt, project.id)}");
                }

                report.AppendLine();
            }

            report.Append("  Population / Happiness:");
            foreach (KeyValuePair<int, double> kv in result.PopulationAtMinute)
            {
                report.Append(string.Format(CultureInfo.InvariantCulture, "  {0}m={1:0}/{2:0}%", kv.Key, kv.Value, 100 * result.HappinessAtMinute[kv.Key]));
            }

            report.AppendLine();
            report.AppendLine("  Shortages (share of time short, separate spells, longest spell, lowest level after 1 min, time below 80%):");
            foreach (ResourceType res in Resources)
            {
                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "    {0,-10} {1,5:0.0}%  {2,4} spells  longest {3,-7}  lowest {4,3:0}%  below 80% for {5}",
                    res, 100.0 * result.ShortSeconds[res] / result.Seconds, result.ShortSpells[res], FormatDuration(result.LongestShortSpell[res]),
                    100 * result.LowestSatisfaction[res], FormatDuration(result.BadShortSeconds[res])));
            }

            report.Append("  First milestone reached:");
            foreach (int milestone in rules.Milestones)
            {
                report.Append($"  {milestone}={FormatTime(result.FirstMilestoneAt, milestone)}");
            }

            report.AppendLine();
            report.AppendLine($"  Longest wait between purchases: {FormatDuration(result.LongestWaitFirstHour)} in the first hour, {FormatDuration(result.LongestWaitSeconds)} overall (ending at {FormatDuration(result.LongestWaitEndedAt)})");
            if (ShouldPlayMinigames(result.Strategy))
            {
                double hours = result.Seconds / 3600.0;
                report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  Crystals: {0} earned ({1:0} an hour, one minigame every {2}), {3} boosts bought, boosts added {4:0.0}% of all credits",
                    result.CrystalsEarned, result.CrystalsEarned / hours, FormatDuration(MinigameEverySeconds), result.BoostsBought,
                    result.TotalCredits > 0 ? 100 * result.BoostCredits / result.TotalCredits : 0));
            }

            WriteTimeline(report, result);
            return report.ToString();
        }

        /*
        ┏━ NewThing ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  marks something new for the player at a moment
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Seconds     int
        ┃      What        string   unlock, level or project
        ┃      IsCounted   bool     false for project starts
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      BalanceSimulator.BuildTimeline   one per event
        */
        public readonly struct NewThing
        {
            public NewThing(int seconds, string what, bool counts)
            {
                Seconds = seconds;
                What = what;
                IsCounted = counts;
            }

            public int Seconds { get; }
            public string What { get; }
            public bool IsCounted { get; }
        }

        public List<NewThing> BuildTimeline(Result result)
        {
            List<NewThing> things = new List<NewThing>();
            int end = TimelineMinutes * 60;
            foreach (BuildingDefinition building in buildings)
            {
                if (building.isPurchasable && result.UnlockedAt.TryGetValue(building.id, out int unlockedAt) && unlockedAt > 0 && unlockedAt <= end)
                {
                    things.Add(new NewThing(unlockedAt, building.displayName, true));
                }
            }

            foreach (KeyValuePair<int, int> kv in result.LevelReachedAt)
            {
                if (kv.Value <= end)
                {
                    things.Add(new NewThing(kv.Value, rules.Levels[kv.Key].displayName.ToUpperInvariant(), true));
                }
            }

            foreach (TerraformProjectDefinition project in rules.Projects)
            {
                if (result.ProjectStartedAt.TryGetValue(project.id, out int started) && started <= end)
                {
                    things.Add(new NewThing(started, $"({project.displayName} started)", false));
                }

                if (result.ProjectDoneAt.TryGetValue(project.id, out int done) && done <= end)
                {
                    things.Add(new NewThing(done, $"{project.displayName} done", true));
                }
            }

            return things.OrderBy(x => x.Seconds).ThenBy(x => x.IsCounted ? 0 : 1).ToList();
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  finds the longest early stretch with nothing new
        ├─ example ───────────────────────────────────────
        │      counted at 300 s and 900 s, 1200 s run  →  (300, 900)
        */
        public (int from, int to) FindBiggestGap(Result result)
        {
            int end = TimelineMinutes * 60;
            int last = 0;
            (int from, int to) biggest = (0, 0);
            foreach (NewThing thing in BuildTimeline(result))
            {
                if (!thing.IsCounted)
                {
                    continue;
                }

                if (thing.Seconds - last > biggest.to - biggest.from)
                {
                    biggest = (last, thing.Seconds);
                }

                last = thing.Seconds;
            }

            if (Math.Min(end, result.Seconds) - last > biggest.to - biggest.from)
            {
                biggest = (last, Math.Min(end, result.Seconds));
            }

            return biggest;
        }

        // "New things, first 2 hours:" with one line per minute something
        // happened, then the biggest gap.
        private void WriteTimeline(StringBuilder report, Result result)
        {
            report.AppendLine($"  New things, first {TimelineMinutes / 60} hours (unlocks, levels, finished projects):");
            foreach (IGrouping<int, NewThing> minute in BuildTimeline(result).GroupBy(x => x.Seconds / 60))
            {
                report.AppendLine($"    {minute.Key,4}m  {string.Join(", ", minute.Select(x => x.What))}");
            }

            (int from, int to) gap = FindBiggestGap(result);
            report.AppendLine($"  Biggest gap with nothing new: {FormatDuration(gap.to - gap.from)} (from {FormatDuration(gap.from)} to {FormatDuration(gap.to)})");
        }

        private static string FormatTime<TKey>(Dictionary<TKey, int> times, TKey key) =>
            times.TryGetValue(key, out int seconds) ? FormatDuration(seconds) : "never";

        public static string FormatDuration(int seconds) =>
            seconds < 60 ? $"{seconds}s" : $"{seconds / 60}m{seconds % 60:00}s";
    }
}
