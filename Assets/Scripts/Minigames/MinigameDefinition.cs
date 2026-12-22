/*
╔═ MinigameDefinition.cs ═══════════════════════════════════════════════════════════════
║  minigames · data
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner.minigames  →  Assets/Data/Minigames/
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameDefinition ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one minigame's tunable settings as an asset
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ScriptableObject
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id                string   log key, never change once released
    ┃      displayName       string
    ┃      howToPlay         string   one line
    ┃      durationSeconds   float    15, 10 to 20
    ┃      minReward         int      2 Crystals, min 1
    ┃      maxReward         int      8 Crystals, min 1
    ┃      prefab            MinigameBase
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FindProblem()  →  string, null when fine
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Assets > Create > Driftward > Minigame   under Assets/Data/Minigames/
    */
    [CreateAssetMenu(menuName = "Driftward/Minigame", fileName = "Minigame")]
    public sealed class MinigameDefinition : ScriptableObject
    {
        private const float ShortestDurationSeconds = 10f;
        private const float LongestDurationSeconds = 20f;

        [Tooltip("Never shown. Used in logs and later analytics, so don't change it once released.")]
        public string id;

        public string displayName;

        [Tooltip("One line telling the player what to do.")]
        public string howToPlay;

        [Tooltip("Longest the round can last, in seconds.")]
        [Range(10f, 20f)] public float durationSeconds = 15f;

        [Tooltip("Crystals for the worst possible round. Every round pays at least this.")]
        [Min(1)] public int minReward = 2;

        [Tooltip("Crystals for a perfect round.")]
        [Min(1)] public int maxReward = 8;

        [Tooltip("The minigame itself: a prefab with a MinigameBase component on it.")]
        public MinigameBase prefab;

        /*
        ┌─ MinigameDefinition ────────────────────────────
        │  describes what's wrong with the numbers, or null
        ├─ example ───────────────────────────────────────
        │      no id  →  "has no id"; all fine  →  null
        */
        public string FindProblem()
        {
            if (string.IsNullOrEmpty(id))
            {
                return "has no id";
            }

            if (durationSeconds < ShortestDurationSeconds || durationSeconds > LongestDurationSeconds)
            {
                return $"lasts {durationSeconds}s; minigames last 10 to 20 seconds";
            }

            if (minReward < 1 || minReward > maxReward)
            {
                return $"pays {minReward} to {maxReward} Crystals; the minimum must be at least 1 and not above the maximum";
            }

            return prefab == null ? "has no prefab" : null;
        }
    }
}
