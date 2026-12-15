using System;

namespace Driftward.Save
{
    /// <summary>
    /// What gets written to the save file. [Serializable] lets Unity's
    /// JsonUtility turn it into text and back.
    /// </summary>
    [Serializable]
    public class ColonySaveData
    {
        /// <summary>Bump this when the save format changes, so old saves can be upgraded.</summary>
        public const int CurrentVersion = 1;

        public int version;
        public double credits;
        public int upgradeLevel;

        /// <summary>When the game was saved, in UTC, as DateTime ticks.</summary>
        public long savedAtUtcTicks;

        public DateTime SavedAtUtc => new DateTime(savedAtUtcTicks, DateTimeKind.Utc);
    }
}
