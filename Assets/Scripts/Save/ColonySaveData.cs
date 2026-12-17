/*
╔═ ColonySaveData.cs ═══════════════════════════════════════════════════════════════════
║  save · colony save
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      ColonySaveData      class
║      BuildingSaveEntry   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SaveSystem  →  read and written as JSON
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;

namespace Driftward.Save
{
    /*
    ┏━ ColonySaveData ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds what the save file stores, as JsonUtility text
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CurrentVersion    const int                 3, bump when the format changes
    ┃      version           int                       1 one upgrade level, 2 per building, 3 cozy roster
    ┃      credits           double
    ┃      upgradeLevel      int                       version 1 saves only
    ┃      buildings         List<BuildingSaveEntry>   by building id, version 2+
    ┃      level             int                       0 = first, missing in older saves
    ┃      savedAtUtcTicks   long                      UTC DateTime ticks
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomyModel.ToSaveData   one per save
    */
    [Serializable]
    public class ColonySaveData
    {
        public const int CurrentVersion = 3;

        public int version;
        public double credits;

        public int upgradeLevel;

        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        public int level;

        /// <summary>How many terraforming projects are finished.</summary>
        public int projectsDone;

        /// <summary>True when the current project has been started.</summary>
        public bool projectRunning;

        /// <summary>Progress on the current project.</summary>
        public double projectProgress;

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
}
