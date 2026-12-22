/*
╔═ ColonyGoals.cs ══════════════════════════════════════════════════════════════════════
║  game logic · goal line
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyHUD goal line, TutorialPanel, BalanceSimulator
║      GetArticle, FormatPlural  →  UI text in BuildingRow, UpgradePopup, DriftPanel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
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
    ┃      GetNextGoal(ColonyEconomyModel)                     →  ColonyGoal
    ┃      GetArticle(string)                                  →  string
    ┃      FormatPlural(string, int)                           →  string
    ┃      GetTotalAmount(List<ResourceAmount>, ResourceType)  →  double
    ┃      FindBestMaker(ColonyEconomyModel, ResourceType)     →  int
    ┃      IsProjectHoldingUpColony(ColonyEconomyModel)        →  bool
    */
    public static class ColonyGoals
    {
        public const double PatienceSeconds = 120;

        public const double SlowProjectSeconds = 180;

        public const double UnlockLookaheadSeconds = 600;

        private const double ShortageSatisfaction = 0.999;
        private const double PopulationRoundingTolerance = 1e-6;
        private const int PercentPerWhole = 100;
        private const int NearMilestoneBuildings = 5;
        private const int PluralFormCount = 2;

        private static readonly ResourceType[] AllResources = (ResourceType[])Enum.GetValues(typeof(ResourceType));

        // check:allow one-thing ordered priority list; each step lives in its own method
        public static ColonyGoal GetNextGoal(ColonyEconomyModel model)
        {
            if (model == null)
            {
                return ColonyGoal.None;
            }

            // 1. The scarcest resource, if something is short and the player can build more of it.
            ColonyGoal shortage = FindShortageGoal(model);
            if (shortage.Kind != GoalKind.None)
            {
                return shortage;
            }

            // 1b. A building upgrade is ready and the player can pay for one.
            ColonyGoal upgrade = FindUpgradeGoal(model);
            if (upgrade.Kind != GoalKind.None)
            {
                return upgrade;
            }

            // 2. Happiness is all that stands between the colony and its next
            // level, and a building that cheers people up is a short wait away.
            ColonyGoal happier = FindHappinessForLevelGoal(model);
            if (IsShortWait(model, happier))
            {
                return happier;
            }

            // 3 and 4. Something new, as long as it's only a short wait away.
            // Further off than that, growing income comes first (step 7), so a
            // new player doesn't save for ages for a building that earns nothing.
            ColonyGoal newThing = FindNewBuildingGoal(model);
            if (IsShortWait(model, newThing))
            {
                return newThing;
            }

            // 5. Start the next terraforming project when it's a short wait away.
            ColonyGoal startProject = FindStartProjectGoal(model);
            if (startProject.Kind != GoalKind.None)
            {
                return startProject;
            }

            // 6. The next level needs the running project, and it's slow:
            // build more of what feeds it.
            ColonyGoal feed = FindFeedProjectGoal(model);
            if (IsShortWait(model, feed))
            {
                return feed;
            }

            // 7. Grow income: the credit earner that gives the most per credit.
            ColonyGoal earn = FindIncomeGoal(model);
            if (earn.Kind != GoalKind.None)
            {
                return earn;
            }

            return newThing.Kind != GoalKind.None ? newThing : happier;
        }

        private static bool IsShortWait(ColonyEconomyModel model, ColonyGoal goal) =>
            goal.Kind != GoalKind.None && GetSecondsToAfford(model, goal.BuildingIndex) <= PatienceSeconds;

        private static ColonyGoal FindShortageGoal(ColonyEconomyModel model)
        {
            ResourceType? worst = FindScarcestResource(model);

            // At night on a planet with long nights, Sunlight is short until sunrise;
            // only something that glows in the dark helps.
            if (worst == ResourceType.Sunlight && model.IsNight)
            {
                return BuildNightGoal(model);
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

            return ColonyGoal.None;
        }

        private static ResourceType? FindScarcestResource(ColonyEconomyModel model)
        {
            ResourceType? worst = null;
            double lowest = ShortageSatisfaction;
            foreach (ResourceType resource in AllResources)
            {
                if (model.GetDemand(resource) > 0 && model.GetSatisfaction(resource) < lowest)
                {
                    lowest = model.GetSatisfaction(resource);
                    worst = resource;
                }
            }

            return worst;
        }

        private static ColonyGoal BuildNightGoal(ColonyEconomyModel model)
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

        private static ColonyGoal FindUpgradeGoal(ColonyEconomyModel model)
        {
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
                            $"Goal: choose an upgrade for your {FormatPlural(name, PluralFormCount)}. Tap Upgrade on its card.");
                    }
                }
            }

            return ColonyGoal.None;
        }

        private static ColonyGoal FindStartProjectGoal(ColonyEconomyModel model)
        {
            if (!(model.IsProjectAvailable && GetSecondsToAfford(model.CurrentProject.startCost, model) <= PatienceSeconds))
            {
                return ColonyGoal.None;
            }

            TerraformProjectDefinition project = model.CurrentProject;
            return new ColonyGoal(GoalKind.StartProject, -1,
                $"Goal: start the {project.displayName} project ({FormatCredits(project.startCost)} credits).");
        }

        // When the best earner is a home and the next level needs more colonists, says so.
        private static ColonyGoal FindIncomeGoal(ColonyEconomyModel model)
        {
            ColonyGoal earn = FindEarnMoreGoal(model);
            if (earn.Kind == GoalKind.None)
            {
                return earn;
            }

            ColonyLevelDefinition next = model.NextLevel;
            if (next != null && !model.HasPopulationForNextLevel &&
                GetTotalAmount(model.GetDefinition(earn.BuildingIndex).makes, ResourceType.Colonists) > 0)
            {
                return new ColonyGoal(GoalKind.LevelUp, earn.BuildingIndex,
                    $"Goal: grow to {next.population:0} colonists to become {GetArticle(next.displayName)} {next.displayName} ({Math.Floor(model.Population + PopulationRoundingTolerance):0}/{next.population:0}). Build {GetArticle(model.GetDefinition(earn.BuildingIndex).displayName)} {model.GetDefinition(earn.BuildingIndex).displayName}.");
            }

            return earn;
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
                $"Goal: raise Happiness to {next.happiness * PercentPerWhole:0}% to become {GetArticle(next.displayName)} {next.displayName}. Build {GetArticle(name)} {name}.");
        }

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
                $"Goal: build {GetArticle(name)} {name}. Spare {fed} speeds up {project.displayName} ({model.ProjectFraction * PercentPerWhole:0}%).");
        }

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  checks the next level waits on a slow running project
        ├─ example ───────────────────────────────────────
        │      level needs Fresh Air, 400 s left  →  true
        */
        public static bool IsProjectHoldingUpColony(ColonyEconomyModel model) =>
            model.CurrentProject != null && model.IsProjectRunning &&
            model.ProjectsNeededForNextLevel.Contains(model.CurrentProject) &&
            model.ProjectSecondsLeft > SlowProjectSeconds;

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  finds the unlocked building adding most project progress per credit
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
        │  counts seconds of income until the player has this many credits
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

            if (IsMakingForUnlockedBuilding(model, index))
            {
                return false;
            }

            return IsNextUnlockFarOff(model, index);
        }

        private static bool IsMakingForUnlockedBuilding(ColonyEconomyModel model, int index)
        {
            foreach (ResourceAmount make in model.GetDefinition(index).makes)
            {
                for (int i = 0; i < model.BuildingCount; i++)
                {
                    if (i != index && model.IsUnlocked(i) && GetTotalAmount(model.GetDefinition(i).uses, make.resource) > 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True when the next locked building after this one waits on a level or is far off.
        private static bool IsNextUnlockFarOff(ColonyEconomyModel model, int index)
        {
            for (int i = index + 1; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && !model.IsUnlocked(i))
                {
                    return model.IsWaitingForLevel(i) || GetSecondsToAfford(model, i) > UnlockLookaheadSeconds;
                }
            }

            return false;
        }

        // An unlocked building the player hasn't tried yet, or else a step
        // toward unlocking the next one.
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
            int best = FindBestEarner(model);
            if (best < 0)
            {
                return ColonyGoal.None;
            }

            return BuildEarnMoreGoal(model, best);
        }

        /*
        ┌─ ColonyGoals ───────────────────────────────────
        │  picks the best credits per credit within PatienceSeconds, else quickest
        ├─ out ───────────────────────────────────────────
        │      int   building index, -1 if none
        */
        private static int FindBestEarner(ColonyEconomyModel model)
        {
            int best = -1;
            double bestValue = 0;
            int quickest = -1;
            double quickestWait = double.MaxValue;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                bool earns = model.GetBaseCredits(i) > 0;
                bool cheers = model.GetBaseCheers(i) > 0;
                if (!model.CanBuildMore(i) || (!earns && !cheers))
                {
                    continue;
                }

                double gain = GetIncomeGain(model, i);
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

            return best >= 0 ? best : quickest;
        }

        // A credit earner counts its full output: if it causes a
        // shortage, step 1 suggests the fix next. A social building
        // counts what the extra Happiness would really add.
        private static double GetIncomeGain(ColonyEconomyModel model, int index)
        {
            BuildingDefinition building = model.GetDefinition(index);
            return model.GetBaseCredits(index) > 0
                ? model.GetBaseCredits(index) * model.GetMultiplier(index) * (building.isIncomeAffectedByHappiness ? model.IncomeMultiplier : 1)
                : model.GetCreditsPerSecondGain(index);
        }

        // Words the goal for the chosen earner, noting a near x2 milestone.
        private static ColonyGoal BuildEarnMoreGoal(ColonyEconomyModel model, int best)
        {
            string name = model.GetDefinition(best).displayName;
            int owned = model.GetOwned(best);
            int next = model.GetNextMilestone(best);
            if (model.GetDefinition(best).creditsPerSecond <= 0)
            {
                return new ColonyGoal(GoalKind.EarnMore, best,
                    $"Goal: build {(owned == 0 ? GetArticle(name) : "another")} {name} to cheer up your colonists.");
            }

            if (next > 0 && next - owned <= NearMilestoneBuildings)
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

        private static string FormatCapitalized(string word) =>
            string.IsNullOrEmpty(word) ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);
    }
}
