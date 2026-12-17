/*
╔═ ColonyLevelDefinition.cs ════════════════════════════════════════════════════════════
║  data · colony levels
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingCatalog.levels
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /*
    ┏━ ColonyLevelDefinition ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one growth step; reached automatically, never lost
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      displayName   string   "Outpost", "Village"
    ┃      population    double   colonists needed
    ┃      happiness     double   0 to 1 minimum
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.levels   first level's needs are ignored
    */
    [Serializable]
    public class ColonyLevelDefinition
    {
        public string displayName;

        public double population;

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
