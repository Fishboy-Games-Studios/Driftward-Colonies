/*
╔═ BuildingRules.cs ════════════════════════════════════════════════════════════════════
║  data · buildings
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
    ┃      Levels                  ColonyLevelDefinition[]        first is the start
    ┃      Projects                TerraformProjectDefinition[]   done in order
    ┃      Boosts                  BoostSettings
    ┃      UnlockAtPreviousCount   int                            3 by default
    ┃      Milestones              int[]                          ×2 output each, smallest first
    ┃      Happiness               HappinessSettings
    ┃      UpgradeAtCount          int                            10, owned before choosing an upgrade
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.Rules, BuildingRules.Default   new copy each read
    */
    public class BuildingRules
    {
        // A new copy each time rather than a stored static, so Unity's
        // fast-enter-Play-mode check has no leftover state to warn about.
        // check:allow named-numbers default unlock count and milestone building counts
        public static BuildingRules Default => new BuildingRules(3, new[] { 25, 50, 100, 200 });

        public BuildingRules(int unlockAtPreviousCount, int[] milestones, HappinessSettings happiness = null,
            ColonyLevelDefinition[] levels = null, TerraformProjectDefinition[] projects = null, BoostSettings boosts = null,
            int upgradeAtCount = 10)
        {
            UpgradeAtCount = Math.Max(1, upgradeAtCount);
            Boosts = boosts ?? new BoostSettings();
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

        public BoostSettings Boosts { get; }

        public TerraformProjectDefinition[] Projects { get; }

        public int UnlockAtPreviousCount { get; }

        public int[] Milestones { get; }

        public HappinessSettings Happiness { get; }

        public int UpgradeAtCount { get; }
    }
}
