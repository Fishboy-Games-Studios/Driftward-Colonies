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
    ┃      None            nothing to suggest
    ┃      FixShortage     build what makes a short resource
    ┃      BuildFirst      unlocked, none owned yet
    ┃      Unlock          buy more to unlock the next
    ┃      EarnMore        best credits per credit
    ┃      Milestone       EarnMore, a few from ×2
    ┃      LevelUp         colonists or Happiness for the next level
    ┃      StartProject    pay to start the next project, index -1
    ┃      FeedProject     build what feeds the running project
    ┃      ChooseUpgrade   upgrades ready, one affordable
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
    ┃      GetNextGoal(ColonyEconomyModel)                                 →  ColonyGoal
    ┃      GetSecondsToAfford(ColonyEconomyModel, int)                     →  double
    ┃      FindBestMaker(ColonyEconomyModel, ResourceType)                 →  int
    ┃      FindBestFeeder(ColonyEconomyModel, TerraformProjectDefinition)  →  int
    ┃      IsProjectHoldingUpColony(ColonyEconomyModel)                    →  bool
    ┃      FormatPlural(string, int)                                       →  string
    */
    public static class ColonyGoals
    {
        private static readonly ResourceType[] AllResources = (ResourceType[])Enum.GetValues(typeof(ResourceType));

        public static ColonyGoal GetNextGoal(ColonyEconomyModel model)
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
                    if (model.CanBuildMore(i) && model.IsGlowingAtNight(i) && GetTotalAmount(model.GetDefinition(i).makes, ResourceType.Sunlight) > 0)
                    {
                        glow = i;
                    }
                }

                string tip = glow >= 0 ? $" {FormatCapitalized(GetArticle(model.GetDefinition(glow).displayName))} {model.GetDefinition(glow).displayName} glows through it." : "";
                return new ColonyGoal(GoalKind.FixShortage, glow,
                    $"Goal: night has fallen, so Sunlight is low until sunrise.{tip}");
            }

            if (worst != null)
            {
                int maker = FindBestMaker(model, worst.Value);
                if (maker >= 0)
                {
                    string name = model.GetDefinition(maker).displayName;
                    return new ColonyGoal(GoalKind.FixShortage, maker,
                        $"Goal: {worst.Value} is running short. Build {GetArticle(name)} {name}.");
                }
            }

            // 1b. A building upgrade is ready and the player can pay for one.
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.IsUpgradeReady(i))
                {
                    continue;
                }

                for (int choice = 0; choice < model.GetUpgradeCount(i); choice++)
                {
                    if (model.Credits >= model.GetUpgradeCost(i, choice))
                    {
                        string name = model.GetDefinition(i).displayName;
                        return new ColonyGoal(GoalKind.ChooseUpgrade, i,
                            $"Goal: choose an upgrade for your {FormatPlural(name, 2)}. Tap Upgrade on its card.");
                    }
                }
            }

            // 2. Happiness is all that stands between the colony and its next
            // level, and a building that cheers people up is a short wait away.
            ColonyGoal happier = FindHappinessForLevelGoal(model);
            if (happier.Kind != GoalKind.None && GetSecondsToAfford(model, happier.BuildingIndex) <= PatienceSeconds)
            {
                return happier;
            }

            // 3 and 4. Something new, as long as it's only a short wait away.
            // Further off than that, growing income comes first (step 7), so a
            // new player doesn't save for ages for a building that earns nothing.
            ColonyGoal newThing = FindNewBuildingGoal(model);
            if (newThing.Kind != GoalKind.None && GetSecondsToAfford(model, newThing.BuildingIndex) <= PatienceSeconds)
            {
                return newThing;
            }

            // 5. Start the next terraforming project when it's a short wait away.
            if (model.IsProjectAvailable && GetSecondsToAfford(model.CurrentProject.startCost, model) <= PatienceSeconds)
            {
                TerraformProjectDefinition project = model.CurrentProject;
                return new ColonyGoal(GoalKind.StartProject, -1,
                    $"Goal: start the {project.displayName} project ({FormatCredits(project.startCost)} credits).");
            }

            // 6. The next level needs the running project, and it's slow:
            // build more of what feeds it.
            ColonyGoal feed = FindFeedProjectGoal(model);
            if (feed.Kind != GoalKind.None && GetSecondsToAfford(model, feed.BuildingIndex) <= PatienceSeconds)
            {
                return feed;
            }

            // 7. Grow income: the credit earner that gives the most per credit.
            // When that's a home and the next level needs more colonists, say so.
            ColonyGoal earn = FindEarnMoreGoal(model);
            if (earn.Kind != GoalKind.None)
            {
                ColonyLevelDefinition next = model.NextLevel;
                if (next != null && !model.HasPopulationForNextLevel &&
                    GetTotalAmount(model.GetDefinition(earn.BuildingIndex).makes, ResourceType.Colonists) > 0)
                {
                    return new ColonyGoal(GoalKind.LevelUp, earn.BuildingIndex,
                        $"Goal: grow to {next.population:0} colonists to become {GetArticle(next.displayName)} {next.displayName} ({Math.Floor(model.Population + 1e-6):0}/{next.population:0}). Build {GetArticle(model.GetDefinition(earn.BuildingIndex).displayName)} {model.GetDefinition(earn.BuildingIndex).displayName}.");
                }

                return earn;
            }

            return newThing.Kind != GoalKind.None ? newThing : happier;
        }

        // When the colony has the colonists for its next level but not the
        // Happiness, the building that raises Happiness for the fewest credits.
        private static ColonyGoal FindHappinessForLevelGoal(ColonyEconomyModel model)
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
                BuildingDefinition building = model.GetDefinition(i);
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
                $"Goal: raise Happiness to {next.happiness * 100:0}% to become {GetArticle(next.displayName)} {next.displayName}. Build {GetArticle(name)} {name}.");
        }

        public const double PatienceSeconds = 120;

        public const double SlowProjectSeconds = 180;

        public const double UnlockLookaheadSeconds = 600;

        // Building more of what feeds the running project, when terraforming
        // is all the next level is waiting for and it would take a while.
        private static ColonyGoal FindFeedProjectGoal(ColonyEconomyModel model)
        {
            TerraformProjectDefinition project = model.CurrentProject;
            if (!IsProjectHoldingUpColony(model))
            {
                return ColonyGoal.None;
            }

            int best = FindBestFeeder(model, project);
            if (best < 0)
            {
                return ColonyGoal.None;
            }

            string name = model.GetDefinition(best).displayName;
            ResourceType fed = GetMainFeed(model, project, best);
            return new ColonyGoal(GoalKind.FeedProject, best,
                $"Goal: build {GetArticle(name)} {name}. Spare {fed} speeds up {project.displayName} ({model.ProjectFraction * 100:0}%).");
        }

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  true when the next level waits on a slow running project
        ├─ example ───────────────────────────────────────
        │      level needs Fresh Air, 400 s left  →  true
        */
        public static bool IsProjectHoldingUpColony(ColonyEconomyModel model) =>
            model.CurrentProject != null && model.IsProjectRunning &&
            model.ProjectsNeededForNextLevel.Contains(model.CurrentProject) &&
            model.ProjectSecondsLeft > SlowProjectSeconds;

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  the unlocked building adding most project progress per credit
        ├─ example ───────────────────────────────────────
        │      Fresh Air fed by Sunlight  →  Sun Catcher's index; none  →  -1
        */
        public static int FindBestFeeder(ColonyEconomyModel model, TerraformProjectDefinition project)
        {
            int best = -1;
            double bestValue = 0;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.CanBuildMore(i))
                {
                    continue;
                }

                BuildingDefinition building = model.GetDefinition(i);
                double progress = 0;
                foreach (ResourceAmount feed in project.feeds)
                {
                    progress += feed.amount * GetTotalAmount(building.makes, feed.resource) * model.GetMultiplier(i);
                    progress -= feed.amount * GetTotalAmount(building.uses, feed.resource);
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

        private static ResourceType GetMainFeed(ColonyEconomyModel model, TerraformProjectDefinition project, int building)
        {
            ResourceType main = project.feeds.Count > 0 ? project.feeds[0].resource : ResourceType.Sunlight;
            double most = 0;
            foreach (ResourceAmount feed in project.feeds)
            {
                double amount = feed.amount * GetTotalAmount(model.GetDefinition(building).makes, feed.resource);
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
        public static double GetSecondsToAfford(double cost, ColonyEconomyModel model)
        {
            double missing = cost - model.Credits;
            if (missing <= 0)
            {
                return 0;
            }

            return model.CreditsPerSecond > 0 ? missing / model.CreditsPerSecond : double.PositiveInfinity;
        }

        public static double GetSecondsToAfford(ColonyEconomyModel model, int index)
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
            BuildingDefinition building = model.GetDefinition(index);
            if (building.creditsPerSecond > 0 || building.cheers > 0)
            {
                return false;
            }

            foreach (ResourceAmount make in building.makes)
            {
                for (int i = 0; i < model.BuildingCount; i++)
                {
                    if (i != index && model.IsUnlocked(i) && GetTotalAmount(model.GetDefinition(i).uses, make.resource) > 0)
                    {
                        return false;
                    }
                }
            }

            for (int i = index + 1; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && !model.IsUnlocked(i))
                {
                    return model.IsWaitingForLevel(i) || GetSecondsToAfford(model, i) > UnlockLookaheadSeconds;
                }
            }

            return false;
        }

        private static ColonyGoal FindNewBuildingGoal(ColonyEconomyModel model)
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
                    int previous = model.FindPreviousPurchasable(i);
                    // Not worth working toward yet if the new building itself
                    // would take ages to afford: grow income first.
                    if (previous < 0 || model.IsWaitingForLevel(i) || GetSecondsToAfford(model, i) > UnlockLookaheadSeconds)
                    {
                        break;
                    }

                    int needed = model.UnlockAtPreviousCount;
                    return new ColonyGoal(GoalKind.Unlock, previous,
                        $"Goal: own {needed} {FormatPlural(model.GetDefinition(previous).displayName, needed)} to unlock a new building ({model.GetOwned(previous)}/{needed}).");
                }
            }

            return ColonyGoal.None;
        }

        // The credit earner or social building that adds the most credits per
        // credit spent, among those affordable within PatienceSeconds (or else
        // the quickest to afford). When it's a few away from its next x2
        // bonus, the goal says so.
        private static ColonyGoal FindEarnMoreGoal(ColonyEconomyModel model)
        {
            int best = -1;
            double bestValue = 0;
            int quickest = -1;
            double quickestWait = double.MaxValue;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                BuildingDefinition building = model.GetDefinition(i);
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
                    ? model.GetBaseCredits(i) * model.GetMultiplier(i) * (building.isIncomeAffectedByHappiness ? model.IncomeMultiplier : 1)
                    : model.GetCreditsPerSecondGain(i);
                if (gain <= 0)
                {
                    continue;
                }

                double wait = GetSecondsToAfford(model, i);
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
                    $"Goal: build {(owned == 0 ? GetArticle(name) : "another")} {name} to cheer up your colonists.");
            }

            if (next > 0 && next - owned <= 5)
            {
                return new ColonyGoal(GoalKind.Milestone, best,
                    $"Goal: get to {next} {FormatPlural(name, next)} to double their output ({owned}/{next}).");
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
        public static int FindBestMaker(ColonyEconomyModel model, ResourceType resource)
        {
            int best = -1;
            double bestPricePerUnit = double.MaxValue;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.CanBuildMore(i))
                {
                    continue;
                }

                double amount = GetTotalAmount(model.GetDefinition(i).makes, resource);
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

        public static double GetTotalAmount(List<ResourceAmount> list, ResourceType resource)
        {
            double total = 0;
            if (list != null)
            {
                foreach (ResourceAmount entry in list)
                {
                    if (entry.resource == resource)
                    {
                        total += entry.amount;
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
        public static string FormatPlural(string name, int count) => count == 1 ? name : name + "s";

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  picks "a" or "an" from the first letter
        ├─ example ───────────────────────────────────────
        │      "Ice Extractor"  →  "an"
        */
        public static string GetArticle(string name) =>
            !string.IsNullOrEmpty(name) && "AEIOUaeiou".IndexOf(name[0]) >= 0 ? "an" : "a";

        static string FormatCapitalized(string word) =>
            string.IsNullOrEmpty(word) ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);
    }
}
