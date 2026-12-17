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
    ┃      CurrentVersion     const int                 4, bump when the format changes
    ┃      version            int                       1 one upgrade level, 2 per building, 3 cozy roster, 4 Crystals
    ┃      credits            double
    ┃      upgradeLevel       int                       version 1 saves only
    ┃      buildings          List<BuildingSaveEntry>   by building id, version 2+
    ┃      level              int                       0 = first, missing in older saves
    ┃      projectsDone       int                       terraforming projects finished
    ┃      projectRunning     bool                      current project started
    ┃      projectProgress    double                    on the current project
    ┃      crystals           int                       version 4+
    ┃      sunnySecondsLeft   double                    version 4+, 0 if none
    ┃      savedAtUtcTicks    long                      UTC DateTime ticks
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
        /// </summary>
        public const int CurrentVersion = 5;

        public int version;
        public double credits;

        public int upgradeLevel;

        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();

        public int level;

        public int projectsDone;

        public bool projectRunning;

        public double projectProgress;

        public int crystals;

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

    /// <summary>A colony left behind by drifting: where it was and how far it got.</summary>
    [Serializable]
    public class PastColonySave
    {
        public int planetIndex;
        public string planetName;
        public int levelReached;
        public int projectsDone;
        public double secondsPlayed;
    }

    /// <summary>A council leader: which one and how rare.</summary>
    [Serializable]
    public class LeaderSave
    {
        public string id;
        public int rarity;
    }
}
