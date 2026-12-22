/*
╔═ LeaderSave.cs ═══════════════════════════════════════════════════════════════════════
║  save · save file
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      SaveSystem  →  JsonUtility, on load and save
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Save
{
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
