/*
╔═ BuildingDefinition.cs ═══════════════════════════════════════════════════════════════
║  data · buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingCatalog.Buildings  →  ColonyEconomyModel, BuildingRow, ColonyHUD
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using UnityEngine.Serialization;

namespace Driftward.Economy
{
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
}
