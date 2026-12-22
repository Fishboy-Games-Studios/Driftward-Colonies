/*
╔═ ColonyEffect.cs ═════════════════════════════════════════════════════════════════════
║  game logic · lasting bonuses
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Leader, PastColony, PlanetRules, ResearchItem  →  ColonyModifiers
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Globalization;

namespace Driftward.Economy
{
    /*
    ┏━ ColonyEffect ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one lasting change: kind, amount, resource if needed
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      kind       EffectKind
    ┃      resource   ResourceType   ResourceOutput only
    ┃      amount     double
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetScaled(double)  →  ColonyEffect
    ┃      Describe()         →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      LeaderArchetype, PlanetRules, ResearchItem, SpecialBuilding   serialized in assets
    ┃      Leader, ColonyModifiers.GetEffects                            scaled or summed copies
    */
    [Serializable]
    public class ColonyEffect
    {
        private const int PercentPerWhole = 100;

        public EffectKind kind;
        public ResourceType resource;
        public double amount;

        public ColonyEffect() { }

        public ColonyEffect(EffectKind kind, double amount, ResourceType resource = ResourceType.Sunlight)
        {
            this.kind = kind;
            this.amount = amount;
            this.resource = resource;
        }

        public ColonyEffect GetScaled(double scale) => new ColonyEffect(kind, amount * scale, resource);

        // check:allow one-thing one switch mapping each effect kind to its line
        /*
        ┌─ ColonyEffect ──────────────────────────────────
        │  writes a short player-facing line
        ├─ example ───────────────────────────────────────
        │      ResourceOutput Harvest 0.2  →  "+20% Harvest"
        */
        public string Describe()
        {
            string sign = amount >= 0 ? "+" : "-";
            double magnitude = Math.Abs(amount);
            string pct = (magnitude * PercentPerWhole).ToString("0.#", CultureInfo.InvariantCulture);
            switch (kind)
            {
                case EffectKind.Credits: return $"{sign}{pct}% credits";
                case EffectKind.BuildingCost: return amount <= 0 ? $"{pct}% cheaper buildings" : $"{pct}% pricier buildings";
                case EffectKind.Happiness: return $"{sign}{pct}% Happiness";
                case EffectKind.ResourceOutput: return $"{sign}{pct}% {resource}";
                case EffectKind.ProjectSpeed: return $"{sign}{pct}% terraforming speed";
                case EffectKind.Crystals: return $"{sign}{pct}% Crystals";
                case EffectKind.OfflineHours: return $"{sign}{magnitude.ToString("0.#", CultureInfo.InvariantCulture)}h offline earnings";
                case EffectKind.StartingCredits: return $"{sign}{magnitude.ToString("0", CultureInfo.InvariantCulture)} starting credits";
                case EffectKind.ResearchSpeed: return $"{sign}{pct}% research speed";
                case EffectKind.MinigameFrequency: return $"{sign}{pct}% more minigames";
                case EffectKind.CouncilBonus: return $"{sign}{pct}% council bonuses";
                default: return kind.ToString();
            }
        }
    }
}
