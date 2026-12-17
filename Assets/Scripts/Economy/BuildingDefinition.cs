using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /// <summary>
    /// Things buildings make and use every second. They are "flows": never
    /// stored up, only compared supply against demand each second.
    /// Credits are the only thing the colony saves up.
    /// Colonists are the population: homes make them, and some buildings
    /// need a crew of them to run.
    /// The numbers are saved in the asset files, so add new ones at the end
    /// and never reorder them.
    /// </summary>
    public enum ResourceType
    {
        Sunlight = 0,
        Water = 1,
        Harvest = 2,
        Colonists = 3,
        Ore = 4,
    }

    /// <summary>An amount of one resource per second, for one building.</summary>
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

    /// <summary>
    /// One kind of building, such as a Solar Panel. The numbers live in the
    /// BuildingCatalog asset, so they can be tuned in the Inspector without
    /// editing code. All amounts are for ONE building running at 100%.
    /// </summary>
    [Serializable]
    public class BuildingDefinition
    {
        /// <summary>
        /// Never shown to the player. Used to find this building in the save
        /// file, so the display name can change and the list can be reordered
        /// without losing anyone's progress. Don't change it once released.
        /// </summary>
        public string id;

        public string displayName;

        /// <summary>One line of flavor text.</summary>
        public string description;

        /// <summary>False for buildings the player can't buy more of, like the Colony HQ.</summary>
        public bool purchasable = true;

        /// <summary>How many the player has at the start of a new game.</summary>
        public int startingCount;

        /// <summary>Price of the first one.</summary>
        public double baseCost = 10;

        /// <summary>Each one costs this many times the last (1.12 = 12% more).</summary>
        public double costGrowth = 1.15;

        /// <summary>Resources one of these needs every second.</summary>
        public List<ResourceAmount> uses = new List<ResourceAmount>();

        /// <summary>Resources one of these makes every second.</summary>
        public List<ResourceAmount> makes = new List<ResourceAmount>();

        /// <summary>Credits one of these earns every second.</summary>
        public double creditsPerSecond;

        /// <summary>
        /// True when these credits are earned by colonists, so Happiness
        /// raises or lowers them (homes). False for things like selling Ore.
        /// </summary>
        public bool happinessAffectsIncome;

        /// <summary>How many colonists one of these keeps cheerful (social buildings like the Campfire).</summary>
        public double cheers;

        /// <summary>
        /// Colony level needed before it can be built (0 = from the start).
        /// Buildings at level 0 also unlock one by one: own a few of the
        /// building above to unlock the next.
        /// </summary>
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
