/*
╔═ PipeLeakRules.cs ════════════════════════════════════════════════════════════════════
║  minigames · Pipe Leak
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Pipe Leak asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ PipeLeakRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Pipe Leak timing, draining and scoring
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Leaks            const int     10 a round
    ┃      DrainPerSecond   const float   0.06 of the tank per open leak
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetSpringTime(int)                 →  float, 0.5 + 1.25 × i, last at 11.75 s
    ┃      GetDrainedTank(float, int, float)  →  float
    ┃      Score(float)                       →  float, water left
    */
    public static class PipeLeakRules
    {
        public const int Leaks = 10;

        public const float DrainPerSecond = 0.06f;

        private const float FirstSpringSeconds = 0.5f;
        private const float SecondsBetweenSprings = 1.25f;

        public static float GetSpringTime(int i) => FirstSpringSeconds + i * SecondsBetweenSprings;

        /*
        ┌─ PipeLeakRules ─────────────────────────────────
        │  the tank after some seconds with leaks open, never below 0
        ├─ example ───────────────────────────────────────
        │      tank 1, 2 leaks, 1 s  →  0.88
        */
        public static float GetDrainedTank(float tank, int openLeaks, float seconds) =>
            Mathf.Max(0f, tank - openLeaks * DrainPerSecond * seconds);

        public static float Score(float tank) => Mathf.Clamp01(tank);
    }
}
