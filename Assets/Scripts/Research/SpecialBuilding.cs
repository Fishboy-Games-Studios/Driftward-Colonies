/*
╔═ SpecialBuilding.cs ══════════════════════════════════════════════════════════════════
║  data · research
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ResearchSettings  →  branch buildings in the Research Settings asset
║      ResearchLab       →  unlocked by finished branches
║      ResearchPanel     →  community building choice
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Economy;
using UnityEngine;

namespace Driftward.Research
{
    /*
    ┏━ SpecialBuilding ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes a building a finished branch unlocks, with its bonus
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id            string   "seed_vault"
    ┃      displayName   string
    ┃      description   string
    ┃      effects       List<ColonyEffect>
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ResearchSettings   serialized in the asset
    */
    [Serializable]
    public class SpecialBuilding
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public List<ColonyEffect> effects = new List<ColonyEffect>();

        public SpecialBuilding() { }

        public SpecialBuilding(string id, string displayName, string description, params ColonyEffect[] effects)
        {
            this.id = id;
            this.displayName = displayName;
            this.description = description;
            this.effects = new List<ColonyEffect>(effects ?? Array.Empty<ColonyEffect>());
        }
    }
}
