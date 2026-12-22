/*
╔═ Leader.cs ═══════════════════════════════════════════════════════════════════════════
║  game logic · council
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftProgress  →  the council and its draw
║      DriftPanel     →  leader cards
║      ColonyEconomy  →  TryDrift, council effects
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;

namespace Driftward.Drift
{
    /*
    ┏━ Leader ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one drawn leader: kind, rarity and scaled effects
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Archetype   LeaderArchetype
    ┃      Rarity      Rarity
    ┃      Bonus       IReadOnlyList<ColonyEffect>   scaled by rarity
    ┃      Drawback    IReadOnlyList<ColonyEffect>   empty when Legendary
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      AddTo(ColonyModifiers)   →  void
    ┃      Describe()               →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CouncilDraw.Draw, DriftProgress.ReadFrom   lives on the council
    */
    public sealed class Leader
    {
        public Leader(LeaderArchetype archetype, Rarity rarity, CouncilSettings council)
        {
            Archetype = archetype ?? throw new ArgumentNullException(nameof(archetype));
            Rarity = rarity;
            double bonusScale = council.GetBonusScale(rarity);
            double drawbackScale = council.GetDrawbackScale(rarity);
            Bonus = archetype.bonus.Where(e => e != null).Select(e => e.GetScaled(bonusScale)).ToList();
            // Legendary leaders never have a drawback, whatever the table says.
            Drawback = rarity == Rarity.Legendary || drawbackScale <= 0
                ? new List<ColonyEffect>()
                : archetype.drawback.Where(e => e != null).Select(e => e.GetScaled(drawbackScale)).ToList();
        }

        public LeaderArchetype Archetype { get; }
        public Rarity Rarity { get; }
        public IReadOnlyList<ColonyEffect> Bonus { get; }
        public IReadOnlyList<ColonyEffect> Drawback { get; }

        public string ID => Archetype.id;
        public string Name => Rarity == Rarity.Common ? Archetype.displayName : $"{Rarity} {Archetype.displayName}";
        public bool HasDrawback => Drawback.Count > 0;

        public void AddTo(ColonyModifiers modifiers)
        {
            modifiers.Add(Bonus);
            modifiers.Add(Drawback);
        }

        /*
        ┌─ Leader ────────────────────────────────────────
        │  writes the leader as "name: bonus / drawback"
        ├─ example ───────────────────────────────────────
        │      Rare Gardener  →  "Rare Gardener: +40% Harvest / 5% pricier buildings"
        */
        public string Describe()
        {
            string plus = string.Join(", ", Bonus.Select(e => e.Describe()));
            string minus = HasDrawback ? string.Join(", ", Drawback.Select(e => e.Describe())) : "no drawback";
            return $"{Name}: {plus} / {minus}";
        }
    }
}
