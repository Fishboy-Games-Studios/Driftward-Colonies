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
        // The older names, kept so the minigames read the same. They follow the theme now.
        public static readonly Color Ink = Theme.Cream;
        public static readonly Color Paper = Theme.Card;
        public static readonly Color Green = Theme.Mint;
        public static readonly Color Crystal = Theme.Sky;
        public static readonly Color Sun = Theme.Sun;

        // ─── rects ───────────────────────────────────────────────────────

        public static RectTransform Fill(Transform parent, string name, float margin = 0)
        {
            RectTransform rt = NewRect(parent, name);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
            return rt;
        }

        public static RectTransform Box(Transform parent, string name, Vector2 size, Vector2 position)
        {
            RectTransform rt = NewRect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  adds a child by anchors and offsets; right and top count inward
        */
        public static RectTransform Anchored(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            RectTransform rt = NewRect(parent, name);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Pinned(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset)
        {
            RectTransform rt = NewRect(parent, name);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
            return rt;
        }

        public static RectTransform Child(Transform parent, string name, float preferredHeight = -1, float preferredWidth = -1, float flexibleWidth = -1)
        {
            RectTransform rt = NewRect(parent, name);
            if (preferredHeight >= 0 || preferredWidth >= 0 || flexibleWidth >= 0)
            {
                LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = preferredHeight;
                le.minHeight = preferredHeight;
                le.preferredWidth = preferredWidth;
                le.flexibleWidth = flexibleWidth;
                if (preferredWidth >= 0)
                {
                    le.minWidth = preferredWidth;
                }
            }

            return rt;
        }

        // ─── surfaces ────────────────────────────────────────────────────

        public static Image Panel(RectTransform rt, Color color, bool catchTaps = true)
        {
            Image image = GetOrAdd<Image>(rt.gameObject);
            image.color = color;
            image.raycastTarget = catchTaps;
            return image;
        }

        public static Image Rounded(RectTransform rt, Color color, float radius = Theme.Radius, bool catchTaps = false)
        {
            Image image = Panel(rt, color, catchTaps);
            image.sprite = UiSprites.Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UiSprites.RadiusMultiplier(radius);
            return image;
        }

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  adds a rounded card with a border and lip, lifted off the background
        */
        public static Image Card(RectTransform rt, Color? color = null, float radius = Theme.Radius, Color? border = null, bool lip = true)
        {
            Image image = Rounded(rt, color ?? Theme.Card, radius);
            if (lip)
            {
                Shadow shadow = rt.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.01f, 0.07f, 0.09f, 0.55f);
                shadow.effectDistance = new Vector2(0, -6);
            }

            Color line = border ?? Theme.Line;
            if (line.a > 0)
            {
                Border(rt, line, radius);
            }

            return image;
        }

        public static Image Border(RectTransform rt, Color color, float radius = Theme.Radius)
        {
            RectTransform b = Fill(rt, "Border");
            b.SetAsFirstSibling();
            Image image = b.gameObject.AddComponent<Image>();
            image.sprite = UiSprites.Outline;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UiSprites.RadiusMultiplier(radius);
            image.color = color;
            image.raycastTarget = false;
            b.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return image;
        }

        public static Image Dot(RectTransform rt, Color color)
        {
            Image image = Panel(rt, color, false);
            image.sprite = UiSprites.Circle;
            image.preserveAspect = true;
            return image;
        }

        public static Image IconImage(RectTransform rt, Icon icon, bool mono = false, Color? tint = null)
        {
            Image image = Panel(rt, tint ?? Color.white, false);
            image.sprite = Icons.Get(icon, mono);
            image.preserveAspect = true;
            return image;
        }

        public static Image IconTile(RectTransform rt, Icon icon, Color tint, float radius = 26f, float inset = 16f)
        {
            Rounded(rt, Theme.WithAlpha(tint, 0.2f), radius);
            Border(rt, Theme.WithAlpha(tint, 0.45f), radius);
            RectTransform i = Fill(rt, "Icon", inset);
            return IconImage(i, icon);
        }

        // ─── text ────────────────────────────────────────────────────────

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  adds theme-font text that shrinks to fit, never below MinSize
        */
        public static TextMeshProUGUI Text(RectTransform rt, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center) =>
            Label(rt, text, size, color, align, heading: size >= Theme.Heading);

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  adds a label; fit shrinks it, else the layout sets its height
        */
        public static TextMeshProUGUI Label(RectTransform rt, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool heading = false, bool fit = true, bool wrap = true)
        {
            TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(rt.gameObject);
            tmp.font = heading ? Theme.HeadingFont : Theme.BodyFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.richText = true;
            tmp.margin = Vector4.zero;
            if (fit)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMax = size;
                tmp.fontSizeMin = Mathf.Min(size, Theme.MinSize);
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }
            else
            {
                tmp.enableAutoSizing = false;
                tmp.overflowMode = TextOverflowModes.Overflow;
            }

            return tmp;
        }

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  sets text only when it changed, so TMP doesn't rebuild
        ├─ example ───────────────────────────────────────
        │      same text as shown  →  false
        */
        public static bool Set(TMP_Text label, string text)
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
        public static Button Button(RectTransform rt, string label, float fontSize, Color color, Action onClick)
        {
            float radius = Mathf.Min(Theme.Radius, rt.rect.height > 0 ? rt.rect.height / 2 : Theme.Radius);
            Image image = Rounded(rt, color, radius, catchTaps: true);
            if (color.a > 0.05f)
            {
                Shadow lip = rt.gameObject.AddComponent<Shadow>();
                lip.effectColor = new Color(0.01f, 0.07f, 0.09f, 0.6f);
                lip.effectDistance = new Vector2(0, -6);
            }

            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            if (label != null)
            {
                Label(Fill(rt, "Label", 10), label, fontSize > 0 ? fontSize : Theme.Heading, OnColor(color),
                    TextAlignmentOptions.Center, heading: true);
            }

            if (color.a > 0.05f)
            {
                rt.gameObject.AddComponent<ButtonLook>().Fill = color;
                rt.gameObject.AddComponent<PressBounce>();
            }

            return button;
        }

        public static Button Primary(RectTransform rt, string label, Action onClick, float fontSize = Theme.Heading, Color? color = null) =>
            Button(rt, label, fontSize, color ?? Theme.Coral, onClick);

        public static Button Secondary(RectTransform rt, string label, Action onClick, float fontSize = Theme.Body, Color? accent = null)
        {
            Button b = Button(rt, label, fontSize, Theme.CardRaised, onClick);
            Border(rt, accent.HasValue ? WithAlphaOf(accent.Value, 0.8f) : Theme.Line,
                Mathf.Min(Theme.Radius, rt.rect.height > 0 ? rt.rect.height / 2 : Theme.Radius));
            if (accent.HasValue)
            {
                Transform l = rt.Find("Label");
                if (l != null)
                {
                    l.GetComponent<TextMeshProUGUI>().color = accent.Value;
                }
            }

            return b;
        }

        private static Color WithAlphaOf(Color c, float a) => new Color(c.r, c.g, c.b, a);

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

        public static ProgressBar Bar(RectTransform rt, Color fill, Color? track = null, float radius = 12f)
        {
            Rounded(rt, track ?? Theme.WithAlpha(Theme.NightDeep, 0.75f), radius);
            RectTransform f = Fill(rt, "Fill", 0);
            f.anchorMax = new Vector2(0, 1);
            Image fi = Rounded(f, fill, radius);
            ProgressBar bar = rt.gameObject.AddComponent<ProgressBar>();
            bar.FillRect = f;
            bar.FillImage = fi;
            return bar;
        }

        public static VerticalLayoutGroup Column(RectTransform rt, float spacing = Theme.Gap, RectOffset padding = null, bool fitHeight = true)
        {
            VerticalLayoutGroup v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset(0, 0, 0, 0);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            if (fitHeight)
            {
                ContentSizeFitter fit = rt.gameObject.AddComponent<ContentSizeFitter>();
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            return v;
        }

        public static HorizontalLayoutGroup Row(RectTransform rt, float spacing = Theme.Gap, RectOffset padding = null,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            HorizontalLayoutGroup h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding ?? new RectOffset(0, 0, 0, 0);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        /*
        ┌─ UiKit ─────────────────────────────────────────
        │  fills a rect with a vertical scroll list; returns its content
        */
        public static RectTransform Scroll(RectTransform rt, RectOffset padding = null, float spacing = Theme.Gap)
        {
            ScrollRect scroll = rt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            scroll.decelerationRate = 0.12f;
            RectTransform viewport = Fill(rt, "Viewport");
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
        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = parent != null ? parent.gameObject.layer : 5;
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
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
    ┃      Snap(float)       →  void, no easing
    ┃      SetColor(Color)   →  void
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

        public void Snap(float value)
        {
            target = Mathf.Clamp01(value);
            Show(target);
        }

        public void SetColor(Color c)
        {
            if (FillImage != null && FillImage.color != c)
            {
                FillImage.color = c;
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

        private void Show(float v)
        {
            shown = v;
            if (FillRect != null)
            {
                FillRect.anchorMax = new Vector2(v, 1);
                FillImage.enabled = v > 0.001f;
            }
        }
    }

    /*
    ┏━ ButtonLook ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  keeps a button's colors in step with whether it's tappable
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Fill        Color   while tappable
    ┃      DriveFill   bool    true, false when a minigame colors it
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SetFill(Color)   →  void
    ┃      Refresh()        →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UiKit.Button   lives with the button
    */
    public sealed class ButtonLook : MonoBehaviour
    {
        public Color Fill;

        public bool DriveFill = true;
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

        public void SetFill(Color c)
        {
            if (Fill != c)
            {
                Fill = c;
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

            if (DriveFill)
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
