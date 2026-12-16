using System;
using System.Linq;

namespace Driftward.Economy
{
    /// <summary>
    /// The rules shared by every building in a roster: when the next one
    /// unlocks, and the counts where output doubles.
    /// </summary>
    public class BuildingRules
    {
        public static readonly BuildingRules Default = new BuildingRules(3, new[] { 25, 50, 100, 200 });

        public BuildingRules(int unlockAtPreviousCount, int[] milestones)
        {
            UnlockAtPreviousCount = Math.Max(0, unlockAtPreviousCount);
            // Sorted and without zeros or repeats, so a typo in the Inspector can't break the math.
            Milestones = (milestones ?? Array.Empty<int>()).Where(m => m > 0).Distinct().OrderBy(m => m).ToArray();
        }

        /// <summary>How many of the building above you need before the next one unlocks.</summary>
        public int UnlockAtPreviousCount { get; }

        /// <summary>Counts where a building's output doubles, smallest first.</summary>
        public int[] Milestones { get; }
    }
}
