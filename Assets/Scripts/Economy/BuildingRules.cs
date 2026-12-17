/*
╔═ BuildingRules.cs ════════════════════════════════════════════════════════════════════
║  data · buildings
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      BuildingRules       class
║      HappinessSettings   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingCatalog.Rules  →  ColonyEconomyModel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Linq;

namespace Driftward.Economy
{
    /*
    ┏━ BuildingRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds unlock, milestone and Happiness rules shared by a roster
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Levels                  ColonyLevelDefinition[]   first is the start
    ┃      UnlockAtPreviousCount   int                       3 by default
    ┃      Milestones              int[]                     ×2 output each, smallest first
    ┃      Happiness               HappinessSettings
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.Rules, BuildingRules.Default   new copy each read
    */
    public class BuildingRules
    {
        // A new copy each time rather than a stored static, so Unity's
        // fast-enter-Play-mode check has no leftover state to warn about.
        public static BuildingRules Default => new BuildingRules(3, new[] { 25, 50, 100, 200 });

        public BuildingRules(int unlockAtPreviousCount, int[] milestones, HappinessSettings happiness = null,
            ColonyLevelDefinition[] levels = null, TerraformProjectDefinition[] projects = null)
        {
            Projects = (projects ?? Array.Empty<TerraformProjectDefinition>()).Where(p => p != null).ToArray();
            UnlockAtPreviousCount = Math.Max(0, unlockAtPreviousCount);
            // Sorted and without zeros or repeats, so a typo in the Inspector can't break the math.
            Milestones = (milestones ?? Array.Empty<int>()).Where(m => m > 0).Distinct().OrderBy(m => m).ToArray();
            Happiness = happiness ?? new HappinessSettings();
            Levels = levels != null && levels.Length > 0
                ? levels.Where(l => l != null).ToArray()
                : new[] { new ColonyLevelDefinition("Colony", 0, 0) };
        }

        public ColonyLevelDefinition[] Levels { get; }

        /// <summary>Terraforming projects, in the order they're done.</summary>
        public TerraformProjectDefinition[] Projects { get; }

        /// <summary>How many of the building above you need before the next one unlocks.</summary>
        public int UnlockAtPreviousCount { get; }

        public int[] Milestones { get; }

        public HappinessSettings Happiness { get; }
    }

    /*
    ┏━ HappinessSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tunes Happiness and how it scales colonist income
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      start             double   0.5, no social buildings or shortages
    ┃      cheerBonus        double   0.5 × share kept cheerful
    ┃      shortagePenalty   double   0.5 × shortfall, for Water and Harvest
    ┃      cap               double   1.0 max
    ┃      minIncome         double   0.5 × income at 0%
    ┃      maxIncome         double   1.5 × income at 100%
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.happiness   serialized in the asset
    */
    [Serializable]
    public class HappinessSettings
    {
        public double start = 0.5;

        public double cheerBonus = 0.5;

        public double shortagePenalty = 0.5;

        public double cap = 1.0;

        public double minIncome = 0.5;

        public double maxIncome = 1.5;
    }
}
