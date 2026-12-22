/*
╔═ UITab.cs ════════════════════════════════════════════════════════════════════════════
║  ui · shell
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame scene  →  the first panel to ask
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.UI
{
    /*
    ┏━ UiTab ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the five tabs of the bottom bar
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Colony     0
    ┃      Research   1
    ┃      Drift      2
    ┃      Daily      3
    ┃      Settings   4
    */
    public enum UITab
    {
        Colony = 0,
        Research = 1,
        Drift = 2,
        Daily = 3,
        Settings = 4,
    }
}
