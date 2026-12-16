using System;
using System.Collections.Generic;
using Driftward.Save;

namespace Driftward.Economy
{
    /// <summary>
    /// The tuning numbers for the colony as a whole. Shown in the Inspector
    /// on ColonyEconomy. Each building's own numbers are in the BuildingCatalog.
    /// </summary>
    [Serializable]
    public class EconomySettings
    {
        /// <summary>Credits a new game starts with.</summary>
        public double startingCredits = 50;

        /// <summary>Most hours of earnings the player can collect while away.</summary>
        public double maxOfflineHours = 8;
    }

    /// <summary>
    /// The colony's math on its own, with no Unity objects involved, so the
    /// automatic tests can check it directly.
    ///
    /// How the resource chain works:
    /// - Buildings make and use resources (Sunlight, Water, Harvest,
    ///   Colonists, Ore) every second. These are never stored, only compared.
    /// - For each resource, satisfaction = supply / demand, at most 100%.
    /// - A building runs at the lowest satisfaction of the things it uses
    ///   (its "efficiency"), so its output and credits shrink with it.
    ///   A shortage of Sunlight slows Water, which then slows Harvest, and so on.
    /// - Happiness (0-100%) rises with social buildings and falls with Water
    ///   or Harvest shortages. It scales what colonists earn.
    /// - Credits are the only thing that is saved up.
    /// The rates only change when a building is bought, so they're worked out
    /// then and reused every frame.
    /// </summary>
    public class ColonyEconomyModel
    {
        private static readonly ResourceType[] AllResources = (ResourceType[])Enum.GetValues(typeof(ResourceType));

        /// <summary>Most passes Recalculate makes. A chain without loops settles in a handful.</summary>
        private const int MaxPasses = 200;

        private readonly EconomySettings settings;
        private readonly IReadOnlyList<BuildingDefinition> buildings;
        private readonly BuildingRules rules;
        private readonly int[] owned;

        private readonly double[] efficiency;
        private readonly double[] supply = new double[AllResources.Length];
        private readonly double[] demand = new double[AllResources.Length];
        private double creditsPerSecond;
        private double cheer;
        private double happiness;
        private double incomeMultiplier = 1;

        public ColonyEconomyModel(EconomySettings settings, IReadOnlyList<BuildingDefinition> buildings, BuildingRules rules = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.buildings = buildings ?? Array.Empty<BuildingDefinition>();
            this.rules = rules ?? BuildingRules.Default;
            owned = new int[this.buildings.Count];
            efficiency = new double[this.buildings.Count];
            Credits = settings.startingCredits;
            ResetToStartingCounts();
            Recalculate();
        }

        /// <summary>Credits the player has right now.</summary>
        public double Credits { get; private set; }

        /// <summary>Credits earned per second by the whole colony.</summary>
        public double CreditsPerSecond => creditsPerSecond;

        /// <summary>How many kinds of building there are.</summary>
        public int BuildingCount => buildings.Count;

        /// <summary>How many of the building above are needed to unlock the next one.</summary>
        public int UnlockAtPreviousCount => rules.UnlockAtPreviousCount;

        public BuildingDefinition GetDefinition(int index) => buildings[index];

        /// <summary>How many of this building the player has.</summary>
        public int GetOwned(int index) => owned[index];

        // ---------- Resources ----------

        /// <summary>How much of a resource all buildings make per second, after slowdowns.</summary>
        public double GetSupply(ResourceType resource) => supply[(int)resource];

        /// <summary>How much of a resource all buildings would use per second at full speed.</summary>
        public double GetDemand(ResourceType resource) => demand[(int)resource];

        /// <summary>Supply / demand, at most 1. 1 when nothing needs it.</summary>
        public double GetSatisfaction(ResourceType resource) => Satisfaction(supply[(int)resource], demand[(int)resource]);

        /// <summary>How fast this building runs, from 0 to 1: the lowest satisfaction of what it uses.</summary>
        public double GetEfficiency(int index) => efficiency[index];

        /// <summary>Credits per second from all of this building.</summary>
        public double GetCreditsPerSecond(int index) =>
            owned[index] * buildings[index].creditsPerSecond * efficiency[index] * GetMultiplier(index) *
            (buildings[index].happinessAffectsIncome ? incomeMultiplier : 1);

        // ---------- Colonists and Happiness ----------

        /// <summary>How many colonists live in the colony: what the homes provide, after slowdowns.</summary>
        public double Population => supply[(int)ResourceType.Colonists];

