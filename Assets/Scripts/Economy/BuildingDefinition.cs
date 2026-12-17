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

        /// <summary>
        /// A planet type id (see PlanetRules) when this is that planet's
        /// signature building, only built there. Empty for every planet.
        /// Signature buildings open with their colony level, not the chain.
        /// </summary>
        public string onlyOnPlanet = "";

        /// <summary>True when its Sunlight keeps flowing at night on planets with long nights.</summary>
        public bool glowsAtNight;

        /// <summary>
        /// Two ways to upgrade this building. Once the player owns enough
        /// (BuildingRules.UpgradeAtCount), they choose one for this colony.
        /// The choice can't be undone, and the next colony chooses again.
        /// Empty for none.
        /// </summary>
        public List<BuildingUpgrade> upgrades = new List<BuildingUpgrade>();
    }

    /// <summary>
    /// One of the two ways to upgrade a building, such as the Sun Catcher's
    /// Mirror Array. It changes every one of that building the colony owns.
    /// Multipliers of 1 change nothing.
    /// </summary>
    [Serializable]
    public class BuildingUpgrade
    {
        /// <summary>Never shown; saved, so don't change it once released.</summary>
        public string id;

        public string displayName;

        /// <summary>One line on what it's like, for the choice popup.</summary>
        public string description;

        /// <summary>Credits, paid once.</summary>
        public double cost;

        /// <summary>Multiplies what it makes, and the credits it earns.</summary>
        public double outputMultiplier = 1;

        /// <summary>Multiplies what it uses (0.5 = needs half as much).</summary>
        public double useMultiplier = 1;

        /// <summary>Multiplies how many colonists it cheers up.</summary>
        public double cheersMultiplier = 1;

        /// <summary>Credits per second it earns on top, for each building.</summary>
        public double extraCredits;

        /// <summary>Colonists each one cheers up on top.</summary>
        public double extraCheers;

        /// <summary>Resources each one makes on top, per second.</summary>
        public List<ResourceAmount> extraMakes = new List<ResourceAmount>();

        /// <summary>True when its Sunlight keeps flowing at night.</summary>
        public bool glowsAtNight;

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
