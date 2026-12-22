/*
╔═ BalanceSimulator.cs ═════════════════════════════════════════════════════════════════
║  tests · balance
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      BalanceSimulator   class
║      Strategy           enum
║      Result             class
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

namespace Driftward.Tests.Balance
{
    /*
    ┏━ BalanceSimulator ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  plays the real economy model with a bot, deterministically
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      AllStrategies          Strategy[]                        Greedy, Guided, Cheapest (report order)
    ┃      ReportMinutes          int[]                             1, 3, 5, 15, 30, 60, 120, 180
    ┃      buildings              IReadOnlyList<BuildingDefinition>
    ┃      rules                  BuildingRules
    ┃      settings               EconomySettings
    ┃      TimelineMinutes        const int                         120, where pacing matters most
    ┃      CrystalsPerMinigame    double                            5, set from the minigame assets
    ┃      MinigameEverySeconds   int                               600
    ┃      Modifiers              ColonyModifiers                   null for none, simulates a drifted colony
    ┃      EverySecond            Action<ColonyEconomyModel, int>   hook for systems bots skip, like research
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run(Strategy, int)   →  Result
    ┃      Describe(Result)     →  string
    ┃      Timeline(Result)     →  List<NewThing>
    ┃      BiggestGap(Result)   →  (int from, int to)
    ┃      Duration(int)        →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BalanceSimTests   one per test run
    */
    public class BalanceSimulator
    {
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

        private static bool IsGuided(Strategy s) => s == Strategy.Guided || s == Strategy.GuidedTimeSkip || s == Strategy.GuidedSunny;

        private static bool PlaysMinigames(Strategy s) => s == Strategy.GuidedTimeSkip || s == Strategy.GuidedSunny;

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
            foreach (ResourceType r in Resources)
            {
                result.ShortSeconds[r] = 0;
                result.ShortSpells[r] = 0;
                result.LongestShortSpell[r] = 0;
                result.LowestSatisfaction[r] = 1;
                result.BadShortSeconds[r] = 0;
                shortRun[r] = 0;
            }

            int lastPurchase = 0;
            Record(model, result, 0);

            double crystalPart = 0;
            for (int t = 1; t <= seconds; t++)
            {
                double earning = model.BoostedCreditsPerSecond;
                result.TotalCredits += earning;
                if (model.IsSunny)
                {
                    result.BoostCredits += earning - model.CreditsPerSecond;
                }

                model.Tick(1);
                EverySecond?.Invoke(model, t);

                if (PlaysMinigames(strategy))
                {
                    if (t % MinigameEverySeconds == 0)
                    {
                        // Fractions carry over, so 5.5 a game pays 5, 6, 5, 6...
                        crystalPart += CrystalsPerMinigame;
                        int whole = (int)Math.Floor(crystalPart);
                        crystalPart -= whole;
                        model.AddCrystals(whole);
                        result.CrystalsEarned += whole;
                    }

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

                // Every strategy starts the next project as soon as it can
                // pay; the guided player waits until the goal line says so.
                if (model.CanStartProject &&
                    (!IsGuided(strategy) || ColonyGoals.Next(model).Kind == GoalKind.StartProject) &&
                    model.TryStartProject())
                {
                    result.ProjectStartedAt[model.CurrentProject.id] = t;
                    lastPurchase = NoteAction(result, t, lastPurchase);
                }

                int guard = 0;
                int pick;
                while (guard++ < 50 && (pick = Choose(model, strategy)) >= 0 && model.TryBuy(pick))
                {
                    result.Purchases++;
                    string id = buildings[pick].id;
                    if (!result.FirstBoughtAt.ContainsKey(id))
                    {
                        result.FirstBoughtAt[id] = t;
                    }

                    lastPurchase = NoteAction(result, t, lastPurchase);
                }

                Record(model, result, t);

                foreach (ResourceType r in Resources)
                {
                    bool isShort = model.GetDemand(r) > 0 && model.GetSatisfaction(r) < 0.999;
                    if (isShort)
                    {
                        if (t > 60)
                        {
                            result.LowestSatisfaction[r] = Math.Min(result.LowestSatisfaction[r], model.GetSatisfaction(r));
                        }

                        if (model.GetSatisfaction(r) < 0.8)
                        {
                            result.BadShortSeconds[r]++;
                        }

                        result.ShortSeconds[r]++;
                        if (shortRun[r] == 0)
                        {
                            result.ShortSpells[r]++;
                        }

                        shortRun[r]++;
                        result.LongestShortSpell[r] = Math.Max(result.LongestShortSpell[r], shortRun[r]);
                    }
                    else
                    {
                        shortRun[r] = 0;
                    }
                }

                if (t % 60 == 0 && ReportMinutes.Contains(t / 60))
                {
                    result.CreditsPerSecondAtMinute[t / 60] = model.CreditsPerSecond;
                    result.PopulationAtMinute[t / 60] = model.Population;
                    result.HappinessAtMinute[t / 60] = model.Happiness;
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

        // A purchase or project start at time t: tracks the longest wait between them.
        private static int NoteAction(Result result, int t, int lastAction)
        {
            int wait = t - lastAction;
            if (t <= 3600 && wait > result.LongestWaitFirstHour)
            {
                result.LongestWaitFirstHour = wait;
            }

            if (wait > result.LongestWaitSeconds)
            {
                result.LongestWaitSeconds = wait;
                result.LongestWaitEndedAt = t;
            }

            return t;
        }

        private void Record(ColonyEconomyModel model, Result result, int t)
        {
            for (int p = 0; p < model.ProjectsDone; p++)
            {
                string id = model.GetProject(p).id;
                if (!result.ProjectDoneAt.ContainsKey(id))
                {
                    result.ProjectDoneAt[id] = t;
                }
            }

            for (int level = 1; level <= model.Level; level++)
            {
                if (!result.LevelReachedAt.ContainsKey(level))
                {
                    result.LevelReachedAt[level] = t;
                }
            }

            for (int i = 0; i < buildings.Count; i++)
            {
                string id = buildings[i].id;
                if (model.IsPurchasable(i) && model.IsUnlocked(i) && !result.UnlockedAt.ContainsKey(id))
                {
                    result.UnlockedAt[id] = t;
                }

                foreach (int milestone in rules.Milestones)
                {
                    if (model.GetOwned(i) >= milestone && !result.FirstMilestoneAt.ContainsKey(milestone))
                    {
                        result.FirstMilestoneAt[milestone] = t;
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
        private int Choose(ColonyEconomyModel model, Strategy strategy)
        {
            switch (strategy)
            {
                case Strategy.Cheapest:
                    return ChooseCheapest(model);
                case Strategy.Guided:
                case Strategy.GuidedTimeSkip:
                case Strategy.GuidedSunny:
                    return ChooseGuided(model);
                default:
                    return ChooseGreedy(model);
            }
        }

        private static int ChooseGuided(ColonyEconomyModel model)
        {
            ColonyGoal goal = ColonyGoals.Next(model);
            if (goal.Kind == GoalKind.StartProject)
            {
                return -1; // Saving up for the project.
            }

            if (goal.Kind == GoalKind.ChooseUpgrade)
            {
                // A new player takes the first upgrade they can pay for.
                for (int c = 0; c < model.GetUpgradeCount(goal.BuildingIndex); c++)
                {
                    if (model.TryChooseUpgrade(goal.BuildingIndex, c))
                    {
                        break;
                    }
                }

                return -1;
            }

            if (goal.BuildingIndex < 0)
            {
                return ChooseCheapest(model);
            }

            return model.CanAfford(goal.BuildingIndex) ? goal.BuildingIndex : -1;
        }

        private static int ChooseCheapest(ColonyEconomyModel model)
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
        │  buys the first item of the best building-plus-support bundle
        ├─ example ───────────────────────────────────────
        │      no bundle earns yet  →  next unlock step
        */
        private int ChooseGreedy(ColonyEconomyModel model)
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

                Plan(model, i, out int first, out double cost, out double gain);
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
            int unlockStep = NextUnlockStep(model);
            if (unlockStep >= 0 && (bestFirst < 0 || model.GetCost(unlockStep) * 2 < bestCost))
            {
                return model.CanAfford(unlockStep) ? unlockStep : -1;
            }

            // A slow project the next level needs: buy what feeds it when
            // that's cheap next to the best bundle.
            if (ColonyGoals.ProjectIsHoldingUpTheColony(model))
            {
                int feeder = ColonyGoals.FeederOf(model, model.CurrentProject);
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
        private void Plan(ColonyEconomyModel model, int target, out int first, out double cost, out double gain)
        {
            ColonyEconomyModel copy = Copy(model, double.MaxValue / 4);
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
                next = SupplierForWorstShortage(copy);
            }

            gain = copy.CreditsPerSecond - startRate;
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  cheapest-per-unit maker of the shortest resource
        ├─ example ───────────────────────────────────────
        │      nothing short  →  -1
        */
        private static int SupplierForWorstShortage(ColonyEconomyModel model)
        {
            ResourceType? worst = null;
            double lowest = 0.999;
            foreach (ResourceType r in Resources)
            {
                if (model.GetDemand(r) > 0 && model.GetSatisfaction(r) < lowest)
                {
                    lowest = model.GetSatisfaction(r);
                    worst = r;
                }
            }

            return worst == null ? -1 : ColonyGoals.BestMakerOf(model, worst.Value);
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  the buyable building that brings the next unlock closer
        ├─ example ───────────────────────────────────────
        │      everything unlocked  →  -1
        */
        private static int NextUnlockStep(ColonyEconomyModel model)
        {
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && !model.IsUnlocked(i) && !model.IsWaitingForLevel(i))
                {
                    return model.PreviousPurchasable(i);
                }
            }

            return -1;
        }

        private ColonyEconomyModel Copy(ColonyEconomyModel model, double credits)
        {
            Save.ColonySaveData data = model.ToSaveData(DateTime.UtcNow);
            data.credits = credits;
            ColonyEconomyModel copy = new ColonyEconomyModel(settings, buildings, rules, Modifiers);
            copy.LoadFrom(data);
            return copy;
        }

        // ─── report ──────────────────────────────────────────────────────

        public string Describe(Result r)
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine($"Strategy: {r.Strategy} ({r.Seconds / 60} simulated minutes, {r.Purchases} purchases)");
            s.AppendLine("  Building           unlocked   first bought   owned at end");
            foreach (BuildingDefinition b in buildings)
            {
                if (!b.purchasable)
                {
                    continue;
                }

                s.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-18} {1,8}   {2,12}   {3,6}",
                    b.displayName, Clock(r.UnlockedAt, b.id), Clock(r.FirstBoughtAt, b.id),
                    r.FinalCounts.TryGetValue(b.id, out int n) ? n : 0));
            }

            s.Append("  Credits/sec:");
            foreach (KeyValuePair<int, double> kv in r.CreditsPerSecondAtMinute)
            {
                s.Append(string.Format(CultureInfo.InvariantCulture, "  {0}m={1:0.#}", kv.Key, kv.Value));
            }

            s.AppendLine();
            if (rules.Levels.Length > 1)
            {
                s.Append("  Colony level reached:");
                for (int level = 1; level < rules.Levels.Length; level++)
                {
                    s.Append(string.Format(CultureInfo.InvariantCulture, "  {0}={1}", rules.Levels[level].displayName,
                        r.LevelReachedAt.TryGetValue(level, out int at) ? Duration(at) : "never"));
                }

                s.AppendLine();
            }

            if (rules.Projects.Length > 0)
            {
                s.Append("  Projects (started / done):");
                foreach (TerraformProjectDefinition p in rules.Projects)
                {
                    s.Append($"  {p.displayName} {Clock(r.ProjectStartedAt, p.id)} / {Clock(r.ProjectDoneAt, p.id)}");
                }

                s.AppendLine();
            }

            s.Append("  Population / Happiness:");
            foreach (KeyValuePair<int, double> kv in r.PopulationAtMinute)
            {
                s.Append(string.Format(CultureInfo.InvariantCulture, "  {0}m={1:0}/{2:0}%", kv.Key, kv.Value, 100 * r.HappinessAtMinute[kv.Key]));
            }

            s.AppendLine();
            s.AppendLine("  Shortages (share of time short, separate spells, longest spell, lowest level after 1 min, time below 80%):");
            foreach (ResourceType res in Resources)
            {
                s.AppendLine(string.Format(CultureInfo.InvariantCulture, "    {0,-10} {1,5:0.0}%  {2,4} spells  longest {3,-7}  lowest {4,3:0}%  below 80% for {5}",
                    res, 100.0 * r.ShortSeconds[res] / r.Seconds, r.ShortSpells[res], Duration(r.LongestShortSpell[res]),
                    100 * r.LowestSatisfaction[res], Duration(r.BadShortSeconds[res])));
            }

            s.Append("  First milestone reached:");
            foreach (int m in rules.Milestones)
            {
                s.Append($"  {m}={Clock(r.FirstMilestoneAt, m)}");
            }

            s.AppendLine();
            s.AppendLine($"  Longest wait between purchases: {Duration(r.LongestWaitFirstHour)} in the first hour, {Duration(r.LongestWaitSeconds)} overall (ending at {Duration(r.LongestWaitEndedAt)})");
            if (PlaysMinigames(r.Strategy))
            {
                double hours = r.Seconds / 3600.0;
                s.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  Crystals: {0} earned ({1:0} an hour, one minigame every {2}), {3} boosts bought, boosts added {4:0.0}% of all credits",
                    r.CrystalsEarned, r.CrystalsEarned / hours, Duration(MinigameEverySeconds), r.BoostsBought,
                    r.TotalCredits > 0 ? 100 * r.BoostCredits / r.TotalCredits : 0));
            }

            AppendTimeline(s, r);
            return s.ToString();
        }

        public const int TimelineMinutes = 120;

        /*
        ┏━ NewThing ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  marks something new for the player at a moment
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Seconds   int
        ┃      What      string   unlock, level or project
        ┃      Counts    bool     false for project starts
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      BalanceSimulator.Timeline   one per event
        */
        public readonly struct NewThing
        {
            public NewThing(int seconds, string what, bool counts)
            {
                Seconds = seconds;
                What = what;
                Counts = counts;
            }

            public int Seconds { get; }
            public string What { get; }
            public bool Counts { get; }
        }

        public List<NewThing> Timeline(Result r)
        {
            List<NewThing> things = new List<NewThing>();
            int end = TimelineMinutes * 60;
            foreach (BuildingDefinition b in buildings)
            {
                if (b.purchasable && r.UnlockedAt.TryGetValue(b.id, out int t) && t > 0 && t <= end)
                {
                    things.Add(new NewThing(t, b.displayName, true));
                }
            }

            foreach (KeyValuePair<int, int> kv in r.LevelReachedAt)
            {
                if (kv.Value <= end)
                {
                    things.Add(new NewThing(kv.Value, rules.Levels[kv.Key].displayName.ToUpperInvariant(), true));
                }
            }

            foreach (TerraformProjectDefinition p in rules.Projects)
            {
                if (r.ProjectStartedAt.TryGetValue(p.id, out int started) && started <= end)
                {
                    things.Add(new NewThing(started, $"({p.displayName} started)", false));
                }

                if (r.ProjectDoneAt.TryGetValue(p.id, out int done) && done <= end)
                {
                    things.Add(new NewThing(done, $"{p.displayName} done", true));
                }
            }

            return things.OrderBy(x => x.Seconds).ThenBy(x => x.Counts ? 0 : 1).ToList();
        }

        /*
        ┌─ BalanceSimulator ──────────────────────────────
        │  the longest early stretch with nothing new
        ├─ example ───────────────────────────────────────
        │      new things at 300 s and 900 s only  →  (300, 900)
        */
        public (int from, int to) BiggestGap(Result r)
        {
            int end = TimelineMinutes * 60;
            int last = 0;
            (int from, int to) biggest = (0, 0);
            foreach (NewThing thing in Timeline(r))
            {
                if (!thing.Counts)
                {
                    continue;
                }

                if (thing.Seconds - last > biggest.to - biggest.from)
                {
                    biggest = (last, thing.Seconds);
                }

                last = thing.Seconds;
            }

            if (Math.Min(end, r.Seconds) - last > biggest.to - biggest.from)
            {
                biggest = (last, Math.Min(end, r.Seconds));
            }

            return biggest;
        }

        // "New things, first 2 hours:" with one line per minute something
        // happened, then the biggest gap.
        private void AppendTimeline(StringBuilder s, Result r)
        {
            s.AppendLine($"  New things, first {TimelineMinutes / 60} hours (unlocks, levels, finished projects):");
            foreach (IGrouping<int, NewThing> minute in Timeline(r).GroupBy(x => x.Seconds / 60))
            {
                s.AppendLine($"    {minute.Key,4}m  {string.Join(", ", minute.Select(x => x.What))}");
            }

            (int from, int to) gap = BiggestGap(r);
            s.AppendLine($"  Biggest gap with nothing new: {Duration(gap.to - gap.from)} (from {Duration(gap.from)} to {Duration(gap.to)})");
        }

        private static string Clock<TKey>(Dictionary<TKey, int> times, TKey key) =>
            times.TryGetValue(key, out int t) ? Duration(t) : "never";

        public static string Duration(int seconds) =>
            seconds < 60 ? $"{seconds}s" : $"{seconds / 60}m{seconds % 60:00}s";
    }
}
