/*
╔═ TerraformProjectDefinition.cs ═══════════════════════════════════════════════════════
║  data · terraforming
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingRules.Projects  →  ColonyEconomyModel, ColonyGoals, ColonyHUD, ZoomPanel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /*
    ┏━ TerraformProjectDefinition ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one terraforming step: paid to start, fed by spare resources
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id                  string                 save key, used by levels
    ┃      displayName         string                 "Fresh Air"
    ┃      description         string                 one line of flavor
    ┃      startCost           double                 1000 credits
    ┃      requiredLevel       int                    0 = the first level
    ┃      feeds               List<ResourceAmount>   progress per spare unit/s
    ┃      progressNeeded      double                 1000
    ┃      happinessCapBonus   double                 0.2 = cap 20 points higher
    ┃      outputBonus         List<ResourceAmount>   0.5 = 50% more
    ┃      creditsBonus        double                 0.25 = 25% more credits
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.projects   serialized, done in list order
    */
    [Serializable]
    public class TerraformProjectDefinition
    {
        public string id;

        public string displayName;

        public string description;

        public double startCost = 1000;

        public int requiredLevel;

        public List<ResourceAmount> feeds = new List<ResourceAmount>();

        public double progressNeeded = 1000;

        // ─── the lasting bonus ───────────────────────────────────────────

        public double happinessCapBonus;

        public List<ResourceAmount> outputBonus = new List<ResourceAmount>();

        public double creditsBonus;
    }
}
