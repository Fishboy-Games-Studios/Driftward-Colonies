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
        /// 5: drifting: the planet number, time on this planet, past colonies,
        ///    the council and the draw seed. Older saves are colony 1 on the
        ///    first planet with no council; their time so far is unknown, so it starts at 0.
        /// 6: the Research Lab: items studied, the one in progress, the community
        ///    building, and research done by past colonies. Older saves have none.
        /// 7: the daily login gift, its streak, today's missions and the clock
        ///    guard. Older saves start with no gift claimed and no missions.
        /// 8: the tutorial step and whether it's done. Older saves count it as done,
        ///    because those players already know the game.
        /// 9: building upgrades chosen in this colony. Older saves have none chosen.
        /// 10: whether the first-launch story was seen. Older saves count it as seen,
        ///     because those players already know the game.
        /// </summary>
        public const int CurrentVersion = 10;

        public int version;
        public double credits;

        /// <summary>Only in version 1 saves. Kept so they can be upgraded.</summary>
        public int upgradeLevel;

        /// <summary>How many of each building, by building id (version 2 and later).</summary>
        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        /// <summary>The upgrade chosen for each building that has one, by id (version 9 and later).</summary>
        public List<UpgradeSaveEntry> upgrades = new List<UpgradeSaveEntry>();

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

        /// <summary>Seconds this colony has existed (version 5 and later).</summary>
        public double secondsPlayed;

        /// <summary>Which planet in the set order this colony is on, 0 for the first (version 5 and later).</summary>
        public int planetIndex;

        /// <summary>Every colony left behind by drifting, oldest first (version 5 and later).</summary>
        public List<PastColonySave> pastColonies = new List<PastColonySave>();

        /// <summary>The leaders on this colony's council (version 5 and later).</summary>
        public List<LeaderSave> council = new List<LeaderSave>();

        /// <summary>Seeds the council draw so reopening it shows the same leaders. 0 until set (version 5 and later).</summary>
        public int driftSeed;

        /// <summary>Ids of research items this colony has studied (version 6 and later).</summary>
        public List<string> researchDone = new List<string>();

        /// <summary>The research item being studied, "" if none (version 6 and later).</summary>
        public string researchCurrent = "";

        /// <summary>Seconds of study done on researchCurrent (version 6 and later).</summary>
        public double researchProgress;

        /// <summary>The community building chosen in this colony, "" if none (version 6 and later).</summary>
        public string communityBuilding = "";

        /// <summary>The latest UTC time the daily clock has seen, as ticks (version 7 and later).</summary>
        public long dailyLatestSeenUtcTicks;

        /// <summary>The daily clock's current day number, -1 if none (version 7 and later).</summary>
        public int dailyToday = -1;

        /// <summary>The day the login gift was last claimed, -1 if never (version 7 and later).</summary>
        public int giftClaimedDay = -1;

        /// <summary>Days in a row the gift was claimed (version 7 and later).</summary>
        public int giftStreak;

        /// <summary>The day today's missions were drawn for, -1 if none (version 7 and later).</summary>
        public int missionDay = -1;

        /// <summary>Today's missions (version 7 and later).</summary>
        public List<MissionSave> missions = new List<MissionSave>();

        /// <summary>The tutorial step the player is on (version 8 and later).</summary>
        public int tutorialStep;

        /// <summary>True once the tutorial is finished or skipped (version 8 and later).</summary>
        public bool tutorialDone;

        /// <summary>True once the first-launch story was read or skipped (version 10 and later).</summary>
        public bool introSeen;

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

    /// <summary>Which of a building's two upgrades this colony chose.</summary>
    [Serializable]
    public class UpgradeSaveEntry
    {
        public string buildingId;
        public string upgradeId;
    }

    /// <summary>A colony left behind by drifting: where it was and how far it got.</summary>
    [Serializable]
    public class PastColonySave
    {
        public int planetIndex;
        public string planetName;
        public int levelReached;
        public int projectsDone;
        public double secondsPlayed;

        /// <summary>Research items it finished (version 6 and later; 0 before).</summary>
        public int researchDone;
    }

    /// <summary>One of today's missions: which one, how far along, and whether it was claimed.</summary>
    [Serializable]
    public class MissionSave
    {
        public string id;
        public double progress;
        public bool claimed;
    }

    /// <summary>A council leader: which one and how rare.</summary>
    [Serializable]
    public class LeaderSave
    {
        public string id;
        public int rarity;
    }
}
