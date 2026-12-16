using System;
using System.Collections.Generic;
using System.Globalization;

namespace Driftward.Economy
{
    /// <summary>The kinds of lasting change a leader, a past colony or research can make to a colony.</summary>
    public enum EffectKind
    {
        /// <summary>All credits, as a fraction: 0.1 = +10%.</summary>
        Credits = 0,
        /// <summary>Building prices, as a fraction: -0.1 = 10% cheaper.</summary>
        BuildingCost = 1,
        /// <summary>Happiness, in points out of 1: 0.05 = +5%.</summary>
        Happiness = 2,
        /// <summary>One resource's output, as a fraction (set resource).</summary>
        ResourceOutput = 3,
        /// <summary>Terraforming speed, as a fraction.</summary>
        ProjectSpeed = 4,
        /// <summary>Crystals from minigames, as a fraction.</summary>
        Crystals = 5,
        /// <summary>Extra hours of earnings collected while away.</summary>
        OfflineHours = 6,
        /// <summary>Extra credits a new colony starts with.</summary>
        StartingCredits = 7,
        /// <summary>Research speed in the Research Lab, as a fraction.</summary>
        ResearchSpeed = 8,
        /// <summary>Minigame pop-ups come sooner, as a fraction: 0.1 = waits 10% shorter.</summary>
        MinigameFrequency = 9,
        /// <summary>Council leaders' bonuses, as a fraction: 0.1 = every leader's bonus 10% bigger.</summary>
        CouncilBonus = 10,
    }

    /// <summary>One change: a kind, an amount, and for ResourceOutput the resource.</summary>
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

        public ColonyEffect Scaled(double scale) => new ColonyEffect(kind, amount * scale, resource);

        /// <summary>A short player-facing line, for example "+20% Harvest" or "-10% building prices".</summary>
        public string Describe()
        {
            string sign = amount >= 0 ? "+" : "-";
            double a = Math.Abs(amount);
            string pct = (a * 100).ToString("0.#", CultureInfo.InvariantCulture);
            switch (kind)
            {
                case EffectKind.Credits: return $"{sign}{pct}% credits";
                case EffectKind.BuildingCost: return amount <= 0 ? $"{pct}% cheaper buildings" : $"{pct}% pricier buildings";
                case EffectKind.Happiness: return $"{sign}{pct}% Happiness";
                case EffectKind.ResourceOutput: return $"{sign}{pct}% {resource}";
                case EffectKind.ProjectSpeed: return $"{sign}{pct}% terraforming speed";
                case EffectKind.Crystals: return $"{sign}{pct}% Crystals";
                case EffectKind.OfflineHours: return $"{sign}{a.ToString("0.#", CultureInfo.InvariantCulture)}h offline earnings";
                case EffectKind.StartingCredits: return $"{sign}{a.ToString("0", CultureInfo.InvariantCulture)} starting credits";
                case EffectKind.ResearchSpeed: return $"{sign}{pct}% research speed";
                case EffectKind.MinigameFrequency: return $"{sign}{pct}% more minigames";
                case EffectKind.CouncilBonus: return $"{sign}{pct}% council bonuses";
                default: return kind.ToString();
            }
        }
    }

    /// <summary>
    /// Every lasting change applied to one colony, added together: bonuses
    /// from past colonies, the council's leaders and (later) research.
    /// Pure C#, so the economy model and the tests can use it directly.
    /// </summary>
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

        public double Output(ResourceType resource) => output[(int)resource];

        // Floors, so a stack of drawbacks can slow a colony but never stop it.
        public double CreditsMultiplier => Math.Max(0.1, 1 + Credits);
        public double CostMultiplier => Math.Max(0.1, 1 + BuildingCost);
        public double ProjectSpeedMultiplier => Math.Max(0.1, 1 + ProjectSpeed);
        public double CrystalMultiplier => Math.Max(0, 1 + Crystals);
        public double ResearchSpeedMultiplier => Math.Max(0.1, 1 + ResearchSpeed);

        /// <summary>What minigame waits are multiplied by: 0.1 more minigames = waits / 1.1.</summary>
        public double MinigameWaitMultiplier => 1 / Math.Max(0.1, 1 + MinigameFrequency);
        public double OutputMultiplier(ResourceType resource) => Math.Max(0.1, 1 + output[(int)resource]);

        public ColonyModifiers Add(ColonyEffect effect, double scale = 1)
        {
            if (effect == null)
            {
                return this;
            }

            double a = effect.amount * scale;
            switch (effect.kind)
            {
                case EffectKind.Credits: Credits += a; break;
                case EffectKind.BuildingCost: BuildingCost += a; break;
                case EffectKind.Happiness: Happiness += a; break;
                case EffectKind.ResourceOutput: output[(int)effect.resource] += a; break;
                case EffectKind.ProjectSpeed: ProjectSpeed += a; break;
                case EffectKind.Crystals: Crystals += a; break;
                case EffectKind.OfflineHours: OfflineHours += a; break;
                case EffectKind.StartingCredits: StartingCredits += a; break;
                case EffectKind.ResearchSpeed: ResearchSpeed += a; break;
                case EffectKind.MinigameFrequency: MinigameFrequency += a; break;
                case EffectKind.CouncilBonus: CouncilBonus += a; break;
            }

            return this;
        }

        public ColonyModifiers Add(IEnumerable<ColonyEffect> effects, double scale = 1)
        {
            if (effects != null)
            {
                foreach (ColonyEffect e in effects)
                {
                    Add(e, scale);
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

        /// <summary>Every non-zero change as a list of effects, for showing to the player.</summary>
        public List<ColonyEffect> ToEffects()
        {
            var list = new List<ColonyEffect>();
            void Put(EffectKind k, double a, ResourceType r = ResourceType.Sunlight)
            {
                if (Math.Abs(a) > 1e-9)
                {
                    list.Add(new ColonyEffect(k, a, r));
                }
            }

            Put(EffectKind.Credits, Credits);
            Put(EffectKind.BuildingCost, BuildingCost);
            Put(EffectKind.Happiness, Happiness);
            foreach (ResourceType r in (ResourceType[])Enum.GetValues(typeof(ResourceType)))
            {
                Put(EffectKind.ResourceOutput, output[(int)r], r);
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
