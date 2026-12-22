/*
╔═ CameraZoomOut.cs ════════════════════════════════════════════════════════════════════
║  ui · zoom
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame scene  →  CameraZoomOut object
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.CameraControl;
using Driftward.Zoom;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ CameraZoomOut ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  opens the planet view when pinching out past max zoom
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      topDownCamera   TopDownCamera
    ┃      zoomPanel       ZoomPanel
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ShouldOpenPlanet(ZoomLevel)   →  bool, Colony only
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class CameraZoomOut : MonoBehaviour
    {
        [SerializeField] private TopDownCamera topDownCamera;
        [SerializeField] private ZoomPanel zoomPanel;

        private void OnEnable()
        {
            if (topDownCamera != null)
            {
                topDownCamera.PushedPastFurthest += OnPushedPastFurthest;
            }
        }

        private void OnDisable()
        {
            if (topDownCamera != null)
            {
                topDownCamera.PushedPastFurthest -= OnPushedPastFurthest;
            }
        }

        public static bool ShouldOpenPlanet(ZoomLevel level) => level == ZoomLevel.Colony;

        private void OnPushedPastFurthest()
        {
            if (zoomPanel != null && ShouldOpenPlanet(zoomPanel.Level))
            {
                zoomPanel.Show(ZoomLevel.Planet);
            }
        }
    }
}
