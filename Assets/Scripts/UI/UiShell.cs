/*
╔═ UiShell.cs ══════════════════════════════════════════════════════════════════════════
║  ui · shell
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      UITab           enum
║      UiShell         MonoBehaviour
║      TabButton       class
║      SafeAreaFit     MonoBehaviour
║      CameraFraming   MonoBehaviour
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame scene  →  the first panel to ask
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ UiTab ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the five tabs of the bottom bar
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Colony     0
    ┃      Research   1
    ┃      Drift      2
    ┃      Daily      3
    ┃      Settings   4
    */
    public enum UITab
    {
        Colony = 0,
        Research = 1,
        Drift = 2,
        Daily = 3,
        Settings = 4,
    }

    /*
    ┏━ UiShell ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  frames every screen inside the safe area: bars, pages, popups
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TopBarHeight   const float      236
    ┃      TabBarHeight   const float      168
    ┃      Instance       static UiShell   null until a panel asks
    ┃      Current        UiTab            Colony
    ┃      TopBar         RectTransform    ColonyHUD fills it
    ┃      BubbleLayer    RectTransform    over every tab
    ┃      TabChanged     event Action<UiTab>
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetOrCreate(RectTransform)             →  UiShell
    ┃      GetSlot(string)                        →  RectTransform
    ┃      AddSection(UiTab, int, string)         →  RectTransform
    ┃      OpenPopup(string, float, bool)         →  (RectTransform, RectTransform)
    ┃      ShowToast(string, Icon)                →  void
    ┃      ShowCelebration(string, string, Icon)  →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UiShell.For   first panel to ask, lives for the scene
    */
    public sealed class UiShell : MonoBehaviour
    {
        public const float TopBarHeight = 236f;
        public const float TabBarHeight = 168f;

        private static readonly string[] TabNames = { "Colony", "Research", "Drift", "Daily", "Settings" };
        private static readonly Icon[] TabIcons = { Icon.Home, Icon.Flask, Icon.Planet, Icon.Gift, Icon.Gear };

        private static UiShell instance;

        private RectTransform root;
        private RectTransform safe;
        private RectTransform pagesRoot;
        private readonly RectTransform[] pages = new RectTransform[5];
        private readonly RectTransform[] pageContent = new RectTransform[5];
        private readonly Dictionary<string, RectTransform> slots = new Dictionary<string, RectTransform>();
        private readonly List<(RectTransform rt, int order)> sections = new List<(RectTransform, int)>();
        private readonly TabButton[] tabs = new TabButton[5];
        private RectTransform modalLayer;
        private RectTransform floatLayer;
        private RectTransform toastLayer;
        private RectTransform toast;
        private RectTransform celebration;

        public static UiShell Instance => instance;

        public UITab Current { get; private set; } = UITab.Colony;

        public RectTransform TopBar { get; private set; }

        public RectTransform Window => GetSlot("Window");

        public RectTransform FloatLayer => floatLayer;

        public RectTransform BubbleLayer { get; private set; }

        public event Action<UITab> TabChanged;

        public static UiShell GetOrCreate(RectTransform canvas)
        {
            if (instance != null)
            {
                return instance;
            }

            if (canvas == null)
            {
                return null;
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                // Always at least 1080 x 1920: taller phones get more height, tablets more width.
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            RectTransform shellRect = UiKit.Fill(canvas, "Shell");
            instance = shellRect.gameObject.AddComponent<UiShell>();
            instance.Build(shellRect);
            return instance;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        // ─── building ────────────────────────────────────────────────────

        private void Build(RectTransform shellRect)
        {
            root = shellRect;
            root.SetAsFirstSibling();

            // The areas outside the safe area, behind the bars, in the bar color.
            RectTransform topBleed = UiKit.Anchored(root, "TopBleed", new Vector2(0, 1), new Vector2(1, 1), 0, -1, 0, 0);
            UiKit.Panel(topBleed, Theme.NightDeep, false);
            RectTransform bottomBleed = UiKit.Anchored(root, "BottomBleed", new Vector2(0, 0), new Vector2(1, 0), 0, 0, 0, -1);
            UiKit.Panel(bottomBleed, Theme.NightDeep, false);

            safe = UiKit.Fill(root, "SafeArea");
            SafeAreaFit area = safe.gameObject.AddComponent<SafeAreaFit>();
            area.TopBleed = topBleed;
            area.BottomBleed = bottomBleed;

            pagesRoot = UiKit.Anchored(safe, "Pages", Vector2.zero, Vector2.one, 0, TabBarHeight - 30, 0, TopBarHeight - 30);
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i] = UiKit.Fill(pagesRoot, TabNames[i] + "Page");
                if ((UITab)i == UITab.Colony)
                {
                    BuildColonyPage(pages[i]);
                }
                else
                {
                    UiKit.Panel(pages[i], Theme.Night, true);
                    RectTransform scroll = UiKit.Anchored(pages[i], "Scroll", Vector2.zero, Vector2.one, 0, 30, 0, 30);
                    pageContent[i] = UiKit.Scroll(scroll, new RectOffset((int)Theme.Margin, (int)Theme.Margin, 28, 48), 20f);
                }

                pages[i].gameObject.AddComponent<CanvasGroup>();
                pages[i].gameObject.SetActive(i == 0);
            }

            BuildTopBar();
            BuildTabBar();

            // Things that float over every tab and can be tapped, like the minigame bubble.
            BubbleLayer = UiKit.Anchored(safe, "Bubbles", Vector2.zero, Vector2.one, 0, TabBarHeight, 0, TopBarHeight);
            modalLayer = UiKit.Fill(root, "Popups");
            toastLayer = UiKit.Fill(safe, "Toasts");
            floatLayer = UiKit.Fill(root, "FloatingText");
            foreach (RectTransform layer in new[] { modalLayer, toastLayer, floatLayer })
            {
                layer.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = layer == modalLayer;
            }

            gameObject.AddComponent<CameraFraming>().Shell = this;
            ShowTab(UITab.Colony, false);
        }

        private void BuildTopBar()
        {
            TopBar = UiKit.Anchored(safe, "TopBar", new Vector2(0, 1), new Vector2(1, 1), 0, -TopBarHeight, 0, 0);
            RectTransform bg = UiKit.Anchored(TopBar, "Background", Vector2.zero, Vector2.one, 0, 0, 0, -60);
            UiKit.Rounded(bg, Theme.NightDeep, 40f, catchTaps: true);
            Shadow lip = bg.gameObject.AddComponent<Shadow>();
            lip.effectColor = new Color(0, 0, 0, 0.35f);
            lip.effectDistance = new Vector2(0, -8);
        }

        private void BuildTabBar()
        {
            RectTransform bar = UiKit.Anchored(safe, "TabBar", new Vector2(0, 0), new Vector2(1, 0), 0, 0, 0, -TabBarHeight);
            RectTransform bg = UiKit.Anchored(bar, "Background", Vector2.zero, Vector2.one, 0, -60, 0, 0);
            UiKit.Rounded(bg, Theme.NightDeep, 40f, catchTaps: true);
            Shadow lip = bg.gameObject.AddComponent<Shadow>();
            lip.effectColor = new Color(0, 0, 0, 0.35f);
            lip.effectDistance = new Vector2(0, 8);

            RectTransform row = UiKit.Fill(bar, "Tabs", 0);
            row.offsetMin = new Vector2(Theme.Gap, 14);
            row.offsetMax = new Vector2(-Theme.Gap, -14);
            HorizontalLayoutGroup tabLayout = UiKit.Row(row, 8, null, TextAnchor.MiddleCenter);
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;
            for (int i = 0; i < tabs.Length; i++)
            {
                UITab tab = (UITab)i;
                RectTransform cell = UiKit.Child(row, TabNames[i] + "Tab");
                tabs[i] = new TabButton(cell, TabNames[i], TabIcons[i], () => ShowTab(tab));
            }
        }

        // The Colony tab: goal banner, a window onto the colony, then fixed
        // slots for terraforming and boosts, and the building list, which
        // takes the rest.
        private void BuildColonyPage(RectTransform page)
        {
            RectTransform column = UiKit.Anchored(page, "Column", Vector2.zero, Vector2.one, 0, 30, 0, 30);
            VerticalLayoutGroup columnLayout = UiKit.Column(column, Theme.Gap, new RectOffset((int)Theme.Margin, (int)Theme.Margin, 18, 0), fitHeight: false);
            columnLayout.childForceExpandHeight = false;

            AddSlot(column, "Goal", 96, 0);
            RectTransform window = AddSlot(column, "Window", -1, 1);
            window.GetComponent<LayoutElement>().minHeight = 200;
            AddSlot(column, "Project", -1, 0);
            AddSlot(column, "Boosts", 112, 0);

            // The building list sits on a dark sheet that runs to the tab bar.
            RectTransform sheet = AddSlot(column, "ListSheet", -1, 2.6f);
            sheet.GetComponent<LayoutElement>().minHeight = 420;
            RectTransform sheetBg = UiKit.Anchored(sheet, "Background", Vector2.zero, Vector2.one, -Theme.Margin, -60, -Theme.Margin, 0);
            UiKit.Rounded(sheetBg, Theme.Night, 44f, catchTaps: true);
            RectTransform list = UiKit.Anchored(sheet, "List", Vector2.zero, Vector2.one, -Theme.Margin, 0, -Theme.Margin, 0);
            slots["List"] = UiKit.Scroll(list, new RectOffset((int)Theme.Margin, (int)Theme.Margin, 24, 40), 18f);
        }

        private RectTransform AddSlot(RectTransform parent, string name, float height, float flexible)
        {
            RectTransform slot = UiKit.Child(parent, name);
            LayoutElement le = slot.gameObject.AddComponent<LayoutElement>();
            if (height >= 0)
            {
                le.preferredHeight = height;
                le.minHeight = height;
            }

            le.flexibleHeight = flexible;
            slots[name] = slot;
            return slot;
        }

        // ─── pages ───────────────────────────────────────────────────────

        /*
        ┌─ UiShell ───────────────────────────────────────
        │  finds a named place on the Colony tab
        ├─ example ───────────────────────────────────────
        │      "List"  →  the scrolling building list
        */
        public RectTransform GetSlot(string name) => slots.TryGetValue(name, out RectTransform slot) ? slot : null;

        /*
        ┌─ UiShell ───────────────────────────────────────
        │  adds a section to a scrolling tab, lower order first
        */
        public RectTransform AddSection(UITab tab, int order, string name)
        {
            RectTransform content = pageContent[(int)tab] ?? GetSlot("List");
            RectTransform newSection = UiKit.Child(content, name);
            UiKit.Column(newSection, Theme.Gap, null, fitHeight: false);
            sections.Add((newSection, order));
            sections.RemoveAll(s => s.rt == null);
            sections.Sort((a, b) => a.order.CompareTo(b.order));
            foreach ((RectTransform section, int _) in sections)
            {
                if (section.parent == content)
                {
                    section.SetAsLastSibling();
                }
            }

            return newSection;
        }

        public RectTransform GetContent(UITab tab) => pageContent[(int)tab] ?? GetSlot("List");

        public void ShowTab(UITab tab) => ShowTab(tab, true);

        private void ShowTab(UITab tab, bool animate)
        {
            bool changed = tab != Current;
            Current = tab;
            for (int i = 0; i < pages.Length; i++)
            {
                bool on = i == (int)tab;
                if (pages[i].gameObject.activeSelf != on)
                {
                    pages[i].gameObject.SetActive(on);
                }

                tabs[i]?.SetActive(on, animate);
            }

            if (animate && changed)
            {
                RectTransform page = pages[(int)tab];
                CanvasGroup group = page.GetComponent<CanvasGroup>();
                group.alpha = 0.4f;
                Juice.PlayFade(group, 1f, 0.18f);
                Vector2 rest = Vector2.zero;
                Tween.Run(page, "enter", 0.24f, k => page.anchoredPosition = new Vector2(0, Mathf.Lerp(-28f, 0f, k)), Ease.ApplyOutCubic,
                    () => page.anchoredPosition = rest);
            }

            if (changed)
            {
                TabChanged?.Invoke(tab);
            }
        }

        /*
        ┌─ UiShell ───────────────────────────────────────
        │  shows a small number or "!" on a tab
        ├─ in ────────────────────────────────────────────
        │      tab    UiTab
        │      text   string   null hides it
        */
        public void SetBadge(UITab tab, string text) => tabs[(int)tab]?.SetBadge(text);

        // ─── popups, toasts, floating text, celebrations ─────────────────

        /*
        ┌─ UiShell ───────────────────────────────────────
        │  opens a dimmed popup with a card that grows to fit
        ├─ out ───────────────────────────────────────────
        │      root   RectTransform   destroy it to close
        │      card   RectTransform   stacks its children
        */
        public (RectTransform root, RectTransform card) OpenPopup(string name, float width = 960f, bool tapOutsideCloses = true)
        {
            RectTransform popup = UiKit.Fill(modalLayer, name);
            Image scrim = UiKit.Panel(popup, Theme.Scrim);
            if (tapOutsideCloses)
            {
                Button close = popup.gameObject.AddComponent<Button>();
                close.transition = Selectable.Transition.None;
                close.onClick.AddListener(() => ClosePopup(popup));
            }

            RectTransform card = UiKit.Box(popup, "Card", new Vector2(width, 400), Vector2.zero);
            UiKit.Card(card, Theme.Card, 40f);
            GameObject cardObject = card.gameObject;
            cardObject.GetComponent<Image>().raycastTarget = true; // taps on the card don't close it
            UiKit.Column(card, Theme.Gap, new RectOffset(40, 40, 44, 44));

            CanvasGroup group = popup.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            Juice.PlayFade(group, 1f, 0.18f);
            Juice.PlayPopIn(card, 0.34f);
            return (popup, card);
        }

        public void ClosePopup(RectTransform popup)
        {
            if (popup == null)
            {
                return;
            }

            CanvasGroup group = popup.GetComponent<CanvasGroup>();
            if (group == null || !Application.isPlaying)
            {
                Destroy(popup.gameObject);
                return;
            }

            Juice.PlayFade(group, 0f, 0.14f, () =>
            {
                if (popup != null)
                {
                    Destroy(popup.gameObject);
                }
            });
        }

        public bool HasPopup => modalLayer != null && modalLayer.childCount > 0;

        public void ShowToast(string message, Icon icon = Icon.Sparkle)
        {
            if (toast != null)
            {
                Destroy(toast.gameObject);
            }

            toast = UiKit.Pinned(toastLayer, "Toast", new Vector2(0.5f, 0), new Vector2(980, 112), new Vector2(0, TabBarHeight + 24));
            UiKit.Card(toast, Theme.CardRaised, 56f, Theme.WithAlpha(Theme.Sun, 0.5f));
            UiKit.IconImage(UiKit.Pinned(toast, "Icon", new Vector2(0, 0.5f), new Vector2(64, 64), new Vector2(32, 0)), icon);
            TextMeshProUGUI text = UiKit.Label(UiKit.Anchored(toast, "Text", Vector2.zero, Vector2.one, 112, 12, 36, 12), message, Theme.Body,
                Theme.Cream, TextAlignmentOptions.MidlineLeft);
            text.fontStyle = FontStyles.Bold;
            RectTransform currentToast = toast;
            CanvasGroup group = currentToast.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Juice.PlayPopIn(currentToast, 0.3f);
            Tween.Run(currentToast, "life", 2.4f, k => group.alpha = k < 0.8f ? 1f : 1f - (k - 0.8f) / 0.2f, Ease.ApplyLinear, () =>
            {
                if (currentToast != null)
                {
                    Destroy(currentToast.gameObject);
                }
            });
        }

        public void ShowFloatingText(Vector3 worldPosition, string text, Color color, float size = Theme.Heading) =>
            Juice.ShowFloatingText(floatLayer, worldPosition, text, color, size);

        /*
        ┌─ UiShell ───────────────────────────────────────
        │  drops a card with confetti; leaves after a few seconds or a tap
        */
        public void ShowCelebration(string title, string subtitle, Icon icon = Icon.Star)
        {
            if (celebration != null)
            {
                Destroy(celebration.gameObject);
            }

            celebration = UiKit.Fill(floatLayer, "Celebration");
            RectTransform currentCelebration = celebration;
            PlayConfetti(currentCelebration, new Vector2(0, 520));

            RectTransform card = UiKit.Pinned(currentCelebration, "Card", new Vector2(0.5f, 1), new Vector2(980, 230), new Vector2(0, -(TopBarHeight + 40)));
            UiKit.Card(card, Theme.CardRaised, 44f, Theme.Sun);
            RectTransform iconRect = UiKit.Pinned(card, "Icon", new Vector2(0, 0.5f), new Vector2(150, 150), new Vector2(36, 0));
            UiKit.Dot(iconRect, Theme.WithAlpha(Theme.Sun, 0.22f));
            UiKit.IconImage(UiKit.Fill(iconRect, "Picture", 22), icon);
            UiKit.Label(UiKit.Anchored(card, "Title", new Vector2(0, 0.5f), Vector2.one, 210, 0, 36, 26), title, Theme.Title, Theme.Sun,
                TextAlignmentOptions.BottomLeft, heading: true);
            UiKit.Label(UiKit.Anchored(card, "Subtitle", Vector2.zero, new Vector2(1, 0.5f), 210, 22, 36, 6), subtitle, Theme.Body,
                Theme.Cream, TextAlignmentOptions.TopLeft);

            Vector2 rest = card.anchoredPosition;
            Tween.Run(card, "drop", 0.55f, k => card.anchoredPosition = rest + new Vector2(0, Mathf.LerpUnclamped(320f, 0f, k)), Ease.ApplyOutBack);
            Tween.Run(iconRect, "spin", 0.9f, k => iconRect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 3) * 14f * (1 - k)),
                Ease.ApplyLinear, null, 0.3f);
            CanvasGroup group = currentCelebration.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Tween.Run(currentCelebration, "life", 3.6f, k => group.alpha = k < 0.85f ? 1f : 1f - (k - 0.85f) / 0.15f, Ease.ApplyLinear, () =>
            {
                if (currentCelebration != null)
                {
                    Destroy(currentCelebration.gameObject);
                }
            });
        }

        // A burst of small rounded bits in the palette that fly out and fall.
        private static void PlayConfetti(RectTransform parent, Vector2 from)
        {
            Color[] colors = { Theme.Coral, Theme.Sun, Theme.Mint, Theme.Sky, Theme.Violet };
            System.Random rng = new System.Random(Environment.TickCount);
            for (int i = 0; i < 36; i++)
            {
                RectTransform bit = UiKit.Box(parent, "Confetti", new Vector2(rng.Next(14, 26), rng.Next(22, 38)), from);
                UiKit.Rounded(bit, colors[i % colors.Length], 6f);
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2);
                float speed = 500f + (float)rng.NextDouble() * 700f;
                Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.6f) * speed;
                float spin = (float)(rng.NextDouble() * 900 - 450);
                Tween.Run(bit, "fly", 1.6f + (float)rng.NextDouble() * 0.6f, k =>
                {
                    float flightTime = k * 1.8f;
                    bit.anchoredPosition = from + new Vector2(velocity.x * flightTime, velocity.y * flightTime - 900f * flightTime * flightTime);
                    bit.localRotation = Quaternion.Euler(0, 0, spin * flightTime);
                    bit.localScale = Vector3.one * (1f - k * 0.4f);
                }, Ease.ApplyLinear, () =>
                {
                    if (bit != null)
                    {
                        Destroy(bit.gameObject);
                    }
                });
            }
        }

        // ─── for the screenshot tool and tests ───────────────────────────

        /*
        ┌─ UiShell ───────────────────────────────────────
        │  shows a tab by name and scrolls it, for screenshots
        ├─ in ────────────────────────────────────────────
        │      tab      string
        │      scroll   float   0 top, 1 bottom, below 0 stays
        */
        public static void ShowTabForShots(string tab, float scroll)
        {
            if (instance == null || !Enum.TryParse(tab, out UITab parsedTab))
            {
                if (instance != null && tab == "Council")
                {
                    parsedTab = UITab.Drift;
                }
                else
                {
                    return;
                }
            }

            instance.ShowTab(parsedTab, false);
            if (scroll >= 0)
            {
                Canvas.ForceUpdateCanvases();
                ScrollRect sr = instance.GetContent(parsedTab).GetComponentInParent<ScrollRect>();
                if (sr != null)
                {
                    sr.StopMovement();
                    sr.verticalNormalizedPosition = 1f - scroll;
                }
            }
        }

        public static void CloseAllForShots()
        {
            if (instance == null)
            {
                return;
            }

            foreach (RectTransform layer in new[] { instance.modalLayer, instance.floatLayer, instance.toastLayer })
            {
                for (int i = layer.childCount - 1; i >= 0; i--)
                {
                    Destroy(layer.GetChild(i).gameObject);
                }
            }

            instance.toast = null;
            instance.celebration = null;
            instance.ShowTab(UITab.Colony, false);
        }

        // ─── tab button ──────────────────────────────────────────────────

        /*
        ┏━ TabButton ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  draws one tab button with its icon, label and badge
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      SetActive(bool)    →  void
        ┃      SetBadge(string)   →  void
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      UiShell   one per tab
        */
        private sealed class TabButton
        {
            private readonly RectTransform pill;
            private readonly Image icon;
            private readonly TextMeshProUGUI label;
            private readonly RectTransform badge;
            private readonly TextMeshProUGUI badgeText;
            private bool isActive;

            public TabButton(RectTransform cell, string name, Icon iconKind, Action onTap)
            {
                Button button = UiKit.Button(cell, null, 0, new Color(0, 0, 0, 0), onTap);
                cell.gameObject.AddComponent<PressBounce>();
                pill = UiKit.Pinned(cell, "Pill", new Vector2(0.5f, 1), new Vector2(128, 76), new Vector2(0, -4));
                UiKit.Rounded(pill, Theme.WithAlpha(Theme.Coral, 0.22f), 38f);
                icon = UiKit.IconImage(UiKit.Pinned(cell, "Icon", new Vector2(0.5f, 1), new Vector2(60, 60), new Vector2(0, -12)), iconKind, true);
                label = UiKit.Label(UiKit.Anchored(cell, "Label", Vector2.zero, new Vector2(1, 0), 0, 6, 0, -40), name, Theme.Small,
                    Theme.FaintText, TextAlignmentOptions.Center, heading: true);
                badge = UiKit.Pinned(cell, "Badge", new Vector2(0.5f, 1), new Vector2(44, 44), new Vector2(38, 2));
                UiKit.Dot(badge, Theme.Coral);
                UiKit.Border(badge, Theme.NightDeep, 22f).sprite = UiSprites.Ring;
                badgeText = UiKit.Label(UiKit.Fill(badge, "Text", 4), "", Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center, heading: true);
                badge.gameObject.SetActive(false);
                button.targetGraphic = icon;
            }

            public void SetActive(bool on, bool animate)
            {
                isActive = on;
                pill.gameObject.SetActive(on);
                icon.color = on ? Theme.Coral : Theme.FaintText;
                label.color = on ? Theme.Cream : Theme.FaintText;
                if (on && animate)
                {
                    Juice.PlayPop(icon.transform, 0.22f);
                    Juice.PlayPopIn(pill, 0.3f);
                }
            }

            public void SetBadge(string text)
            {
                bool show = !string.IsNullOrEmpty(text);
                if (badge.gameObject.activeSelf != show)
                {
                    badge.gameObject.SetActive(show);
                    if (show)
                    {
                        Juice.PlayPopIn(badge, 0.4f);
                    }
                }

                if (show && UiKit.TrySetText(badgeText, text))
                {
                    Juice.PlayPop(badge, 0.25f);
                }
            }
        }
    }

    /*
    ┏━ SafeAreaFit ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  fits its rect to the safe area and sizes the bar strips
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Simulated               static Rect?    0..1 of the screen, shots and tests
    ┃      TopBleed, BottomBleed   RectTransform   strips outside the safe area
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetNormalizedSafeArea()  →  Rect, 0..1 of the screen
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UiShell, MinigameRunner, ZoomPanel   lives with its rect
    */
    public sealed class SafeAreaFit : MonoBehaviour
    {
        public static Rect? Simulated;

        public RectTransform TopBleed;
        public RectTransform BottomBleed;
        private Rect applied = new Rect(-1, -1, -1, -1);

        private void Update()
        {
            Rect safeArea = GetNormalizedSafeArea();
            if (safeArea == applied)
            {
                return;
            }

            applied = safeArea;
            RectTransform fittedRect = (RectTransform)transform;
            fittedRect.anchorMin = safeArea.min;
            fittedRect.anchorMax = safeArea.max;
            fittedRect.offsetMin = fittedRect.offsetMax = Vector2.zero;
            if (TopBleed != null)
            {
                TopBleed.anchorMin = new Vector2(0, safeArea.yMax);
                TopBleed.offsetMin = new Vector2(0, -UiShell.TopBarHeight * 0.5f);
            }

            if (BottomBleed != null)
            {
                BottomBleed.anchorMax = new Vector2(1, safeArea.yMin);
                BottomBleed.offsetMax = new Vector2(0, UiShell.TabBarHeight * 0.5f);
            }
        }

        public static Rect GetNormalizedSafeArea()
        {
            if (Simulated.HasValue)
            {
                return Simulated.Value;
            }

            // The editor's Game view and batch mode don't report a real safe area.
            if (Application.isEditor || Screen.width <= 0 || Screen.height <= 0)
            {
                return new Rect(0, 0, 1, 1);
            }

            Rect screenSafeArea = Screen.safeArea;
            float xMin = Mathf.Clamp01(screenSafeArea.xMin / Screen.width), xMax = Mathf.Clamp01(screenSafeArea.xMax / Screen.width);
            float yMin = Mathf.Clamp01(screenSafeArea.yMin / Screen.height), yMax = Mathf.Clamp01(screenSafeArea.yMax / Screen.height);
            // Ignore anything that would leave less than most of the screen.
            return xMax - xMin < 0.7f || yMax - yMin < 0.7f ? new Rect(0, 0, 1, 1) : Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }

    /*
    ┏━ CameraFraming ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  lifts the camera's picture so the colony sits in the window
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyHeight   float   0.05, -1 bottom to 1 top
    ┃      Lift           float   0.07 above the window's middle
    ┃      Shell          UiShell
    ┃      LastCentre     float   -1 to 1, for checks
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UiShell   lives with the shell
    */
    public sealed class CameraFraming : MonoBehaviour
    {
        public float ColonyHeight = 0.05f;

        public float Lift = 0.07f;

        public UiShell Shell;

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
            float centre = ((top + bottom) / 2f) / Mathf.Max(1f, height) * 2f - 1f;
            LastCentre = centre;

            cam.ResetProjectionMatrix();
            Matrix4x4 projection = cam.projectionMatrix;
            // Shifts the picture up by (centre - ColonyHeight) in clip space.
            projection[1, 2] = -(Mathf.Clamp(centre + Lift, -1f, 1f) - ColonyHeight);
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
