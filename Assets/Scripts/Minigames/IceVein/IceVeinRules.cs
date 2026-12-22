/*
╔═ IceVeinRules.cs ═════════════════════════════════════════════════════════════════════
║  minigames · Ice Vein
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Ice Vein asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ IceVeinRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Ice Vein block taps and scoring
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Blocks   const int   8
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetHitsFor(int)  →  int
    ┃      GetTotalHits()   →  int
    ┃      Score(int)       →  float
    */
    public static class IceVeinRules
    {
        public const int Blocks = 8;

        private const int RhythmLength = 3;
        private const int HardBlockInRhythm = 2;
        private const int HardBlockHits = 3;
        private const int NormalBlockHits = 2;

        /*
        ┌─ IceVeinRules ──────────────────────────────────
        │  taps to crack a block, varying the rhythm
        ├─ example ───────────────────────────────────────
        │      block 0  →  2; block 2  →  3
        */
        public static int GetHitsFor(int i) => i % RhythmLength == HardBlockInRhythm ? HardBlockHits : NormalBlockHits;

        public static int GetTotalHits()
        {
            int total = 0;
            for (int i = 0; i < Blocks; i++)
            {
                total += GetHitsFor(i);
            }

            return total;
        }

        /*
        ┌─ IceVeinRules ──────────────────────────────────
        │  share of the vein freed; every tap counts
        ├─ example ───────────────────────────────────────
        │      9 of 18 taps  →  0.5
        */
        public static float Score(int hits) => Mathf.Clamp01(hits / (float)GetTotalHits());
    }
}
