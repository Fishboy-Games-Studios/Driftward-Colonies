/*
╔═ BuildingUpgrade.cs ══════════════════════════════════════════════════════════════════
║  data · buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingDefinition.upgrades  →  ColonyEconomyModel, BuildingRow, UpgradePopup
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using UnityEngine.Serialization;

namespace Driftward.Economy
{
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
