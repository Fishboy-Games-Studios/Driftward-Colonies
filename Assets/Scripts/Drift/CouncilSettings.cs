/*
╔═ CouncilSettings.cs ══════════════════════════════════════════════════════════════════
║  game logic · council
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftSettings  →  council in the Drift Settings asset
║      DriftPanel     →  seats and rarity odds
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Linq;

namespace Driftward.Drift
{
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
        private const double SecondsPerHour = 3600.0;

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
        │  counts seats for a colony number, capped at maxSeats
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
        │  scores level plus hours played, time capped at maxTimePoints
        ├─ example ───────────────────────────────────────
        │      Village (2), 90 min  →  3.5; Village, 10 h  →  5
        */
        public double GetProgressPoints(int levelReached, double secondsPlayed)
        {
            double time = hoursPerPoint > 0 ? secondsPlayed / SecondsPerHour / hoursPerPoint : 0;
            return Math.Max(0, levelReached) + Math.Max(0, Math.Min(maxTimePoints, time));
        }

        /*
        ┌─ CouncilSettings ───────────────────────────────
        │  gives each rarity's chance for one leader, Common first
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
        │  gives the chance a draw holds at least one Legendary
        ├─ example ───────────────────────────────────────
        │      0 points, draw of 5  →  about 0.049
        */
        public double GetChanceOfLegendaryInDraw(double progressPoints) =>
            1 - Math.Pow(1 - GetRarityOdds(progressPoints)[(int)Rarity.Legendary], Math.Max(0, drawSize));

        private static double GetByRarity(double[] table, Rarity rarity, double fallback) =>
            table != null && (int)rarity < table.Length ? Math.Max(0, table[(int)rarity]) : fallback;
    }
}
