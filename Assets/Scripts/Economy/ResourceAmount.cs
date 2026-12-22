/*
╔═ ResourceAmount.cs ═══════════════════════════════════════════════════════════════════
║  data · buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingDefinition lists  →  ColonyEconomyModel, ColonyGoals, BuildingRow
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Economy
{
    /*
    ┏━ ResourceAmount ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one resource's per-second amount for one building
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      resource   ResourceType
    ┃      amount     double   per second
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingDefinition, BuildingUpgrade lists   serialized in the catalog asset
    ┃      TerraformProjectDefinition lists            serialized in the catalog asset
    ┃      ColonyEconomyModel                          effective copies, rebuilt on upgrade
    */
    [Serializable]
    public class ResourceAmount
    {
        public ResourceType resource;
        public double amount;

        public ResourceAmount() { }

        public ResourceAmount(ResourceType resource, double amount)
        {
            this.resource = resource;
            this.amount = amount;
        }
    }
}
