using System;
using System.Linq;

namespace Driftward.Economy
{
    /// <summary>
    /// The rules shared by every building in a roster: when the next one
    /// unlocks, the counts where output doubles, and how Happiness works.
    /// </summary>
    public class BuildingRules
    {
        // A new copy each time rather than a stored static, so Unity's
        // fast-enter-Play-mode check has no leftover state to warn about.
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

        /// <summary>The colony's levels in order. The first is where every colony starts.</summary>
        public ColonyLevelDefinition[] Levels { get; }

        /// <summary>What the Crystal boosts cost and do.</summary>
        public BoostSettings Boosts { get; }

        /// <summary>Terraforming projects, in the order they're done.</summary>
        public TerraformProjectDefinition[] Projects { get; }

        /// <summary>How many of the building above you need before the next one unlocks.</summary>
        public int UnlockAtPreviousCount { get; }

        /// <summary>Counts where a building's output doubles, smallest first.</summary>
        public int[] Milestones { get; }

        public HappinessSettings Happiness { get; }

        /// <summary>How many of a building the player needs before choosing its upgrade.</summary>
        public int UpgradeAtCount { get; }
    }

    /// <summary>
    /// The boosts players buy with Crystals, the bonus currency that
    /// minigames pay out. The numbers are a starting point to tune.
    /// </summary>
    [Serializable]
    public class BoostSettings
    {
        /// <summary>Crystals for a Sunny Spell.</summary>
        public int sunnySpellCost = 20;

        /// <summary>How long a Sunny Spell lasts. Buying another while one runs adds this much more.</summary>
        public double sunnySpellMinutes = 10;

        /// <summary>What credits are multiplied by during a Sunny Spell.</summary>
        public double sunnySpellMultiplier = 2;

        /// <summary>Crystals for a Time Skip.</summary>
        public int timeSkipCost = 45;

        /// <summary>A Time Skip pays this many minutes of credits at today's rate, right away.</summary>
        public double timeSkipMinutes = 30;
    }

    /// <summary>
    /// How Happiness is worked out. All values are fractions: 0.5 = 50%.
    ///
    /// Happiness = start + (cheer bonus x share of colonists kept cheerful)
    ///             - (shortage penalty x how short Water is)
    ///             - (shortage penalty x how short Harvest is),
    /// kept between 0 and the cap.
    /// Colonist income is multiplied by a number from minIncome (at 0%) to
    /// maxIncome (at 100%), so 50% Happiness means x1.
    /// </summary>
    [Serializable]
    public class HappinessSettings
    {
        /// <summary>Happiness with no social buildings and no shortages.</summary>
        public double start = 0.5;

        /// <summary>Added when every colonist is kept cheerful by social buildings.</summary>
        public double cheerBonus = 0.5;

        /// <summary>Taken off for a total shortage of Water, and again for Harvest.</summary>
        public double shortagePenalty = 0.5;

        /// <summary>The highest Happiness can go. Terraforming can raise it later.</summary>
        public double cap = 1.0;

        /// <summary>Colonist income multiplier at 0% Happiness.</summary>
        public double minIncome = 0.5;

        /// <summary>Colonist income multiplier at 100% Happiness.</summary>
        public double maxIncome = 1.5;
    }
}
