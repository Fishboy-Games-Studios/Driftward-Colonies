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
using UnityEngine.Serialization;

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
            child.anchorMin = child.anchorMax = new Vector2(0.5f, 0.5f);
            child.sizeDelta = size;
            child.anchoredPosition = position;
            return child;
        }

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  adds a child by anchors and offsets; right and top count inward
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
            image.sprite = UiSprites.Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UiSprites.GetRadiusMultiplier(radius);
            return image;
        }

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  adds a rounded card with a border and lip, lifted off the background
        */
        public static Image Card(RectTransform rect, Color? color = null, float radius = Theme.Radius, Color? border = null, bool lip = true)
        {
            Image image = Rounded(rect, color ?? Theme.Card, radius);
            if (lip)
            {
                Shadow shadow = rect.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.01f, 0.07f, 0.09f, 0.55f);
                shadow.effectDistance = new Vector2(0, -6);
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
            image.sprite = UiSprites.Outline;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UiSprites.GetRadiusMultiplier(radius);
            image.color = color;
            image.raycastTarget = false;
            borderRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return image;
        }

        public static Image Dot(RectTransform rect, Color color)
        {
            Image image = Panel(rect, color, false);
            image.sprite = UiSprites.Circle;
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
            Rounded(rect, Theme.WithAlpha(tint, 0.2f), radius);
            Border(rect, Theme.WithAlpha(tint, 0.45f), radius);
            RectTransform i = Fill(rect, "Icon", inset);
            return IconImage(i, icon);
        }

        // ─── text ────────────────────────────────────────────────────────

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  adds theme-font text that shrinks to fit, never below MinSize
        */
        public static TextMeshProUGUI Text(RectTransform rect, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center) =>
            Label(rect, text, size, color, align, heading: size >= Theme.Heading);

        /*
        ┌─ UiKit ─────────────────────────────────────────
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
        ┌─ UiKit ─────────────────────────────────────────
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
        ┌─ UiKit ─────────────────────────────────────────
        │  adds a rounded button that bounces and mutes when switched off
        */
        public static Button Button(RectTransform rect, string label, float fontSize, Color color, Action onClick)
        {
            float radius = Mathf.Min(Theme.Radius, rect.rect.height > 0 ? rect.rect.height / 2 : Theme.Radius);
            Image image = Rounded(rect, color, radius, catchTaps: true);
            if (color.a > 0.05f)
            {
                Shadow lip = rect.gameObject.AddComponent<Shadow>();
                lip.effectColor = new Color(0.01f, 0.07f, 0.09f, 0.6f);
                lip.effectDistance = new Vector2(0, -6);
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
                Label(Fill(rect, "Label", 10), label, fontSize > 0 ? fontSize : Theme.Heading, OnColor(color),
                    TextAlignmentOptions.Center, heading: true);
            }

            if (color.a > 0.05f)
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
            Border(rect, accent.HasValue ? WithAlphaOf(accent.Value, 0.8f) : Theme.Line,
                Mathf.Min(Theme.Radius, rect.rect.height > 0 ? rect.rect.height / 2 : Theme.Radius));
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
        ┌─ UiKit ─────────────────────────────────────────
        │  picks dark or cream text to read on this fill
        */
        public static Color OnColor(Color fill)
        {
            if (fill.a < 0.05f)
            {
                return Theme.Cream;
            }

            float lum = 0.299f * fill.r + 0.587f * fill.g + 0.114f * fill.b;
            return lum > 0.55f ? Theme.NightDeep : Theme.Cream;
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
            Rounded(rect, track ?? Theme.WithAlpha(Theme.NightDeep, 0.75f), radius);
            RectTransform fillRect = Fill(rect, "Fill", 0);
            fillRect.anchorMax = new Vector2(0, 1);
            Image fi = Rounded(fillRect, fill, radius);
            ProgressBar bar = rect.gameObject.AddComponent<ProgressBar>();
            bar.FillRect = fillRect;
            bar.FillImage = fi;
            return bar;
        }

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
        ┌─ UiKit ─────────────────────────────────────────
        │  fills a rect with a vertical scroll list; returns its content
        */
        public static RectTransform Scroll(RectTransform rect, RectOffset padding = null, float spacing = Theme.Gap)
        {
            ScrollRect scroll = rect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            scroll.decelerationRate = 0.12f;
            RectTransform viewport = Fill(rect, "Viewport");
            viewport.gameObject.AddComponent<RectMask2D>();
            Image catcher = Panel(viewport, new Color(0, 0, 0, 0));
            catcher.raycastTarget = true;
            RectTransform content = NewRect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            Column(content, spacing, padding ?? new RectOffset((int)Theme.Margin, (int)Theme.Margin, (int)Theme.Gap, (int)Theme.Margin * 2));
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /*
        ┌─ UiKit ─────────────────────────────────────────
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
            gameObject.layer = parent != null ? parent.gameObject.layer : 5;
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }

    /*
    ┏━ ProgressBar ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  eases a rounded bar toward its value
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FillRect    RectTransform
    ┃      FillImage   Image
    ┃      Value       float   0..1, eased
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SetValueInstantly(float)  →  void, no easing
    ┃      SetColor(Color)           →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UiKit.Bar   lives with the bar
    */
    public sealed class ProgressBar : MonoBehaviour
    {
        public RectTransform FillRect;
        public Image FillImage;
        private float shown = -1f;
        private float target;

        public float Value
        {
            get => target;
            set
            {
                target = Mathf.Clamp01(value);
                if (shown < 0f || !Application.isPlaying)
                {
                    Show(target);
                }
            }
        }

        public void SetValueInstantly(float value)
        {
            target = Mathf.Clamp01(value);
            Show(target);
        }

        public void SetColor(Color color)
        {
            if (FillImage != null && FillImage.color != color)
            {
                FillImage.color = color;
            }
        }

        private void Update()
        {
            if (Mathf.Abs(shown - target) > 0.0005f)
            {
                // Big drops (a reset) jump; growth glides.
                Show(target < shown - 0.25f ? target : Mathf.Lerp(shown, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime)));
            }
        }

        private void Show(float fraction)
        {
            shown = fraction;
            if (FillRect != null)
            {
                FillRect.anchorMax = new Vector2(fraction, 1);
                FillImage.enabled = fraction > 0.001f;
            }
        }
    }

    /*
    ┏━ ButtonLook ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  keeps a button's colors in step with whether it's tappable
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Fill              Color   while tappable
    ┃      ShouldDriveFill   bool    true, false when a minigame colors it
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SetFill(Color)   →  void
    ┃      Refresh()        →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UiKit.Button   lives with the button
    */
    public sealed class ButtonLook : MonoBehaviour
    {
        public Color Fill;

        [FormerlySerializedAs("DriveFill")]
        public bool ShouldDriveFill = true;
        private Button button;
        private Image image;
        private TMP_Text[] labels;
        private Image[] icons;
        private Color[] labelColors;
        private Color[] iconColors;
        private int state = -1;

        private void Awake()
        {
            button = GetComponent<Button>();
            image = GetComponent<Image>();
        }

        public void SetFill(Color color)
        {
            if (Fill != color)
            {
                Fill = color;
                state = -1;
            }
        }

        /*
        ┌─ ButtonLook ────────────────────────────────────
        │  picks up labels and icons added after the button was built
        */
        public void Refresh()
        {
            if (labels != null && state == 0)
            {
                // Put the remembered colors back before looking again.
                for (int i = 0; i < labels.Length; i++)
                {
                    if (labels[i] != null)
                    {
                        labels[i].color = labelColors[i];
                    }
                }

                for (int i = 0; i < icons.Length; i++)
                {
                    if (icons[i] != null)
                    {
                        icons[i].color = iconColors[i];
                    }
                }
            }

            labels = null;
            icons = null;
            state = -1;
        }

        private void LateUpdate()
        {
            bool on = button != null && button.IsInteractable();
            int now = on ? 1 : 0;
            if (now == state || image == null)
            {
                return;
            }

            state = now;
            if (labels == null)
            {
                // Remember each label's and icon's own color, to put back when tappable again.
                labels = GetComponentsInChildren<TMP_Text>(true);
                labelColors = new Color[labels.Length];
                for (int i = 0; i < labels.Length; i++)
                {
                    labelColors[i] = labels[i].color;
                }

                icons = GetIcons();
                iconColors = new Color[icons.Length];
                for (int i = 0; i < icons.Length; i++)
                {
                    iconColors[i] = icons[i].color;
                }
            }

            if (ShouldDriveFill)
            {
                image.color = on ? Fill : Theme.Disabled;
            }
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null)
                {
                    labels[i].color = on ? labelColors[i] : Theme.WithAlpha(Theme.FaintText, Mathf.Min(1f, labelColors[i].a));
                }
            }

            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null)
                {
                    icons[i].color = on ? iconColors[i] : Theme.WithAlpha(iconColors[i], iconColors[i].a * 0.4f);
                }
            }
        }

        private Image[] GetIcons()
        {
            System.Collections.Generic.List<Image> list = new System.Collections.Generic.List<Image>();
            foreach (Image i in GetComponentsInChildren<Image>(true))
            {
                if (i != image && i.name == "Icon")
                {
                    list.Add(i);
                }
            }

            return list.ToArray();
        }
    }
}
