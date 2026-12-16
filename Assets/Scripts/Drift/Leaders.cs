using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;

namespace Driftward.Drift
{
    /// <summary>How rare a leader is. Rarer leaders have bigger bonuses and smaller drawbacks; Legendary ones have none.</summary>
    public enum Rarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4,
    }

    /// <summary>
    /// A kind of leader, such as the Gardener, with its bonus and drawback at
    /// Common rarity. Every leader comes in all five rarities; the rarity
    /// scales the numbers (see CouncilSettings).
    /// </summary>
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

    /// <summary>One leader as drawn: a kind and a rarity, with its numbers worked out.</summary>
    public sealed class Leader
    {
        public Leader(LeaderArchetype archetype, Rarity rarity, CouncilSettings council)
        {
            Archetype = archetype ?? throw new ArgumentNullException(nameof(archetype));
            Rarity = rarity;
            double b = council.BonusScale(rarity);
            double d = council.DrawbackScale(rarity);
            Bonus = archetype.bonus.Where(e => e != null).Select(e => e.Scaled(b)).ToList();
            // Legendary leaders never have a drawback, whatever the table says.
            Drawback = rarity == Rarity.Legendary || d <= 0
                ? new List<ColonyEffect>()
                : archetype.drawback.Where(e => e != null).Select(e => e.Scaled(d)).ToList();
        }

        public LeaderArchetype Archetype { get; }
        public Rarity Rarity { get; }
        public IReadOnlyList<ColonyEffect> Bonus { get; }
        public IReadOnlyList<ColonyEffect> Drawback { get; }

        public string Id => Archetype.id;
        public string Name => Rarity == Rarity.Common ? Archetype.displayName : $"{Rarity} {Archetype.displayName}";
        public bool HasDrawback => Drawback.Count > 0;

        public void AddTo(ColonyModifiers modifiers)
        {
            modifiers.Add(Bonus);
            modifiers.Add(Drawback);
        }

        /// <summary>For example "Rare Gardener: +40% Harvest / 5% pricier buildings".</summary>
        public string Describe()
        {
            string plus = string.Join(", ", Bonus.Select(e => e.Describe()));
            string minus = HasDrawback ? string.Join(", ", Drawback.Select(e => e.Describe())) : "no drawback";
            return $"{Name}: {plus} / {minus}";
        }
    }

    /// <summary>
    /// The council's rules: seats, how many leaders a draw offers, rarity
    /// odds and how they improve, and how rarity scales a leader's numbers.
    /// The numbers are a starting point to tune with the balance sim.
    /// </summary>
    [Serializable]
    public class CouncilSettings
    {
        /// <summary>Seats on the first council.</summary>
        public int startingSeats = 3;

        /// <summary>Most seats there can ever be.</summary>
        public int maxSeats = 5;

        /// <summary>
        /// Colony numbers that open one more seat each: with {5, 10}, colony 5
        /// gets 4 seats and colony 10 gets 5. Proposed, not decided.
        /// </summary>
        public int[] extraSeatAtColony = { 5, 10 };

        /// <summary>Leaders offered in each draw; the player picks up to the seat count.</summary>
        public int drawSize = 5;

        /// <summary>Chance weights for Common, Uncommon, Rare, Epic, Legendary with no progress.</summary>
        public double[] baseWeights = { 60, 25, 10, 4, 1 };

        /// <summary>
        /// How much each progress point raises rarer weights: a rarity's
        /// weight is multiplied by (1 + this x points) ^ (its tier).
        /// </summary>
        public double oddsGrowthPerPoint = 0.15;

        /// <summary>Hours on a planet that count as one progress point.</summary>
        public double hoursPerPoint = 1;

        /// <summary>Most progress points that time alone can give, so idling forever isn't the answer.</summary>
        public double maxTimePoints = 3;

        /// <summary>Bonus multiplier for each rarity, Common first.</summary>
        public double[] bonusScale = { 1, 1.5, 2, 2.75, 3.5 };

        /// <summary>Drawback multiplier for each rarity, Common first. Legendary is always 0.</summary>
        public double[] drawbackScale = { 1, 0.75, 0.5, 0.25, 0 };

        public double BonusScale(Rarity r) => Pick(bonusScale, r, 1);

        public double DrawbackScale(Rarity r) => r == Rarity.Legendary ? 0 : Pick(drawbackScale, r, 1);

        /// <summary>Seats for this colony number (1 for the first colony).</summary>
        public int SeatsFor(int colonyNumber)
        {
            int seats = startingSeats;
            if (extraSeatAtColony != null)
            {
                seats += extraSeatAtColony.Count(c => c > 0 && colonyNumber >= c);
            }

            return Math.Max(0, Math.Min(maxSeats, seats));
        }

        /// <summary>
        /// Progress points for a colony: its level (0 = Landing Pod, 2 =
        /// Village, 4 = Thriving Colony) plus time on the planet, capped.
        /// </summary>
        public double ProgressPoints(int levelReached, double secondsPlayed)
        {
            double time = hoursPerPoint > 0 ? secondsPlayed / 3600.0 / hoursPerPoint : 0;
            return Math.Max(0, levelReached) + Math.Max(0, Math.Min(maxTimePoints, time));
        }

        /// <summary>The chance of each rarity for one leader in a draw, Common first. Adds up to 1.</summary>
        public double[] RarityOdds(double progressPoints)
        {
            int tiers = Enum.GetValues(typeof(Rarity)).Length;
            var odds = new double[tiers];
            double growth = 1 + Math.Max(0, oddsGrowthPerPoint) * Math.Max(0, progressPoints);
            double total = 0;
            for (int i = 0; i < tiers; i++)
            {
                double w = baseWeights != null && i < baseWeights.Length ? Math.Max(0, baseWeights[i]) : 0;
                odds[i] = w * Math.Pow(growth, i);
                total += odds[i];
            }

            for (int i = 0; i < tiers; i++)
            {
                odds[i] = total > 0 ? odds[i] / total : (i == 0 ? 1 : 0);
            }

            return odds;
        }

        /// <summary>The chance a whole draw has at least one Legendary leader.</summary>
        public double ChanceOfLegendaryInDraw(double progressPoints) =>
            1 - Math.Pow(1 - RarityOdds(progressPoints)[(int)Rarity.Legendary], Math.Max(0, drawSize));

        private static double Pick(double[] table, Rarity r, double fallback) =>
            table != null && (int)r < table.Length ? Math.Max(0, table[(int)r]) : fallback;
    }

    /// <summary>Draws leaders for a council. The same seed and progress always give the same draw.</summary>
    public static class CouncilDraw
    {
        public static List<Leader> Draw(IReadOnlyList<LeaderArchetype> archetypes, CouncilSettings council, double progressPoints, int seed)
        {
            var result = new List<Leader>();
            if (archetypes == null || archetypes.Count == 0 || council == null)
            {
                return result;
            }

            var random = new Random(seed);
            double[] odds = council.RarityOdds(progressPoints);
            var pool = archetypes.Where(a => a != null).ToList();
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
