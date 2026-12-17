using System;
using System.Collections.Generic;

namespace Driftward.Save
{
    /*
    ┏━ ColonySaveData ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds what the save file stores, as JsonUtility text
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CurrentVersion            const int                 9, bump when the format changes
    ┃      version                   int                       1 upgrade level, 2 per building, 3 cozy roster, 4 Crystals, 5 drifting, 6 research, 7 daily, 8 tutorial, 9 upgrades
    ┃      credits                   double
    ┃      upgradeLevel              int                       version 1 saves only
    ┃      buildings                 List<BuildingSaveEntry>   by building id, version 2+
    ┃      upgrades                  List<UpgradeSaveEntry>    by building id, version 9+
    ┃      level                     int                       0 = first, missing in older saves
    ┃      projectsDone              int                       terraforming projects finished
    ┃      projectRunning            bool                      current project started
    ┃      projectProgress           double                    on the current project
    ┃      crystals                  int                       version 4+
    ┃      sunnySecondsLeft          double                    version 4+, 0 if none
    ┃      secondsPlayed             double                    version 5+, 0 when unknown
    ┃      planetIndex               int                       version 5+, 0 = first planet
    ┃      pastColonies              List<PastColonySave>      version 5+, oldest first
    ┃      council                   List<LeaderSave>          version 5+
    ┃      driftSeed                 int                       version 5+, 0 until set
    ┃      researchDone              List<string>              version 6+, item ids
    ┃      researchCurrent           string                    version 6+, "" if none
    ┃      researchProgress          double                    version 6+, study seconds
    ┃      communityBuilding         string                    version 6+, "" if none
    ┃      dailyLatestSeenUtcTicks   long                      version 7+
    ┃      dailyToday                int                       version 7+, -1 if none
    ┃      giftClaimedDay            int                       version 7+, -1 if never
    ┃      giftStreak                int                       version 7+
    ┃      missionDay                int                       version 7+, -1 if none
    ┃      missions                  List<MissionSave>         version 7+
    ┃      tutorialStep              int                       version 8+
    ┃      tutorialDone              bool                      version 8+, finished or skipped
    ┃      savedAtUtcTicks           long                      UTC DateTime ticks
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

        public int upgradeLevel;

        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        public List<UpgradeSaveEntry> upgrades = new List<UpgradeSaveEntry>();

        public int level;

        public int projectsDone;

        public bool projectRunning;

        public double projectProgress;

        public int crystals;

        public double sunnySecondsLeft;

        public double secondsPlayed;

        public int planetIndex;

        public List<PastColonySave> pastColonies = new List<PastColonySave>();

        public List<LeaderSave> council = new List<LeaderSave>();

        public int driftSeed;

        public List<string> researchDone = new List<string>();

        public string researchCurrent = "";

        public double researchProgress;

        public string communityBuilding = "";

        public long dailyLatestSeenUtcTicks;

        public int dailyToday = -1;

        public int giftClaimedDay = -1;

        public int giftStreak;

        public int missionDay = -1;

        public List<MissionSave> missions = new List<MissionSave>();

        public int tutorialStep;

        public bool tutorialDone;

        /// <summary>True once the first-launch story was read or skipped (version 10 and later).</summary>
        public bool introSeen;

        /// <summary>When the game was saved, in UTC, as DateTime ticks.</summary>
        public long savedAtUtcTicks;

        public DateTime SavedAtUtc => new DateTime(savedAtUtcTicks, DateTimeKind.Utc);
    }

    /*
    ┏━ BuildingSaveEntry ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one building's owned count in the save
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id      string   BuildingDefinition.id
    ┃      count   int
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomyModel.ToSaveData   one per building
    */
    [Serializable]
    public class BuildingSaveEntry
    {
        public string id;
        public int count;
    }

    /*
    ┏━ UpgradeSaveEntry ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  saves which upgrade a colony chose for a building
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      buildingId   string
    ┃      upgradeId    string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomyModel.ToSaveData   one per chosen upgrade
    */
    [Serializable]
    public class UpgradeSaveEntry
    {
        public string buildingId;
        public string upgradeId;
    }

    /*
    ┏━ PastColonySave ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  saves a colony left behind by drifting
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      planetIndex     int
    ┃      planetName      string
    ┃      levelReached    int
    ┃      projectsDone    int
    ┃      secondsPlayed   double
    ┃      researchDone    int   version 6+, 0 before
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftProgress.WriteTo   one per past colony
    */
    [Serializable]
    public class PastColonySave
    {
        public int planetIndex;
        public string planetName;
        public int levelReached;
        public int projectsDone;
        public double secondsPlayed;

        public int researchDone;
    }

    /*
    ┏━ MissionSave ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  saves one of today's missions
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id         string   MissionDefinition.id
    ┃      progress   double
    ┃      claimed    bool
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DailyRewards.WriteTo   one per mission
    */
    [Serializable]
    public class MissionSave
    {
        public string id;
        public double progress;
        public bool claimed;
    }

    /*
    ┏━ LeaderSave ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  saves one council leader
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id       string   LeaderArchetype.id
    ┃      rarity   int      Rarity, Common = 0
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftProgress.WriteTo   one per seat
    */
    [Serializable]
    public class LeaderSave
    {
        public string id;
        public int rarity;
    }
}
