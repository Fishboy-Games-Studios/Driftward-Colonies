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
    ┃      projectsDone      int                       terraforming projects finished
    ┃      projectRunning    bool                      current project started
    ┃      projectProgress   double                    on the current project
    ┃      savedAtUtcTicks   long                      UTC DateTime ticks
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
        /// </summary>
        public const int CurrentVersion = 4;

        public int version;
        public double credits;

        public int upgradeLevel;

        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        public int level;

        public int projectsDone;

        public bool projectRunning;

        public double projectProgress;

        /// <summary>Crystals, the bonus currency from minigames (version 4 and later).</summary>
        public int crystals;

        /// <summary>Seconds left on a running Sunny Spell, 0 if none (version 4 and later).</summary>
        public double sunnySecondsLeft;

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
