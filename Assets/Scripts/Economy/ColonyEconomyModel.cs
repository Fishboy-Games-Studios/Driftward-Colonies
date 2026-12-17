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
    ┃  runs the resource chain, Happiness, levels and credits without Unity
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
    ┃      Credits            double              the only thing saved up
    ┃      Level              int                 0 = Landing Pod
    ┃      LevelReached       event Action<int>   new level
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TryBuy(int)                        →  bool
    ┃      Tick(double)                       →  void
    ┃      ApplyOfflineEarnings(TimeSpan)     →  double
    ┃      PreviewCreditsPerSecondGain(int)   →  double
    ┃      ToSaveData(DateTime)               →  ColonySaveData
    ┃      LoadFrom(ColonySaveData)           →  void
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
            return b.baseCost * Math.Pow(b.costGrowth, bought);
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

                return rate;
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

            return bonus;
        }

        /// <summary>What all credits are multiplied by because of finished projects.</summary>
        public double CreditsBonus
        {
            get
            {
                double bonus = 1;
                for (int i = 0; i < ProjectsDone && i < rules.Projects.Length; i++)
                {
                    bonus += rules.Projects[i].creditsBonus;
                }

                return bonus;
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

        // ─── time ────────────────────────────────────────────────────────

        /// <summary>Adds the earnings and project progress for the given number of seconds.</summary>
        public void Tick(double seconds)
        {
            Advance(seconds);
        }

        // Moves time forward. Rates only change when a project finishes, so
        // this stops at that moment, applies the bonus, and carries on with
        // the new rates. That keeps a long time away exact.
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

                Credits += creditsPerSecond * step;
                ProjectProgress += rate * step;
                seconds -= step;
                if (finishes)
                {
                    FinishProject();
                }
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
            double seconds = Math.Min(timeAway.TotalSeconds, settings.maxOfflineHours * 3600.0);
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
