/*
╔═ BuildingSaveEntry.cs ════════════════════════════════════════════════════════════════
║  save · save file
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SaveSystem  →  JsonUtility, on load and save
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Save
{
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