        /// <summary>How many colonists buildings need as crew.</summary>
        public double CrewNeeded => demand[(int)ResourceType.Colonists];

        /// <summary>How many colonists social buildings like the Campfire keep cheerful.</summary>
        public double Cheer => cheer;

        /// <summary>From 0 to 1 (0% to 100%). See HappinessSettings for how it's worked out.</summary>
        public double Happiness => happiness;

        /// <summary>What colonist income is multiplied by because of Happiness (x0.5 to x1.5 by default).</summary>
        public double IncomeMultiplier => incomeMultiplier;

        /// <summary>
        /// How many more credits per second the colony would earn with one
        /// more of this building, everything else the same. Used by the goal
        /// line to suggest the best next purchase.
        /// </summary>
        public double PreviewCreditsPerSecondGain(int index)
        {
            if (index < 0 || index >= owned.Length)
            {
                return 0;
            }

            double before = creditsPerSecond;
            owned[index]++;
            Recalculate();
            double after = creditsPerSecond;
            owned[index]--;
            Recalculate();
            return after - before;
        }

        // ---------- Buying ----------

        /// <summary>Price of the next one: baseCost x growth ^ (owned - starting count).</summary>
        public double GetCost(int index)
        {
            BuildingDefinition b = buildings[index];
            int bought = Math.Max(0, owned[index] - b.startingCount);
            return b.baseCost * Math.Pow(b.costGrowth, bought);
        }

        public bool IsPurchasable(int index) => buildings[index].purchasable;

        /// <summary>True when the player can buy this building right now.</summary>
        public bool CanAfford(int index) => IsPurchasable(index) && IsUnlocked(index) && Credits >= GetCost(index);

        /// <summary>
        /// The first building you can buy is always unlocked. Each one after it
        /// unlocks once the player owns enough of the buyable one above it.
        /// Buildings you can't buy (the Colony HQ) are always shown. One the
        /// player already owns stays unlocked, even if the rules change later.
        /// </summary>
        public bool IsUnlocked(int index)
        {
            if (!IsPurchasable(index) || owned[index] > 0)
            {
                return true;
            }

            if (Level < buildings[index].requiredLevel)
            {
                return false;
            }

            // The first building of a new level opens with the level itself.
            int previous = PreviousPurchasable(index);
            return previous < 0 ||
                   buildings[previous].requiredLevel < buildings[index].requiredLevel ||
                   owned[previous] >= rules.UnlockAtPreviousCount;
        }

        /// <summary>True when this building waits on a colony level the colony hasn't reached.</summary>
        public bool IsWaitingForLevel(int index) =>
            IsPurchasable(index) && owned[index] == 0 && Level < buildings[index].requiredLevel;

        // ---------- Colony level ----------

        /// <summary>Position in the list of levels: 0 is the first (Landing Pod).</summary>
        public int Level { get; private set; }

        public int LevelCount => rules.Levels.Length;

        public ColonyLevelDefinition GetLevel(int level) => rules.Levels[Math.Max(0, Math.Min(level, rules.Levels.Length - 1))];

        public string LevelName => GetLevel(Level).displayName;

        /// <summary>The level after this one, or null at the top.</summary>
        public ColonyLevelDefinition NextLevel => Level + 1 < rules.Levels.Length ? rules.Levels[Level + 1] : null;

        /// <summary>True when the colony has enough colonists for the next level.</summary>
        public bool HasPopulationForNextLevel => NextLevel != null && Population >= NextLevel.population - 1e-6;

        /// <summary>True when the colony is happy enough for the next level.</summary>
        public bool HasHappinessForNextLevel => NextLevel != null && Happiness >= NextLevel.happiness - 1e-6;

        /// <summary>Raised when the colony moves up a level, with the new level.</summary>
        public event Action<int> LevelReached;

        // Moves up as many levels as the colony now qualifies for.
        private void CheckLevelUp()
        {
            while (NextLevel != null && MeetsNextLevel())
            {
                Level++;
                LevelReached?.Invoke(Level);
            }
        }

        private bool MeetsNextLevel() => HasPopulationForNextLevel && HasHappinessForNextLevel;

