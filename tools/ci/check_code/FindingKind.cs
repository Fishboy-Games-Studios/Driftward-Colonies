/*
╔═ FindingKind.cs ══════════════════════════════════════════════════════════════════════
║  tools · check_code
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      CodeCheck.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Tools.CheckCode
{
    /*
    ┏━ FindingKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  what a finding does to the run
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Failure   fails the run
    ┃      Flag      printed, never fails
    */
    public enum FindingKind
    {
        Failure,
        Flag,
    }
}
