/*
╔═ ColonyModifiers.cs ══════════════════════════════════════════════════════════════════
║  game logic · lasting bonuses
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      EffectKind        enum
║      ColonyEffect      class
║      ColonyModifiers   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomyModel  →  one per colony
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Driftward.Economy
{
    /*
    ┏━ EffectKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names a lasting change from leaders, past colonies or research
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Credits             0    0.1 = +10% credits
    ┃      BuildingCost        1    -0.1 = 10% cheaper
    ┃      Happiness           2    0.05 = +5 points
    ┃      ResourceOutput      3    fraction, for one resource
    ┃      ProjectSpeed        4    fraction
    ┃      Crystals            5    fraction, from minigames
    ┃      OfflineHours        6    extra hours away
    ┃      StartingCredits     7    extra at a new colony
    ┃      ResearchSpeed       8    fraction
    ┃      MinigameFrequency   9    0.1 = waits 10% shorter
    ┃      CouncilBonus        10   0.1 = leader bonuses 10% bigger
    */
    public enum EffectKind
    {
        Credits = 0,
        BuildingCost = 1,
        Happiness = 2,
        ResourceOutput = 3,
        ProjectSpeed = 4,
        Crystals = 5,
        OfflineHours = 6,
        StartingCredits = 7,
        ResearchSpeed = 8,
        MinigameFrequency = 9,
        CouncilBonus = 10,
    }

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
    ┃      LeaderArchetype lists, Leader   serialized or scaled per rarity
    */
    [Serializable]
    public class ColonyEffect
    {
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
            string pct = (magnitude * 100).ToString("0.#", CultureInfo.InvariantCulture);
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

    /*
    ┏━ ColonyModifiers ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  sums every lasting change on a colony: past colonies, council, research
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      None                               ColonyModifiers   static, no changes
    ┃      Credits, BuildingCost              double            fractions
    ┃      Happiness                          double            points out of 1
    ┃      ProjectSpeed, Crystals             double            fractions
    ┃      OfflineHours                       double            extra hours
    ┃      StartingCredits                    double
    ┃      ResearchSpeed, MinigameFrequency   double            fractions
    ┃      CouncilBonus                       double            fraction
    ┃      output                             double[]          per resource, fractions
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Add(ColonyEffect)                  →  void
    ┃      Add(ColonyModifiers)               →  void
    ┃      GetOutputMultiplier(ResourceType)  →  double
    ┃      GetEffects()                       →  List<ColonyEffect>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftProgress.Modifiers   fixed for a colony's life
    */
    public class ColonyModifiers
    {
        private static readonly int ResourceCount = Enum.GetValues(typeof(ResourceType)).Length;

        private readonly double[] output = new double[ResourceCount];

        public static ColonyModifiers None => new ColonyModifiers();

        public double Credits { get; private set; }
        public double BuildingCost { get; private set; }
        public double Happiness { get; private set; }
        public double ProjectSpeed { get; private set; }
        public double Crystals { get; private set; }
        public double OfflineHours { get; private set; }
        public double StartingCredits { get; private set; }
        public double ResearchSpeed { get; private set; }
        public double MinigameFrequency { get; private set; }
        public double CouncilBonus { get; private set; }

        public double GetOutput(ResourceType resource) => output[(int)resource];

        // Floors, so a stack of drawbacks can slow a colony but never stop it.
        public double CreditsMultiplier => Math.Max(0.1, 1 + Credits);
        public double CostMultiplier => Math.Max(0.1, 1 + BuildingCost);
        public double ProjectSpeedMultiplier => Math.Max(0.1, 1 + ProjectSpeed);
        public double CrystalMultiplier => Math.Max(0, 1 + Crystals);
        public double ResearchSpeedMultiplier => Math.Max(0.1, 1 + ResearchSpeed);

        /*
        ┌─ ColonyModifiers ───────────────────────────────
        │  what minigame waits are multiplied by
        ├─ example ───────────────────────────────────────
        │      MinigameFrequency 0.1  →  1 / 1.1 ≈ 0.909
        */
        public double MinigameWaitMultiplier => 1 / Math.Max(0.1, 1 + MinigameFrequency);
        public double GetOutputMultiplier(ResourceType resource) => Math.Max(0.1, 1 + output[(int)resource]);

        public ColonyModifiers Add(ColonyEffect effect, double scale = 1)
        {
            if (effect == null)
            {
                return this;
            }

            double scaledAmount = effect.amount * scale;
            switch (effect.kind)
            {
                case EffectKind.Credits: Credits += scaledAmount; break;
                case EffectKind.BuildingCost: BuildingCost += scaledAmount; break;
                case EffectKind.Happiness: Happiness += scaledAmount; break;
                case EffectKind.ResourceOutput: output[(int)effect.resource] += scaledAmount; break;
                case EffectKind.ProjectSpeed: ProjectSpeed += scaledAmount; break;
                case EffectKind.Crystals: Crystals += scaledAmount; break;
                case EffectKind.OfflineHours: OfflineHours += scaledAmount; break;
                case EffectKind.StartingCredits: StartingCredits += scaledAmount; break;
                case EffectKind.ResearchSpeed: ResearchSpeed += scaledAmount; break;
                case EffectKind.MinigameFrequency: MinigameFrequency += scaledAmount; break;
                case EffectKind.CouncilBonus: CouncilBonus += scaledAmount; break;
            }

            return this;
        }

        public ColonyModifiers Add(IEnumerable<ColonyEffect> effects, double scale = 1)
        {
            if (effects != null)
            {
                foreach (ColonyEffect effect in effects)
                {
                    Add(effect, scale);
                }
            }

            return this;
        }

        public ColonyModifiers Add(ColonyModifiers other)
        {
            if (other == null)
            {
                return this;
            }

            Credits += other.Credits;
            BuildingCost += other.BuildingCost;
            Happiness += other.Happiness;
            ProjectSpeed += other.ProjectSpeed;
            Crystals += other.Crystals;
            OfflineHours += other.OfflineHours;
            StartingCredits += other.StartingCredits;
            ResearchSpeed += other.ResearchSpeed;
            MinigameFrequency += other.MinigameFrequency;
            CouncilBonus += other.CouncilBonus;
            for (int i = 0; i < output.Length; i++)
            {
                output[i] += other.output[i];
            }

            return this;
        }

        public List<ColonyEffect> GetEffects()
        {
            List<ColonyEffect> list = new List<ColonyEffect>();
            void Put(EffectKind k, double amount, ResourceType resource = ResourceType.Sunlight)
            {
                if (Math.Abs(amount) > 1e-9)
                {
                    list.Add(new ColonyEffect(k, amount, resource));
                }
            }

            Put(EffectKind.Credits, Credits);
            Put(EffectKind.BuildingCost, BuildingCost);
            Put(EffectKind.Happiness, Happiness);
            foreach (ResourceType resource in (ResourceType[])Enum.GetValues(typeof(ResourceType)))
            {
                Put(EffectKind.ResourceOutput, output[(int)resource], resource);
            }

            Put(EffectKind.ProjectSpeed, ProjectSpeed);
            Put(EffectKind.Crystals, Crystals);
            Put(EffectKind.OfflineHours, OfflineHours);
            Put(EffectKind.StartingCredits, StartingCredits);
            Put(EffectKind.ResearchSpeed, ResearchSpeed);
            Put(EffectKind.MinigameFrequency, MinigameFrequency);
            Put(EffectKind.CouncilBonus, CouncilBonus);
            return list;
        }
    }
}
