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
        private double creditsBonus = 1;
        private readonly double[] outputBonus = new double[AllResources.Length];

        // The building's numbers after its chosen upgrade (see RebuildEffective).
        private readonly int[] chosenUpgrade;
        private readonly List<ResourceAmount>[] effUses;
        private readonly List<ResourceAmount>[] effMakes;
        private readonly double[] effCredits;
        private readonly double[] effCheers;
        private readonly bool[] effGlows;
        private bool night;

        /// <param name="modifiers">
        /// Lasting changes from past colonies and the council (see ColonyModifiers).
        /// Null for none, as on the first planet.
        /// </param>
        /// <param name="planet">
        /// The kind of planet this colony is on (see PlanetRules): nights,
        /// plots, limits and signature buildings. Null for the plain Meadow world.
        /// Its gift and hardship come in through the modifiers.
        /// </param>
        public ColonyEconomyModel(EconomySettings settings, IReadOnlyList<BuildingDefinition> buildings, BuildingRules rules = null,
            ColonyModifiers modifiers = null, PlanetRules planet = null)
        {
            Planet = planet ?? PlanetRules.Plain;
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.buildings = buildings ?? Array.Empty<BuildingDefinition>();
            this.rules = rules ?? BuildingRules.Default;
            BaseModifiers = modifiers ?? ColonyModifiers.None;
            Modifiers = BaseModifiers;
            owned = new int[this.buildings.Count];
            efficiency = new double[this.buildings.Count];
            int n = this.buildings.Count;
            chosenUpgrade = new int[n];
            effUses = new List<ResourceAmount>[n];
            effMakes = new List<ResourceAmount>[n];
            effCredits = new double[n];
            effCheers = new double[n];
            effGlows = new bool[n];
            ClearUpgrades();
            Credits = settings.startingCredits + Math.Max(0, Modifiers.StartingCredits);
            ResetToStartingCounts();
            Recalculate();
        }

        /// <summary>The kind of planet this colony is on. Never null: the Meadow world has no rules.</summary>
        public PlanetRules Planet { get; }

        /// <summary>Lasting changes from past colonies and the council. Fixed for the colony's life.</summary>
        public ColonyModifiers BaseModifiers { get; }

        /// <summary>
        /// Everything that changes this colony right now: BaseModifiers plus
        /// changes earned during its life, such as finished research.
        /// </summary>
        public ColonyModifiers Modifiers { get; private set; }

        /// <summary>
        /// Sets the changes earned during this colony's life (for example
        /// research) on top of BaseModifiers. Replaces the previous set.
        /// Starting credits only count when the colony is made, so they are ignored here.
        /// </summary>
        public void SetExtraModifiers(ColonyModifiers extra)
        {
            Modifiers = new ColonyModifiers().Add(BaseModifiers).Add(extra);
            Recalculate();
        }

        /// <summary>Spends credits on something outside the model, such as research. Returns false if there aren't enough.</summary>
        public bool TrySpendCredits(double amount)
        {
            if (amount < 0 || Credits < amount)
            {
                return false;
            }

            Credits -= amount;
            return true;
        }

        /// <summary>Adds credits from outside the model, such as a playtest gift. Ignores zero and negative amounts.</summary>
        public void AddCredits(double amount)
        {
            if (amount > 0)
            {
                Credits += amount;
            }
        }

        /// <summary>Seconds this colony has existed, played or away. Shown on The Road So Far.</summary>
        public double SecondsPlayed { get; private set; }

        /// <summary>Most hours of earnings collected while away, leaders included.</summary>
        public double MaxOfflineHours => Math.Max(0, settings.maxOfflineHours + Modifiers.OfflineHours);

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
            owned[index] * effCredits[index] * efficiency[index] * GetMultiplier(index) *
            (buildings[index].happinessAffectsIncome ? incomeMultiplier : 1) * creditsBonus;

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
            return b.baseCost * Math.Pow(b.costGrowth, bought) * Modifiers.CostMultiplier;
        }

        /// <summary>False for buildings that are never for sale (the Landing Pod) and for another planet's signature building.</summary>
        public bool IsPurchasable(int index) => buildings[index].purchasable && IsAvailableHere(index);

        /// <summary>False for a signature building that belongs to another kind of planet.</summary>
        public bool IsAvailableHere(int index) =>
            string.IsNullOrEmpty(buildings[index].onlyOnPlanet) || buildings[index].onlyOnPlanet == Planet.id;

        /// <summary>True for a planet's own signature building.</summary>
        public bool IsSignature(int index) => !string.IsNullOrEmpty(buildings[index].onlyOnPlanet);

        /// <summary>True when one more could be built, credits aside: unlocked, with a free plot and room under any limit.</summary>
        public bool CanBuildMore(int index) => IsPurchasable(index) && IsUnlocked(index) && !NeedsFreePlot(index) && !IsAtLimit(index);

        /// <summary>True when the player can buy this building right now.</summary>
        public bool CanAfford(int index) => CanBuildMore(index) && Credits >= GetCost(index);

        // ---------- Plots and limits ----------

        /// <summary>True when this planet only has room for so many kinds of building.</summary>
        public bool HasPlotLimit => Planet.plots > 0;

        /// <summary>How many kinds of building fit right now, or -1 with no limit.</summary>
        public int PlotsTotal => HasPlotLimit ? Planet.plots + Planet.plotsPerLevel * Level : -1;

        /// <summary>How many kinds of building the colony has built. The Landing Pod doesn't count.</summary>
        public int PlotsUsed
        {
            get
            {
                int used = 0;
                for (int i = 0; i < owned.Length; i++)
                {
                    if (buildings[i].purchasable && owned[i] > 0)
                    {
                        used++;
                    }
                }

                return used;
            }
        }

        /// <summary>True when this would be a new kind of building and every plot is taken.</summary>
        public bool NeedsFreePlot(int index) => HasPlotLimit && owned[index] == 0 && PlotsUsed >= PlotsTotal;

        /// <summary>The most of this building the planet allows right now, or -1 for no limit.</summary>
        public int GetLimit(int index)
        {
            BuildingLimit limit = Planet.FindLimit(buildings[index].id);
            return limit == null ? -1 : limit.count + limit.perProject * ProjectsDone;
        }

        /// <summary>What the planet calls this building's room, for example "oasis spots", or "" with no limit.</summary>
        public string GetLimitName(int index) => Planet.FindLimit(buildings[index].id)?.spotName ?? "";

        public bool IsAtLimit(int index)
        {
            int limit = GetLimit(index);
            return limit >= 0 && owned[index] >= limit;
        }

        // ---------- Night ----------

        /// <summary>True during a long night, when Sunlight drops.</summary>
        public bool IsNight => night;

        /// <summary>Seconds until night falls or the sun comes up; infinity on planets with no nights.</summary>
        public double SecondsToDayChange => Planet.SecondsToNextChange(SecondsPlayed + PhaseNudge) + PhaseNudge;

        // A sliver of time, so a moment exactly at sunset counts as night.
        private const double PhaseNudge = 1e-6;

        /// <summary>True when this building's Sunlight keeps flowing at night.</summary>
        public bool GlowsAtNight(int index) => effGlows[index];

        // ---------- Upgrades ----------

        /// <summary>How many of a building the player needs before choosing its upgrade.</summary>
        public int UpgradeAtCount => rules.UpgradeAtCount;

        public int GetUpgradeCount(int index) => buildings[index].upgrades?.Count ?? 0;

        public BuildingUpgrade GetUpgrade(int index, int choice) => buildings[index].upgrades[choice];

        /// <summary>The upgrade chosen for this building in this colony, or null.</summary>
        public BuildingUpgrade GetChosenUpgrade(int index) => chosenUpgrade[index] >= 0 ? buildings[index].upgrades[chosenUpgrade[index]] : null;

        /// <summary>True when the player owns enough of it and hasn't chosen yet.</summary>
        public bool IsUpgradeReady(int index) =>
            GetUpgradeCount(index) > 0 && chosenUpgrade[index] < 0 && IsAvailableHere(index) && owned[index] >= UpgradeAtCount;

        /// <summary>Building prices are changed by leaders and research; upgrades too.</summary>
        public double GetUpgradeCost(int index, int choice) => GetUpgrade(index, choice).cost * Modifiers.CostMultiplier;

        /// <summary>Pays for and applies one of a building's upgrades. Returns true if it was chosen.</summary>
        public bool TryChooseUpgrade(int index, int choice)
        {
            if (index < 0 || index >= owned.Length || !IsUpgradeReady(index) || choice < 0 || choice >= GetUpgradeCount(index))
            {
                return false;
            }

            double cost = GetUpgradeCost(index, choice);
            if (Credits < cost)
            {
                return false;
            }

            Credits -= cost;
            chosenUpgrade[index] = choice;
            RebuildEffective(index);
            Recalculate();
            return true;
        }

        /// <summary>What one of this building uses per second, its upgrade included.</summary>
        public IReadOnlyList<ResourceAmount> GetUses(int index) => effUses[index];

        /// <summary>What one of this building makes per second, its upgrade included.</summary>
        public IReadOnlyList<ResourceAmount> GetMakes(int index) => effMakes[index];

        /// <summary>Credits one of this building earns per second, its upgrade included, before bonuses.</summary>
        public double GetBaseCredits(int index) => effCredits[index];

        /// <summary>Colonists one of this building cheers up, its upgrade included, before bonuses.</summary>
        public double GetBaseCheers(int index) => effCheers[index];

        private void ClearUpgrades()
        {
            for (int i = 0; i < chosenUpgrade.Length; i++)
            {
                chosenUpgrade[i] = -1;
                RebuildEffective(i);
            }
        }

        // Works out one building's numbers with its chosen upgrade, if any.
        private void RebuildEffective(int i)
        {
            BuildingDefinition b = buildings[i];
            BuildingUpgrade u = GetChosenUpgrade(i);
            double outMul = u?.outputMultiplier ?? 1;
            double useMul = u?.useMultiplier ?? 1;
            effUses[i] = new List<ResourceAmount>();
            foreach (ResourceAmount a in (IEnumerable<ResourceAmount>)b.uses ?? Array.Empty<ResourceAmount>())
            {
                if (a != null && a.amount * useMul > 0)
                {
                    effUses[i].Add(new ResourceAmount(a.resource, a.amount * useMul));
                }
            }

            effMakes[i] = new List<ResourceAmount>();
            foreach (ResourceAmount a in (IEnumerable<ResourceAmount>)b.makes ?? Array.Empty<ResourceAmount>())
            {
                if (a != null)
                {
                    effMakes[i].Add(new ResourceAmount(a.resource, a.amount * outMul));
                }
            }

            if (u?.extraMakes != null)
            {
                foreach (ResourceAmount extra in u.extraMakes)
                {
                    if (extra == null || extra.amount <= 0)
                    {
                        continue;
                    }

                    ResourceAmount same = effMakes[i].Find(m => m.resource == extra.resource);
                    if (same != null)
                    {
                        same.amount += extra.amount;
                    }
                    else
                    {
                        effMakes[i].Add(new ResourceAmount(extra.resource, extra.amount));
                    }
                }
            }

            effCredits[i] = b.creditsPerSecond * outMul + (u?.extraCredits ?? 0);
            effCheers[i] = b.cheers * (u?.cheersMultiplier ?? 1) + (u?.extraCheers ?? 0);
            effGlows[i] = b.glowsAtNight || (u != null && u.glowsAtNight);
        }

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

            // A planet's signature building opens with its level alone.
            if (IsSignature(index))
            {
                return true;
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

        private bool MeetsNextLevel() => HasPopulationForNextLevel && HasHappinessForNextLevel && HasProjectForNextLevel;

        /// <summary>True when every project the next level needs is finished (or it needs none).</summary>
        public bool HasProjectForNextLevel => NextLevel != null && ProjectsNeededForNextLevel.Count == 0;

        /// <summary>The first project the next level still waits on, or null if none.</summary>
        public TerraformProjectDefinition ProjectNeededForNextLevel
        {
            get
            {
                List<TerraformProjectDefinition> needed = ProjectsNeededForNextLevel;
                return needed.Count > 0 ? needed[0] : null;
            }
        }

        /// <summary>Every project the next level still waits on, in the order they're done. Empty if none.</summary>
        public List<TerraformProjectDefinition> ProjectsNeededForNextLevel
        {
            get
            {
                var needed = new List<TerraformProjectDefinition>();
                if (NextLevel?.requiredProjects == null)
                {
                    return needed;
                }

                foreach (TerraformProjectDefinition p in rules.Projects)
                {
                    if (NextLevel.requiredProjects.Contains(p.id) && !IsProjectDone(p.id))
                    {
                        needed.Add(p);
                    }
                }

                return needed;
            }
        }

        /// <summary>
        /// How far along a project looks, from 0 to 1, for visuals: 1 once
        /// it's finished, its progress while it runs, 0 before it starts.
        /// </summary>
        public double GetProjectStage(string id)
        {
            for (int i = 0; i < rules.Projects.Length; i++)
            {
                if (rules.Projects[i].id != id)
                {
                    continue;
                }

                if (i < ProjectsDone)
                {
                    return 1;
                }

                return i == ProjectsDone && IsProjectRunning ? ProjectFraction : 0;
            }

            return 0;
        }

        // ---------- Terraforming ----------

        /// <summary>How many projects are finished. They go in order, so these are the first ones.</summary>
        public int ProjectsDone { get; private set; }

        public int ProjectCount => rules.Projects.Length;

        public TerraformProjectDefinition GetProject(int index) => rules.Projects[index];

        /// <summary>The project to work on now (running or not started yet), or null when all are done.</summary>
        public TerraformProjectDefinition CurrentProject => ProjectsDone < rules.Projects.Length ? rules.Projects[ProjectsDone] : null;

        /// <summary>True once the player has paid to start the current project.</summary>
        public bool IsProjectRunning { get; private set; }

        /// <summary>Progress on the current project.</summary>
        public double ProjectProgress { get; private set; }

        /// <summary>Progress on the current project from 0 to 1.</summary>
        public double ProjectFraction =>
            CurrentProject == null ? 1 : CurrentProject.progressNeeded <= 0 ? 1 : Math.Min(1, ProjectProgress / CurrentProject.progressNeeded);

        /// <summary>Progress per second the current project would get from the colony's spare resources.</summary>
        public double ProjectRate
        {
            get
            {
                TerraformProjectDefinition project = CurrentProject;
                if (project?.feeds == null)
                {
                    return 0;
                }

                double rate = 0;
                foreach (ResourceAmount feed in project.feeds)
                {
                    rate += feed.amount * GetSpare(feed.resource);
                }

                return rate * Modifiers.ProjectSpeedMultiplier;
            }
        }

        /// <summary>Seconds until the running project is done at today's rate; infinity if it isn't moving.</summary>
        public double ProjectSecondsLeft
        {
            get
            {
                double rate = ProjectRate;
                return rate > 0 ? Math.Max(0, CurrentProject.progressNeeded - ProjectProgress) / rate : double.PositiveInfinity;
            }
        }

        /// <summary>What buildings make beyond what other buildings use, per second. Never below 0.</summary>
        public double GetSpare(ResourceType resource) => Math.Max(0, supply[(int)resource] - demand[(int)resource]);

        /// <summary>True when the current project could be started if the player had the credits.</summary>
        public bool IsProjectAvailable => CurrentProject != null && !IsProjectRunning && Level >= CurrentProject.requiredLevel;

        public bool CanStartProject => IsProjectAvailable && Credits >= CurrentProject.startCost;

        /// <summary>Pays for and starts the current project. Returns true if it started.</summary>
        public bool TryStartProject()
        {
            if (!CanStartProject)
            {
                return false;
            }

            Credits -= CurrentProject.startCost;
            IsProjectRunning = true;
            ProjectProgress = 0;
            return true;
        }

        /// <summary>Raised when a project is finished, with the project.</summary>
        public event Action<TerraformProjectDefinition> ProjectFinished;

        public bool IsProjectDone(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return true;
            }

            for (int i = 0; i < ProjectsDone && i < rules.Projects.Length; i++)
            {
                if (rules.Projects[i].id == id)
                {
                    return true;
                }
            }

            // A level can't wait on a project that doesn't exist.
            return FindProject(id) == null;
        }

        private TerraformProjectDefinition FindProject(string id)
        {
            foreach (TerraformProjectDefinition p in rules.Projects)
            {
                if (p.id == id)
                {
                    return p;
                }
            }

            return null;
        }

        private void FinishProject()
        {
            TerraformProjectDefinition done = CurrentProject;
            ProjectsDone++;
            IsProjectRunning = false;
            ProjectProgress = 0;
            Recalculate();
            ProjectFinished?.Invoke(done);
            CheckLevelUp();
        }

        // Bonuses from finished projects.
        private double OutputBonus(ResourceType resource)
        {
            double bonus = 1;
            for (int i = 0; i < ProjectsDone && i < rules.Projects.Length; i++)
            {
                bonus += ColonyGoals.AmountOf(rules.Projects[i].outputBonus, resource);
            }

            return bonus * Modifiers.OutputMultiplier(resource);
        }

        /// <summary>What all credits are multiplied by because of finished projects, past colonies and the council.</summary>
        public double CreditsBonus
        {
            get
            {
                double bonus = 1;
                for (int i = 0; i < ProjectsDone && i < rules.Projects.Length; i++)
                {
                    bonus += rules.Projects[i].creditsBonus;
                }

                return bonus * Modifiers.CreditsMultiplier;
            }
        }

        /// <summary>The buyable building just above this one, or -1 if there is none.</summary>
        public int PreviousPurchasable(int index)
        {
            for (int i = index - 1; i >= 0; i--)
            {
                if (IsPurchasable(i) && !IsSignature(i))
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

        // ---------- Crystals and boosts ----------

        /// <summary>Crystals, the bonus currency minigames pay out. Spent on boosts.</summary>
        public int Crystals { get; private set; }

        /// <summary>Adds Crystals. Ignores zero and negative amounts.</summary>
        public void AddCrystals(int amount)
        {
            if (amount > 0)
            {
                Crystals += amount;
            }
        }

        /// <summary>Takes Crystals if the player has enough. Returns true if it did.</summary>
        public bool TrySpendCrystals(int amount)
        {
            if (amount < 0 || Crystals < amount)
            {
                return false;
            }

            Crystals -= amount;
            return true;
        }

        public BoostSettings Boosts => rules.Boosts;

        /// <summary>Seconds left on the Sunny Spell, 0 when none is running.</summary>
        public double SunnySecondsLeft { get; private set; }

        public bool IsSunny => SunnySecondsLeft > 0;

        /// <summary>What credits are multiplied by right now: x2 during a Sunny Spell, otherwise x1.</summary>
        public double EarningsMultiplier => IsSunny ? Math.Max(1, rules.Boosts.sunnySpellMultiplier) : 1;

        /// <summary>Credits per second being earned right now, boosts included.</summary>
        public double BoostedCreditsPerSecond => creditsPerSecond * EarningsMultiplier;

        /// <summary>
        /// Spends Crystals on a Sunny Spell: more credits for a while. Buying
        /// one while another runs adds its time on. Returns true if bought.
        /// </summary>
        public bool TryBuySunnySpell()
        {
            if (!TrySpendCrystals(rules.Boosts.sunnySpellCost))
            {
                return false;
            }

            SunnySecondsLeft += Math.Max(0, rules.Boosts.sunnySpellMinutes) * 60;
            return true;
        }

        /// <summary>Credits a Time Skip would pay right now (its minutes of earnings at today's rate, boosts not counted).</summary>
        public double TimeSkipCredits => creditsPerSecond * Math.Max(0, rules.Boosts.timeSkipMinutes) * 60;

        /// <summary>
        /// Spends Crystals on a Time Skip: collects its minutes of credits
        /// right away. Returns the credits added, or 0 if it couldn't buy it.
        /// </summary>
        public double TryBuyTimeSkip()
        {
            double credits = TimeSkipCredits;
            if (!TrySpendCrystals(rules.Boosts.timeSkipCost))
            {
                return 0;
            }

            Credits += credits;
            return credits;
        }

        // ---------- Time ----------

        /// <summary>Adds the earnings and project progress for the given number of seconds.</summary>
        public void Tick(double seconds)
        {
            Advance(seconds);
        }

        // Moves time forward. Rates only change when a project finishes or a
        // Sunny Spell runs out, so this stops at those moments, applies the
        // change, and carries on with the new rates. That keeps a long time
        // away exact.
        private void Advance(double seconds)
        {
            // Long nights change the rates every few minutes, so 8 hours away is a few hundred steps.
            int guard = 0;
            while (seconds > 1e-12 && guard++ < 100000)
            {
                double step = seconds;
                double rate = IsProjectRunning ? ProjectRate : 0;
                bool finishes = false;
                if (rate > 0)
                {
                    double toFinish = Math.Max(0, CurrentProject.progressNeeded - ProjectProgress) / rate;
                    if (toFinish <= step)
                    {
                        step = toFinish;
                        finishes = true;
                    }
                }

                if (SunnySecondsLeft > 0 && SunnySecondsLeft < step)
                {
                    step = SunnySecondsLeft;
                    finishes = false;
                }

                double toDayChange = SecondsToDayChange;
                if (toDayChange < step)
                {
                    step = toDayChange;
                    finishes = false;
                }

                Credits += creditsPerSecond * EarningsMultiplier * step;
                ProjectProgress += rate * step;
                SecondsPlayed += step;
                SunnySecondsLeft = Math.Max(0, SunnySecondsLeft - step);
                seconds -= step;
                if (finishes)
                {
                    FinishProject();
                }

                UpdateNight();
            }
        }

        /// <summary>
        /// Gives the player what the colony earned while the game was closed,
        /// capped at maxOfflineHours, and moves the running project along.
        /// Returns the credits added. A project that finishes while away
        /// gives its bonus from that moment on.
        /// A negative time (the phone's clock was moved back) earns nothing.
        /// </summary>
        public double ApplyOfflineEarnings(TimeSpan timeAway)
        {
            double seconds = Math.Min(timeAway.TotalSeconds, MaxOfflineHours * 3600.0);
            if (seconds <= 0)
            {
                return 0;
            }

            double before = Credits;
            Advance(seconds);
            return Credits - before;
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

            foreach (ResourceType r in AllResources)
            {
                outputBonus[(int)r] = OutputBonus(r);
            }

            creditsBonus = CreditsBonus;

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
                        double dark = night && make.resource == ResourceType.Sunlight && !effGlows[i] ? Planet.nightSunlight : 1;
                        supply[(int)make.resource] += rate * make.amount * outputBonus[(int)make.resource] * dark;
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
                cheer += owned[i] * effCheers[i] * efficiency[i] * GetMultiplier(i);
            }

            double population = Population;
            double cheerful = population > 0 ? Math.Min(1, cheer / population) : 0;
            double value = h.start + h.cheerBonus * cheerful;
            value -= h.shortagePenalty * (1 - GetSatisfaction(ResourceType.Water));
            value -= h.shortagePenalty * (1 - GetSatisfaction(ResourceType.Harvest));
            value += Modifiers.Happiness;
            happiness = Math.Max(0, Math.Min(HappinessCap, value));
            incomeMultiplier = h.minIncome + (h.maxIncome - h.minIncome) * happiness;
        }

        /// <summary>The highest Happiness can go right now.</summary>
        public double HappinessCap
        {
            get
            {
                double cap = rules.Happiness.cap;
                for (int i = 0; i < ProjectsDone && i < rules.Projects.Length; i++)
                {
                    cap += rules.Projects[i].happinessCapBonus;
                }

                return Math.Max(0, Math.Min(1, cap));
            }
        }

        private static double Satisfaction(double have, double need) =>
            need <= 0 ? 1 : Math.Min(1, have / need);

        private IEnumerable<ResourceAmount> Uses(int index) => effUses[index];

        private IEnumerable<ResourceAmount> Makes(int index) => effMakes[index];

        // Day or night from the colony's age; recalculates when it changes.
        private void UpdateNight()
        {
            bool now = Planet.IsNightAt(SecondsPlayed + PhaseNudge);
            if (now != night)
            {
                night = now;
                Recalculate();
            }
        }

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
                projectsDone = ProjectsDone,
                projectRunning = IsProjectRunning,
                projectProgress = ProjectProgress,
                crystals = Crystals,
                sunnySecondsLeft = SunnySecondsLeft,
                secondsPlayed = SecondsPlayed,
                savedAtUtcTicks = nowUtc.Ticks,
            };

            for (int i = 0; i < owned.Length; i++)
            {
                data.buildings.Add(new BuildingSaveEntry { id = buildings[i].id, count = owned[i] });
                BuildingUpgrade u = GetChosenUpgrade(i);
                if (u != null)
                {
                    data.upgrades.Add(new UpgradeSaveEntry { buildingId = buildings[i].id, upgradeId = u.id });
                }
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
            ProjectsDone = Math.Max(0, Math.Min(data.projectsDone, rules.Projects.Length));
            IsProjectRunning = data.projectRunning && CurrentProject != null;
            ProjectProgress = IsProjectRunning ? Math.Max(0, data.projectProgress) : 0;
            Crystals = Math.Max(0, data.crystals);
            SunnySecondsLeft = Math.Max(0, data.sunnySecondsLeft);
            SecondsPlayed = Math.Max(0, data.secondsPlayed);
            night = Planet.IsNightAt(SecondsPlayed + PhaseNudge);
            ResetToStartingCounts();
            ClearUpgrades();
            if (data.upgrades != null)
            {
                // By id, so reordering the catalog or its upgrades is safe. Unknown ones are skipped.
                foreach (UpgradeSaveEntry entry in data.upgrades)
                {
                    int index = entry != null ? IndexOf(entry.buildingId) : -1;
                    int choice = index >= 0 && buildings[index].upgrades != null
                        ? buildings[index].upgrades.FindIndex(u => u != null && u.id == entry.upgradeId)
                        : -1;
                    if (choice >= 0)
                    {
                        chosenUpgrade[index] = choice;
                        RebuildEffective(index);
                    }
                }
            }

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
