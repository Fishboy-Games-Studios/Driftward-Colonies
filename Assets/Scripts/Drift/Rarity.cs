/*
╔═ Rarity.cs ═══════════════════════════════════════════════════════════════════════════
║  game logic · council
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Leader, CouncilSettings  →  rarity of a drawn leader
║      DriftPanel               →  rarity colors and icons
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Drift
{
    /*
    ┏━ Rarity ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  ranks a leader; rarer means bigger bonus, smaller drawback
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Common
    ┃      Uncommon
    ┃      Rare
    ┃      Epic
    ┃      Legendary   no drawback
    */
    public enum Rarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4,
    }
}
