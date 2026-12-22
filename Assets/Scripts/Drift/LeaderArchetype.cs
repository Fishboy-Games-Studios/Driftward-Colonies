/*
╔═ LeaderArchetype.cs ══════════════════════════════════════════════════════════════════
║  game logic · council
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftSettings  →  leaders in the Drift Settings asset
║      Leader         →  scaled by rarity
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Economy;

namespace Driftward.Drift
{
    /*
    ┏━ LeaderArchetype ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes a kind of leader at Common rarity
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id            string               "gardener"
    ┃      displayName   string               "Gardener"
    ┃      bonus         List<ColonyEffect>   at Common
    ┃      drawback      List<ColonyEffect>   at Common
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DriftSettings.leaders   serialized in the asset
    */
    [Serializable]
    public class LeaderArchetype
    {
        public string id;
        public string displayName;
        public List<ColonyEffect> bonus = new List<ColonyEffect>();
        public List<ColonyEffect> drawback = new List<ColonyEffect>();

        public LeaderArchetype() { }

        public LeaderArchetype(string id, string displayName, ColonyEffect[] bonus, ColonyEffect[] drawback)
        {
            this.id = id;
            this.displayName = displayName;
            this.bonus = new List<ColonyEffect>(bonus ?? Array.Empty<ColonyEffect>());
            this.drawback = new List<ColonyEffect>(drawback ?? Array.Empty<ColonyEffect>());
        }
    }
}
