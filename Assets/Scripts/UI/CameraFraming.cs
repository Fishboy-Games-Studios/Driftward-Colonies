/*
╔═ CameraFraming.cs ════════════════════════════════════════════════════════════════════
║  ui · shell
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIShell  →  added when the shell builds
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ CameraFraming ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  lifts the camera's picture so the colony sits in the window
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyHeight   float   0.05, -1 bottom to 1 top
    ┃      Lift           float   0.07 above the window's middle
    ┃      Shell          UIShell
    ┃      LastCentre     float   -1 to 1, for checks
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UIShell   lives with the shell
    */
    public sealed class CameraFraming : MonoBehaviour
    {
        private const float CentreDivisor = 2f;
        private const float ClipSpaceScale = 2f;
        private const int ProjectionOffsetColumn = 2;

        public float ColonyHeight = 0.05f;

        public float Lift = 0.07f;

        public UIShell Shell;

        public float LastCentre { get; private set; }

        private Camera cam;
        private readonly Vector3[] corners = new Vector3[4];

        private void LateUpdate()
        {
            if (cam == null)
            {
                cam = Camera.main;
                if (cam == null)
                {
                    return;
                }
            }

            RectTransform window = Shell != null ? Shell.Window : null;
            Canvas canvas = window != null ? window.GetComponentInParent<Canvas>() : null;
            if (window == null || canvas == null)
            {
                return;
            }

            window.GetWorldCorners(corners);
            Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            float top = RectTransformUtility.WorldToScreenPoint(uiCam, corners[1]).y;
            float bottom = RectTransformUtility.WorldToScreenPoint(uiCam, corners[0]).y;
            float height = cam.pixelHeight > 0 ? cam.pixelHeight : Screen.height;
            float centre = ((top + bottom) / CentreDivisor) / Mathf.Max(1f, height) * ClipSpaceScale - 1f;
            LastCentre = centre;

            cam.ResetProjectionMatrix();
            Matrix4x4 projection = cam.projectionMatrix;
            // Shifts the picture up by (centre + Lift - ColonyHeight) in clip space.
            projection[1, ProjectionOffsetColumn] = -(Mathf.Clamp(centre + Lift, -1f, 1f) - ColonyHeight);
            cam.projectionMatrix = projection;
        }

        private void OnDisable()
        {
            if (cam != null)
            {
                cam.ResetProjectionMatrix();
            }
        }
    }
}
