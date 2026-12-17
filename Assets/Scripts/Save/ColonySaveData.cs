/*
╔═ ColonySaveData.cs ═══════════════════════════════════════════════════════════════════
║  save · colony save
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SaveSystem  →  read and written as JSON
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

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
        public const int CurrentVersion = 1;

        public int version;
        public double credits;
        public int upgradeLevel;

        public long savedAtUtcTicks;

        public DateTime SavedAtUtc => new DateTime(savedAtUtcTicks, DateTimeKind.Utc);
    }
}
