/*
╔═ ZoomLevel.cs ════════════════════════════════════════════════════════════════════════
║  game logic · zoom and galaxy map
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ZoomPanel, GalaxyMap  →  zoom steps
║      CameraZoomOut         →  opens the Planet view
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Zoom
{
    /*
    ┏━ ZoomLevel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names how far the player has pulled back
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Colony   overlay closed
    ┃      Planet
    ┃      Galaxy
    */
    public enum ZoomLevel
    {
        Colony = 0,
        Planet = 1,
        Galaxy = 2,
    }
}
