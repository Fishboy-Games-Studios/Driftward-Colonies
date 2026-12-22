/*
╔═ BoostSettings.cs ════════════════════════════════════════════════════════════════════
║  data · buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingRules.Boosts  →  ColonyEconomyModel, CrystalBoostBar
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Economy
{
    /*
    ┏━ BoostSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  sets prices and effects of the Crystal boosts
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      sunnySpellCost         int      20 Crystals
    ┃      sunnySpellMinutes      double   10, stacks when rebought
    ┃      sunnySpellMultiplier   double   2 × credits
    ┃      timeSkipCost           int      45 Crystals
    ┃      timeSkipMinutes        double   30 min of credits now
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.boosts   serialized in the asset
    */
    [Serializable]
    public class BoostSettings
    {
        public int sunnySpellCost = 20;

        public double sunnySpellMinutes = 10;

        public double sunnySpellMultiplier = 2;

        public int timeSkipCost = 45;

        public double timeSkipMinutes = 30;
    }
}
