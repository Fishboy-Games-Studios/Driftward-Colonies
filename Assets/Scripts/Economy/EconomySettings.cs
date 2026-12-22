/*
╔═ EconomySettings.cs ══════════════════════════════════════════════════════════════════
║  game logic · economy
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy.settings  →  ColonyEconomyModel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Economy
{
    /*
    ┏━ EconomySettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds colony-wide tuning; buildings' numbers live in the catalog
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      startingCredits   double   50
    ┃      maxOfflineHours   double   8 h cap on offline pay
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   serialized, tuned in the Inspector
    */
    [Serializable]
    public class EconomySettings
    {
        public double startingCredits = 50;

        public double maxOfflineHours = 8;
    }
}
