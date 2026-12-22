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
using UnityEngine.Serialization;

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
    ┃      id                            string                  save key, never change once released
    ┃      displayName                   string
    ┃      description                   string                  one line of flavor
    ┃      isPurchasable                 bool                    true, false for the Colony HQ
    ┃      startingCount                 int                     owned at a new game
    ┃      baseCost                      double                  10, price of the first
    ┃      costGrowth                    double                  1.15, ×last price each
    ┃      uses                          List<ResourceAmount>    per second
    ┃      makes                         List<ResourceAmount>    per second
    ┃      creditsPerSecond              double
    ┃      isIncomeAffectedByHappiness   bool                    true for homes
    ┃      cheers                        double                  colonists kept cheerful
    ┃      requiredLevel                 int                     0 = from the start
    ┃      onlyOnPlanet                  string                  planet type id, "" = every planet
    ┃      isGlowingAtNight              bool                    Sunlight keeps flowing at night
    ┃      upgrades                      List<BuildingUpgrade>   two to choose from, empty = none
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.buildings   serialized in the asset
    */
    [Serializable]
    public class BuildingDefinition
    {
        public string id;

        public string displayName;

        public string description;

        [FormerlySerializedAs("purchasable")]
        public bool isPurchasable = true;

        public int startingCount;

        public double baseCost = 10;

        public double costGrowth = 1.15;

        public List<ResourceAmount> uses = new List<ResourceAmount>();

        public List<ResourceAmount> makes = new List<ResourceAmount>();

        public double creditsPerSecond;

        [FormerlySerializedAs("happinessAffectsIncome")]
        public bool isIncomeAffectedByHappiness;

        public double cheers;

        public int requiredLevel;

        public string onlyOnPlanet = "";

        [FormerlySerializedAs("glowsAtNight")]
        public bool isGlowingAtNight;

        public List<BuildingUpgrade> upgrades = new List<BuildingUpgrade>();
    }

    /*
    ┏━ BuildingUpgrade ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one way to upgrade every one of a building owned
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id                 string                 save key, never change once released
    ┃      displayName        string
    ┃      description        string                 one line, for the choice popup
    ┃      cost               double                 credits, paid once
    ┃      outputMultiplier   double                 1, credits too
    ┃      useMultiplier      double                 1, 0.5 = half the inputs
    ┃      cheersMultiplier   double                 1
    ┃      extraCredits       double                 per second, each
    ┃      extraCheers        double                 colonists, each
    ┃      extraMakes         List<ResourceAmount>   per second, each
    ┃      isGlowingAtNight   bool                   Sunlight keeps flowing at night
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingDefinition.upgrades   serialized in the catalog asset
    */
    [Serializable]
    public class BuildingUpgrade
    {
        public string id;

        public string displayName;

        public string description;

        public double cost;

        public double outputMultiplier = 1;

        public double useMultiplier = 1;

        public double cheersMultiplier = 1;

        public double extraCredits;

        public double extraCheers;

        public List<ResourceAmount> extraMakes = new List<ResourceAmount>();

        [FormerlySerializedAs("glowsAtNight")]
        public bool isGlowingAtNight;

        public BuildingUpgrade() { }

        public BuildingUpgrade(string id, string displayName, string description, double cost)
        {
            this.id = id;
            this.displayName = displayName;
            this.description = description;
            this.cost = cost;
        }
    }
}
