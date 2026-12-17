/*
╔═ ColonyEconomyModel.cs ═══════════════════════════════════════════════════════════════
║  game logic · economy
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      EconomySettings      class
║      ColonyEconomyModel   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  one model per colony
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using Driftward.Save;

namespace Driftward.Economy
{
    /*
    ┏━ EconomySettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the economy's tuning numbers
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      startingCredits           double   0
    ┃      baseProductionPerSecond   double   1
    ┃      productionPerUpgrade      double   1
    ┃      baseUpgradeCost           double   10
    ┃      upgradeCostGrowth         double   1.15 a level
    ┃      maxOfflineHours           double   8 h cap on offline pay
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   serialized, tuned in the Inspector
    */
    [Serializable]
    public class EconomySettings
    {
        public double startingCredits = 0;
        public double baseProductionPerSecond = 1;
        public double productionPerUpgrade = 1;
        public double baseUpgradeCost = 10;
        public double upgradeCostGrowth = 1.15;

        public double maxOfflineHours = 8;
    }

    /*
    ┏━ ColonyEconomyModel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  does the money math without Unity, so tests can check it
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      settings       EconomySettings   never null
    ┃      Credits        double            ≥ 0
    ┃      UpgradeLevel   int               ≥ 0
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Tick(double)                     →  void
    ┃      TryBuyUpgrade()                  →  bool
    ┃      ApplyOfflineEarnings(TimeSpan)   →  double
    ┃      ToSaveData(DateTime)             →  ColonySaveData
    ┃      LoadFrom(ColonySaveData)         →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy.Awake   lives for the scene
    */
    public class ColonyEconomyModel
    {
        private readonly EconomySettings settings;

        public ColonyEconomyModel(EconomySettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Credits = settings.startingCredits;
        }

        public double Credits { get; private set; }

        public int UpgradeLevel { get; private set; }

        public double ProductionPerSecond =>
            settings.baseProductionPerSecond + settings.productionPerUpgrade * UpgradeLevel;

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  price of the next upgrade, growing each level
        ├─ example ───────────────────────────────────────
        │      base 10, ×1.15 a level, level 2  →  13.225
        */
        public double UpgradeCost =>
            settings.baseUpgradeCost * Math.Pow(settings.upgradeCostGrowth, UpgradeLevel);

        public bool CanAffordUpgrade => Credits >= UpgradeCost;

        public void Tick(double seconds)
        {
            if (seconds > 0)
            {
                Credits += ProductionPerSecond * seconds;
            }
        }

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

        /*
        ┌─ ColonyEconomyModel ────────────────────────────
        │  pays earnings for time away, capped at maxOfflineHours
        ├─ in ────────────────────────────────────────────
        │      timeAway   TimeSpan   negative (clock moved back) earns 0
        ├─ out ───────────────────────────────────────────
        │      double   credits added
        ├─ example ───────────────────────────────────────
        │      1/s, away 2 h  →  7200
        */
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
