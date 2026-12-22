/*
╔═ MissionDefinition.cs ════════════════════════════════════════════════════════════════
║  data · daily rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DailySettings  →  mission pool in the Daily Settings asset
║      DailyRewards   →  draws today's missions
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using UnityEngine;

namespace Driftward.Daily
{
    /*
    ┏━ MissionDefinition ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one mission that can come up, like "Buy 10 buildings"
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id         string
    ┃      text       string   "Buy {0} buildings", {0} = target
    ┃      kind       MissionKind
    ┃      target     double   1, min 1
    ┃      crystals   int      5, min 1
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Describe()   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DailySettings.missionPool   serialized in the asset
    */
    [Serializable]
    public class MissionDefinition
    {
        public string id;

        [Tooltip("Shown to the player. {0} is replaced by the target, for example \"Buy {0} buildings\".")]
        public string text;

        public MissionKind kind;

        [Min(1)] public double target = 1;

        [Min(1)] public int crystals = 5;

        public MissionDefinition() { }

        public MissionDefinition(string id, string text, MissionKind kind, double target, int crystals)
        {
            this.id = id;
            this.text = text;
            this.kind = kind;
            this.target = target;
            this.crystals = crystals;
        }

        public string Describe() => string.Format(text, Driftward.UI.ColonyHUD.FormatNumber(target));
    }
}
