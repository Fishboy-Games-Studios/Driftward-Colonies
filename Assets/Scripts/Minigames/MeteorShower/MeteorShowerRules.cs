/*
╔═ MeteorShowerRules.cs ════════════════════════════════════════════════════════════════
║  minigames · Meteor Shower
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Meteor Shower asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ MeteorShowerRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Meteor Shower timing and scoring, apart from the screen
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Meteors       const int     12 a round
    ┃      FallSeconds   const float   2.4 s top to ground
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetSpawnTime(int)  →  float, 0.3 + 0.6 × i, last lands by 9.3 s
    ┃      Score(int)         →  float, share caught
    */
    public static class MeteorShowerRules
    {
        public const int Meteors = 12;

        public const float FallSeconds = 2.4f;

        private const float FirstSpawnSeconds = 0.3f;
        private const float SecondsBetweenSpawns = 0.6f;

        public static float GetSpawnTime(int i) => FirstSpawnSeconds + i * SecondsBetweenSpawns;

        public static float Score(int caught) => Mathf.Clamp01(caught / (float)Meteors);
    }
}
