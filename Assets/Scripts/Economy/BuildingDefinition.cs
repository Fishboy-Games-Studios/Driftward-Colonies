using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
    /// <summary>
    /// Things buildings make and use every second. They are "flows": never
    /// stored up, only compared supply against demand each second.
    /// Credits are the only thing the colony saves up.
    /// </summary>
    public enum ResourceType
    {
        Power,
        Water,
        Food,
        Colonists,
        Ore,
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
    }
}