        /// <summary>The buyable building just above this one, or -1 if there is none.</summary>
        public int PreviousPurchasable(int index)
        {
            for (int i = index - 1; i >= 0; i--)
            {
                if (IsPurchasable(i))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Buys one if it's buyable, unlocked and affordable. Returns true if it was bought.</summary>
        public bool TryBuy(int index)
        {
            if (index < 0 || index >= owned.Length || !CanAfford(index))
            {
                return false;
            }

            Credits -= GetCost(index);
            owned[index]++;
            Recalculate();
            CheckLevelUp();
            return true;
        }

        // ---------- Milestones ----------

        /// <summary>How many milestones this building has reached.</summary>
        public int GetMilestonesReached(int index)
        {
            int reached = 0;
            foreach (int milestone in rules.Milestones)
            {
                if (owned[index] >= milestone)
                {
                    reached++;
                }
            }

            return reached;
        }

        /// <summary>Milestone bonus: x1 at first, then doubled at each milestone (x2, x4, x8, x16).</summary>
        public double GetMultiplier(int index) => Math.Pow(2, GetMilestonesReached(index));

        /// <summary>The count where this building's output doubles next, or -1 after the last milestone.</summary>
        public int GetNextMilestone(int index)
        {
            int reached = GetMilestonesReached(index);
            return reached < rules.Milestones.Length ? rules.Milestones[reached] : -1;
        }

        /// <summary>How far from the last milestone to the next one, from 0 to 1 (1 after the last).</summary>
        public float GetMilestoneProgress(int index)
        {
            int reached = GetMilestonesReached(index);
            if (reached >= rules.Milestones.Length)
            {
                return 1f;
            }

            int from = reached > 0 ? rules.Milestones[reached - 1] : 0;
            int to = rules.Milestones[reached];
            return (owned[index] - from) / (float)(to - from);
        }

        // ---------- Time ----------

        /// <summary>Adds the earnings for the given number of seconds.</summary>
        public void Tick(double seconds)
        {
            if (seconds > 0)
            {
                Credits += creditsPerSecond * seconds;
            }
        }

        /// <summary>
        /// Gives the player what the colony earned while the game was closed,
        /// capped at maxOfflineHours. Returns the credits added. Rates don't
        /// change while the game is closed, so this is exact.
        /// A negative time (the phone's clock was moved back) earns nothing.
        /// </summary>
        public double ApplyOfflineEarnings(TimeSpan timeAway)
        {
            double seconds = Math.Min(timeAway.TotalSeconds, settings.maxOfflineHours * 3600.0);
            if (seconds <= 0)
            {
                return 0;
            }

            double earned = creditsPerSecond * seconds;
            Credits += earned;
            return earned;
        }

        // ---------- The resource chain ----------

        /// <summary>
        /// Works out every building's efficiency, the supply and demand of each
        /// resource, and credits per second.
        ///
        /// It starts by assuming everything runs at 100%, then repeats: work
        /// out supply from the current efficiencies, then efficiencies from the
        /// new supply. Each pass settles one more step of the chain (Power,
        /// then Water, then Food...). Efficiencies only ever go down, so this
        /// also settles when the chain loops back on itself (the Fusion Reactor
        /// turns Ore into Power, and Ore Drills need Power). It stops once
        /// nothing changes, or after MaxPasses.
        /// </summary>
        private void Recalculate()
        {
            for (int i = 0; i < efficiency.Length; i++)
            {
                efficiency[i] = 1;
            }

            // Demand is what buildings would use at full speed, so it doesn't change between passes.
            Array.Clear(demand, 0, demand.Length);
            for (int i = 0; i < buildings.Count; i++)
            {
                foreach (ResourceAmount use in Uses(i))
                {
                    demand[(int)use.resource] += owned[i] * use.amount;
                }
            }

            for (int pass = 0; pass < MaxPasses; pass++)
            {
                double biggestChange = 0;
                Array.Clear(supply, 0, supply.Length);
                for (int i = 0; i < buildings.Count; i++)
                {
                    double rate = owned[i] * efficiency[i] * GetMultiplier(i);
                    foreach (ResourceAmount make in Makes(i))
                    {
                        supply[(int)make.resource] += rate * make.amount;
                    }
                }

                for (int i = 0; i < buildings.Count; i++)
                {
                    double lowest = 1;
                    foreach (ResourceAmount use in Uses(i))
                    {
                        if (use.amount > 0)
                        {
                            lowest = Math.Min(lowest, GetSatisfaction(use.resource));
                        }
                    }

                    biggestChange = Math.Max(biggestChange, Math.Abs(efficiency[i] - lowest));
                    efficiency[i] = lowest;
                }

                if (biggestChange < 1e-9)
                {
                    break;
                }
            }

            CalculateHappiness();

            creditsPerSecond = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                creditsPerSecond += GetCreditsPerSecond(i);
            }
        }

        // Happiness = start + cheer bonus x share of colonists kept cheerful
        //           - shortage penalty for Water and for Harvest, between 0 and the cap.
        private void CalculateHappiness()
        {
            HappinessSettings h = rules.Happiness;
            cheer = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                cheer += owned[i] * buildings[i].cheers * efficiency[i] * GetMultiplier(i);
            }

            double population = Population;
            double cheerful = population > 0 ? Math.Min(1, cheer / population) : 0;
            double value = h.start + h.cheerBonus * cheerful;
            value -= h.shortagePenalty * (1 - GetSatisfaction(ResourceType.Water));
            value -= h.shortagePenalty * (1 - GetSatisfaction(ResourceType.Harvest));
            happiness = Math.Max(0, Math.Min(HappinessCap, value));
            incomeMultiplier = h.minIncome + (h.maxIncome - h.minIncome) * happiness;
        }

