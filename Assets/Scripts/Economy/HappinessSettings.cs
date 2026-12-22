/*
╔═ HappinessSettings.cs ════════════════════════════════════════════════════════════════
║  data · buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingCatalog.Rules  →  ColonyEconomyModel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Economy
{
    /*
    ┏━ HappinessSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tunes Happiness and how it scales colonist income
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      start             double   0.5, no social buildings or shortages
    ┃      cheerBonus        double   0.5 × share kept cheerful
    ┃      shortagePenalty   double   0.5 × shortfall, for Water and Harvest
    ┃      cap               double   1.0 max
    ┃      minIncome         double   0.5 × income at 0%
    ┃      maxIncome         double   1.5 × income at 100%
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuildingCatalog.happiness   serialized in the asset
    */
    [Serializable]
    public class HappinessSettings
    {
        public double start = 0.5;

        public double cheerBonus = 0.5;

        public double shortagePenalty = 0.5;

        public double cap = 1.0;

        public double minIncome = 0.5;

        public double maxIncome = 1.5;
    }
}
