/*
╔═ StopKind.cs ═════════════════════════════════════════════════════════════════════════
║  game logic · zoom and galaxy map
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      GalaxyMap, GalaxyStop  →  kind of each stop
║      ZoomPanel              →  stop styling
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Zoom
{
    /*
    ┏━ StopKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names where a planet sits relative to the current colony
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Past
    ┃      Current
    ┃      Ahead
    */
    public enum StopKind
    {
        Past,
        Current,
        Ahead,
    }
}
