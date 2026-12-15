using System;
using Driftward.Save;

namespace Driftward.Economy
{
    /// <summary>
    /// The tuning numbers for the colony's economy. Shown in the Inspector
    /// on ColonyEconomy so they can be changed without editing code.
    /// </summary>
    [Serializable]
    public class EconomySettings
    {
        public double startingCredits = 0;
        public double baseProductionPerSecond = 1;
        public double productionPerUpgrade = 1;
        public double baseUpgradeCost = 10;
        public double upgradeCostGrowth = 1.15;

        /// <summary>Most hours of earnings the player can collect while away.</summary>
        public double maxOfflineHours = 8;
    }

    /// <summary>
    /// The money math on its own, with no Unity objects involved. Keeping it
    /// separate means the automatic tests can check it directly, and the
    /// MonoBehaviour (ColonyEconomy) just passes time and taps to it.
    /// </summary>
    public class ColonyEconomyModel
    {
        private readonly EconomySettings settings;

        public ColonyEconomyModel(EconomySettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Credits = settings.startingCredits;
        }

        /// <summary>Credits the player has right now.</summary>
        public double Credits { get; private set; }

        /// <summary>How many upgrades the player has bought.</summary>
        public int UpgradeLevel { get; private set; }

        /// <summary>Credits earned per second at the current upgrade level.</summary>
        public double ProductionPerSecond =>
            settings.baseProductionPerSecond + settings.productionPerUpgrade * UpgradeLevel;

        /// <summary>Price of the next upgrade: baseCost Ã— growth ^ level.</summary>
        public double UpgradeCost =>
            settings.baseUpgradeCost * Math.Pow(settings.upgradeCostGrowth, UpgradeLevel);

        /// <summary>True when the player has enough credits for the next upgrade.</summary>
        public bool CanAffordUpgrade => Credits >= UpgradeCost;

        /// <summary>Adds the earnings for the given number of seconds.</summary>
        public void Tick(double seconds)
        {
            if (seconds > 0)
            {
                Credits += ProductionPerSecond * seconds;
            }
        }

        /// <summary>
        /// Buys one upgrade if the player can afford it.
        /// Returns true if it was bought, false if there weren't enough credits.
        /// </summary>
        public bool TryBuyUpgrade()
        {
            double cost = UpgradeCost;
            if (Credits < cost)
            {
                return false;
            }

            Credits -= cost;
            UpgradeLevel++;
            return true;
        }

        /// <summary>
        /// Gives the player what the colony earned while the game was closed,
        /// capped at maxOfflineHours. Returns the credits added.
        /// A negative time (the phone's clock was moved back) earns nothing.
        /// </summary>
        public double ApplyOfflineEarnings(TimeSpan timeAway)
        {
            double seconds = Math.Min(timeAway.TotalSeconds, settings.maxOfflineHours * 3600.0);
            if (seconds <= 0)
            {
                return 0;
            }

            double earned = ProductionPerSecond * seconds;
            Credits += earned;
            return earned;
        }

        /// <summary>Copies the current progress into a save file record.</summary>
        public ColonySaveData ToSaveData(DateTime nowUtc)
        {
            return new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion,
                credits = Credits,
                upgradeLevel = UpgradeLevel,
                savedAtUtcTicks = nowUtc.Ticks,
            };
        }

        /// <summary>Restores progress from a save file record.</summary>
        public void LoadFrom(ColonySaveData data)
        {
            if (data == null)
            {
                return;
            }

            Credits = Math.Max(0, data.credits);
            UpgradeLevel = Math.Max(0, data.upgradeLevel);
        }
    }
}
