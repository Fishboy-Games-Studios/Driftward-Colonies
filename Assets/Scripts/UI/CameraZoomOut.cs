using Driftward.CameraControl;
using Driftward.Zoom;
using UnityEngine;

namespace Driftward.UI
{
    /// <summary>
    /// Links the top-down colony camera to the zoom views: pinching (or
    /// scrolling) out past the camera's furthest zoom opens the planet view,
    /// the next step out from the colony.
    /// </summary>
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

        /// <summary>Only the colony view hands over to the planet view; the zoomed-out views have their own buttons.</summary>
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
