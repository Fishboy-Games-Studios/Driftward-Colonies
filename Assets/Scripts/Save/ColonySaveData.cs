using System;
using System.Collections.Generic;

namespace Driftward.Save
{
    /*
    ┏━ ColonySaveData ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds what the save file stores, as JsonUtility text
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CurrentVersion    const int   1, bump when the format changes
    ┃      version           int
    ┃      credits           double
    ┃      upgradeLevel      int
    ┃      savedAtUtcTicks   long        UTC DateTime ticks
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomyModel.ToSaveData   one per save
    */
    [Serializable]
    public class ColonySaveData
    {
        /// <summary>
        /// Bump this when the save format changes, so old saves can be upgraded.
        /// 1: credits and one upgrade level. 2: credits and a count per building.
        /// 3: the cozy roster (buildings renamed, e.g. solar_panel became sun_catcher).
        /// </summary>
        public const int CurrentVersion = 3;

        public int version;
        public double credits;

        /// <summary>Only in version 1 saves. Kept so they can be upgraded.</summary>
        public int upgradeLevel;

        /// <summary>How many of each building, by building id (version 2 and later).</summary>
        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        /// <summary>The colony's level (0 = the first). Missing in older saves, which start at 0 and catch up on load.</summary>
        public int level;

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
