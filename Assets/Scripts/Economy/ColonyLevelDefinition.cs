using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /// <summary>
    /// One step in the colony's growth, such as Outpost or Village. The
    /// colony moves up a level by itself once it meets every requirement,
    /// and never moves back down. Each level can unlock new buildings
    /// (see BuildingDefinition.requiredLevel). The first level in the list
    /// is where every colony starts, so its requirements are ignored.
    /// </summary>
    [Serializable]
    public class ColonyLevelDefinition
    {
        public string displayName;

        /// <summary>Colonists the colony needs to reach this level.</summary>
        public double population;

        /// <summary>Lowest Happiness for this level, from 0 to 1 (0.6 = 60%).</summary>
        public double happiness;

        /// <summary>
        /// Ids of terraforming projects that must all be finished first.
        /// Empty for none. Thriving Colony needs both Living Soil and Blooming Life.
        /// </summary>
        public List<string> requiredProjects = new List<string>();

        public ColonyLevelDefinition() { }

        public ColonyLevelDefinition(string displayName, double population, double happiness, params string[] requiredProjects)
        {
            this.displayName = displayName;
            this.population = population;
            this.happiness = happiness;
            this.requiredProjects = new List<string>(requiredProjects ?? Array.Empty<string>());
        }
    }
}
