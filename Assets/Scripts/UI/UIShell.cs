/*
╔═ UIShell.cs ══════════════════════════════════════════════════════════════════════════
║  ui · shell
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
    ┏━ UIShell ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  frames every screen inside the safe area: bars, pages, popups
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TopBarHeight   const float      236
    ┃      TabBarHeight   const float      168
    ┃      Instance       static UIShell   null until a panel asks
    ┃      Current        UITab            Colony
    ┃      TopBar         RectTransform    ColonyHUD fills it
    ┃      BubbleLayer    RectTransform    over every tab
    ┃      TabChanged     event Action<UITab>
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetOrCreate(RectTransform)             →  UIShell
    ┃      GetSlot(string)                        →  RectTransform
    ┃      AddSection(UITab, int, string)         →  RectTransform
    ┃      OpenPopup(string, float, bool)         →  (RectTransform, RectTransform)
    ┃      ShowToast(string, Icon)                →  void
    ┃      ShowCelebration(string, string, Icon)  →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UIShell.For   first panel to ask, lives for the scene
    */
    public sealed class UIShell : MonoBehaviour
    {
        public const float TopBarHeight = 236f;
        public const float TabBarHeight = 168f;

        private static readonly string[] TabNames = { "Colony", "Research", "Drift", "Daily", "Settings" };
        private static readonly Icon[] TabIcons = { Icon.Home, Icon.Flask, Icon.Planet, Icon.Gift, Icon.Gear };

        private static UIShell instance;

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

        public static UIShell Instance => instance;

        public UITab Current { get; private set; } = UITab.Colony;

        public RectTransform TopBar { get; private set; }

        public RectTransform Window => GetSlot("Window");

        public RectTransform FloatLayer => floatLayer;

        public RectTransform BubbleLayer { get; private set; }

        public event Action<UITab> TabChanged;

        public static UIShell GetOrCreate(RectTransform canvas)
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

            RectTransform shellRect = UIKit.Fill(canvas, "Shell");
            instance = shellRect.gameObject.AddComponent<UIShell>();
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
            BuildSafeArea();
            BuildPages();
            BuildTopBar();
            BuildTabBar();
            BuildOverlayLayers();
            gameObject.AddComponent<CameraFraming>().Shell = this;
            ShowTab(UITab.Colony, false);
        }

        private void BuildSafeArea()
        {
            // The areas outside the safe area, behind the bars, in the bar color.
            RectTransform topBleed = UIKit.Anchored(root, "TopBleed", new Vector2(0, 1), new Vector2(1, 1), 0, -1, 0, 0);
            UIKit.Panel(topBleed, Theme.NightDeep, false);
            RectTransform bottomBleed = UIKit.Anchored(root, "BottomBleed", new Vector2(0, 0), new Vector2(1, 0), 0, 0, 0, -1);
            UIKit.Panel(bottomBleed, Theme.NightDeep, false);

            safe = UIKit.Fill(root, "SafeArea");
            SafeAreaFit area = safe.gameObject.AddComponent<SafeAreaFit>();
            area.TopBleed = topBleed;
            area.BottomBleed = bottomBleed;
        }

        private void BuildPages()
        {
            pagesRoot = UIKit.Anchored(safe, "Pages", Vector2.zero, Vector2.one, 0, TabBarHeight - 30, 0, TopBarHeight - 30);
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i] = UIKit.Fill(pagesRoot, TabNames[i] + "Page");
                if ((UITab)i == UITab.Colony)
                {
                    BuildColonyPage(pages[i]);
                }
                else
                {
                    BuildScrollPage(i);
                }

                pages[i].gameObject.AddComponent<CanvasGroup>();
                pages[i].gameObject.SetActive(i == 0);
            }
        }

        private void BuildScrollPage(int i)
        {
            UIKit.Panel(pages[i], Theme.Night, true);
            RectTransform scroll = UIKit.Anchored(pages[i], "Scroll", Vector2.zero, Vector2.one, 0, 30, 0, 30);
            pageContent[i] = UIKit.Scroll(scroll, new RectOffset((int)Theme.Margin, (int)Theme.Margin, 28, 48), 20f);
        }

        private void BuildOverlayLayers()
        {
            // Things that float over every tab and can be tapped, like the minigame bubble.
            BubbleLayer = UIKit.Anchored(safe, "Bubbles", Vector2.zero, Vector2.one, 0, TabBarHeight, 0, TopBarHeight);
            modalLayer = UIKit.Fill(root, "Popups");
            toastLayer = UIKit.Fill(safe, "Toasts");
            floatLayer = UIKit.Fill(root, "FloatingText");
            foreach (RectTransform layer in new[] { modalLayer, toastLayer, floatLayer })
            {
                layer.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = layer == modalLayer;
            }
        }

        private void BuildTopBar()
        {
            TopBar = UIKit.Anchored(safe, "TopBar", new Vector2(0, 1), new Vector2(1, 1), 0, -TopBarHeight, 0, 0);
            RectTransform bg = UIKit.Anchored(TopBar, "Background", Vector2.zero, Vector2.one, 0, 0, 0, -60);
            UIKit.Rounded(bg, Theme.NightDeep, 40f, catchTaps: true);
            Shadow lip = bg.gameObject.AddComponent<Shadow>();
            lip.effectColor = new Color(0, 0, 0, 0.35f);
            lip.effectDistance = new Vector2(0, -8);
        }

        private void BuildTabBar()
        {
            RectTransform bar = UIKit.Anchored(safe, "TabBar", new Vector2(0, 0), new Vector2(1, 0), 0, 0, 0, -TabBarHeight);
            RectTransform bg = UIKit.Anchored(bar, "Background", Vector2.zero, Vector2.one, 0, -60, 0, 0);
            UIKit.Rounded(bg, Theme.NightDeep, 40f, catchTaps: true);
            Shadow lip = bg.gameObject.AddComponent<Shadow>();
            lip.effectColor = new Color(0, 0, 0, 0.35f);
            lip.effectDistance = new Vector2(0, 8);

            RectTransform row = UIKit.Fill(bar, "Tabs", 0);
            row.offsetMin = new Vector2(Theme.Gap, 14);
            row.offsetMax = new Vector2(-Theme.Gap, -14);
            HorizontalLayoutGroup tabLayout = UIKit.Row(row, 8, null, TextAnchor.MiddleCenter);
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;
            for (int i = 0; i < tabs.Length; i++)
            {
                UITab tab = (UITab)i;
                RectTransform cell = UIKit.Child(row, TabNames[i] + "Tab");
                tabs[i] = new TabButton(cell, TabNames[i], TabIcons[i], () => ShowTab(tab));
            }
        }

        // The Colony tab: goal banner, a window onto the colony, then fixed
        // slots for terraforming and boosts, and the building list, which
        // takes the rest.
        private void BuildColonyPage(RectTransform page)
        {
            RectTransform column = UIKit.Anchored(page, "Column", Vector2.zero, Vector2.one, 0, 30, 0, 30);
            VerticalLayoutGroup columnLayout = UIKit.Column(column, Theme.Gap, new RectOffset((int)Theme.Margin, (int)Theme.Margin, 18, 0), fitHeight: false);
            columnLayout.childForceExpandHeight = false;

            AddSlot(column, "Goal", 96, 0);
            RectTransform window = AddSlot(column, "Window", -1, 1);
            window.GetComponent<LayoutElement>().minHeight = 200;
            AddSlot(column, "Project", -1, 0);
            AddSlot(column, "Boosts", 112, 0);

            // The building list sits on a dark sheet that runs to the tab bar.
            RectTransform sheet = AddSlot(column, "ListSheet", -1, 2.6f);
            sheet.GetComponent<LayoutElement>().minHeight = 420;
            RectTransform sheetBg = UIKit.Anchored(sheet, "Background", Vector2.zero, Vector2.one, -Theme.Margin, -60, -Theme.Margin, 0);
            UIKit.Rounded(sheetBg, Theme.Night, 44f, catchTaps: true);
            RectTransform list = UIKit.Anchored(sheet, "List", Vector2.zero, Vector2.one, -Theme.Margin, 0, -Theme.Margin, 0);
            slots["List"] = UIKit.Scroll(list, new RectOffset((int)Theme.Margin, (int)Theme.Margin, 24, 40), 18f);
        }

        private RectTransform AddSlot(RectTransform parent, string name, float height, float flexible)
        {
            RectTransform slot = UIKit.Child(parent, name);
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
        ┌─ UIShell ───────────────────────────────────────
        │  finds a named place on the Colony tab
        ├─ example ───────────────────────────────────────
        │      "List"  →  the scrolling building list
        */
        public RectTransform GetSlot(string name) => slots.TryGetValue(name, out RectTransform slot) ? slot : null;

        /*
        ┌─ UIShell ───────────────────────────────────────
        │  adds a section to a scrolling tab, lower order first
        */
        public RectTransform AddSection(UITab tab, int order, string name)
        {
            RectTransform content = pageContent[(int)tab] ?? GetSlot("List");
            RectTransform newSection = UIKit.Child(content, name);
            UIKit.Column(newSection, Theme.Gap, null, fitHeight: false);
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
        ┌─ UIShell ───────────────────────────────────────
        │  shows a small number or "!" on a tab
        ├─ in ────────────────────────────────────────────
        │      tab    UITab
        │      text   string   null hides it
        */
        public void SetBadge(UITab tab, string text) => tabs[(int)tab]?.SetBadge(text);

        // ─── popups, toasts, floating text, celebrations ─────────────────

        // check:allow one-thing tapOutsideCloses only adds a close button to the scrim
        /*
        ┌─ UIShell ───────────────────────────────────────
        │  opens a dimmed popup with a card that grows to fit
        ├─ out ───────────────────────────────────────────
        │      root   RectTransform   destroy it to close
        │      card   RectTransform   stacks its children
        */
        public (RectTransform root, RectTransform card) OpenPopup(string name, float width = 960f, bool tapOutsideCloses = true)
        {
            RectTransform popup = UIKit.Fill(modalLayer, name);
            Image scrim = UIKit.Panel(popup, Theme.Scrim);
            if (tapOutsideCloses)
            {
                Button close = popup.gameObject.AddComponent<Button>();
                close.transition = Selectable.Transition.None;
                close.onClick.AddListener(() => ClosePopup(popup));
            }

            RectTransform card = UIKit.Box(popup, "Card", new Vector2(width, 400), Vector2.zero);
            UIKit.Card(card, Theme.Card, 40f);
            GameObject cardObject = card.gameObject;
            cardObject.GetComponent<Image>().raycastTarget = true; // taps on the card don't close it
            UIKit.Column(card, Theme.Gap, new RectOffset(40, 40, 44, 44));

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

            toast = UIKit.Pinned(toastLayer, "Toast", new Vector2(0.5f, 0), new Vector2(980, 112), new Vector2(0, TabBarHeight + 24));
            UIKit.Card(toast, Theme.CardRaised, 56f, Theme.WithAlpha(Theme.Sun, 0.5f));
            UIKit.IconImage(UIKit.Pinned(toast, "Icon", new Vector2(0, 0.5f), new Vector2(64, 64), new Vector2(32, 0)), icon);
            TextMeshProUGUI text = UIKit.Label(UIKit.Anchored(toast, "Text", Vector2.zero, Vector2.one, 112, 12, 36, 12), message, Theme.Body,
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
        ┌─ UIShell ───────────────────────────────────────
        │  drops a card with confetti; leaves after a few seconds or a tap
        */
        public void ShowCelebration(string title, string subtitle, Icon icon = Icon.Star)
        {
            if (celebration != null)
            {
                Destroy(celebration.gameObject);
            }

            celebration = UIKit.Fill(floatLayer, "Celebration");
            RectTransform currentCelebration = celebration;
            PlayConfetti(currentCelebration, new Vector2(0, 520));

            RectTransform card = UIKit.Pinned(currentCelebration, "Card", new Vector2(0.5f, 1), new Vector2(980, 230), new Vector2(0, -(TopBarHeight + 40)));
            UIKit.Card(card, Theme.CardRaised, 44f, Theme.Sun);
            RectTransform iconRect = UIKit.Pinned(card, "Icon", new Vector2(0, 0.5f), new Vector2(150, 150), new Vector2(36, 0));
            UIKit.Dot(iconRect, Theme.WithAlpha(Theme.Sun, 0.22f));
            UIKit.IconImage(UIKit.Fill(iconRect, "Picture", 22), icon);
            UIKit.Label(UIKit.Anchored(card, "Title", new Vector2(0, 0.5f), Vector2.one, 210, 0, 36, 26), title, Theme.Title, Theme.Sun,
                TextAlignmentOptions.BottomLeft, heading: true);
            UIKit.Label(UIKit.Anchored(card, "Subtitle", Vector2.zero, new Vector2(1, 0.5f), 210, 22, 36, 6), subtitle, Theme.Body,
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
                RectTransform bit = UIKit.Box(parent, "Confetti", new Vector2(rng.Next(14, 26), rng.Next(22, 38)), from);
                UIKit.Rounded(bit, colors[i % colors.Length], 6f);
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
        ┌─ UIShell ───────────────────────────────────────
        │  shows a tab by name, scrolled to a point, for screenshots
        ├─ in ────────────────────────────────────────────
        │      tab      string
        │      scroll   float   0 top, 1 bottom, below 0 stays
        */
        public static void ShowTabForShots(string tab, float scroll)
        {
            if (instance == null || !TryParseShotTab(tab, out UITab parsedTab))
            {
                return;
            }

            instance.ShowTab(parsedTab, false);
            if (scroll >= 0)
            {
                instance.SetScrollForShots(parsedTab, scroll);
            }
        }

        /*
        ┌─ UIShell ───────────────────────────────────────
        │  reads a tab name, taking "Council" as Drift
        ├─ example ───────────────────────────────────────
        │      "Council"  →  true, Drift
        */
        private static bool TryParseShotTab(string tab, out UITab parsedTab)
        {
            if (Enum.TryParse(tab, out parsedTab))
            {
                return true;
            }

            parsedTab = UITab.Drift;
            return tab == "Council";
        }

        private void SetScrollForShots(UITab tab, float scroll)
        {
            Canvas.ForceUpdateCanvases();
            ScrollRect sr = GetContent(tab).GetComponentInParent<ScrollRect>();
            if (sr != null)
            {
                sr.StopMovement();
                sr.verticalNormalizedPosition = 1f - scroll;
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
        ┃      UIShell   one per tab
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
                Button button = UIKit.Button(cell, null, 0, new Color(0, 0, 0, 0), onTap);
                cell.gameObject.AddComponent<PressBounce>();
                pill = UIKit.Pinned(cell, "Pill", new Vector2(0.5f, 1), new Vector2(128, 76), new Vector2(0, -4));
                UIKit.Rounded(pill, Theme.WithAlpha(Theme.Coral, 0.22f), 38f);
                icon = UIKit.IconImage(UIKit.Pinned(cell, "Icon", new Vector2(0.5f, 1), new Vector2(60, 60), new Vector2(0, -12)), iconKind, true);
                label = UIKit.Label(UIKit.Anchored(cell, "Label", Vector2.zero, new Vector2(1, 0), 0, 6, 0, -40), name, Theme.Small,
                    Theme.FaintText, TextAlignmentOptions.Center, heading: true);
                badge = UIKit.Pinned(cell, "Badge", new Vector2(0.5f, 1), new Vector2(44, 44), new Vector2(38, 2));
                UIKit.Dot(badge, Theme.Coral);
                UIKit.Border(badge, Theme.NightDeep, 22f).sprite = UISprites.Ring;
                badgeText = UIKit.Label(UIKit.Fill(badge, "Text", 4), "", Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center, heading: true);
                badge.gameObject.SetActive(false);
                button.targetGraphic = icon;
            }

            // check:allow one-thing on is the tab's state; ternaries pick its colors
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

                if (show && UIKit.TrySetText(badgeText, text))
                {
                    Juice.PlayPop(badge, 0.25f);
                }
            }
        }
    }
}
