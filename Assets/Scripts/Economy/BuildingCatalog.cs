using System.Collections.Generic;
using UnityEngine;

namespace Driftward.Economy
{
    /// <summary>
    /// A roster of buildings the player can buy, plus the colony's rules,
    /// saved as an asset file (a "ScriptableObject"). Select the asset in
    /// the Project window to change names, prices, output, milestones and
    /// Happiness in the Inspector, no code needed. A future planet can have
    /// its own catalog asset.
    /// Make a new one with Assets > Create > Driftward > Building Catalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Driftward/Building Catalog", fileName = "BuildingCatalog")]
    public class BuildingCatalog : ScriptableObject
    {
        [Tooltip("Shown top to bottom. Each one unlocks after owning a few of the one above it.")]
        [SerializeField] private List<BuildingDefinition> buildings = new List<BuildingDefinition>();

        [Tooltip("How many of the building above you need before the next one unlocks.")]
        [SerializeField, Min(0)] private int unlockAtPreviousCount = 3;

        [Tooltip("Owning this many of one building doubles its output. Each one reached doubles it again.")]
        [SerializeField] private int[] milestones = { 25, 50, 100, 200 };

        [Tooltip("How cheerful colonists are, and how much that changes what they earn.")]
        [SerializeField] private HappinessSettings happiness = new HappinessSettings();

        [Tooltip("The colony's levels in order, such as Outpost and Village. The first is where every colony starts.")]
        [SerializeField] private List<ColonyLevelDefinition> levels = new List<ColonyLevelDefinition>();

        [Tooltip("Terraforming projects, done one at a time in this order (Fresh Air first).")]
        [SerializeField] private List<TerraformProjectDefinition> projects = new List<TerraformProjectDefinition>();

        [Tooltip("How many of a building the player needs before choosing one of its two upgrades.")]
        [SerializeField, Min(1)] private int upgradeAtCount = 10;

        [Tooltip("What the Crystal boosts (Sunny Spell, Time Skip) cost and do.")]
        [SerializeField] private BoostSettings boosts = new BoostSettings();

        public IReadOnlyList<BuildingDefinition> Buildings => buildings;

        public BuildingRules Rules => new BuildingRules(unlockAtPreviousCount, milestones, happiness, levels.ToArray(), projects.ToArray(), boosts, upgradeAtCount);
    }
}
