/*
╔═ StargazingRules.cs ══════════════════════════════════════════════════════════════════
║  minigames · Stargazing
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Stargazing asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ StargazingRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Stargazing star counts and scoring
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Constellations   const int     4, one after another
    ┃      StarsEach        const int     3 twinkling
    ┃      Decoys           const int     6 plain stars each
    ┃      MissCost         const float   0.5 of a found star
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TotalStars        →  int, 12
    ┃      Score(int, int)   →  float
    */
    public static class StargazingRules
    {
        public const int Constellations = 4;

        public const int StarsEach = 3;

        public const int Decoys = 6;

        public const float MissCost = 0.5f;

        public static int TotalStars => Constellations * StarsEach;

        /*
        ┌─ StargazingRules ───────────────────────────────
        │  share of stars found, less a little per plain star tapped
        ├─ example ───────────────────────────────────────
        │      12 found, 2 misses  →  (12 - 1) / 12 ≈ 0.92
        */
        public static float Score(int found, int misses) => Mathf.Clamp01((found - MissCost * misses) / TotalStars);
    }
}
