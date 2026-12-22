/*
╔═ Leaders.cs ══════════════════════════════════════════════════════════════════════════
║  game logic · council
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      Rarity            enum
║      LeaderArchetype   class
║      Leader            class
║      CouncilSettings   class
║      CouncilDraw       static class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftProgress, DriftPanel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;

namespace Driftward.Drift
{
    /*
    ┏━ Rarity ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  ranks a leader; rarer means bigger bonus, smaller drawback
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Common
    ┃      Uncommon
    ┃      Rare
    ┃      Epic
    ┃      Legendary   no drawback
    */
    public enum Rarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4,
    }

    /*
    ┏━ LeaderArchetype ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes a kind of leader at Common rarity
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id            string               "gardener"
    ┃      displayName   string               "Gardener"
    ┃      bonus         List<ColonyEffect>   at Common
    ┃      drawback      List<ColonyEffect>   at Common
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftSettings.leaders   serialized in the asset
    */
    [Serializable]
    public class LeaderArchetype
    {
        public string id;
        public string displayName;
        public List<ColonyEffect> bonus = new List<ColonyEffect>();
        public List<ColonyEffect> drawback = new List<ColonyEffect>();

        public LeaderArchetype() { }

        public LeaderArchetype(string id, string displayName, ColonyEffect[] bonus, ColonyEffect[] drawback)
        {
            this.id = id;
            this.displayName = displayName;
            this.bonus = new List<ColonyEffect>(bonus ?? Array.Empty<ColonyEffect>());
            this.drawback = new List<ColonyEffect>(drawback ?? Array.Empty<ColonyEffect>());
        }
    }

    /*
    ┏━ Leader ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one drawn leader: kind, rarity and scaled effects
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Archetype   LeaderArchetype
    ┃      Rarity      Rarity
    ┃      Bonus       IReadOnlyList<ColonyEffect>   scaled by rarity
    ┃      Drawback    IReadOnlyList<ColonyEffect>   empty when Legendary
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      AddTo(ColonyModifiers)   →  void
    ┃      Describe()               →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CouncilDraw.Draw, DriftProgress.ReadFrom   lives on the council
    */
    public sealed class Leader
    {
        public Leader(LeaderArchetype archetype, Rarity rarity, CouncilSettings council)
        {
            Archetype = archetype ?? throw new ArgumentNullException(nameof(archetype));
            Rarity = rarity;
            double bonusScale = council.GetBonusScale(rarity);
            double drawbackScale = council.GetDrawbackScale(rarity);
            Bonus = archetype.bonus.Where(e => e != null).Select(e => e.GetScaled(bonusScale)).ToList();
            // Legendary leaders never have a drawback, whatever the table says.
            Drawback = rarity == Rarity.Legendary || drawbackScale <= 0
                ? new List<ColonyEffect>()
                : archetype.drawback.Where(e => e != null).Select(e => e.GetScaled(drawbackScale)).ToList();
        }

        public LeaderArchetype Archetype { get; }
        public Rarity Rarity { get; }
        public IReadOnlyList<ColonyEffect> Bonus { get; }
        public IReadOnlyList<ColonyEffect> Drawback { get; }

        public string ID => Archetype.id;
        public string Name => Rarity == Rarity.Common ? Archetype.displayName : $"{Rarity} {Archetype.displayName}";
        public bool HasDrawback => Drawback.Count > 0;

        public void AddTo(ColonyModifiers modifiers)
        {
            modifiers.Add(Bonus);
            modifiers.Add(Drawback);
        }

        /*
        ┌─ Leader ────────────────────────────────────────
        │  writes the leader's name, bonus and drawback
        ├─ example ───────────────────────────────────────
        │      Rare Gardener  →  "Rare Gardener: +40% Harvest / 5% pricier buildings"
        */
        public string Describe()
        {
            string plus = string.Join(", ", Bonus.Select(e => e.Describe()));
            string minus = HasDrawback ? string.Join(", ", Drawback.Select(e => e.Describe())) : "no drawback";
            return $"{Name}: {plus} / {minus}";
        }
    }

    /*
    ┏━ CouncilSettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tunes seats, draw size, rarity odds and rarity scaling
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      startingSeats        int        3
    ┃      maxSeats             int        5
    ┃      extraSeatAtColony    int[]      5, 10, proposed
    ┃      drawSize             int        5 leaders offered
    ┃      baseWeights          double[]   60, 25, 10, 4, 1, Common first
    ┃      oddsGrowthPerPoint   double     0.15, weight × (1 + this × points)^tier
    ┃      hoursPerPoint        double     1
    ┃      maxTimePoints        double     3
    ┃      bonusScale           double[]   1, 1.5, 2, 2.75, 3.5
    ┃      drawbackScale        double[]   1, 0.75, 0.5, 0.25, 0
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetSeats(int)                       →  int
    ┃      GetProgressPoints(int, double)      →  double
    ┃      GetRarityOdds(double)               →  double[]
    ┃      GetChanceOfLegendaryInDraw(double)  →  double
    ┃      GetBonusScale(Rarity)               →  double
    ┃      GetDrawbackScale(Rarity)            →  double
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftSettings.council   serialized in the asset
    */
    [Serializable]
    public class CouncilSettings
    {
        public int startingSeats = 3;

        public int maxSeats = 5;

        public int[] extraSeatAtColony = { 5, 10 };

        public int drawSize = 5;

        public double[] baseWeights = { 60, 25, 10, 4, 1 };

        public double oddsGrowthPerPoint = 0.15;

        public double hoursPerPoint = 1;

        public double maxTimePoints = 3;

        public double[] bonusScale = { 1, 1.5, 2, 2.75, 3.5 };

        public double[] drawbackScale = { 1, 0.75, 0.5, 0.25, 0 };

        public double GetBonusScale(Rarity rarity) => GetByRarity(bonusScale, rarity, 1);

        public double GetDrawbackScale(Rarity rarity) => rarity == Rarity.Legendary ? 0 : GetByRarity(drawbackScale, rarity, 1);

        /*
        ┌─ CouncilSettings ───────────────────────────────
        │  seats for a colony number, capped at maxSeats
        ├─ example ───────────────────────────────────────
        │      colony 1  →  3; colony 5  →  4; colony 10  →  5
        */
        public int GetSeats(int colonyNumber)
        {
            int seats = startingSeats;
            if (extraSeatAtColony != null)
            {
                seats += extraSeatAtColony.Count(c => c > 0 && colonyNumber >= c);
            }

            return Math.Max(0, Math.Min(maxSeats, seats));
        }

        /*
        ┌─ CouncilSettings ───────────────────────────────
        │  level plus hours on the planet, time capped at maxTimePoints
        ├─ example ───────────────────────────────────────
        │      Village (2), 90 min  →  3.5; Village, 10 h  →  5
        */
        public double GetProgressPoints(int levelReached, double secondsPlayed)
        {
            double time = hoursPerPoint > 0 ? secondsPlayed / 3600.0 / hoursPerPoint : 0;
            return Math.Max(0, levelReached) + Math.Max(0, Math.Min(maxTimePoints, time));
        }

        /*
        ┌─ CouncilSettings ───────────────────────────────
        │  each rarity's chance for one leader, Common first, sums to 1
        ├─ example ───────────────────────────────────────
        │      0 points  →  0.60, 0.25, 0.10, 0.04, 0.01
        */
        public double[] GetRarityOdds(double progressPoints)
        {
            int tiers = Enum.GetValues(typeof(Rarity)).Length;
            double[] odds = new double[tiers];
            double growth = 1 + Math.Max(0, oddsGrowthPerPoint) * Math.Max(0, progressPoints);
            double total = 0;
            for (int i = 0; i < tiers; i++)
            {
                double weight = baseWeights != null && i < baseWeights.Length ? Math.Max(0, baseWeights[i]) : 0;
                odds[i] = weight * Math.Pow(growth, i);
                total += odds[i];
            }

            for (int i = 0; i < tiers; i++)
            {
                odds[i] = total > 0 ? odds[i] / total : (i == 0 ? 1 : 0);
            }

            return odds;
        }

        /*
        ┌─ CouncilSettings ───────────────────────────────
        │  chance a whole draw holds at least one Legendary
        ├─ example ───────────────────────────────────────
        │      0 points, draw of 5  →  about 0.049
        */
        public double GetChanceOfLegendaryInDraw(double progressPoints) =>
            1 - Math.Pow(1 - GetRarityOdds(progressPoints)[(int)Rarity.Legendary], Math.Max(0, drawSize));

        private static double GetByRarity(double[] table, Rarity rarity, double fallback) =>
            table != null && (int)rarity < table.Length ? Math.Max(0, table[(int)rarity]) : fallback;
    }

    /*
    ┏━ CouncilDraw ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  draws council leaders; same seed and progress, same draw
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Draw(…)   →  List<Leader>
    */
    public static class CouncilDraw
    {
        public static List<Leader> Draw(IReadOnlyList<LeaderArchetype> archetypes, CouncilSettings council, double progressPoints, int seed)
        {
            List<Leader> result = new List<Leader>();
            if (archetypes == null || archetypes.Count == 0 || council == null)
            {
                return result;
            }

            Random random = new Random(seed);
            double[] odds = council.GetRarityOdds(progressPoints);
            List<LeaderArchetype> pool = archetypes.Where(a => a != null).ToList();
            int count = Math.Min(Math.Max(0, council.drawSize), pool.Count);
            for (int i = 0; i < count; i++)
            {
                // Roll the rarity first, then a kind not already in this draw.
                double roll = random.NextDouble();
                int tier = 0;
                double sum = 0;
                for (; tier < odds.Length - 1; tier++)
                {
                    sum += odds[tier];
                    if (roll < sum)
                    {
                        break;
                    }
                }

                int pick = random.Next(pool.Count);
                result.Add(new Leader(pool[pick], (Rarity)tier, council));
                pool.RemoveAt(pick);
            }

            return result;
        }
    }
}
