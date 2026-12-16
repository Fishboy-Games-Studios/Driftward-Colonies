using System;
using System.Collections.Generic;

namespace Driftward.Save
{
    /// <summary>
    /// What gets written to the save file. [Serializable] lets Unity's
    /// JsonUtility turn it into text and back.
    /// </summary>
    [Serializable]
    public class ColonySaveData
    {
        /// <summary>
        /// Bump this when the save format changes, so old saves can be upgraded.
        /// 1: credits and one upgrade level. 2: credits and a count per building.
        /// 3: the cozy roster (buildings renamed, e.g. solar_panel became sun_catcher).
        /// 4: Crystals and the Sunny Spell boost. Older saves start with none.
        /// </summary>
        public const int CurrentVersion = 4;

        public int version;
        public double credits;

        /// <summary>Only in version 1 saves. Kept so they can be upgraded.</summary>
        public int upgradeLevel;

        /// <summary>How many of each building, by building id (version 2 and later).</summary>
        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        /// <summary>The colony's level (0 = the first). Missing in older saves, which start at 0 and catch up on load.</summary>
        public int level;

        /// <summary>How many terraforming projects are finished.</summary>
        public int projectsDone;

        /// <summary>True when the current project has been started.</summary>
        public bool projectRunning;

        /// <summary>Progress on the current project.</summary>
        public double projectProgress;

        /// <summary>Crystals, the bonus currency from minigames (version 4 and later).</summary>
        public int crystals;

        /// <summary>Seconds left on a running Sunny Spell, 0 if none (version 4 and later).</summary>
        public double sunnySecondsLeft;

        /// <summary>When the game was saved, in UTC, as DateTime ticks.</summary>
        public long savedAtUtcTicks;

        public DateTime SavedAtUtc => new DateTime(savedAtUtcTicks, DateTimeKind.Utc);
    }

    [Serializable]
    public class BuildingSaveEntry
    {
        public string id;
        public int count;
    }
}
