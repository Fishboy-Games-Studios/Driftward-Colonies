/*
╔═ MinigameReward.cs ═══════════════════════════════════════════════════════════════════
║  minigames · rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  result panel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameReward ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  turns a 0 to 1 score into Crystals, never below the minimum
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetBaseReward(int, int, float)            →  int
    ┃      GetBaseReward(MinigameDefinition, float)  →  int
    ┃      GetDoubledReward(int)                     →  int
    */
    public static class MinigameReward
    {
        private const int AdRewardMultiplier = 2;

        /*
        ┌─ MinigameReward ────────────────────────────────
        │  converts a score to Crystals, from min to max
        ├─ example ───────────────────────────────────────
        │      2, 8, score 0.5  →  5
        */
        public static int GetBaseReward(int minReward, int maxReward, float score)
        {
            float clampedScore = float.IsNaN(score) ? 0f : Math.Max(0f, Math.Min(1f, score));
            return (int)Math.Round(minReward + (maxReward - minReward) * clampedScore, MidpointRounding.AwayFromZero);
        }

        public static int GetBaseReward(MinigameDefinition definition, float score) =>
            GetBaseReward(definition.minReward, definition.maxReward, score);

        public static int GetDoubledReward(int baseReward) => baseReward * AdRewardMultiplier;
    }
}
