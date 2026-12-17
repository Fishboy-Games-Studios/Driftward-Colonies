/*
╔═ UiKit.cs ════════════════════════════════════════════════════════════════════════════
║  ui · helpers
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner, CrystalBoostBar
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ UiKit ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds simple panels, text and buttons from code, no prefabs
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Ink, Paper            Color   cozy HUD colors
    ┃      Green, Crystal, Sun   Color
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Fill(Transform, string, float)                        →  RectTransform
    ┃      Box(Transform, string, Vector2, Vector2)              →  RectTransform
    ┃      Panel(RectTransform, Color, bool)                     →  Image
    ┃      Text(RectTransform, string, float, Color, …)          →  TextMeshProUGUI
    ┃      Button(RectTransform, string, float, Color, Action)   →  Button
    ┃      SetLabel(Button, string)                              →  void
    */
    public static class UiKit
    {
        public static readonly Color Ink = new Color(0.12f, 0.12f, 0.12f);
        public static readonly Color Paper = new Color(1f, 1f, 1f, 0.94f);
        public static readonly Color Green = new Color(0.18f, 0.62f, 0.35f);
        public static readonly Color Crystal = new Color(0.45f, 0.35f, 0.85f);
        public static readonly Color Sun = new Color(1f, 0.75f, 0.2f);

        public static RectTransform Fill(Transform parent, string name, float margin = 0)
        {
            var rt = NewRect(parent, name);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
            return rt;
        }

        public static RectTransform Box(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var rt = NewRect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        public static Image Panel(RectTransform rt, Color color, bool catchTaps = true)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = catchTaps;
            return image;
        }

        public static TextMeshProUGUI Text(RectTransform rt, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        public static Button Button(RectTransform rt, string label, float fontSize, Color color, Action onClick)
        {
            Image image = Panel(rt, color);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            if (label != null)
            {
                Text(Fill(rt, "Label", 6), label, fontSize, Color.white).fontStyle = FontStyles.Bold;
            }

            return button;
        }

        public static void SetLabel(Button button, string label)
        {
            var text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (text != null && text.text != label)
            {
                text.text = label;
            }
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent != null ? parent.gameObject.layer : 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }
    }
}
