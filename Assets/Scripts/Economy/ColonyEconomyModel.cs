/*
╔═ ColonyEconomyModel.cs ═══════════════════════════════════════════════════════════════
║  game logic · economy
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      EconomySettings      class
║      ColonyEconomyModel   class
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
    ┏━ EconomySettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds colony-wide tuning; buildings' numbers live in the catalog
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      startingCredits   double   50
    ┃      maxOfflineHours   double   8 h cap on offline pay
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   serialized, tuned in the Inspector
    */
    [Serializable]
    public class EconomySettings
    {
        public double startingCredits = 50;

        public double maxOfflineHours = 8;
    }

    /*
    ┏━ ColonyEconomyModel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs the resource chain, Happiness, levels, terraforming and credits
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MaxPasses          const int           200 chain passes
    ┃      settings           EconomySettings
    ┃      buildings          IReadOnlyList<BuildingDefinition>
    ┃      rules              BuildingRules       Default if null
    ┃      owned              int[]               one per building
    ┃      efficiency         double[]            0 to 1, lowest satisfaction of uses
    ┃      supply             double[]            per resource, per second
    ┃      demand             double[]            per resource, at full speed
    ┃      creditsPerSecond   double              recalculated on purchase
    ┃      cheer              double              colonists kept cheerful
    ┃      happiness          double              0 to cap
    ┃      incomeMultiplier   double              ×0.5 to ×1.5 by default
    ┃      creditsBonus       double              1, raised by finished projects
    ┃      outputBonus        double[]            per resource, from finished projects
    ┃      Modifiers          ColonyModifiers     past colonies and council, fixed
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
    ┃      TryBuy(int)                      →  bool
    ┃      TryStartProject()                →  bool
    ┃      Tick(double)                     →  void
    ┃      ApplyOfflineEarnings(TimeSpan)   →  double
    ┃      ToSaveData(DateTime)             →  ColonySaveData
    ┃      LoadFrom(ColonySaveData)         →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy.Awake, tests, balance sim   lives for the scene
    */
    public class ColonyEconomyModel
    {
        private static readonly ResourceType[] AllResources = (ResourceType[])Enum.GetValues(typeof(ResourceType));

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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  builds a fresh colony with lasting modifiers applied
        ├─ in ────────────────────────────────────────────
        │      settings    EconomySettings   never null
        │      buildings   IReadOnlyList<BuildingDefinition>
        │      rules       BuildingRules     null for Default
        │      modifiers   ColonyModifiers   null for none, as on the first planet
        */
        public ColonyEconomyModel(EconomySettings settings, IReadOnlyList<BuildingDefinition> buildings, BuildingRules rules = null,
            ColonyModifiers modifiers = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.buildings = buildings ?? Array.Empty<BuildingDefinition>();
            this.rules = rules ?? BuildingRules.Default;
            BaseModifiers = modifiers ?? ColonyModifiers.None;
            Modifiers = BaseModifiers;
            owned = new int[this.buildings.Count];
            efficiency = new double[this.buildings.Count];
            Credits = settings.startingCredits + Math.Max(0, Modifiers.StartingCredits);
            ResetToStartingCounts();
            Recalculate();
        }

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
        │  supply over demand, at most 1
        ├─ example ───────────────────────────────────────
        │      Water 3 of 4 needed  →  0.75; nothing needs it  →  1
        */
        public double GetSatisfaction(ResourceType resource) => Satisfaction(supply[(int)resource], demand[(int)resource]);

        public double GetEfficiency(int index) => efficiency[index];

        public double GetCreditsPerSecond(int index) =>
            owned[index] * buildings[index].creditsPerSecond * efficiency[index] * GetMultiplier(index) *
            (buildings[index].happinessAffectsIncome ? incomeMultiplier : 1) * creditsBonus;

        // ─── colonists and happiness ─────────────────────────────────────

        public double Population => supply[(int)ResourceType.Colonists];

        public double CrewNeeded => demand[(int)ResourceType.Colonists];

        public double Cheer => cheer;

        public double Happiness => happiness;

        public double IncomeMultiplier => incomeMultiplier;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  extra credits per second from one more of a building
        ├─ example ───────────────────────────────────────
        │      Hab Dome at 2/s each, fully supplied  →  2
        */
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

        // ─── buying ──────────────────────────────────────────────────────

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  price of the next one, growing with each owned
        ├─ example ───────────────────────────────────────
        │      base 10, ×1.15, own 2 past starting  →  13.225
        */
        public double GetCost(int index)
        {
            BuildingDefinition b = buildings[index];
            int bought = Math.Max(0, owned[index] - b.startingCount);
            return b.baseCost * Math.Pow(b.costGrowth, bought) * Modifiers.CostMultiplier;
        }

        public bool IsPurchasable(int index) => buildings[index].purchasable;

        public bool CanAfford(int index) => IsPurchasable(index) && IsUnlocked(index) && Credits >= GetCost(index);

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  unlocked by owning enough of the buyable one above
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

            // The first building of a new level opens with the level itself.
            int previous = PreviousPurchasable(index);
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

        public bool HasPopulationForNextLevel => NextLevel != null && Population >= NextLevel.population - 1e-6;

        public bool HasHappinessForNextLevel => NextLevel != null && Happiness >= NextLevel.happiness - 1e-6;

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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  how far along a project looks, 0 to 1, for visuals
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
        │  progress per second from spare resources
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
        │  seconds until the running project finishes at today's rate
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
        │  what buildings make beyond what others use, per second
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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  credit multiplier from projects, past colonies and the council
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
        │  the buyable building just above this one
        ├─ example ───────────────────────────────────────
        │      first buyable building  →  -1
        */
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
        │  output bonus, doubled at each milestone reached
        ├─ example ───────────────────────────────────────
        │      own 60, milestones 25 and 50 reached  →  4
        */
        public double GetMultiplier(int index) => Math.Pow(2, GetMilestonesReached(index));

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  the count where output doubles next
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
        │  progress from the last milestone to the next, 0 to 1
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
        │  credit multiplier right now from boosts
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

            SunnySecondsLeft += Math.Max(0, rules.Boosts.sunnySpellMinutes) * 60;
            return true;
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  credits a Time Skip would pay now, boosts not counted
        ├─ example ───────────────────────────────────────
        │      10/s, 30 min  →  18000
        */
        public double TimeSkipCredits => creditsPerSecond * Math.Max(0, rules.Boosts.timeSkipMinutes) * 60;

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
            Advance(seconds);
        }

        // Moves time forward. Rates only change when a project finishes or a
        // Sunny Spell runs out, so this stops at those moments, applies the
        // change, and carries on with the new rates. That keeps a long time
        // away exact.
        private void Advance(double seconds)
        {
            int guard = 0;
            while (seconds > 1e-12 && guard++ < 100)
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

                Credits += creditsPerSecond * EarningsMultiplier * step;
                ProjectProgress += rate * step;
                SecondsPlayed += step;
                SunnySecondsLeft = Math.Max(0, SunnySecondsLeft - step);
                seconds -= step;
                if (finishes)
                {
                    FinishProject();
                }
            }
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  pays time away and moves the running project, capped at maxOfflineHours
        ├─ in ────────────────────────────────────────────
        │      timeAway   TimeSpan   negative (clock moved back) earns 0
        ├─ out ───────────────────────────────────────────
        │      double   credits added, bonus from when a project finished
        ├─ example ───────────────────────────────────────
        │      1/s, away 2 h, no project  →  7200
        */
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

        // ─── the resource chain ──────────────────────────────────────────

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  settles efficiencies, supply, demand and credits by repeated passes
        ├─ example ───────────────────────────────────────
        │      Sunlight 50% short  →  Water 50%, then Harvest 50%
        */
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
                        supply[(int)make.resource] += rate * make.amount * outputBonus[(int)make.resource];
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
            value += Modifiers.Happiness;
            happiness = Math.Max(0, Math.Min(HappinessCap, value));
            incomeMultiplier = h.minIncome + (h.maxIncome - h.minIncome) * happiness;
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

        // ─── saving ──────────────────────────────────────────────────────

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
            }

            return data;
        }

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  restores progress, upgrading version 1 and 2 saves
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
            IsProjectRunning = data.projectRunning && CurrentProject != null;
            ProjectProgress = IsProjectRunning ? Math.Max(0, data.projectProgress) : 0;
            Crystals = Math.Max(0, data.crystals);
            SunnySecondsLeft = Math.Max(0, data.sunnySecondsLeft);
            SecondsPlayed = Math.Max(0, data.secondsPlayed);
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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  maps a version 2 building id to its cozy-roster id
        ├─ example ───────────────────────────────────────
        │      "solar_panel"  →  "sun_catcher"; "fusion_reactor"  →  unchanged, skipped
        */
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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  what a version 1 player spent on upgrades
        ├─ example ───────────────────────────────────────
        │      level 2  →  10 + 11.5 = 21.5
        */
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
