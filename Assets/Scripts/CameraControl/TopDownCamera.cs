/*
╔═ TopDownCamera.cs ════════════════════════════════════════════════════════════════════
║  camera · colony view
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      "CameraRig" object  →  FullGame and TopDownViewTest scenes
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Driftward.CameraControl
{
    /*
    ┏━ TopDownCamera ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  angles the camera down at the colony; drag pans, pinch zooms
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      targetCamera          Camera
    ┃      pitch                 float          55°, 30 to 90
    ┃      yaw                   float          45°, diamond grid
    ┃      distance              float          40, clipping only
    ┃      zoom                  float          10
    ┃      minZoom, maxZoom      float          5, 18
    ┃      mouseWheelZoomSpeed   float          0.01
    ┃      panLimit              Vector2        15 m each way, X and Z
    ┃      PushedPastFurthest    event Action   zooming out at max zoom
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PushesPastFurthest(float, float, float)   →  bool
    ┃      ClampZoom(float, float, float)            →  float
    ┃      ClampPan(Vector3, Vector3, Vector2)       →  Vector3
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      "CameraRig" object on the ground   lives for the scene
    */
    [DisallowMultipleComponent]
    public class TopDownCamera : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;

        [Header("Angle")]
        [Tooltip("How far the camera tilts down. 90 looks straight down.")]
        [Range(30f, 90f)] [SerializeField] private float pitch = 55f;
        [Tooltip("Turns the view around the colony. 45 gives a diamond-shaped grid.")]
        [SerializeField] private float yaw = 45f;
        [Tooltip("How far the camera sits from the point it looks at. Only matters for clipping.")]
        [SerializeField] private float distance = 40f;

        [Header("Zoom (orthographic size)")]
        [SerializeField] private float zoom = 10f;
        [SerializeField] private float minZoom = 5f;
        [SerializeField] private float maxZoom = 18f;
        [SerializeField] private float mouseWheelZoomSpeed = 0.01f;

        [Header("Limits")]
        [Tooltip("The rig can't be dragged further than this from where it started (in metres, X and Z).")]
        [SerializeField] private Vector2 panLimit = new Vector2(15f, 15f);

        private static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);

        private Vector3 startPosition;
        private bool dragging;
        private Vector3 dragWorldPoint;
        private float lastPinchDistance;
        private bool pinchOnColony;
        private bool wasPinching;

        public float Zoom => zoom;

        public float MaxZoom => maxZoom;

        public event Action PushedPastFurthest;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponentInChildren<Camera>();
            }

            startPosition = transform.position;
            ApplyView();
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable() => EnhancedTouchSupport.Disable();

        private void OnValidate()
        {
            maxZoom = Mathf.Max(minZoom, maxZoom);
            zoom = Mathf.Clamp(zoom, minZoom, maxZoom);
            // A switched-off rig leaves the camera alone, so a scene can keep
            // the rig ready without it taking over the camera.
            if (targetCamera != null && isActiveAndEnabled)
            {
                ApplyView();
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                return;
            }

            if (Touch.activeTouches.Count > 0)
            {
                HandleTouch();
            }
            else
            {
                HandleMouse();
            }

            ApplyView();
        }

        private void HandleTouch()
        {
            var touches = Touch.activeTouches;

            if (touches.Count >= 2)
            {
                // Pinch to zoom: fingers apart = zoom in.
                dragging = false;
                if (!wasPinching)
                {
                    // A pinch on a list, popup or minigame isn't for the camera.
                    wasPinching = true;
                    pinchOnColony = !IsOverUI(touches[0].touchId) && !IsOverUI(touches[1].touchId);
                }

                if (!pinchOnColony)
                {
                    return;
                }

                float pinch = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (lastPinchDistance > 0f && pinch > 0f)
                {
                    SetZoom(zoom * (lastPinchDistance / pinch));
                }

                lastPinchDistance = pinch;
                return;
            }

            lastPinchDistance = 0f;
            wasPinching = false;
            var touch = touches[0];
            bool began = touch.phase == UnityEngine.InputSystem.TouchPhase.Began;
            DragWithPointer(touch.screenPosition, began, IsOverUI(touch.touchId));
        }

        private void HandleMouse()
        {
            lastPinchDistance = 0f;
            wasPinching = false;
            var mouse = Mouse.current;
            if (mouse == null)
            {
                dragging = false;
                return;
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !IsOverUI(-1))
            {
                SetZoom(zoom - scroll * mouseWheelZoomSpeed * zoom);
            }

            if (!mouse.leftButton.isPressed)
            {
                dragging = false;
                return;
            }

            DragWithPointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, IsOverUI(-1));
        }

        private void DragWithPointer(Vector2 screenPosition, bool justPressed, bool overUI)
        {
            if (justPressed)
            {
                // Don't move the camera when the press starts on a button.
                dragging = !overUI && TryGetGroundPoint(screenPosition, out dragWorldPoint);
                return;
            }

            if (!dragging || !TryGetGroundPoint(screenPosition, out Vector3 current))
            {
                return;
            }

            // Keep the ground point that was under the finger under the finger.
            Vector3 moved = transform.position + (dragWorldPoint - current);
            transform.position = ClampPan(moved, startPosition, panLimit);
            ApplyView();
        }

        private bool TryGetGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            Ray ray = targetCamera.ScreenPointToRay(screenPosition);
            if (Ground.Raycast(ray, out float enter))
            {
                point = ray.GetPoint(enter);
                return true;
            }

            point = default;
            return false;
        }

        private static bool IsOverUI(int pointerId)
        {
            var eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId);
        }

        private void ApplyView()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            targetCamera.orthographic = true;
            targetCamera.orthographicSize = zoom;
            targetCamera.transform.SetPositionAndRotation(
                transform.position - rotation * Vector3.forward * distance,
                rotation);
        }

        private void SetZoom(float wanted)
        {
            if (PushesPastFurthest(zoom, wanted, maxZoom))
            {
                PushedPastFurthest?.Invoke();
            }

            zoom = ClampZoom(wanted, minZoom, maxZoom);
        }

        /*
        ┌─ TopDownCamera ─────────────────────────────────
        │  true when asking to zoom out while already at max
        ├─ example ───────────────────────────────────────
        │      18, wanted 19, max 18  →  true
        */
        public static bool PushesPastFurthest(float current, float wanted, float max)
        {
            return current >= max - 0.001f && wanted > max + 0.001f;
        }

        public static float ClampZoom(float value, float min, float max)
        {
            return Mathf.Clamp(value, min, Mathf.Max(min, max));
        }

        /*
        ┌─ TopDownCamera ─────────────────────────────────
        │  keeps the rig inside the box around its start, on the ground
        ├─ example ───────────────────────────────────────
        │      (20, 3, 0), origin 0, limit (15, 15)  →  (15, 0, 0)
        */
        public static Vector3 ClampPan(Vector3 position, Vector3 origin, Vector2 limit)
        {
            return new Vector3(
                Mathf.Clamp(position.x, origin.x - limit.x, origin.x + limit.x),
                origin.y,
                Mathf.Clamp(position.z, origin.z - limit.y, origin.z + limit.y));
        }
    }
}
