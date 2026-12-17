using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Driftward.Economy;

namespace Driftward.Tests.Balance
{
    /// <summary>
    /// Plays the colony with a simple bot, using the real economy model, to
    /// see how the numbers feel over time without anyone tapping buttons.
    /// Pure C#, so it runs fast and gives the same answer every time.
    /// </summary>
    public class BalanceSimulator
    {
        public enum Strategy
        {
            /// <summary>Saves up for whatever adds the most credits/sec per credit, support buildings included.</summary>
            Greedy,
            /// <summary>Buys the cheapest thing it can afford, whenever it can.</summary>
            Cheapest,
            /// <summary>
            /// A new player who does what the goal line says: saves up for the
            /// building it names. With no goal, buys the cheapest thing.
            /// </summary>
            Guided,
            /// <summary>
            /// Guided, and also plays every pop-up minigame (one every
            /// MinigameEverySeconds, paying CrystalsPerMinigame) and spends
            /// the Crystals on Time Skips.
            /// </summary>
            GuidedTimeSkip,
            /// <summary>Like GuidedTimeSkip, but spends the Crystals on Sunny Spells.</summary>
            GuidedSunny,
        }

        /// <summary>Every strategy, in the order the report lists them.</summary>
        public static readonly Strategy[] AllStrategies =
            { Strategy.Greedy, Strategy.Guided, Strategy.Cheapest, Strategy.GuidedTimeSkip, Strategy.GuidedSunny };

        /// <summary>Crystals an average minigame pays (no ad). Set from the minigame assets.</summary>
        public double CrystalsPerMinigame { get; set; } = 5;

        /// <summary>Lasting changes from past colonies and the council, to simulate a colony after a drift. Null for none.</summary>
        public ColonyModifiers Modifiers { get; set; }

        /// <summary>
        /// Called after every simulated second with the colony and the time,
        /// so a test can play a system the bots don't know about (such as research).
        /// </summary>
        public Action<ColonyEconomyModel, int> EverySecond { get; set; }

        /// <summary>How often a crystal bot plays a minigame: the middle of the 8 to 12 minute wait.</summary>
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
            /// <summary>Lowest satisfaction seen after the first minute, to tell a 99% shortage from a 30% one.</summary>
            public readonly Dictionary<ResourceType, double> LowestSatisfaction = new Dictionary<ResourceType, double>();
            /// <summary>Seconds spent below 80% satisfaction: shortages that really hurt.</summary>
            public readonly Dictionary<ResourceType, int> BadShortSeconds = new Dictionary<ResourceType, int>();
            public readonly Dictionary<int, int> FirstMilestoneAt = new Dictionary<int, int>();
            public readonly Dictionary<string, int> FinalCounts = new Dictionary<string, int>();
            /// <summary>When each colony level was reached, by level number.</summary>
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
            /// <summary>Extra credits from boosts: Time Skip payouts, or the extra half of credits earned during Sunny Spells.</summary>
            public double BoostCredits;
            /// <summary>Every credit earned, boosts included.</summary>
            public double TotalCredits;
        }

        public Result Run(Strategy strategy, int seconds = 7200)
        {
            var model = new ColonyEconomyModel(settings, buildings, rules, Modifiers);
            var result = new Result { Strategy = strategy, Seconds = seconds };
            var shortRun = new Dictionary<ResourceType, int>();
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

        // ---------- Strategies ----------

        /// <summary>The building to buy now, or -1 to wait.</summary>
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

        /// <summary>
        /// For each building, plans a small "bundle": the building plus the
        /// support buildings it would need to run at full speed. Picks the
        /// bundle with the best credits/sec gained per credit spent, and buys
        /// its first item when affordable (otherwise waits for it). When no
        /// bundle earns anything yet, works toward unlocking the next building.
        /// </summary>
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

        /// <summary>
        /// Buys `target` on a copy of the colony, then keeps adding whichever
        /// unlocked building makes the scarcest input, until the colony runs
        /// smoothly again (or 12 steps). Returns the first item, total cost
        /// and credits/sec gained.
        /// </summary>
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

        /// <summary>
        /// The unlocked building that makes the most-short resource for the
        /// fewest credits per unit (so a Fusion Reactor beats a 100th Solar
        /// Panel), or -1 if nothing is short.
        /// </summary>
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

        /// <summary>The buyable building that gets the next locked one closer to unlocking, or -1.</summary>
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
            var data = model.ToSaveData(DateTime.UtcNow);
            data.credits = credits;
            var copy = new ColonyEconomyModel(settings, buildings, rules, Modifiers);
            copy.LoadFrom(data);
            return copy;
        }

        // ---------- Report ----------

        public string Describe(Result r)
        {
            var s = new StringBuilder();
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
            foreach (var kv in r.CreditsPerSecondAtMinute)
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
            foreach (var kv in r.PopulationAtMinute)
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

        /// <summary>Minutes the timeline covers: the first two hours, where pacing matters most.</summary>
        public const int TimelineMinutes = 120;

        /// <summary>
        /// Something new for the player at a moment in time: a building
        /// unlocking, a colony level, or a terraforming project finishing.
        /// Project starts are listed too, but don't count as new.
        /// </summary>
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

        /// <summary>Everything new in the first TimelineMinutes, in time order.</summary>
        public List<NewThing> Timeline(Result r)
        {
            var things = new List<NewThing>();
            int end = TimelineMinutes * 60;
            foreach (BuildingDefinition b in buildings)
            {
                if (b.purchasable && r.UnlockedAt.TryGetValue(b.id, out int t) && t > 0 && t <= end)
                {
                    things.Add(new NewThing(t, b.displayName, true));
                }
            }

            foreach (var kv in r.LevelReachedAt)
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

        /// <summary>The longest stretch in the first TimelineMinutes with nothing new: (from, to) in seconds.</summary>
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
            foreach (var minute in Timeline(r).GroupBy(x => x.Seconds / 60))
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
