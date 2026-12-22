/*
╔═ UIKit.cs ════════════════════════════════════════════════════════════════════════════
║  ui · helpers
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      UIShell, every panel, Juice  →  builds all UI from code
║      MinigameRunner, MinigameLook, the minigames  →  minigame screens
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ UIKit ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds simple panels, text and buttons from code, no prefabs
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Ink, Paper            Color   Theme.Cream, Theme.Card
    ┃      Green, Crystal, Sun   Color   Theme.Mint, Theme.Sky, Theme.Sun
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Anchored(Transform, string, Vector2, Vector2, …)       →  RectTransform
    ┃      Label(RectTransform, string, float, Color, …)          →  TextMeshProUGUI
    ┃      Pinned(Transform, string, Vector2, Vector2, Vector2)   →  RectTransform
    ┃      Child(Transform, string, float, float, float)          →  RectTransform
    ┃      TrySetText(TMP_Text, string)                           →  bool
    ┃      IconImage(RectTransform, Icon, bool, Color?)           →  Image
    */
    public static class UIKit
    {
        private const float CenterAnchor = 0.5f;

        private const float ShadowRed = 0.01f;
        private const float ShadowGreen = 0.07f;
        private const float ShadowBlue = 0.09f;
        private const float CardShadowAlpha = 0.55f;
        private const float ButtonShadowAlpha = 0.6f;
        private const int ShadowDrop = 6;

        private const float IconTileFillAlpha = 0.2f;
        private const float IconTileBorderAlpha = 0.45f;

        private const int CapsuleRadiusDivisor = 2;
        private const float VisibleAlphaThreshold = 0.05f;
        private const int ButtonLabelMargin = 10;
        private const float AccentBorderAlpha = 0.8f;

        private const float LumaRed = 0.299f;
        private const float LumaGreen = 0.587f;
        private const float LumaBlue = 0.114f;
        private const float LightFillLuma = 0.55f;

        private const float BarTrackAlpha = 0.75f;
        private const float ScrollSensitivity = 40f;
        private const float ScrollDeceleration = 0.12f;
        private const int ScrollBottomMargins = 2;
        private const int UILayer = 5;

        // The older names, kept so the minigames read the same. They follow the theme now.
        public static readonly Color Ink = Theme.Cream;
        public static readonly Color Paper = Theme.Card;
        public static readonly Color Green = Theme.Mint;
        public static readonly Color Crystal = Theme.Sky;
        public static readonly Color Sun = Theme.Sun;

        // ─── rects ───────────────────────────────────────────────────────

        public static RectTransform Fill(Transform parent, string name, float margin = 0)
        {
            RectTransform child = NewRect(parent, name);
            child.anchorMin = Vector2.zero;
            child.anchorMax = Vector2.one;
            child.offsetMin = new Vector2(margin, margin);
            child.offsetMax = new Vector2(-margin, -margin);
            return child;
        }

        public static RectTransform Box(Transform parent, string name, Vector2 size, Vector2 position)
        {
            RectTransform child = NewRect(parent, name);
            child.anchorMin = child.anchorMax = new Vector2(CenterAnchor, CenterAnchor);
            child.sizeDelta = size;
            child.anchoredPosition = position;
            return child;
        }

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  adds a child at anchors, inset by each edge's offset
        */
        public static RectTransform Anchored(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            RectTransform child = NewRect(parent, name);
            child.anchorMin = anchorMin;
            child.anchorMax = anchorMax;
            child.offsetMin = new Vector2(left, bottom);
            child.offsetMax = new Vector2(-right, -top);
            return child;
        }

        public static RectTransform Pinned(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset)
        {
            RectTransform child = NewRect(parent, name);
            child.anchorMin = child.anchorMax = anchor;
            child.pivot = anchor;
            child.sizeDelta = size;
            child.anchoredPosition = offset;
            return child;
        }

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  adds a layout child; a size of -1 is left unset
        ├─ example ───────────────────────────────────────
        │      "Header", 84  →  child 84 tall, width from layout
        */
        public static RectTransform Child(Transform parent, string name, float preferredHeight = -1, float preferredWidth = -1, float flexibleWidth = -1)
        {
            RectTransform child = NewRect(parent, name);
            if (preferredHeight >= 0 || preferredWidth >= 0 || flexibleWidth >= 0)
            {
                LayoutElement le = child.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = preferredHeight;
                le.minHeight = preferredHeight;
                le.preferredWidth = preferredWidth;
                le.flexibleWidth = flexibleWidth;
                if (preferredWidth >= 0)
                {
                    le.minWidth = preferredWidth;
                }
            }

            return child;
        }

        // ─── surfaces ────────────────────────────────────────────────────

        public static Image Panel(RectTransform rect, Color color, bool catchTaps = true)
        {
            Image image = GetOrAdd<Image>(rect.gameObject);
            image.color = color;
            image.raycastTarget = catchTaps;
            return image;
        }

        public static Image Rounded(RectTransform rect, Color color, float radius = Theme.Radius, bool catchTaps = false)
        {
            Image image = Panel(rect, color, catchTaps);
            image.sprite = UISprites.Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UISprites.GetRadiusMultiplier(radius);
            return image;
        }

        // check:allow one-thing lip only adds a drop shadow to the same card
        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  adds a rounded, bordered card; the lip lifts it off the background
        */
        public static Image Card(RectTransform rect, Color? color = null, float radius = Theme.Radius, Color? border = null, bool lip = true)
        {
            Image image = Rounded(rect, color ?? Theme.Card, radius);
            if (lip)
            {
                Shadow shadow = rect.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(ShadowRed, ShadowGreen, ShadowBlue, CardShadowAlpha);
                shadow.effectDistance = new Vector2(0, -ShadowDrop);
            }

            Color line = border ?? Theme.Line;
            if (line.a > 0)
            {
                Border(rect, line, radius);
            }

            return image;
        }

        public static Image Border(RectTransform rect, Color color, float radius = Theme.Radius)
        {
            RectTransform borderRect = Fill(rect, "Border");
            borderRect.SetAsFirstSibling();
            Image image = borderRect.gameObject.AddComponent<Image>();
            image.sprite = UISprites.Outline;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UISprites.GetRadiusMultiplier(radius);
            image.color = color;
            image.raycastTarget = false;
            borderRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return image;
        }

        public static Image Dot(RectTransform rect, Color color)
        {
            Image image = Panel(rect, color, false);
            image.sprite = UISprites.Circle;
            image.preserveAspect = true;
            return image;
        }

        public static Image IconImage(RectTransform rect, Icon icon, bool mono = false, Color? tint = null)
        {
            Image image = Panel(rect, tint ?? Color.white, false);
            image.sprite = Icons.Get(icon, mono);
            image.preserveAspect = true;
            return image;
        }

        public static Image IconTile(RectTransform rect, Icon icon, Color tint, float radius = 26f, float inset = 16f)
        {
            Rounded(rect, Theme.WithAlpha(tint, IconTileFillAlpha), radius);
            Border(rect, Theme.WithAlpha(tint, IconTileBorderAlpha), radius);
            RectTransform i = Fill(rect, "Icon", inset);
            return IconImage(i, icon);
        }

        // ─── text ────────────────────────────────────────────────────────

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  adds theme-font text that shrinks to fit, never below MinSize
        */
        public static TextMeshProUGUI Text(RectTransform rect, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center) =>
            Label(rect, text, size, color, align, heading: size >= Theme.Heading);

        // check:allow one-thing the bools pick style values for one label
        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  adds a label; fit shrinks it, else the layout sets its height
        */
        public static TextMeshProUGUI Label(RectTransform rect, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool heading = false, bool fit = true, bool wrap = true)
        {
            TextMeshProUGUI label = GetOrAdd<TextMeshProUGUI>(rect.gameObject);
            label.font = heading ? Theme.HeadingFont : Theme.BodyFont;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.richText = true;
            label.margin = Vector4.zero;
            if (fit)
            {
                label.enableAutoSizing = true;
                label.fontSizeMax = size;
                label.fontSizeMin = Mathf.Min(size, Theme.MinSize);
                label.overflowMode = TextOverflowModes.Ellipsis;
            }
            else
            {
                label.enableAutoSizing = false;
                label.overflowMode = TextOverflowModes.Overflow;
            }

            return label;
        }

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  sets text only when it changed, so TMP doesn't rebuild
        ├─ example ───────────────────────────────────────
        │      same text as shown  →  false
        */
        public static bool TrySetText(TMP_Text label, string text)
        {
            if (label == null || label.text == text)
            {
                return false;
            }

            label.text = text;
            return true;
        }

        // ─── buttons ─────────────────────────────────────────────────────

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  adds a rounded button with press bounce, muted while switched off
        */
        public static Button Button(RectTransform rect, string label, float fontSize, Color color, Action onClick)
        {
            float radius = Mathf.Min(Theme.Radius, rect.rect.height > 0 ? rect.rect.height / CapsuleRadiusDivisor : Theme.Radius);
            Image image = Rounded(rect, color, radius, catchTaps: true);
            if (color.a > VisibleAlphaThreshold)
            {
                Shadow lip = rect.gameObject.AddComponent<Shadow>();
                lip.effectColor = new Color(ShadowRed, ShadowGreen, ShadowBlue, ButtonShadowAlpha);
                lip.effectDistance = new Vector2(0, -ShadowDrop);
            }

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            if (label != null)
            {
                Label(Fill(rect, "Label", ButtonLabelMargin), label, fontSize > 0 ? fontSize : Theme.Heading, OnColor(color),
                    TextAlignmentOptions.Center, heading: true);
            }

            if (color.a > VisibleAlphaThreshold)
            {
                rect.gameObject.AddComponent<ButtonLook>().Fill = color;
                rect.gameObject.AddComponent<PressBounce>();
            }

            return button;
        }

        public static Button Primary(RectTransform rect, string label, Action onClick, float fontSize = Theme.Heading, Color? color = null) =>
            Button(rect, label, fontSize, color ?? Theme.Coral, onClick);

        public static Button Secondary(RectTransform rect, string label, Action onClick, float fontSize = Theme.Body, Color? accent = null)
        {
            Button button = Button(rect, label, fontSize, Theme.CardRaised, onClick);
            Border(rect, accent.HasValue ? WithAlphaOf(accent.Value, AccentBorderAlpha) : Theme.Line,
                Mathf.Min(Theme.Radius, rect.rect.height > 0 ? rect.rect.height / CapsuleRadiusDivisor : Theme.Radius));
            if (accent.HasValue)
            {
                Transform labelTransform = rect.Find("Label");
                if (labelTransform != null)
                {
                    labelTransform.GetComponent<TextMeshProUGUI>().color = accent.Value;
                }
            }

            return button;
        }

        private static Color WithAlphaOf(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  picks dark or cream text to read on this fill
        */
        public static Color OnColor(Color fill)
        {
            if (fill.a < VisibleAlphaThreshold)
            {
                return Theme.Cream;
            }

            float lum = LumaRed * fill.r + LumaGreen * fill.g + LumaBlue * fill.b;
            return lum > LightFillLuma ? Theme.NightDeep : Theme.Cream;
        }

        public static void SetLabel(Button button, string label)
        {
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (text != null && text.text != label)
            {
                text.text = label;
            }
        }

        // ─── bars and lists ──────────────────────────────────────────────

        public static ProgressBar Bar(RectTransform rect, Color fill, Color? track = null, float radius = 12f)
        {
            Rounded(rect, track ?? Theme.WithAlpha(Theme.NightDeep, BarTrackAlpha), radius);
            RectTransform fillRect = Fill(rect, "Fill", 0);
            fillRect.anchorMax = new Vector2(0, 1);
            Image fi = Rounded(fillRect, fill, radius);
            ProgressBar bar = rect.gameObject.AddComponent<ProgressBar>();
            bar.FillRect = fillRect;
            bar.FillImage = fi;
            return bar;
        }

        // check:allow one-thing fitHeight only adds a size fitter to the column
        public static VerticalLayoutGroup Column(RectTransform rect, float spacing = Theme.Gap, RectOffset padding = null, bool fitHeight = true)
        {
            VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            if (fitHeight)
            {
                ContentSizeFitter fit = rect.gameObject.AddComponent<ContentSizeFitter>();
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            return layout;
        }

        public static HorizontalLayoutGroup Row(RectTransform rect, float spacing = Theme.Gap, RectOffset padding = null,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            HorizontalLayoutGroup layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childAlignment = align;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  fills a rect with a vertical scroll list; returns its content
        */
        public static RectTransform Scroll(RectTransform rect, RectOffset padding = null, float spacing = Theme.Gap)
        {
            ScrollRect scroll = rect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = ScrollSensitivity;
            scroll.decelerationRate = ScrollDeceleration;
            RectTransform viewport = Fill(rect, "Viewport");
            viewport.gameObject.AddComponent<RectMask2D>();
            Image catcher = Panel(viewport, new Color(0, 0, 0, 0));
            catcher.raycastTarget = true;
            RectTransform content = NewRect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(CenterAnchor, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            Column(content, spacing, padding ?? new RectOffset((int)Theme.Margin, (int)Theme.Margin, (int)Theme.Gap, (int)Theme.Margin * ScrollBottomMargins));
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /*
        ┌─ UIKit ─────────────────────────────────────────
        │  gets a component or adds it; ?? misses Unity's fake null
        */
        public static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = parent != null ? parent.gameObject.layer : UILayer;
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
