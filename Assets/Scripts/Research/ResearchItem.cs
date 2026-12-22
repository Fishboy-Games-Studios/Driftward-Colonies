/*
╔═ ResearchItem.cs ═════════════════════════════════════════════════════════════════════
║  data · research
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ResearchSettings  →  items in the Research Settings asset
║      ResearchLab       →  studied one at a time
║      ResearchPanel     →  item cards
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.Research
{
    /*
    ┏━ ResearchItem ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one research item: time, cost and effects
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id             string
    ┃      displayName    string
    ┃      description    string
    ┃      branch         ResearchBranch
    ┃      studyMinutes   float    5, min 0.1
    ┃      cost           double   credits to start, min 0
    ┃      effects        List<ColonyEffect>
    ┃      unlock         string   optional feature id, "galaxy_map"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ResearchSettings.items   serialized, studied in list order
    */
    [Serializable]
    public class ResearchItem
    {
        private const double SecondsPerMinute = 60.0;

        public string id;
        public string displayName;
        [TextArea] public string description;
        public ResearchBranch branch;

        [Tooltip("Minutes of study at normal speed.")]
        [Min(0.1f)] public float studyMinutes = 5;

        [Tooltip("Credits paid to start studying it.")]
        [Min(0)] public double cost;

        public List<ColonyEffect> effects = new List<ColonyEffect>();

        [Tooltip("Optional feature this unlocks, for other systems to check (for example galaxy_map).")]
        public string unlock = "";

        public ResearchItem() { }

        public ResearchItem(string id, string displayName, ResearchBranch branch, float studyMinutes, double cost, string description,
            ColonyEffect[] effects, string unlock = "")
        {
            this.id = id;
            this.displayName = displayName;
            this.branch = branch;
            this.studyMinutes = studyMinutes;
            this.cost = cost;
            this.description = description;
            this.effects = new List<ColonyEffect>(effects ?? Array.Empty<ColonyEffect>());
            this.unlock = unlock ?? "";
        }

        public double StudySeconds => Math.Max(1, studyMinutes * SecondsPerMinute);
    }
}
