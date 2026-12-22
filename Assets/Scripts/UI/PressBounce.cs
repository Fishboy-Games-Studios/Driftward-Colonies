/*
╔═ PressBounce.cs ══════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIKit.Button, UIShell tab buttons  →  every tappable button
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ PressBounce ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  squashes a button while pressed; shakes it when switched off
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour, IPointerDown/Up/ClickHandler
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      OnRefused   Action   tapped while switched off
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UIKit.Button, UIShell tab buttons   lives with the button
    */
    public sealed class PressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        private const float PressSeconds = 0.08f;
        private const float PressedScale = 0.93f;
        private const float ReleaseSeconds = 0.32f;

        public System.Action OnRefused;
        private Selectable selectable;

        private void Awake() => selectable = GetComponent<Selectable>();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable != null && !selectable.IsInteractable())
            {
                return;
            }

            Transform buttonTransform = transform;
            Tween.Run(buttonTransform, "scale", PressSeconds, k => buttonTransform.localScale = Vector3.one * Mathf.Lerp(buttonTransform.localScale.x, PressedScale, k), Ease.ApplyOutCubic);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (selectable != null && !selectable.IsInteractable())
            {
                return;
            }

            Transform buttonTransform = transform;
            float from = buttonTransform.localScale.x;
            Tween.Run(buttonTransform, "scale", ReleaseSeconds, k => buttonTransform.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, k), Ease.ApplyOutBack,
                () => buttonTransform.localScale = Vector3.one);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (selectable != null && !selectable.IsInteractable())
            {
                Juice.PlayShake((RectTransform)transform);
                OnRefused?.Invoke();
            }
        }
    }
}
