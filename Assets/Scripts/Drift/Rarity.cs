/*
╔═ Rarity.cs ═══════════════════════════════════════════════════════════════════════════
║  game logic · council
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DriftProgress, DriftPanel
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
