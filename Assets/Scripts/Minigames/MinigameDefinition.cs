using UnityEngine;

namespace Driftward.Minigames
{
    /// <summary>
    /// One minigame's settings, saved as an asset under Assets/Data/Minigames/
    /// so the numbers can be tuned in the Inspector.
    /// Make a new one with Assets > Create > Driftward > Minigame.
    /// </summary>
    [CreateAssetMenu(menuName = "Driftward/Minigame", fileName = "Minigame")]
    public sealed class MinigameDefinition : ScriptableObject
    {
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

        /// <summary>Problems with the numbers, or null if they're fine. Checked by the tests.</summary>
        public string Problem()
        {
            if (string.IsNullOrEmpty(id))
            {
                return "has no id";
            }

            if (durationSeconds < 10f || durationSeconds > 20f)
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
