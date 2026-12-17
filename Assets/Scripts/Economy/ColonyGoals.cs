/*
╔═ ColonyGoals.cs ══════════════════════════════════════════════════════════════════════
║  game logic · goal line
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      GoalKind      enum
║      ColonyGoal    struct
║      ColonyGoals   static class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyHUD goal line, BalanceSimulator
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /*
    ┏━ GoalKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the kind of next step the goal line suggests
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      None           nothing to suggest
    ┃      FixShortage    build what makes a short resource
    ┃      BuildFirst     unlocked, none owned yet
    ┃      Unlock         buy more to unlock the next
    ┃      EarnMore       best credits per credit
    ┃      Milestone      EarnMore, a few from ×2
    ┃      LevelUp        colonists or Happiness for the next level
    ┃      StartProject   pay to start the next project, index -1
    ┃      FeedProject    build what feeds the running project
    */
    public enum GoalKind
    {
        None,
        FixShortage,
        BuildFirst,
        Unlock,
        EarnMore,
        Milestone,
        LevelUp,
        StartProject,
        FeedProject,
        /// <summary>A building's two upgrades are ready and one is affordable: pick one.</summary>
        ChooseUpgrade,
    }

    /*
    ┏━ ColonyGoal ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one suggested next step and its building
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Kind            GoalKind
    ┃      BuildingIndex   int      -1 when none
    ┃      Text            string   "Goal: build your first Hab Dome"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyGoals.Next   recomputed as the colony changes
    */
    public readonly struct ColonyGoal
    {
        public ColonyGoal(GoalKind kind, int buildingIndex, string text)
        {
            Kind = kind;
            BuildingIndex = buildingIndex;
            Text = text;
        }

        public GoalKind Kind { get; }

        public int BuildingIndex { get; }

        public string Text { get; }

        public static ColonyGoal None => new ColonyGoal(GoalKind.None, -1, "");
    }

    /*
    ┏━ ColonyGoals ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  picks the most useful next step: shortage, new building, income
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PatienceSeconds          const double   120 s saving before suggesting income
    ┃      SlowProjectSeconds       const double   180 s left before suggesting feeding it
    ┃      UnlockLookaheadSeconds   const double   600 s of income to chase an unlock
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Next(ColonyEconomyModel)                                   →  ColonyGoal
    ┃      SecondsToAfford(ColonyEconomyModel, int)                   →  double
    ┃      BestMakerOf(ColonyEconomyModel, ResourceType)              →  int
    ┃      FeederOf(ColonyEconomyModel, TerraformProjectDefinition)   →  int
    ┃      ProjectIsHoldingUpTheColony(ColonyEconomyModel)            →  bool
    ┃      Plural(string, int)                                        →  string
    */
    public static class ColonyGoals
    {
        private static readonly ResourceType[] AllResources = (ResourceType[])Enum.GetValues(typeof(ResourceType));

        public static ColonyGoal Next(ColonyEconomyModel model)
        {
            if (model == null)
            {
                return ColonyGoal.None;
            }

            // 1. The scarcest resource, if something is short and the player can build more of it.
            ResourceType? worst = null;
            double lowest = 0.999;
            foreach (ResourceType resource in AllResources)
            {
                if (model.GetDemand(resource) > 0 && model.GetSatisfaction(resource) < lowest)
                {
                    lowest = model.GetSatisfaction(resource);
                    worst = resource;
                }
            }

            // At night on a planet with long nights, Sunlight is short until sunrise;
            // only something that glows in the dark helps.
            if (worst == ResourceType.Sunlight && model.IsNight)
            {
                int glow = -1;
                for (int i = 0; i < model.BuildingCount && glow < 0; i++)
                {
                    if (model.CanBuildMore(i) && model.GlowsAtNight(i) && AmountOf(model.GetDefinition(i).makes, ResourceType.Sunlight) > 0)
                    {
                        glow = i;
                    }
                }

                string tip = glow >= 0 ? $" {Capitalize(Article(model.GetDefinition(glow).displayName))} {model.GetDefinition(glow).displayName} glows through it." : "";
                return new ColonyGoal(GoalKind.FixShortage, glow,
                    $"Goal: night has fallen, so Sunlight is low until sunrise.{tip}");
            }

            if (worst != null)
            {
                int maker = BestMakerOf(model, worst.Value);
                if (maker >= 0)
                {
                    string name = model.GetDefinition(maker).displayName;
                    return new ColonyGoal(GoalKind.FixShortage, maker,
                        $"Goal: {worst.Value} is running short. Build {Article(name)} {name}.");
                }
            }

            // 1b. A building upgrade is ready and the player can pay for one.
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.IsUpgradeReady(i))
                {
                    continue;
                }

                for (int c = 0; c < model.GetUpgradeCount(i); c++)
                {
                    if (model.Credits >= model.GetUpgradeCost(i, c))
                    {
                        string name = model.GetDefinition(i).displayName;
                        return new ColonyGoal(GoalKind.ChooseUpgrade, i,
                            $"Goal: choose an upgrade for your {Plural(name, 2)}. Tap Upgrade on its card.");
                    }
                }
            }

            // 2. Happiness is all that stands between the colony and its next
            // level, and a building that cheers people up is a short wait away.
            ColonyGoal happier = HappinessForLevelGoal(model);
            if (happier.Kind != GoalKind.None && SecondsToAfford(model, happier.BuildingIndex) <= PatienceSeconds)
            {
                return happier;
            }

            // 3 and 4. Something new, as long as it's only a short wait away.
            // Further off than that, growing income comes first (step 7), so a
            // new player doesn't save for ages for a building that earns nothing.
            ColonyGoal newThing = NewBuildingGoal(model);
            if (newThing.Kind != GoalKind.None && SecondsToAfford(model, newThing.BuildingIndex) <= PatienceSeconds)
            {
                return newThing;
            }

            // 5. Start the next terraforming project when it's a short wait away.
            if (model.IsProjectAvailable && SecondsToAfford(model.CurrentProject.startCost, model) <= PatienceSeconds)
            {
                TerraformProjectDefinition p = model.CurrentProject;
                return new ColonyGoal(GoalKind.StartProject, -1,
                    $"Goal: start the {p.displayName} project ({FormatCredits(p.startCost)} credits).");
            }

            // 6. The next level needs the running project, and it's slow:
            // build more of what feeds it.
            ColonyGoal feed = FeedProjectGoal(model);
            if (feed.Kind != GoalKind.None && SecondsToAfford(model, feed.BuildingIndex) <= PatienceSeconds)
            {
                return feed;
            }

            // 7. Grow income: the credit earner that gives the most per credit.
            // When that's a home and the next level needs more colonists, say so.
            ColonyGoal earn = EarnMoreGoal(model);
            if (earn.Kind != GoalKind.None)
            {
                ColonyLevelDefinition next = model.NextLevel;
                if (next != null && !model.HasPopulationForNextLevel &&
                    AmountOf(model.GetDefinition(earn.BuildingIndex).makes, ResourceType.Colonists) > 0)
                {
                    return new ColonyGoal(GoalKind.LevelUp, earn.BuildingIndex,
                        $"Goal: grow to {next.population:0} colonists to become {Article(next.displayName)} {next.displayName} ({Math.Floor(model.Population + 1e-6):0}/{next.population:0}). Build {Article(model.GetDefinition(earn.BuildingIndex).displayName)} {model.GetDefinition(earn.BuildingIndex).displayName}.");
                }

                return earn;
            }

            return newThing.Kind != GoalKind.None ? newThing : happier;
        }

        // When the colony has the colonists for its next level but not the
        // Happiness, the building that raises Happiness for the fewest credits.
        private static ColonyGoal HappinessForLevelGoal(ColonyEconomyModel model)
        {
            ColonyLevelDefinition next = model.NextLevel;
            if (next == null || !model.HasPopulationForNextLevel || model.HasHappinessForNextLevel)
            {
                return ColonyGoal.None;
            }

            int best = -1;
            double bestPrice = double.MaxValue;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                BuildingDefinition b = model.GetDefinition(i);
                if (!model.CanBuildMore(i) || model.GetBaseCheers(i) <= 0)
                {
                    continue;
                }

                double price = model.GetCost(i) / (model.GetBaseCheers(i) * model.GetMultiplier(i));
                if (price < bestPrice)
                {
                    bestPrice = price;
                    best = i;
                }
            }

            if (best < 0)
            {
                return ColonyGoal.None;
            }

            string name = model.GetDefinition(best).displayName;
            return new ColonyGoal(GoalKind.LevelUp, best,
                $"Goal: raise Happiness to {next.happiness * 100:0}% to become {Article(next.displayName)} {next.displayName}. Build {Article(name)} {name}.");
        }

        public const double PatienceSeconds = 120;

        public const double SlowProjectSeconds = 180;

        public const double UnlockLookaheadSeconds = 600;

        // Building more of what feeds the running project, when terraforming
        // is all the next level is waiting for and it would take a while.
        private static ColonyGoal FeedProjectGoal(ColonyEconomyModel model)
        {
            TerraformProjectDefinition p = model.CurrentProject;
            if (!ProjectIsHoldingUpTheColony(model))
            {
                return ColonyGoal.None;
            }

            int best = FeederOf(model, p);
            if (best < 0)
            {
                return ColonyGoal.None;
            }

            string name = model.GetDefinition(best).displayName;
            ResourceType fed = MainFeed(model, p, best);
            return new ColonyGoal(GoalKind.FeedProject, best,
                $"Goal: build {Article(name)} {name}. Spare {fed} speeds up {p.displayName} ({model.ProjectFraction * 100:0}%).");
        }

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  true when the next level waits on a slow running project
        ├─ example ───────────────────────────────────────
        │      level needs Fresh Air, 400 s left  →  true
        */
        public static bool ProjectIsHoldingUpTheColony(ColonyEconomyModel model) =>
            model.CurrentProject != null && model.IsProjectRunning &&
            model.ProjectsNeededForNextLevel.Contains(model.CurrentProject) &&
            model.ProjectSecondsLeft > SlowProjectSeconds;

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  the unlocked building adding most project progress per credit
        ├─ example ───────────────────────────────────────
        │      Fresh Air fed by Sunlight  →  Sun Catcher's index; none  →  -1
        */
        public static int FeederOf(ColonyEconomyModel model, TerraformProjectDefinition project)
        {
            int best = -1;
            double bestValue = 0;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.CanBuildMore(i))
                {
                    continue;
                }

                BuildingDefinition b = model.GetDefinition(i);
                double progress = 0;
                foreach (ResourceAmount feed in project.feeds)
                {
                    progress += feed.amount * AmountOf(b.makes, feed.resource) * model.GetMultiplier(i);
                    progress -= feed.amount * AmountOf(b.uses, feed.resource);
                }

                double value = progress / model.GetCost(i);
                if (value > bestValue)
                {
                    bestValue = value;
                    best = i;
                }
            }

            return best;
        }

        private static ResourceType MainFeed(ColonyEconomyModel model, TerraformProjectDefinition project, int building)
        {
            ResourceType main = project.feeds.Count > 0 ? project.feeds[0].resource : ResourceType.Sunlight;
            double most = 0;
            foreach (ResourceAmount feed in project.feeds)
            {
                double amount = feed.amount * AmountOf(model.GetDefinition(building).makes, feed.resource);
                if (amount > most)
                {
                    most = amount;
                    main = feed.resource;
                }
            }

            return main;
        }

        private static string FormatCredits(double credits) =>
            credits.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  seconds of income until the player has this many credits
        ├─ out ───────────────────────────────────────────
        │      double   0 if affordable, ∞ with no income
        ├─ example ───────────────────────────────────────
        │      cost 100, have 40, 10/s  →  6
        */
        public static double SecondsToAfford(double cost, ColonyEconomyModel model)
        {
            double missing = cost - model.Credits;
            if (missing <= 0)
            {
                return 0;
            }

            return model.CreditsPerSecond > 0 ? missing / model.CreditsPerSecond : double.PositiveInfinity;
        }

        public static double SecondsToAfford(ColonyEconomyModel model, int index)
        {
            double missing = model.GetCost(index) - model.Credits;
            if (missing <= 0)
            {
                return 0;
            }

            return model.CreditsPerSecond > 0 ? missing / model.CreditsPerSecond : double.PositiveInfinity;
        }

        // An unlocked building the player hasn't tried yet, or else a step
        // toward unlocking the next one.
        // True for a building that earns nothing, cheers no one and makes only
        // things no unlocked building uses yet (a Pebble Quarry before the
        // Trading Post), when the building that would use it is still far off.
        private static bool IsUselessForNow(ColonyEconomyModel model, int index)
        {
            BuildingDefinition b = model.GetDefinition(index);
            if (b.creditsPerSecond > 0 || b.cheers > 0)
            {
                return false;
            }

            foreach (ResourceAmount make in b.makes)
            {
                for (int i = 0; i < model.BuildingCount; i++)
                {
                    if (i != index && model.IsUnlocked(i) && AmountOf(model.GetDefinition(i).uses, make.resource) > 0)
                    {
                        return false;
                    }
                }
            }

            for (int i = index + 1; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && !model.IsUnlocked(i))
                {
                    return model.IsWaitingForLevel(i) || SecondsToAfford(model, i) > UnlockLookaheadSeconds;
                }
            }

            return false;
        }

        private static ColonyGoal NewBuildingGoal(ColonyEconomyModel model)
        {
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.CanBuildMore(i) && model.GetOwned(i) == 0 && !IsUselessForNow(model, i))
                {
                    return new ColonyGoal(GoalKind.BuildFirst, i, $"Goal: build your first {model.GetDefinition(i).displayName}.");
                }
            }

            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && !model.IsUnlocked(i))
                {
                    int previous = model.PreviousPurchasable(i);
                    // Not worth working toward yet if the new building itself
                    // would take ages to afford: grow income first.
                    if (previous < 0 || model.IsWaitingForLevel(i) || SecondsToAfford(model, i) > UnlockLookaheadSeconds)
                    {
                        break;
                    }

                    int needed = model.UnlockAtPreviousCount;
                    return new ColonyGoal(GoalKind.Unlock, previous,
                        $"Goal: own {needed} {Plural(model.GetDefinition(previous).displayName, needed)} to unlock a new building ({model.GetOwned(previous)}/{needed}).");
                }
            }

            return ColonyGoal.None;
        }

        // The credit earner or social building that adds the most credits per
        // credit spent, among those affordable within PatienceSeconds (or else
        // the quickest to afford). When it's a few away from its next x2
        // bonus, the goal says so.
        private static ColonyGoal EarnMoreGoal(ColonyEconomyModel model)
        {
            int best = -1;
            double bestValue = 0;
            int quickest = -1;
            double quickestWait = double.MaxValue;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                BuildingDefinition b = model.GetDefinition(i);
                bool earns = model.GetBaseCredits(i) > 0;
                bool cheers = model.GetBaseCheers(i) > 0;
                if (!model.CanBuildMore(i) || (!earns && !cheers))
                {
                    continue;
                }

                // A credit earner counts its full output: if it causes a
                // shortage, step 1 suggests the fix next. A social building
                // counts what the extra Happiness would really add.
                double gain = earns
                    ? model.GetBaseCredits(i) * model.GetMultiplier(i) * (b.happinessAffectsIncome ? model.IncomeMultiplier : 1)
                    : model.PreviewCreditsPerSecondGain(i);
                if (gain <= 0)
                {
                    continue;
                }

                double wait = SecondsToAfford(model, i);
                if (wait < quickestWait)
                {
                    quickestWait = wait;
                    quickest = i;
                }

                double value = gain / model.GetCost(i);
                if (wait <= PatienceSeconds && value > bestValue)
                {
                    bestValue = value;
                    best = i;
                }
            }

            if (best < 0)
            {
                best = quickest;
            }

            if (best < 0)
            {
                return ColonyGoal.None;
            }

            string name = model.GetDefinition(best).displayName;
            int owned = model.GetOwned(best);
            int next = model.GetNextMilestone(best);
            if (model.GetDefinition(best).creditsPerSecond <= 0)
            {
                return new ColonyGoal(GoalKind.EarnMore, best,
                    $"Goal: build {(owned == 0 ? Article(name) : "another")} {name} to cheer up your colonists.");
            }

            if (next > 0 && next - owned <= 5)
            {
                return new ColonyGoal(GoalKind.Milestone, best,
                    $"Goal: get to {next} {Plural(name, next)} to double their output ({owned}/{next}).");
            }

            return new ColonyGoal(GoalKind.EarnMore, best,
                owned == 0 ? $"Goal: build your first {name} to earn more credits." : $"Goal: build another {name} to earn more credits.");
        }

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  finds the cheapest unlocked maker of a resource, per unit
        ├─ out ───────────────────────────────────────────
        │      int   building index, -1 if none
        ├─ example ───────────────────────────────────────
        │      Ore before any mine unlocks  →  -1
        */
        public static int BestMakerOf(ColonyEconomyModel model, ResourceType resource)
        {
            int best = -1;
            double bestPricePerUnit = double.MaxValue;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.CanBuildMore(i))
                {
                    continue;
                }

                double amount = AmountOf(model.GetDefinition(i).makes, resource);
                if (amount <= 0)
                {
                    continue;
                }

                double pricePerUnit = model.GetCost(i) / (amount * model.GetMultiplier(i));
                if (pricePerUnit < bestPricePerUnit)
                {
                    bestPricePerUnit = pricePerUnit;
                    best = i;
                }
            }

            return best;
        }

        public static double AmountOf(List<ResourceAmount> list, ResourceType resource)
        {
            double total = 0;
            if (list != null)
            {
                foreach (ResourceAmount a in list)
                {
                    if (a.resource == resource)
                    {
                        total += a.amount;
                    }
                }
            }

            return total;
        }

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  adds an s unless the count is 1
        ├─ example ───────────────────────────────────────
        │      "Solar Panel", 2  →  "Solar Panels"
        */
        public static string Plural(string name, int count) => count == 1 ? name : name + "s";

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  picks "a" or "an" from the first letter
        ├─ example ───────────────────────────────────────
        │      "Ice Extractor"  →  "an"
        */
        public static string Article(string name) =>
            !string.IsNullOrEmpty(name) && "AEIOUaeiou".IndexOf(name[0]) >= 0 ? "an" : "a";

        static string Capitalize(string word) =>
            string.IsNullOrEmpty(word) ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);
    }
}
