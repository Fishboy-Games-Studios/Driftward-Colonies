/*
╔═ PullUpSheet.cs ══════════════════════════════════════════════════════════════════════
║  ui · colony tab
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      PullUpSheet     MonoBehaviour
║      SheetListDrag   MonoBehaviour
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UiShell  →  the building list's sheet
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ PullUpSheet ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  rests low over the colony and pulls up to the full list
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      HandleHeight   const float   34
    ┃      FlickSpeed     const float   700 canvas units a second
    ┃      IsUp           bool          false at start
    ┃      Height         float         canvas units
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Init(ScrollRect, LayoutElement)           →  void
    ┃      Set(bool, bool)                           →  void
    ┃      RestHeight(float)                         →  float
    ┃      FullHeight(float)                         →  float
    ┃      SettlesUp(float, float, float, float)     →  bool
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UiShell   lives with the Colony tab
    */
    public sealed class PullUpSheet : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public const float HandleHeight = 34f;
        public const float FlickSpeed = 700f;

        private RectTransform rt;
        private RectTransform area;
        private ScrollRect list;
        private LayoutElement room;
        private float areaHeight = -1f;
        private bool dragging;
        private int pointer;
        private float grabbedAt;
        private float grabbedHeight;
        private float lastY;
        private float lastTime;
        private float speed;

        public bool IsUp { get; private set; }

        public float Height => rt.sizeDelta.y;

        /*
        ┌─ PullUpSheet ───────────────────────────────────
        │  links the sheet to its list and the gap kept under it
        ├─ in ────────────────────────────────────────────
        │      scroll   ScrollRect      scrolls only while up
        │      gap      LayoutElement   sized to the resting sheet
        */
        public void Init(ScrollRect scroll, LayoutElement gap)
        {
            rt = (RectTransform)transform;
            area = (RectTransform)rt.parent;
            list = scroll;
            room = gap;
            list.gameObject.AddComponent<SheetListDrag>().Init(this, list);
            Fit();
            Set(false, false);
        }

        public static float RestHeight(float area) => Mathf.Clamp(area * 0.34f, 470f, 620f);

        /*
        ┌─ PullUpSheet ───────────────────────────────────
        │  leaves the goal and a strip of colony showing on top
        ├─ example ───────────────────────────────────────
        │      1516  →  1106
        */
        public static float FullHeight(float area) => Mathf.Max(RestHeight(area), area - 410f);

        /*
        ┌─ PullUpSheet ───────────────────────────────────
        │  follows a flick, else goes to the nearer end
        ├─ in ────────────────────────────────────────────
        │      height       float   where it was let go
        │      rest, full   float
        │      speed        float   units a second, up is positive
        ├─ example ───────────────────────────────────────
        │      600, 500, 1100, 900  →  true
        */
        public static bool SettlesUp(float height, float rest, float full, float speed)
        {
            if (Mathf.Abs(speed) >= FlickSpeed)
            {
                return speed > 0f;
            }

            return height > (rest + full) / 2f;
        }

        public void Toggle() => Set(!IsUp, true);

        public void Set(bool up, bool animate)
        {
            IsUp = up;
            list.vertical = up;
            list.StopMovement();
            float from = Height;
            float to = up ? FullHeight(areaHeight) : RestHeight(areaHeight);
            Tween.Kill(this, "slide");
            if (!animate || !isActiveAndEnabled)
            {
                SetHeight(to);
                return;
            }

            Tween.Run(this, "slide", 0.26f, k => SetHeight(Mathf.Lerp(from, to, k)), Ease.OutCubic);
        }

        private void SetHeight(float height) => rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);

        private void Update()
        {
            // A rotated tablet, a resized browser window or a safe area changes the room.
            if (!Mathf.Approximately(area.rect.height, areaHeight))
            {
                Fit();
                dragging = false;
                Set(IsUp, false);
            }
        }

        private void Fit()
        {
            areaHeight = area.rect.height;
            room.minHeight = room.preferredHeight = RestHeight(areaHeight);
        }

        private void OnDisable()
        {
            // Leaving the tab halfway through a drag or slide finishes it.
            dragging = false;
            if (list != null)
            {
                Set(IsUp, false);
            }
        }

        // ─── dragging ────────────────────────────────────────────────────

        public void OnBeginDrag(PointerEventData e)
        {
            if (dragging || !PointerY(e, out float y))
            {
                return;
            }

            Tween.Kill(this, "slide");
            dragging = true;
            pointer = e.pointerId;
            grabbedAt = lastY = y;
            grabbedHeight = Height;
            lastTime = Time.unscaledTime;
            speed = 0f;
            list.vertical = false;
            list.StopMovement();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || e.pointerId != pointer || !PointerY(e, out float y))
            {
                return;
            }

            SetHeight(Mathf.Clamp(grabbedHeight + y - grabbedAt, RestHeight(areaHeight), FullHeight(areaHeight)));
            float dt = Time.unscaledTime - lastTime;
            if (dt > 0f)
            {
                speed = Mathf.Lerp(speed, (y - lastY) / dt, 0.5f);
                lastY = y;
                lastTime = Time.unscaledTime;
            }
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging || e.pointerId != pointer)
            {
                return;
            }

            dragging = false;
            // A finger that stopped before letting go isn't flicking.
            float let = Time.unscaledTime - lastTime > 0.1f ? 0f : speed;
            Set(SettlesUp(Height, RestHeight(areaHeight), FullHeight(areaHeight), let), true);
        }

        private bool PointerY(PointerEventData e, out float y)
        {
            bool hit = RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local);
            y = local.y;
            return hit;
        }
    }

    /*
    ┏━ SheetListDrag ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  hands drags on the list to the sheet when they should move it
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      sheet    PullUpSheet
    ┃      list     ScrollRect
    ┃      moving   bool          this drag moves the sheet
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Init(PullUpSheet, ScrollRect)   →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      PullUpSheet.Init   sits beside the list's ScrollRect
    */
    public sealed class SheetListDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        private PullUpSheet sheet;
        private ScrollRect list;
        private bool moving;

        public void Init(PullUpSheet owner, ScrollRect scroll)
        {
            sheet = owner;
            list = scroll;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            // Resting, any drag pulls the sheet. Up, only pulling down from the top of the list does.
            bool atTop = list.content.anchoredPosition.y <= 1f;
            moving = !sheet.IsUp || (atTop && e.position.y < e.pressPosition.y);
            if (moving)
            {
                sheet.OnBeginDrag(e);
            }
        }

        public void OnDrag(PointerEventData e)
        {
            if (moving)
            {
                sheet.OnDrag(e);
            }
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (moving)
            {
                moving = false;
                sheet.OnEndDrag(e);
            }
        }

        public void OnScroll(PointerEventData e)
        {
            if (!sheet.IsUp && e.scrollDelta.y < 0f)
            {
                sheet.Set(true, true);
            }
        }
    }
}
