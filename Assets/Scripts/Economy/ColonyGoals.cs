using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /// <summary>What kind of next step the goal line suggests.</summary>
    public enum GoalKind
    {
        /// <summary>Nothing to suggest.</summary>
        None,
        /// <summary>A resource is short: build more of what makes it.</summary>
        FixShortage,
        /// <summary>A building is unlocked but the player has none yet.</summary>
        BuildFirst,
        /// <summary>Buy more of a building to unlock the next one.</summary>
        Unlock,
        /// <summary>Buy another of the building that earns the most per credit.</summary>
        EarnMore,
        /// <summary>Same as EarnMore, but the building is a few away from its next x2 bonus.</summary>
        Milestone,
        /// <summary>A step toward the next colony level: more colonists or more Happiness.</summary>
        LevelUp,
    }

    /// <summary>One suggested next step, and the building it points at.</summary>
    public readonly struct ColonyGoal
    {
        public ColonyGoal(GoalKind kind, int buildingIndex, string text)
        {
            Kind = kind;
            BuildingIndex = buildingIndex;
            Text = text;
        }

        public GoalKind Kind { get; }

        /// <summary>The building to buy next, or -1 when there is none.</summary>
        public int BuildingIndex { get; }

        /// <summary>The line shown at the top of the screen, for example "Goal: build your first Hab Dome".</summary>
        public string Text { get; }

        public static ColonyGoal None => new ColonyGoal(GoalKind.None, -1, "");
    }

    /// <summary>
    /// Works out the one most useful next step, so a new player always knows
    /// what to do: first fix a shortage, then try a new building or unlock the
    /// next one if it's affordable soon, otherwise build what earns the most.
    /// Pure C#, so the tests and the balance simulator can use it too.
    /// </summary>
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

            // 2. Happiness is all that stands between the colony and its next
            // level, and a building that cheers people up is a short wait away.
            ColonyGoal happier = HappinessForLevelGoal(model);
            if (happier.Kind != GoalKind.None && SecondsToAfford(model, happier.BuildingIndex) <= PatienceSeconds)
            {
                return happier;
            }

            // 3 and 4. Something new, as long as it's only a short wait away.
            // Further off than that, growing income comes first (step 4), so a
            // new player doesn't save for ages for a building that earns nothing.
            ColonyGoal newThing = NewBuildingGoal(model);
            if (newThing.Kind != GoalKind.None && SecondsToAfford(model, newThing.BuildingIndex) <= PatienceSeconds)
            {
                return newThing;
            }

            // 5. Grow income: the credit earner that gives the most per credit.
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
                if (!model.IsPurchasable(i) || !model.IsUnlocked(i) || b.cheers <= 0)
                {
                    continue;
                }

                double price = model.GetCost(i) / (b.cheers * model.GetMultiplier(i));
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

        /// <summary>
        /// How long the goal line will suggest saving up for something new
        /// before it suggests growing income instead.
        /// </summary>
        public const double PatienceSeconds = 120;

        /// <summary>Seconds of income until the player can afford this building, 0 if they already can.</summary>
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
        private static ColonyGoal NewBuildingGoal(ColonyEconomyModel model)
        {
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && model.IsUnlocked(i) && model.GetOwned(i) == 0)
                {
                    return new ColonyGoal(GoalKind.BuildFirst, i, $"Goal: build your first {model.GetDefinition(i).displayName}.");
                }
            }

            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.IsPurchasable(i) && !model.IsUnlocked(i))
                {
                    int previous = model.PreviousPurchasable(i);
                    if (previous < 0 || model.IsWaitingForLevel(i))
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
                bool earns = b.creditsPerSecond > 0;
                bool cheers = b.cheers > 0;
                if (!model.IsPurchasable(i) || !model.IsUnlocked(i) || (!earns && !cheers))
                {
                    continue;
                }

                // A credit earner counts its full output: if it causes a
                // shortage, step 1 suggests the fix next. A social building
                // counts what the extra Happiness would really add.
                double gain = earns
                    ? b.creditsPerSecond * model.GetMultiplier(i) * (b.happinessAffectsIncome ? model.IncomeMultiplier : 1)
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

        /// <summary>
        /// The unlocked, buyable building that makes this resource for the
        /// fewest credits per unit, or -1 if there is none.
        /// </summary>
        public static int BestMakerOf(ColonyEconomyModel model, ResourceType resource)
        {
            int best = -1;
            double bestPricePerUnit = double.MaxValue;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (!model.IsPurchasable(i) || !model.IsUnlocked(i))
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

        /// <summary>How much of a resource is in the list, 0 if none.</summary>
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

        /// <summary>"Solar Panel" -> "Solar Panels" when there's more than one.</summary>
        public static string Plural(string name, int count) => count == 1 ? name : name + "s";

        /// <summary>"a" or "an", for example "an Ice Extractor".</summary>
        public static string Article(string name) =>
            !string.IsNullOrEmpty(name) && "AEIOUaeiou".IndexOf(name[0]) >= 0 ? "an" : "a";
    }
}
