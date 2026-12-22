/*
╔═ ColonyEconomyModel.cs ═══════════════════════════════════════════════════════════════
║  game logic · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  one model per colony
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Save;

namespace Driftward.Economy
{
    /*
    ┏━ ColonyEconomyModel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs the resource chain, Happiness, levels, terraforming and credits
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MaxPasses          const int           200 chain passes
    ┃      settings           EconomySettings
    ┃      buildings          IReadOnlyList<BuildingDefinition>
    ┃      rules              BuildingRules       Default if null
    ┃      owned              int[]               one per building
    ┃      chosenUpgrade      int[]               per building, -1 = none
    ┃      Planet             PlanetRules         never null, Meadow has no rules
    ┃      efficiency         double[]            0 to 1, lowest satisfaction of uses
    ┃      supply             double[]            per resource, per second
    ┃      demand             double[]            per resource, at full speed
    ┃      creditsPerSecond   double              recalculated on purchase
    ┃      cheer              double              colonists kept cheerful
    ┃      happiness          double              0 to cap
    ┃      incomeMultiplier   double              ×0.5 to ×1.5 by default
    ┃      creditsBonus       double              1, raised by finished projects
    ┃      outputBonus        double[]            per resource, from finished projects
    ┃      BaseModifiers      ColonyModifiers     past colonies and council, fixed
    ┃      Modifiers          ColonyModifiers     BaseModifiers plus research
    ┃      SecondsPlayed      double              played or away
    ┃      Credits            double              the only thing saved up
    ┃      Crystals           int                 bonus currency from minigames
    ┃      SunnySecondsLeft   double              0 when no Sunny Spell
    ┃      Level              int                 0 = Landing Pod
    ┃      ProjectsDone       int                 finished, in order
    ┃      IsProjectRunning   bool                paid to start
    ┃      ProjectProgress    double              on the current project
    ┃      LevelReached       event Action<int>   new level
    ┃      ProjectFinished    event Action<TerraformProjectDefinition>
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TryBuy(int)                     →  bool
    ┃      TryStartProject()               →  bool
    ┃      Tick(double)                    →  void
    ┃      ApplyOfflineEarnings(TimeSpan)  →  double
    ┃      CreateSaveData(DateTime)        →  ColonySaveData
    ┃      LoadFrom(ColonySaveData)        →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy.CreateColony, tests, balance sim   one per colony, replaced on drift
    */
    public class ColonyEconomyModel
    {
        private static readonly ResourceType[] AllResources = (ResourceType[])Enum.GetValues(typeof(ResourceType));

        private const int MaxPasses = 200;
        private const int MaxTimeSteps = 100000;

        // A sliver of time, so a moment exactly at sunset counts as night.
        private const double PhaseNudge = 1e-6;
        private const double LevelRequirementTolerance = 1e-6;
        private const double SettledEfficiencyChange = 1e-9;
        private const double SmallestTimeStep = 1e-12;

        private const int SecondsPerMinute = 60;
        private const double SecondsPerHour = 3600.0;

        private const int MilestoneOutputMultiplier = 2;

        private const int FirstVersionWithBuildings = 2;
        private const int FirstVersionWithCozyRoster = 3;
        private const int Version1UpgradeBaseCost = 10;
        private const double Version1UpgradeCostGrowth = 1.15;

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

        // The building's numbers after its chosen upgrade (see UpdateEffectiveNumbers).
        private readonly int[] chosenUpgrade;
        private readonly List<ResourceAmount>[] effUses;
        private readonly List<ResourceAmount>[] effMakes;
        private readonly double[] effCredits;
        private readonly double[] effCheers;
        private readonly bool[] effGlows;
        private bool isNight;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  builds a fresh colony with lasting modifiers applied
        ├─ in ────────────────────────────────────────────
        │      settings    EconomySettings   never null
        │      buildings   IReadOnlyList<BuildingDefinition>
        │      rules       BuildingRules     null for Default
        │      modifiers   ColonyModifiers   null for none, as on the first planet
        │      planet      PlanetRules       null for Plain
        */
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
            int buildingCount = this.buildings.Count;
            chosenUpgrade = new int[buildingCount];
            effUses = new List<ResourceAmount>[buildingCount];
            effMakes = new List<ResourceAmount>[buildingCount];
            effCredits = new double[buildingCount];
            effCheers = new double[buildingCount];
            effGlows = new bool[buildingCount];
            RemoveChosenUpgrades();
            Credits = settings.startingCredits + Math.Max(0, Modifiers.StartingCredits);
            SetStartingCounts();
            RefreshRates();
        }

        public PlanetRules Planet { get; }

        public ColonyModifiers BaseModifiers { get; }

        public ColonyModifiers Modifiers { get; private set; }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  replaces the in-life changes added on top of BaseModifiers
        ├─ example ───────────────────────────────────────
        │      research +5% credits  →  Modifiers = base + 5%; starting credits ignored
        */
        public void SetExtraModifiers(ColonyModifiers extra)
        {
            Modifiers = new ColonyModifiers().Add(BaseModifiers).Add(extra);
            RefreshRates();
        }

        public bool TrySpendCredits(double amount)
        {
            if (amount < 0 || Credits < amount)
            {
                return false;
            }

            Credits -= amount;
            return true;
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  adds credits from outside, such as a playtest gift
        ├─ example ───────────────────────────────────────
        │      -5  →  nothing changes
        */
        public void AddCredits(double amount)
        {
            if (amount > 0)
            {
                Credits += amount;
            }
        }

        public double SecondsPlayed { get; private set; }

        public double MaxOfflineHours => Math.Max(0, settings.maxOfflineHours + Modifiers.OfflineHours);

        public double Credits { get; private set; }

        public double CreditsPerSecond => creditsPerSecond;

        public int BuildingCount => buildings.Count;

        public int UnlockAtPreviousCount => rules.UnlockAtPreviousCount;

        public BuildingDefinition GetDefinition(int index) => buildings[index];

        public int GetOwned(int index) => owned[index];

        // ─── resources ───────────────────────────────────────────────────

        public double GetSupply(ResourceType resource) => supply[(int)resource];

        public double GetDemand(ResourceType resource) => demand[(int)resource];

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  divides supply by demand, at most 1
        ├─ example ───────────────────────────────────────
        │      Water 3 of 4 needed  →  0.75; nothing needs it  →  1
        */
        public double GetSatisfaction(ResourceType resource) => ScoreSatisfaction(supply[(int)resource], demand[(int)resource]);

        public double GetEfficiency(int index) => efficiency[index];

        public double GetCreditsPerSecond(int index) =>
            owned[index] * effCredits[index] * efficiency[index] * GetMultiplier(index) *
            (buildings[index].isIncomeAffectedByHappiness ? incomeMultiplier : 1) * creditsBonus;

        // ─── colonists and happiness ─────────────────────────────────────

        public double Population => supply[(int)ResourceType.Colonists];

        public double CrewNeeded => demand[(int)ResourceType.Colonists];

        public double Cheer => cheer;

        public double Happiness => happiness;

        public double IncomeMultiplier => incomeMultiplier;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  measures extra credits per second from one more of a building
        ├─ example ───────────────────────────────────────
        │      Hab Dome at 2/s each, fully supplied  →  2
        */
        public double GetCreditsPerSecondGain(int index)
        {
            if (index < 0 || index >= owned.Length)
            {
                return 0;
            }

            double before = creditsPerSecond;
            owned[index]++;
            RefreshRates();
            double after = creditsPerSecond;
            owned[index]--;
            RefreshRates();
            return after - before;
        }

        // ─── buying ──────────────────────────────────────────────────────

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  prices the next one, growing with each owned
        ├─ example ───────────────────────────────────────
        │      base 10, ×1.15, own 2 past starting  →  13.225
        */
        public double GetCost(int index)
        {
            BuildingDefinition building = buildings[index];
            int bought = Math.Max(0, owned[index] - building.startingCount);
            return building.baseCost * Math.Pow(building.costGrowth, bought) * Modifiers.CostMultiplier;
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  returns false for the Landing Pod or another planet's signature building
        */
        public bool IsPurchasable(int index) => buildings[index].isPurchasable && IsAvailableHere(index);

        public bool IsAvailableHere(int index) =>
            string.IsNullOrEmpty(buildings[index].onlyOnPlanet) || buildings[index].onlyOnPlanet == Planet.id;

        public bool IsSignature(int index) => !string.IsNullOrEmpty(buildings[index].onlyOnPlanet);

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  checks one more fits, credits aside
        */
        public bool CanBuildMore(int index) => IsPurchasable(index) && IsUnlocked(index) && !IsWaitingForPlot(index) && !IsAtLimit(index);

        public bool CanAfford(int index) => CanBuildMore(index) && Credits >= GetCost(index);

        // ─── plots and limits ────────────────────────────────────────────

        public bool HasPlotLimit => Planet.plots > 0;

        public int PlotsTotal => HasPlotLimit ? Planet.plots + Planet.plotsPerLevel * Level : -1;

        public int PlotsUsed
        {
            get
            {
                int used = 0;
                for (int i = 0; i < owned.Length; i++)
                {
                    if (buildings[i].isPurchasable && owned[i] > 0)
                    {
                        used++;
                    }
                }

                return used;
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  checks a new kind needs a plot but none is free
        */
        public bool IsWaitingForPlot(int index) => HasPlotLimit && owned[index] == 0 && PlotsUsed >= PlotsTotal;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  gives the most of a building this planet allows now
        ├─ out ───────────────────────────────────────────
        │      int   -1 = no limit
        */
        public int GetLimit(int index)
        {
            BuildingLimit limit = Planet.FindLimit(buildings[index].id);
            return limit == null ? -1 : limit.count + limit.perProject * ProjectsDone;
        }

        public string GetLimitName(int index) => Planet.FindLimit(buildings[index].id)?.spotName ?? "";

        public bool IsAtLimit(int index)
        {
            int limit = GetLimit(index);
            return limit >= 0 && owned[index] >= limit;
        }

        // ─── night ───────────────────────────────────────────────────────

        public bool IsNight => isNight;

        public double SecondsToDayChange => Planet.GetSecondsToNextChange(SecondsPlayed + PhaseNudge) + PhaseNudge;

        public bool IsGlowingAtNight(int index) => effGlows[index];

        // ─── upgrades ────────────────────────────────────────────────────

        public int UpgradeAtCount => rules.UpgradeAtCount;

        public int GetUpgradeCount(int index) => buildings[index].upgrades?.Count ?? 0;

        public BuildingUpgrade GetUpgrade(int index, int choice) => buildings[index].upgrades[choice];

        public BuildingUpgrade GetChosenUpgrade(int index) => chosenUpgrade[index] >= 0 ? buildings[index].upgrades[chosenUpgrade[index]] : null;

        public bool IsUpgradeReady(int index) =>
            GetUpgradeCount(index) > 0 && chosenUpgrade[index] < 0 && IsAvailableHere(index) && owned[index] >= UpgradeAtCount;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  prices an upgrade with every cost discount applied
        */
        public double GetUpgradeCost(int index, int choice) => GetUpgrade(index, choice).cost * Modifiers.CostMultiplier;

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
            UpdateEffectiveNumbers(index);
            RefreshRates();
            return true;
        }

        public IReadOnlyList<ResourceAmount> GetUses(int index) => effUses[index];

        public IReadOnlyList<ResourceAmount> GetMakes(int index) => effMakes[index];

        public double GetBaseCredits(int index) => effCredits[index];

        public double GetBaseCheers(int index) => effCheers[index];

        private void RemoveChosenUpgrades()
        {
            for (int i = 0; i < chosenUpgrade.Length; i++)
            {
                chosenUpgrade[i] = -1;
                UpdateEffectiveNumbers(i);
            }
        }

        // Works out one building's numbers with its chosen upgrade, if any.
        private void UpdateEffectiveNumbers(int i)
        {
            BuildingDefinition building = buildings[i];
            BuildingUpgrade upgrade = GetChosenUpgrade(i);
            double outMul = upgrade?.outputMultiplier ?? 1;
            double useMul = upgrade?.useMultiplier ?? 1;
            effUses[i] = BuildEffectiveUses(building, useMul);
            effMakes[i] = BuildEffectiveMakes(building, outMul);
            AddExtraMakes(effMakes[i], upgrade);
            effCredits[i] = building.creditsPerSecond * outMul + (upgrade?.extraCredits ?? 0);
            effCheers[i] = building.cheers * (upgrade?.cheersMultiplier ?? 1) + (upgrade?.extraCheers ?? 0);
            effGlows[i] = building.isGlowingAtNight || (upgrade != null && upgrade.isGlowingAtNight);
        }

        private static List<ResourceAmount> BuildEffectiveUses(BuildingDefinition building, double useMul)
        {
            List<ResourceAmount> uses = new List<ResourceAmount>();
            foreach (ResourceAmount input in (IEnumerable<ResourceAmount>)building.uses ?? Array.Empty<ResourceAmount>())
            {
                if (input != null && input.amount * useMul > 0)
                {
                    uses.Add(new ResourceAmount(input.resource, input.amount * useMul));
                }
            }

            return uses;
        }

        private static List<ResourceAmount> BuildEffectiveMakes(BuildingDefinition building, double outMul)
        {
            List<ResourceAmount> makes = new List<ResourceAmount>();
            foreach (ResourceAmount output in (IEnumerable<ResourceAmount>)building.makes ?? Array.Empty<ResourceAmount>())
            {
                if (output != null)
                {
                    makes.Add(new ResourceAmount(output.resource, output.amount * outMul));
                }
            }

            return makes;
        }

        // Adds an upgrade's extra outputs, merging into a resource already made.
        private static void AddExtraMakes(List<ResourceAmount> makes, BuildingUpgrade upgrade)
        {
            if (upgrade?.extraMakes == null)
            {
                return;
            }

            foreach (ResourceAmount extra in upgrade.extraMakes)
            {
                if (extra == null || extra.amount <= 0)
                {
                    continue;
                }

                ResourceAmount same = makes.Find(m => m.resource == extra.resource);
                if (same != null)
                {
                    same.amount += extra.amount;
                }
                else
                {
                    makes.Add(new ResourceAmount(extra.resource, extra.amount));
                }
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  checks enough of the buyable one above is owned
        ├─ example ───────────────────────────────────────
        │      first buyable, HQ, or already owned  →  true
        */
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
            int previous = FindPreviousPurchasable(index);
            return previous < 0 ||
                   buildings[previous].requiredLevel < buildings[index].requiredLevel ||
                   owned[previous] >= rules.UnlockAtPreviousCount;
        }

        public bool IsWaitingForLevel(int index) =>
            IsPurchasable(index) && owned[index] == 0 && Level < buildings[index].requiredLevel;

        // ─── colony level ────────────────────────────────────────────────

        public int Level { get; private set; }

        public int LevelCount => rules.Levels.Length;

        public ColonyLevelDefinition GetLevel(int level) => rules.Levels[Math.Max(0, Math.Min(level, rules.Levels.Length - 1))];

        public string LevelName => GetLevel(Level).displayName;

        public ColonyLevelDefinition NextLevel => Level + 1 < rules.Levels.Length ? rules.Levels[Level + 1] : null;

        public bool HasPopulationForNextLevel => NextLevel != null && Population >= NextLevel.population - LevelRequirementTolerance;

        public bool HasHappinessForNextLevel => NextLevel != null && Happiness >= NextLevel.happiness - LevelRequirementTolerance;

        public event Action<int> LevelReached;

        // Moves up as many levels as the colony now qualifies for.
        private void ApplyLevelUps()
        {
            while (NextLevel != null && IsReadyForNextLevel())
            {
                Level++;
                LevelReached?.Invoke(Level);
            }
        }

        private bool IsReadyForNextLevel() => HasPopulationForNextLevel && HasHappinessForNextLevel && HasProjectForNextLevel;

        public bool HasProjectForNextLevel => NextLevel != null && ProjectsNeededForNextLevel.Count == 0;

        public TerraformProjectDefinition ProjectNeededForNextLevel
        {
            get
            {
                List<TerraformProjectDefinition> needed = ProjectsNeededForNextLevel;
                return needed.Count > 0 ? needed[0] : null;
            }
        }

        public List<TerraformProjectDefinition> ProjectsNeededForNextLevel
        {
            get
            {
                List<TerraformProjectDefinition> needed = new List<TerraformProjectDefinition>();
                if (NextLevel?.requiredProjects == null)
                {
                    return needed;
                }

                foreach (TerraformProjectDefinition project in rules.Projects)
                {
                    if (NextLevel.requiredProjects.Contains(project.id) && !IsProjectDone(project.id))
                    {
                        needed.Add(project);
                    }
                }

                return needed;
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  measures how far along a project looks, 0 to 1, for visuals
        ├─ example ───────────────────────────────────────
        │      done  →  1; running at 40%  →  0.4; not started  →  0
        */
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

        // ─── terraforming ────────────────────────────────────────────────

        public int ProjectsDone { get; private set; }

        public int ProjectCount => rules.Projects.Length;

        public TerraformProjectDefinition GetProject(int index) => rules.Projects[index];

        public TerraformProjectDefinition CurrentProject => ProjectsDone < rules.Projects.Length ? rules.Projects[ProjectsDone] : null;

        public bool IsProjectRunning { get; private set; }

        public double ProjectProgress { get; private set; }

        public double ProjectFraction =>
            CurrentProject == null ? 1 : CurrentProject.progressNeeded <= 0 ? 1 : Math.Min(1, ProjectProgress / CurrentProject.progressNeeded);

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  sums project progress per second from spare resources
        ├─ example ───────────────────────────────────────
        │      feeds Sunlight 1, 10 spare Sunlight/s  →  10
        */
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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  estimates seconds until the running project finishes at today's rate
        ├─ example ───────────────────────────────────────
        │      600 left, 10/s  →  60; not moving  →  ∞
        */
        public double ProjectSecondsLeft
        {
            get
            {
                double rate = ProjectRate;
                return rate > 0 ? Math.Max(0, CurrentProject.progressNeeded - ProjectProgress) / rate : double.PositiveInfinity;
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  measures what buildings make beyond what others use, per second
        ├─ example ───────────────────────────────────────
        │      Sunlight 12 made, 8 used  →  4; short  →  0
        */
        public double GetSpare(ResourceType resource) => Math.Max(0, supply[(int)resource] - demand[(int)resource]);

        public bool IsProjectAvailable => CurrentProject != null && !IsProjectRunning && Level >= CurrentProject.requiredLevel;

        public bool CanStartProject => IsProjectAvailable && Credits >= CurrentProject.startCost;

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
            foreach (TerraformProjectDefinition project in rules.Projects)
            {
                if (project.id == id)
                {
                    return project;
                }
            }

            return null;
        }

        private void CloseProject()
        {
            TerraformProjectDefinition done = CurrentProject;
            ProjectsDone++;
            IsProjectRunning = false;
            ProjectProgress = 0;
            RefreshRates();
            ProjectFinished?.Invoke(done);
            ApplyLevelUps();
        }

        // Bonuses from finished projects.
        private double GetOutputBonus(ResourceType resource)
        {
            double bonus = 1;
            for (int i = 0; i < ProjectsDone && i < rules.Projects.Length; i++)
            {
                bonus += ColonyGoals.GetTotalAmount(rules.Projects[i].outputBonus, resource);
            }

            return bonus * Modifiers.GetOutputMultiplier(resource);
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  multiplies credits for projects, past colonies and the council
        ├─ example ───────────────────────────────────────
        │      one project at 0.25, council +10%  →  1.25 × 1.1 = 1.375
        */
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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  finds the buyable building just above this one
        ├─ example ───────────────────────────────────────
        │      first buyable building  →  -1
        */
        public int FindPreviousPurchasable(int index)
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

        public bool TryBuy(int index)
        {
            if (index < 0 || index >= owned.Length || !CanAfford(index))
            {
                return false;
            }

            Credits -= GetCost(index);
            owned[index]++;
            RefreshRates();
            ApplyLevelUps();
            return true;
        }

        // ─── milestones ──────────────────────────────────────────────────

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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  doubles output at each milestone reached
        ├─ example ───────────────────────────────────────
        │      own 60, milestones 25 and 50 reached  →  4
        */
        public double GetMultiplier(int index) => Math.Pow(MilestoneOutputMultiplier, GetMilestonesReached(index));

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  gives the count where output doubles next
        ├─ example ───────────────────────────────────────
        │      own 30  →  50; own 250  →  -1
        */
        public int GetNextMilestone(int index)
        {
            int reached = GetMilestonesReached(index);
            return reached < rules.Milestones.Length ? rules.Milestones[reached] : -1;
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  measures progress from the last milestone to the next, 0 to 1
        ├─ example ───────────────────────────────────────
        │      own 30, between 25 and 50  →  0.2
        */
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

        // ─── crystals and boosts ─────────────────────────────────────────

        public int Crystals { get; private set; }

        public void AddCrystals(int amount)
        {
            if (amount > 0)
            {
                Crystals += amount;
            }
        }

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

        public double SunnySecondsLeft { get; private set; }

        public bool IsSunny => SunnySecondsLeft > 0;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  gives the credit multiplier from boosts right now
        ├─ example ───────────────────────────────────────
        │      Sunny Spell running  →  2; none  →  1
        */
        public double EarningsMultiplier => IsSunny ? Math.Max(1, rules.Boosts.sunnySpellMultiplier) : 1;

        public double BoostedCreditsPerSecond => creditsPerSecond * EarningsMultiplier;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  spends Crystals on a Sunny Spell; a second one adds time
        ├─ example ───────────────────────────────────────
        │      20 Crystals, 4 min left  →  true, 14 min left
        */
        public bool TryBuySunnySpell()
        {
            if (!TrySpendCrystals(rules.Boosts.sunnySpellCost))
            {
                return false;
            }

            SunnySecondsLeft += Math.Max(0, rules.Boosts.sunnySpellMinutes) * SecondsPerMinute;
            return true;
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  works out what a Time Skip would pay now, boosts not counted
        ├─ example ───────────────────────────────────────
        │      10/s, 30 min  →  18000
        */
        public double TimeSkipCredits => creditsPerSecond * Math.Max(0, rules.Boosts.timeSkipMinutes) * SecondsPerMinute;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  spends Crystals to collect a Time Skip's credits now
        ├─ out ───────────────────────────────────────────
        │      double   credits added, 0 if not bought
        ├─ example ───────────────────────────────────────
        │      45 Crystals, 10/s, 30 min  →  18000
        */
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

        // ─── time ────────────────────────────────────────────────────────

        public void Tick(double seconds)
        {
            RunTime(seconds);
        }

        // Moves time forward. Rates only change when a project finishes or a
        // Sunny Spell runs out, so this stops at those moments, applies the
        // change, and carries on with the new rates. That keeps a long time
        // away exact.
        private void RunTime(double seconds)
        {
            // Long nights change the rates every few minutes, so 8 hours away is a few hundred steps.
            int guard = 0;
            while (seconds > SmallestTimeStep && guard++ < MaxTimeSteps)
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
                    CloseProject();
                }

                UpdateNight();
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  runs the colony through time away, capped at MaxOfflineHours
        ├─ in ────────────────────────────────────────────
        │      timeAway   TimeSpan   negative (clock moved back) earns 0
        ├─ out ───────────────────────────────────────────
        │      double   credits added, bonus from when a project finished
        ├─ example ───────────────────────────────────────
        │      1/s, away 2 h, no project  →  7200
        */
        public double ApplyOfflineEarnings(TimeSpan timeAway)
        {
            double seconds = Math.Min(timeAway.TotalSeconds, MaxOfflineHours * SecondsPerHour);
            if (seconds <= 0)
            {
                return 0;
            }

            double before = Credits;
            RunTime(seconds);
            return Credits - before;
        }

        // ─── the resource chain ──────────────────────────────────────────

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  recalculates every rate, settling efficiency by repeated passes
        ├─ example ───────────────────────────────────────
        │      Sunlight 50% short  →  Water 50%, then Harvest 50%
        */
        private void RefreshRates()
        {
            for (int i = 0; i < efficiency.Length; i++)
            {
                efficiency[i] = 1;
            }

            RefreshBonuses();
            RefreshDemand();
            RunEfficiencyPasses();
            UpdateHappiness();
            RefreshCreditsPerSecond();
        }

        private void RefreshBonuses()
        {
            foreach (ResourceType resource in AllResources)
            {
                outputBonus[(int)resource] = GetOutputBonus(resource);
            }

            creditsBonus = CreditsBonus;
        }

        // Demand is what buildings would use at full speed, so it doesn't change between passes.
        private void RefreshDemand()
        {
            Array.Clear(demand, 0, demand.Length);
            for (int i = 0; i < buildings.Count; i++)
            {
                foreach (ResourceAmount use in GetEffectiveUses(i))
                {
                    demand[(int)use.resource] += owned[i] * use.amount;
                }
            }
        }

        // Repeats supply then efficiency until efficiencies stop changing.
        private void RunEfficiencyPasses()
        {
            for (int pass = 0; pass < MaxPasses; pass++)
            {
                RefreshSupply();
                double biggestChange = UpdateEfficiency();
                if (biggestChange < SettledEfficiencyChange)
                {
                    break;
                }
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  adds up output per resource, dimming Sunlight at night unless glowing
        ├─ example ───────────────────────────────────────
        │      2 Sun Catchers at 1/s, night 0.2  →  Sunlight 0.4
        */
        private void RefreshSupply()
        {
            Array.Clear(supply, 0, supply.Length);
            for (int i = 0; i < buildings.Count; i++)
            {
                double rate = owned[i] * efficiency[i] * GetMultiplier(i);
                foreach (ResourceAmount make in GetEffectiveMakes(i))
                {
                    double dark = isNight && make.resource == ResourceType.Sunlight && !effGlows[i] ? Planet.nightSunlight : 1;
                    supply[(int)make.resource] += rate * make.amount * outputBonus[(int)make.resource] * dark;
                }
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  sets each building's efficiency to its scarcest input
        ├─ out ───────────────────────────────────────────
        │      double   biggest change in any efficiency
        */
        private double UpdateEfficiency()
        {
            double biggestChange = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                double lowest = GetLowestSatisfaction(i);
                biggestChange = Math.Max(biggestChange, Math.Abs(efficiency[i] - lowest));
                efficiency[i] = lowest;
            }

            return biggestChange;
        }

        private double GetLowestSatisfaction(int index)
        {
            double lowest = 1;
            foreach (ResourceAmount use in GetEffectiveUses(index))
            {
                if (use.amount > 0)
                {
                    lowest = Math.Min(lowest, GetSatisfaction(use.resource));
                }
            }

            return lowest;
        }

        private void RefreshCreditsPerSecond()
        {
            creditsPerSecond = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                creditsPerSecond += GetCreditsPerSecond(i);
            }
        }

        // Happiness = start + cheer bonus x share of colonists kept cheerful
        //           - shortage penalty for Water and for Harvest, between 0 and the cap.
        private void UpdateHappiness()
        {
            HappinessSettings happinessSettings = rules.Happiness;
            cheer = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                cheer += owned[i] * effCheers[i] * efficiency[i] * GetMultiplier(i);
            }

            double population = Population;
            double cheerful = population > 0 ? Math.Min(1, cheer / population) : 0;
            double value = happinessSettings.start + happinessSettings.cheerBonus * cheerful;
            value -= happinessSettings.shortagePenalty * (1 - GetSatisfaction(ResourceType.Water));
            value -= happinessSettings.shortagePenalty * (1 - GetSatisfaction(ResourceType.Harvest));
            value += Modifiers.Happiness;
            happiness = Math.Max(0, Math.Min(HappinessCap, value));
            incomeMultiplier = happinessSettings.minIncome + (happinessSettings.maxIncome - happinessSettings.minIncome) * happiness;
        }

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

        private static double ScoreSatisfaction(double have, double need) =>
            need <= 0 ? 1 : Math.Min(1, have / need);

        private IEnumerable<ResourceAmount> GetEffectiveUses(int index) => effUses[index];

        private IEnumerable<ResourceAmount> GetEffectiveMakes(int index) => effMakes[index];

        // Day or night from the colony's age; recalculates when it changes.
        private void UpdateNight()
        {
            bool now = Planet.IsNightAt(SecondsPlayed + PhaseNudge);
            if (now != isNight)
            {
                isNight = now;
                RefreshRates();
            }
        }

        private void SetStartingCounts()
        {
            for (int i = 0; i < owned.Length; i++)
            {
                owned[i] = Math.Max(0, buildings[i].startingCount);
            }
        }

        // ─── saving ──────────────────────────────────────────────────────

        public ColonySaveData CreateSaveData(DateTime nowUtc)
        {
            ColonySaveData data = new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion,
                credits = Credits,
                level = Level,
                projectsDone = ProjectsDone,
                isProjectRunning = IsProjectRunning,
                projectProgress = ProjectProgress,
                crystals = Crystals,
                sunnySecondsLeft = SunnySecondsLeft,
                secondsPlayed = SecondsPlayed,
                savedAtUtcTicks = nowUtc.Ticks,
            };

            for (int i = 0; i < owned.Length; i++)
            {
                data.buildings.Add(new BuildingSaveEntry { id = buildings[i].id, count = owned[i] });
                BuildingUpgrade upgrade = GetChosenUpgrade(i);
                if (upgrade != null)
                {
                    data.upgrades.Add(new UpgradeSaveEntry { buildingID = buildings[i].id, upgradeID = upgrade.id });
                }
            }

            return data;
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  restores progress, upgrading saves from older versions
        ├─ example ───────────────────────────────────────
        │      version 1, upgrade level 3  →  credits refunded, buildings at start
        */
        public void LoadFrom(ColonySaveData data)
        {
            if (data == null)
            {
                return;
            }

            Credits = Math.Max(0, data.credits);
            Level = Math.Max(0, Math.Min(data.level, rules.Levels.Length - 1));
            ProjectsDone = Math.Max(0, Math.Min(data.projectsDone, rules.Projects.Length));
            IsProjectRunning = data.isProjectRunning && CurrentProject != null;
            ProjectProgress = IsProjectRunning ? Math.Max(0, data.projectProgress) : 0;
            Crystals = Math.Max(0, data.crystals);
            SunnySecondsLeft = Math.Max(0, data.sunnySecondsLeft);
            SecondsPlayed = Math.Max(0, data.secondsPlayed);
            isNight = Planet.IsNightAt(SecondsPlayed + PhaseNudge);
            SetStartingCounts();
            RemoveChosenUpgrades();
            LoadChosenUpgrades(data.upgrades);
            LoadBuildingCounts(data);
            RefreshRates();
            ApplyLevelUps();
        }

        // By id, so reordering the catalog or its upgrades is safe. Unknown ones are skipped.
        private void LoadChosenUpgrades(List<UpgradeSaveEntry> upgrades)
        {
            if (upgrades == null)
            {
                return;
            }

            foreach (UpgradeSaveEntry entry in upgrades)
            {
                int index = entry != null ? FindBuildingIndex(entry.buildingID) : -1;
                int choice = index >= 0 && buildings[index].upgrades != null
                    ? buildings[index].upgrades.FindIndex(u => u != null && u.id == entry.upgradeID)
                    : -1;
                if (choice >= 0)
                {
                    chosenUpgrade[index] = choice;
                    UpdateEffectiveNumbers(index);
                }
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  sets owned counts from a save, refunding version 1 upgrades
        ├─ example ───────────────────────────────────────
        │      version 2, "solar_panel" 4  →  sun_catcher owned 4
        */
        private void LoadBuildingCounts(ColonySaveData data)
        {
            if (data.version < FirstVersionWithBuildings)
            {
                // Version 1 had one upgrade instead of buildings. Upgrades don't
                // map onto the new chain (a Solar Panel alone earns nothing), so
                // the player gets back every credit they spent on them instead.
                Credits += GetVersion1UpgradeRefund(data.upgradeLevel);
            }
            else if (data.buildings != null)
            {
                // Match by id, not by position, so reordering the catalog is safe.
                // Buildings that no longer exist are skipped.
                foreach (BuildingSaveEntry entry in data.buildings)
                {
                    string id = data.version < FirstVersionWithCozyRoster ? GetIDFromVersion2(entry.id) : entry.id;
                    int index = FindBuildingIndex(id);
                    if (index >= 0 && IsPurchasable(index))
                    {
                        owned[index] = Math.Max(0, entry.count);
                    }
                }
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  maps a version 2 building id to its cozy-roster id
        ├─ example ───────────────────────────────────────
        │      "solar_panel"  →  "sun_catcher"; "fusion_reactor"  →  unchanged, skipped
        */
        public static string GetIDFromVersion2(string oldID)
        {
            switch (oldID)
            {
                case "solar_panel": return "sun_catcher";
                case "ice_extractor": return "dew_collector";
                case "hydroponics_farm": return "garden_dome";
                case "hab_dome": return "cozy_home";
                case "ore_drill": return "pebble_quarry";
                case "cargo_launcher": return "trading_post";
                default: return oldID;
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  totals what a version 1 player spent on upgrades
        ├─ example ───────────────────────────────────────
        │      level 2  →  10 + 11.5 = 21.5
        */
        public static double GetVersion1UpgradeRefund(int upgradeLevel)
        {
            double total = 0;
            for (int level = 0; level < upgradeLevel; level++)
            {
                total += Version1UpgradeBaseCost * Math.Pow(Version1UpgradeCostGrowth, level);
            }

            return total;
        }

        private int FindBuildingIndex(string id)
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
