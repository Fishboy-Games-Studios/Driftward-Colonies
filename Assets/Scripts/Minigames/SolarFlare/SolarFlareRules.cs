/*
╔═ SolarFlareRules.cs ══════════════════════════════════════════════════════════════════
║  minigames · Solar Flare
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Solar Flare asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ SolarFlareRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Solar Flare swing timing and scoring
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Tries           const int     3
    ┃      ZoneHalfWidth   const float   0.18 on a -1 to 1 track
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetSwingSeconds(int)             →  float
    ┃      GetMarkerPosition(float, float)  →  float
    ┃      ScoreTap(float, float, float)    →  float
    ┃      Score(float)                     →  float
    */
    public static class SolarFlareRules
    {
        public const int Tries = 3;

        public const float ZoneHalfWidth = 0.18f;

        private const float FirstSwingSeconds = 1.8f;
        private const float SwingSpeedUpPerTry = 0.3f;
        private const float PiPerSwing = 2f;
        private const float EdgeScoreDrop = 0.5f;

        /*
        ┌─ SolarFlareRules ───────────────────────────────
        │  seconds for one full swing, quicker each try
        ├─ example ───────────────────────────────────────
        │      try 0  →  1.8; try 2  →  1.2
        */
        public static float GetSwingSeconds(int tryIndex) => FirstSwingSeconds - SwingSpeedUpPerTry * Mathf.Clamp(tryIndex, 0, Tries - 1);

        /*
        ┌─ SolarFlareRules ───────────────────────────────
        │  the marker's place on the track, -1 left to 1 right
        ├─ example ───────────────────────────────────────
        │      0 s  →  0; a quarter swing  →  1
        */
        public static float GetMarkerPosition(float seconds, float swingSeconds) =>
            Mathf.Sin(seconds * PiPerSwing * Mathf.PI / swingSeconds);

        /*
        ┌─ SolarFlareRules ───────────────────────────────
        │  scores one tap: 1 at the zone's middle, 0.5 at its edges
        ├─ example ───────────────────────────────────────
        │      marker 0, zone 0  →  1; marker 0.5, zone 0  →  0
        */
        public static float ScoreTap(float marker, float zoneCenter, float zoneHalfWidth = ZoneHalfWidth)
        {
            float off = Mathf.Abs(marker - zoneCenter);
            return off > zoneHalfWidth ? 0f : 1f - EdgeScoreDrop * off / zoneHalfWidth;
        }

        /*
        ┌─ SolarFlareRules ───────────────────────────────
        │  averages tap scores over all tries, untried as 0
        ├─ example ───────────────────────────────────────
        │      taps 1 and 0.5 of 3  →  0.5
        */
        public static float Score(float totalTapScore) => Mathf.Clamp01(totalTapScore / Tries);
    }
}
