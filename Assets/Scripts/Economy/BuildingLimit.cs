/*
╔═ BuildingLimit.cs ════════════════════════════════════════════════════════════════════
║  game logic · planets
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftSettings  →  ColonyEconomyModel.Planet
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Driftward.Economy
{
    /*
    ┏━ BuildingLimit ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  caps one building on a planet, growing with terraforming
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      buildingID   string
    ┃      count        int      5, before terraforming
    ┃      perProject   int      5 more a project
    ┃      spotName     string   "spots", e.g. "oasis spots"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PlanetRules.limits   serialized in Drift Settings
    */
    [Serializable]
    public class BuildingLimit
    {
        [FormerlySerializedAs("buildingId")]
        public string buildingID;

        [Tooltip("How many fit before any terraforming.")]
        [Min(0)] public int count = 5;

        [Tooltip("Extra room for each terraforming project finished.")]
        [Min(0)] public int perProject = 5;

        [Tooltip("What the player calls the room, for example \"oasis spots\".")]
        public string spotName = "spots";

        public BuildingLimit() { }

        public BuildingLimit(string buildingID, int count, int perProject, string spotName)
        {
            this.buildingID = buildingID;
            this.count = count;
            this.perProject = perProject;
            this.spotName = spotName;
        }
    }
}
