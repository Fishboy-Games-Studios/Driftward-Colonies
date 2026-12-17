/*
╔═ BuildingDefinition.cs ═══════════════════════════════════════════════════════════════
║  data · buildings
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      ResourceType         enum
║      ResourceAmount       class
║      BuildingDefinition   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingCatalog  →  one entry per building
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /*
    ┏━ ResourceType ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names per-second flows; append new ones, never reorder
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Sunlight    0
    ┃      Water       1
    ┃      Harvest     2
    ┃      Colonists   3   population, homes make them
    ┃      Ore         4
    */
    public enum ResourceType
    {
        Sunlight = 0,
        Water = 1,
        Harvest = 2,
        Colonists = 3,
        Ore = 4,
    }

    /*
    ┏━ ResourceAmount ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one resource's per-second amount for one building
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      resource   ResourceType
    ┃      amount     double   per second
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingDefinition lists   serialized in the catalog asset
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

    /*
    ┏━ BuildingDefinition ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one kind of building; amounts are for one at 100%
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id                       string                 save key, never change once released
    ┃      displayName              string
    ┃      description              string                 one line of flavor
    ┃      purchasable              bool                   true, false for the Colony HQ
    ┃      startingCount            int                    owned at a new game
    ┃      baseCost                 double                 10, price of the first
    ┃      costGrowth               double                 1.15, ×last price each
    ┃      uses                     List<ResourceAmount>   per second
    ┃      makes                    List<ResourceAmount>   per second
    ┃      creditsPerSecond         double
    ┃      happinessAffectsIncome   bool                   true for homes
    ┃      cheers                   double                 colonists kept cheerful
    ┃      requiredLevel            int                    0 = from the start
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.buildings   serialized in the asset
    */
    [Serializable]
    public class BuildingDefinition
    {
        public string id;

        public string displayName;

        public string description;

        public bool purchasable = true;

        public int startingCount;

        public double baseCost = 10;

        public double costGrowth = 1.15;

        public List<ResourceAmount> uses = new List<ResourceAmount>();

        public List<ResourceAmount> makes = new List<ResourceAmount>();

        public double creditsPerSecond;

        public bool happinessAffectsIncome;

        public double cheers;

        public int requiredLevel;
    }
}
