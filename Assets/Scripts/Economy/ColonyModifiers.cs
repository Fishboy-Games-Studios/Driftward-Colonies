/*
╔═ ColonyModifiers.cs ══════════════════════════════════════════════════════════════════
║  game logic · lasting bonuses
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomyModel.Modifiers  →  ColonyEconomy, DriftProgress, ResearchLab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Economy
{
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
    ┃      Add(ColonyEffect, double)                 →  ColonyModifiers
    ┃      Add(IEnumerable<ColonyEffect>, double)    →  ColonyModifiers
    ┃      Add(ColonyModifiers)                      →  ColonyModifiers
    ┃      GetOutputMultiplier(ResourceType)         →  double
    ┃      GetEffects()                              →  List<ColonyEffect>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftProgress.GetModifiers                    fixed for a colony's life
    ┃      ResearchLab.GetModifiers, SetExtraModifiers   rebuilt when research changes
    */
    public class ColonyModifiers
    {
        private const double SmallestMultiplier = 0.1;
        private const double SmallestEffectAmount = 1e-9;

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
        public double CreditsMultiplier => Math.Max(SmallestMultiplier, 1 + Credits);
        public double CostMultiplier => Math.Max(SmallestMultiplier, 1 + BuildingCost);
        public double ProjectSpeedMultiplier => Math.Max(SmallestMultiplier, 1 + ProjectSpeed);
        public double CrystalMultiplier => Math.Max(0, 1 + Crystals);
        public double ResearchSpeedMultiplier => Math.Max(SmallestMultiplier, 1 + ResearchSpeed);

        /*
        ┌─ ColonyModifiers ───────────────────────────────
        │  shortens minigame waits as MinigameFrequency rises
        ├─ example ───────────────────────────────────────
        │      MinigameFrequency 0.1  →  1 / 1.1 ≈ 0.909
        */
        public double MinigameWaitMultiplier => 1 / Math.Max(SmallestMultiplier, 1 + MinigameFrequency);
        public double GetOutputMultiplier(ResourceType resource) => Math.Max(SmallestMultiplier, 1 + output[(int)resource]);

        // check:allow one-thing one switch adding each effect kind to its total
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
                if (Math.Abs(amount) > SmallestEffectAmount)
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
