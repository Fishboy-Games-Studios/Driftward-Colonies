/*
╔═ UITab.cs ════════════════════════════════════════════════════════════════════════════
║  ui · shell
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIShell and the tab panels  →  bottom bar tabs
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.UI
{
    /*
    ┏━ UITab ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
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
