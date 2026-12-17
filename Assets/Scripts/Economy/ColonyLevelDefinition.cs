/*
╔═ ColonyLevelDefinition.cs ════════════════════════════════════════════════════════════
║  data · colony levels
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingCatalog.levels
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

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

        public ColonyLevelDefinition() { }

        public ColonyLevelDefinition(string displayName, double population, double happiness)
        {
            this.displayName = displayName;
            this.population = population;
            this.happiness = happiness;
        }
    }
}
