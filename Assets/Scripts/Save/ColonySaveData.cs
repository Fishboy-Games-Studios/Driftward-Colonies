/*
╔═ ColonySaveData.cs ═══════════════════════════════════════════════════════════════════
║  save · save file
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      ColonySaveData      class
║      BuildingSaveEntry   class
║      UpgradeSaveEntry    class
║      PastColonySave      class
║      MissionSave         class
║      LeaderSave          class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SaveSystem  →  JsonUtility, on load and save
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.Save
{
    /*
    ┏━ ColonySaveData ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds what the save file stores, as JsonUtility text
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CurrentVersion            const int                 10, bump when the format changes
    ┃      version                   int                       1 upgrade level, 2 per building, 3 cozy roster, 4 Crystals, 5 drifting, 6 research, 7 daily, 8 tutorial, 9 upgrades, 10 story
    ┃      credits                   double
    ┃      upgradeLevel              int                       version 1 saves only
    ┃      buildings                 List<BuildingSaveEntry>   by building id, version 2+
    ┃      upgrades                  List<UpgradeSaveEntry>    by building id, version 9+
    ┃      isIntroSeen               bool                      version 10+, story read or skipped
    ┃      level                     int                       0 = first, missing in older saves
    ┃      projectsDone              int                       terraforming projects finished
    ┃      isProjectRunning          bool                      current project started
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
    ┃      isTutorialDone            bool                      version 8+, finished or skipped
    ┃      savedAtUtcTicks           long                      UTC DateTime ticks
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomyModel.ToSaveData   one per save
    */
    [Serializable]
    public class ColonySaveData
    {
        public const int CurrentVersion = 11;

        private const int FirstVersionWithNewKeys = 11;

        // Version 11 renamed these keys to follow the naming standards. A save from
        // before then still holds the old ones, so ReadJson renames them on the way in.
        private static readonly string[] KeysBeforeVersion11 = { "projectRunning", "tutorialDone", "introSeen", "buildingId", "upgradeId", "claimed" };
        private static readonly string[] KeysFromVersion11 = { "isProjectRunning", "isTutorialDone", "isIntroSeen", "buildingID", "upgradeID", "isClaimed" };

        public int version;
        public double credits;

        public int upgradeLevel;

        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        public List<UpgradeSaveEntry> upgrades = new List<UpgradeSaveEntry>();

        public int level;

        public int projectsDone;

        public bool isProjectRunning;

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

        public bool isTutorialDone;

        public bool isIntroSeen;

        public long savedAtUtcTicks;

        public DateTime SavedAtUtc => new DateTime(savedAtUtcTicks, DateTimeKind.Utc);

        /*
        ┌─ ColonySaveData ────────────────────────────────
        │  reads save text of any version, old key names included
        ├─ in ────────────────────────────────────────────
        │      json   string   the save file's text
        ├─ out ───────────────────────────────────────────
        │      ColonySaveData   version as the file wrote it
        ├─ example ───────────────────────────────────────
        │      {"version":10,"introSeen":true}  →  isIntroSeen true
        */
        public static ColonySaveData ReadJson(string json)
        {
            ColonySaveData data = JsonUtility.FromJson<ColonySaveData>(json);
            if (data == null || data.version >= FirstVersionWithNewKeys)
            {
                return data;
            }

            for (int i = 0; i < KeysBeforeVersion11.Length; i++)
            {
                json = json.Replace($"\"{KeysBeforeVersion11[i]}\":", $"\"{KeysFromVersion11[i]}\":");
            }

            return JsonUtility.FromJson<ColonySaveData>(json);
        }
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
    ┃      buildingID   string
    ┃      upgradeID    string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomyModel.ToSaveData   one per chosen upgrade
    */
    [Serializable]
    public class UpgradeSaveEntry
    {
        public string buildingID;
        public string upgradeID;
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
    ┃      id          string   MissionDefinition.id
    ┃      progress    double
    ┃      isClaimed   bool
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DailyRewards.WriteTo   one per mission
    */
    [Serializable]
    public class MissionSave
    {
        public string id;
        public double progress;
        public bool isClaimed;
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