        /// <summary>The highest Happiness can go right now.</summary>
        public double HappinessCap => Math.Max(0, Math.Min(1, rules.Happiness.cap));

        private static double Satisfaction(double have, double need) =>
            need <= 0 ? 1 : Math.Min(1, have / need);

        private IEnumerable<ResourceAmount> Uses(int index) =>
            (IEnumerable<ResourceAmount>)buildings[index].uses ?? Array.Empty<ResourceAmount>();

        private IEnumerable<ResourceAmount> Makes(int index) =>
            (IEnumerable<ResourceAmount>)buildings[index].makes ?? Array.Empty<ResourceAmount>();

        private void ResetToStartingCounts()
        {
            for (int i = 0; i < owned.Length; i++)
            {
                owned[i] = Math.Max(0, buildings[i].startingCount);
            }
        }

        // ---------- Saving ----------

        /// <summary>Copies the current progress into a save file record.</summary>
        public ColonySaveData ToSaveData(DateTime nowUtc)
        {
            var data = new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion,
                credits = Credits,
                level = Level,
                savedAtUtcTicks = nowUtc.Ticks,
            };

            for (int i = 0; i < owned.Length; i++)
            {
                data.buildings.Add(new BuildingSaveEntry { id = buildings[i].id, count = owned[i] });
            }

            return data;
        }

        /// <summary>Restores progress from a save file record, upgrading old saves.</summary>
        public void LoadFrom(ColonySaveData data)
        {
            if (data == null)
            {
                return;
            }

            Credits = Math.Max(0, data.credits);
            Level = Math.Max(0, Math.Min(data.level, rules.Levels.Length - 1));
            ResetToStartingCounts();

            if (data.version < 2)
            {
                // Version 1 had one upgrade instead of buildings. Upgrades don't
                // map onto the new chain (a Solar Panel alone earns nothing), so
                // the player gets back every credit they spent on them instead.
                Credits += Version1UpgradeRefund(data.upgradeLevel);
            }
            else if (data.buildings != null)
            {
                // Match by id, not by position, so reordering the catalog is safe.
                // Buildings that no longer exist are skipped.
                foreach (BuildingSaveEntry entry in data.buildings)
                {
                    string id = data.version < 3 ? Version2Id(entry.id) : entry.id;
                    int index = IndexOf(id);
                    if (index >= 0 && IsPurchasable(index))
                    {
                        owned[index] = Math.Max(0, entry.count);
                    }
                }
            }

            Recalculate();
            CheckLevelUp();
        }

        /// <summary>
        /// Version 3 renamed the buildings for the cozy roster. This gives
        /// the new id for a version 2 id, so those saves keep their buildings.
        /// Buildings that were dropped (the Fusion Reactor and Spaceport)
        /// keep their old id, which no longer matches, so they are skipped.
        /// </summary>
        public static string Version2Id(string oldId)
        {
            switch (oldId)
            {
                case "solar_panel": return "sun_catcher";
                case "ice_extractor": return "dew_collector";
                case "hydroponics_farm": return "garden_dome";
                case "hab_dome": return "cozy_home";
                case "ore_drill": return "pebble_quarry";
                case "cargo_launcher": return "trading_post";
                default: return oldId;
            }
        }

        /// <summary>What a version 1 player spent on upgrades: 10 x 1.15^level for each level bought.</summary>
        public static double Version1UpgradeRefund(int upgradeLevel)
        {
            double total = 0;
            for (int level = 0; level < upgradeLevel; level++)
            {
                total += 10 * Math.Pow(1.15, level);
            }

            return total;
        }

        private int IndexOf(string id)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].id == id)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
