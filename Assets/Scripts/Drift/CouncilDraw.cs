/*
╔═ CouncilDraw.cs ══════════════════════════════════════════════════════════════════════
║  game logic · council
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftProgress.DrawFor  →  the Drift panel's council draw
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;

namespace Driftward.Drift
{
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
        /*
        ┌─ CouncilDraw ───────────────────────────────────
        │  rolls each leader's rarity, then picks an unused kind
        ├─ in ────────────────────────────────────────────
        │      archetypes       IReadOnlyList<LeaderArchetype>
        │      council          CouncilSettings                  drawSize and rarity odds
        │      progressPoints   double                           raises rarer tiers' odds
        │      seed             int                              same seed, same draw
        ├─ out ───────────────────────────────────────────
        │      List<Leader>   empty without archetypes or council
        ├─ example ───────────────────────────────────────
        │      9 kinds, drawSize 5  →  5 leaders, no kind twice
        */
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
