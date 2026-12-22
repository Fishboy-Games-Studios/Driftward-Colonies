/*
╔═ ResearchPanel.cs ════════════════════════════════════════════════════════════════════
║  ui · research
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  Research Lab button
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Linq;
using Driftward.Economy;
using Driftward.Research;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ ResearchPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds the Research tab: lab status, branches, item cards
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy   ColonyEconomy
    ┃      canvas    RectTransform    the shell is built on it
    ┃      shell     UIShell
    ┃      cards     List<ItemCard>   one per item
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetItemState(…)                                                 →  ItemState
    ┃      FormatLockedReason(…)                                           →  string
    ┃      FormatButtonText(…)                                             →  string
    ┃      FormatIntroText(…)                                              →  string
    ┃      FormatItemLabel(ResearchLab, ResearchItem, ColonyEconomyModel)  →  string
    ┃      FormatBuildingChoiceText(…)                                     →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class ResearchPanel : MonoBehaviour
    {
        /*
        ┏━ ItemState ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  names an item card's four looks, never color alone
        ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Done       check
        ┃      Studying   bar and time left
        ┃      Ready      bright, coral Study button
        ┃      Locked     dimmed, padlock and the reason
        */
        public enum ItemState
        {
            Done,
            Studying,
            Ready,
            Locked,
        }

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private UIShell shell;
        private RectTransform closedCard;
        private TextMeshProUGUI closedText;
        private RectTransform statusCard;
        private Image statusIcon;
        private TextMeshProUGUI statusTitle;
        private TextMeshProUGUI statusLine;
        private ProgressBar statusBar;
        private RectTransform branches;
        private readonly List<ItemCard> cards = new List<ItemCard>();
        private readonly Dictionary<ResearchBranch, TextMeshProUGUI> branchTitles = new Dictionary<ResearchBranch, TextMeshProUGUI>();
        private RectTransform choiceSection;
        private string shownChoice = "?";

        private void Start()
        {
            if (canvas == null || economy == null || economy.Research == null)
            {
                enabled = false;
                return;
            }

            shell = UIShell.GetOrCreate(canvas);
            RectTransform section = shell.AddSection(UITab.Research, 0, "Research");
            BuildHeader(section, "Research Lab", Icon.Flask);
            BuildClosed(section);
            BuildStatus(section);
            branches = UIKit.Child(section, "Branches");
            UIKit.Column(branches, 20f, null, fitHeight: false);
            foreach (ResearchBranch branch in new[] { ResearchBranch.Nature, ResearchBranch.Community, ResearchBranch.Discovery })
            {
                BuildBranch(branches, branch);
                if (branch == ResearchBranch.Community)
                {
                    choiceSection = UIKit.Child(branches, "CommunityChoice");
                    UIKit.Column(choiceSection, 12f, null, fitHeight: false);
                }
            }

            economy.ResearchFinished += OnFinished;
        }

        private void OnDestroy()
        {
            if (economy != null)
            {
                economy.ResearchFinished -= OnFinished;
            }
        }

        private void OnFinished(ResearchItem item)
        {
            shell.ShowCelebration("Research done!", $"{item.displayName}: {string.Join(", ", item.effects.Select(e => e.Describe()))}", Icon.Flask);
        }

        public static void BuildHeader(RectTransform parent, string title, Icon icon)
        {
            RectTransform row = UIKit.Child(parent, "Header", 84);
            UIKit.IconImage(UIKit.Pinned(row, "Icon", new Vector2(0, 0.5f), new Vector2(76, 76), new Vector2(0, 0)), icon);
            UIKit.Label(UIKit.Anchored(row, "Title", Vector2.zero, Vector2.one, 96, 0, 0, 0), title, Theme.Title, Theme.Cream,
                TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
        }

        private void BuildClosed(RectTransform parent)
        {
            closedCard = UIKit.Child(parent, "Closed", 380);
            UIKit.Card(closedCard, Theme.Card, 36f);
            UIKit.IconImage(UIKit.Pinned(closedCard, "Icon", new Vector2(0.5f, 1), new Vector2(120, 120), new Vector2(0, -40)), Icon.Lock);
            closedText = UIKit.Label(UIKit.Anchored(closedCard, "Title", new Vector2(0, 1), new Vector2(1, 1), 40, -232, 40, 176), "",
                Theme.Heading, Theme.Cream, TextAlignmentOptions.Center, heading: true);
            UIKit.Label(UIKit.Anchored(closedCard, "Body", Vector2.zero, new Vector2(1, 1), 50, 30, 50, 240),
                "Colonists will study upgrades for you, one at a time, even while you're away.", Theme.Body, Theme.SoftText,
                TextAlignmentOptions.Top);
        }

        private void BuildStatus(RectTransform parent)
        {
            statusCard = UIKit.Child(parent, "Status", 176);
            UIKit.Card(statusCard, Theme.CardRaised, 36f, Theme.WithAlpha(Theme.Violet, 0.55f));
            RectTransform tile = UIKit.Pinned(statusCard, "Tile", new Vector2(0, 0.5f), new Vector2(116, 116), new Vector2(26, 0));
            statusIcon = UIKit.IconTile(tile, Icon.Flask, Theme.Violet, 30f, 18f);
            statusTitle = UIKit.Label(UIKit.Anchored(statusCard, "Title", new Vector2(0, 1), new Vector2(1, 1), 166, -78, 30, 24), "",
                Theme.Heading, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            statusLine = UIKit.Label(UIKit.Anchored(statusCard, "Line", new Vector2(0, 0), new Vector2(1, 0), 166, 56, 30, -100), "",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft);
            statusBar = UIKit.Bar(UIKit.Anchored(statusCard, "Bar", new Vector2(0, 0), new Vector2(1, 0), 166, 28, 30, -48), Theme.Sun, null, 10f);
        }

        private void BuildBranch(RectTransform parent, ResearchBranch branch)
        {
            RectTransform head = UIKit.Child(parent, $"{branch}Title", 96);
            Icon icon = branch == ResearchBranch.Nature ? Icon.Leaf : branch == ResearchBranch.Community ? Icon.Colonists : Icon.Star;
            UIKit.IconImage(UIKit.Pinned(head, "Icon", new Vector2(0, 0.5f), new Vector2(60, 60), new Vector2(4, 4)), icon);
            branchTitles[branch] = UIKit.Label(UIKit.Anchored(head, "Text", Vector2.zero, Vector2.one, 80, 0, 0, 0), "", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true);
            foreach (ResearchItem item in economy.Research.Settings.GetItemsInBranch(branch))
            {
                cards.Add(new ItemCard(parent, item, this));
            }
        }

        private void Update()
        {
            ResearchLab lab = economy.Research;
            ColonyEconomyModel model = economy.Model;
            if (lab == null || model == null || shell == null)
            {
                return;
            }

            bool open = lab.IsOpen(model);
            closedCard.gameObject.SetActive(!open);
            statusCard.gameObject.SetActive(open);
            branches.gameObject.SetActive(open);
            int ready = open ? cards.Count(c => GetItemState(lab, c.Item, model) == ItemState.Ready) : 0;
            bool choosing = lab.GetCommunityOffer().Count > 0;
            shell.SetBadge(UITab.Research, !open ? null : choosing ? "!" : lab.Current == null && ready > 0 ? ready.ToString() : null);
            if (!open)
            {
                UIKit.TrySetText(closedText, $"The Research Lab opens at {model.GetLevel(lab.Settings.RequiredLevel).displayName}");
                return;
            }

            UpdateStatus(lab, model, ready, choosing);
            UpdateBranchTitles(lab);
            foreach (ItemCard card in cards)
            {
                card.Refresh(lab, model);
            }

            UpdateChoice(lab);
        }

        private void UpdateBranchTitles(ResearchLab lab)
        {
            foreach (ResearchBranch branch in branchTitles.Keys)
            {
                int total = lab.Settings.GetItemsInBranch(branch).Count();
                int done = lab.Settings.GetItemsInBranch(branch).Count(i => lab.IsDone(i.id));
                UIKit.TrySetText(branchTitles[branch], $"{branch}  <color={Theme.Tag(Theme.FaintText)}><size={Theme.Body}>{done}/{total}</size></color>\n" +
                                                $"<size={Theme.Small}><color={Theme.Tag(Theme.SoftText)}>{FormatBranchReward(lab, branch)}</color></size>");
            }
        }

        // check:allow one-thing choosing only picks which idle status message shows
        private void UpdateStatus(ResearchLab lab, ColonyEconomyModel model, int ready, bool choosing)
        {
            double speed = model.Modifiers.ResearchSpeedMultiplier;
            if (lab.Current != null)
            {
                statusIcon.sprite = Icons.Get(Icon.Flask);
                UIKit.TrySetText(statusTitle, $"Studying {lab.Current.displayName}");
                string left = ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(lab.GetSecondsLeft(speed)));
                UIKit.TrySetText(statusLine, $"{lab.CurrentFraction * 100:0}% · {left} left{(speed > 1.0001 ? $" · speed x{speed:0.00}" : "")}");
                statusBar.gameObject.SetActive(true);
                statusBar.Value = (float)lab.CurrentFraction;
                return;
            }

            statusBar.gameObject.SetActive(false);
            statusIcon.sprite = Icons.Get(choosing ? Icon.Colonists : ready > 0 ? Icon.Sparkle : Icon.Check);
            UIKit.TrySetText(statusTitle, choosing ? "Choose a community building!" : ready > 0 ? "The lab is free" : "Nothing to study right now");
            UIKit.TrySetText(statusLine, choosing ? "Community is finished. Pick one below."
                : ready > 0 ? $"{ready} {(ready == 1 ? "study is" : "studies are")} ready. Tap Study to start one."
                : "Earn more credits, or finish a branch, to study more.");
        }

        private static string FormatBranchReward(ResearchLab lab, ResearchBranch branch)
        {
            switch (branch)
            {
                case ResearchBranch.Nature:
                    return lab.IsBranchDone(branch) ? $"Built: {lab.Settings.NatureBuilding.displayName}" : $"Finish all to build the {lab.Settings.NatureBuilding.displayName}";
                case ResearchBranch.Discovery:
                    return lab.IsBranchDone(branch) ? $"Built: {lab.Settings.DiscoveryBuilding.displayName}" : $"Finish all to build the {lab.Settings.DiscoveryBuilding.displayName}";
                default:
                    return lab.CommunityBuilding != null ? $"Built: {lab.CommunityBuilding.displayName}"
                        : lab.IsBranchDone(branch) ? "Choose a building below" : "Finish all to choose 1 of 3 community buildings";
            }
        }

        private void UpdateChoice(ResearchLab lab)
        {
            IReadOnlyList<SpecialBuilding> offer = lab.GetCommunityOffer();
            string key = string.Join(",", offer.Select(b => b.id));
            if (key == shownChoice)
            {
                return;
            }

            shownChoice = key;
            for (int i = choiceSection.childCount - 1; i >= 0; i--)
            {
                Destroy(choiceSection.GetChild(i).gameObject);
            }

            foreach (SpecialBuilding offered in offer)
            {
                SpecialBuilding building = offered;
                RectTransform card = UIKit.Child(choiceSection, offered.id, 150);
                UIKit.Card(card, Theme.CardRaised, 32f, Theme.Violet);
                UIKit.IconTile(UIKit.Pinned(card, "Tile", new Vector2(0, 0.5f), new Vector2(100, 100), new Vector2(22, 0)), Icon.House, Theme.Violet, 26f, 16f);
                UIKit.Label(UIKit.Anchored(card, "Name", new Vector2(0, 0.5f), Vector2.one, 144, 0, 250, 18), offered.displayName, Theme.Body, Theme.Cream,
                    TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
                UIKit.Label(UIKit.Anchored(card, "Effects", Vector2.zero, new Vector2(1, 0.5f), 144, 16, 250, 4),
                    string.Join(", ", offered.effects.Select(e => e.Describe())), Theme.Small, Theme.SoftText, TextAlignmentOptions.TopLeft);
                RectTransform choose = UIKit.Pinned(card, "Choose", new Vector2(1, 0.5f), new Vector2(210, 104), new Vector2(-22, 0));
                UIKit.Primary(choose, "Choose", () =>
                {
                    if (economy.TryChooseCommunityBuilding(building.id))
                    {
                        shell.ShowCelebration($"{building.displayName} built!", string.Join(", ", building.effects.Select(e => e.Describe())), Icon.House);
                    }
                }, Theme.Body);
                Juice.PlayPopIn(card);
            }
        }

        // ─── states ──────────────────────────────────────────────────────

        public static ItemState GetItemState(ResearchLab lab, ResearchItem item, ColonyEconomyModel model)
        {
            if (lab.IsDone(item.id)) return ItemState.Done;
            if (lab.Current == item) return ItemState.Studying;
            return lab.CanStart(item, model) ? ItemState.Ready : ItemState.Locked;
        }

        /*
        ┌─ ResearchPanel ─────────────────────────────────
        │  says in a few words why a locked item can't start
        ├─ example ───────────────────────────────────────
        │      240 credits short  →  "Needs 240 more credits"
        */
        public static string FormatLockedReason(ResearchLab lab, ResearchItem item, ColonyEconomyModel model)
        {
            if (!lab.IsOpen(model)) return $"Opens at {model.GetLevel(lab.Settings.RequiredLevel).displayName}";
            ResearchItem next = lab.FindNextInBranch(item.branch);
            if (next != item && next != null) return $"Needs {next.displayName} first";
            if (lab.Current != null) return $"Lab busy with {lab.Current.displayName}";
            if (model.Credits < item.cost) return $"Needs {ColonyHUD.FormatNumber(System.Math.Ceiling(item.cost - model.Credits))} more credits";
            return lab.DescribeWhyBlocked(item, model).TrimEnd('.');
        }

        // One item: state badge, name with a state tag, effects, and a bar,
        // a reason or a Study button depending on the state.
        /*
        ┏━ ItemCard ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  shows one research item in one of four looks
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Item   ResearchItem
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Refresh()   →  void
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      ResearchPanel   one per item
        */
        private sealed class ItemCard
        {
            public readonly ResearchItem Item;
            private readonly ResearchPanel panel;
            private readonly RectTransform cardRect;
            private readonly CanvasGroup group;
            private readonly Image back;
            private readonly Image border;
            private readonly Image badge;
            private readonly Image badgeIcon;
            private readonly RectTransform tag;
            private readonly Image tagBack;
            private readonly Image tagIcon;
            private readonly TextMeshProUGUI tagText;
            private readonly TextMeshProUGUI line;
            private readonly ProgressBar bar;
            private readonly RectTransform text;
            private readonly RectTransform study;
            private readonly Button studyButton;
            private readonly TextMeshProUGUI studyPrice;
            private ItemState shown = (ItemState)(-1);

            public ItemCard(RectTransform parent, ResearchItem item, ResearchPanel panel)
            {
                Item = item;
                this.panel = panel;
                cardRect = UIKit.Child(parent, item.id, 160);
                group = cardRect.gameObject.AddComponent<CanvasGroup>();
                back = UIKit.Card(cardRect, Theme.Card, 32f);
                border = cardRect.Find("Border").GetComponent<Image>();

                RectTransform badgeRect = UIKit.Pinned(cardRect, "Badge", new Vector2(0, 0.5f), new Vector2(96, 96), new Vector2(22, 0));
                badge = UIKit.Dot(badgeRect, Theme.Mint);
                badgeIcon = UIKit.IconImage(UIKit.Fill(badgeRect, "Icon", 18), Icon.Check);

                text = UIKit.Anchored(cardRect, "Text", Vector2.zero, Vector2.one, 138, 18, 250, 18);
                UIKit.Label(UIKit.Anchored(text, "Name", new Vector2(0, 1), new Vector2(1, 1), 0, -44, 0, 0), item.displayName, Theme.Body,
                    Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                UIKit.Label(UIKit.Anchored(text, "Effects", new Vector2(0, 1), new Vector2(1, 1), 0, -84, 0, 46),
                    string.Join(", ", item.effects.Select(e => e.Describe())), Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft,
                    wrap: false);
                line = UIKit.Label(UIKit.Anchored(text, "Line", Vector2.zero, new Vector2(1, 0), 0, 0, 0, -36), "", Theme.Small, Theme.FaintText,
                    TextAlignmentOptions.MidlineLeft, wrap: false);
                bar = UIKit.Bar(UIKit.Anchored(text, "Bar", Vector2.zero, new Vector2(1, 0), 0, 12, 150, -26), Theme.Sun, null, 7f);

                tag = UIKit.Pinned(cardRect, "Tag", new Vector2(1, 1), new Vector2(186, 50), new Vector2(-24, -20));
                tagBack = UIKit.Rounded(tag, Theme.Mint, 25f);
                tagIcon = UIKit.IconImage(UIKit.Pinned(tag, "Icon", new Vector2(0, 0.5f), new Vector2(34, 34), new Vector2(10, 0)), Icon.Check, true);
                tagText = UIKit.Label(UIKit.Anchored(tag, "Text", Vector2.zero, Vector2.one, 48, 4, 12, 4), "", Theme.Small, Theme.NightDeep,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);

                study = UIKit.Pinned(cardRect, "Study", new Vector2(1, 0.5f), new Vector2(214, 124), new Vector2(-22, 0));
                studyButton = UIKit.Button(study, null, 0, Theme.Coral, () => panel.StartStudy(item, study));
                UIKit.Label(UIKit.Anchored(study, "Caption", new Vector2(0, 0.5f), Vector2.one, 10, 0, 10, 12), "Study", Theme.Body,
                    Theme.NightDeep, TextAlignmentOptions.Bottom, heading: true, wrap: false);
                RectTransform price = UIKit.Anchored(study, "Price", Vector2.zero, new Vector2(1, 0.5f), 10, 14, 10, 0);
                UIKit.IconImage(UIKit.Pinned(price, "Icon", new Vector2(0, 0.5f), new Vector2(36, 36), new Vector2(8, 0)), Icon.Credits);
                studyPrice = UIKit.Label(UIKit.Anchored(price, "Text", Vector2.zero, Vector2.one, 50, 0, 4, 0),
                    ColonyHUD.FormatNumber(item.cost), Theme.Body, Theme.NightDeep, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                studyButton.GetComponent<ButtonLook>().Refresh();
                studyButton.GetComponent<PressBounce>().OnRefused = () =>
                    panel.shell.ShowToast(FormatLockedReason(panel.economy.Research, item, panel.economy.Model) + ".", Icon.Lock);
            }

            public void Refresh(ResearchLab lab, ColonyEconomyModel model)
            {
                ItemState state = GetItemState(lab, Item, model);
                if (state != shown)
                {
                    bool finished = shown == ItemState.Studying && state == ItemState.Done;
                    shown = state;
                    ApplyStateStyle(state);
                    if (finished)
                    {
                        Juice.PlayPop(cardRect, 0.06f);
                        Juice.PlayPopIn(badge.transform);
                    }
                }

                double speed = model.Modifiers.ResearchSpeedMultiplier;
                switch (state)
                {
                    case ItemState.Done:
                        UIKit.TrySetText(line, "Studied. The bonus is working.");
                        break;
                    case ItemState.Studying:
                        bar.Value = (float)lab.CurrentFraction;
                        UIKit.TrySetText(line, $"{ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(lab.GetSecondsLeft(speed)))} left");
                        break;
                    case ItemState.Ready:
                        UIKit.TrySetText(line, $"Takes {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(Item.StudySeconds / speed))}");
                        break;
                    default:
                        UIKit.TrySetText(line, $"Locked: {FormatLockedReason(lab, Item, model)}");
                        // Show the price too when only credits are missing.
                        bool onlyCredits = lab.FindNextInBranch(Item.branch) == Item && lab.Current == null;
                        study.gameObject.SetActive(onlyCredits);
                        tag.gameObject.SetActive(!onlyCredits);
                        text.offsetMax = new Vector2(onlyCredits ? -250 : -28, text.offsetMax.y);
                        break;
                }

                studyButton.interactable = state == ItemState.Ready;
            }

            // check:allow one-thing maps one item state onto every part of the card
            private void ApplyStateStyle(ItemState state)
            {
                Color accent;
                Icon icon;
                string word;
                switch (state)
                {
                    case ItemState.Done: accent = Theme.Mint; icon = Icon.Check; word = "Done"; break;
                    case ItemState.Studying: accent = Theme.Sun; icon = Icon.Flask; word = "Studying"; break;
                    case ItemState.Ready: accent = Theme.Coral; icon = Icon.Sparkle; word = "Ready"; break;
                    default: accent = Theme.SoftText; icon = Icon.Lock; word = "Locked"; break;
                }

                group.alpha = state == ItemState.Locked ? 0.62f : state == ItemState.Done ? 0.85f : 1f;
                back.color = state == ItemState.Ready ? Theme.CardRaised : state == ItemState.Studying ? Theme.Hex("#2a5246") : Theme.Card;
                border.color = state == ItemState.Locked ? Theme.Line : Theme.WithAlpha(accent, state == ItemState.Done ? 0.45f : 0.9f);
                badge.color = Theme.WithAlpha(accent, state == ItemState.Locked ? 0.15f : 0.25f);
                badgeIcon.sprite = Icons.Get(icon);
                bool locked = state == ItemState.Locked;
                tagBack.color = locked ? Theme.Disabled : accent;
                tagIcon.sprite = Icons.Get(icon, true);
                tagIcon.color = locked ? Theme.Cream : Theme.NightDeep;
                tagText.color = locked ? Theme.Cream : Theme.NightDeep;
                UIKit.TrySetText(tagText, word);
                line.color = state == ItemState.Locked ? Theme.SoftText : state == ItemState.Done ? Theme.Mint : Theme.FaintText;
                // While studying, the bar takes the line's place and the time left sits at its right end.
                line.alignment = state == ItemState.Studying ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;

                bool showStudy = state == ItemState.Ready;
                study.gameObject.SetActive(showStudy);
                tag.gameObject.SetActive(!showStudy);
                bar.gameObject.SetActive(state == ItemState.Studying);
                text.offsetMax = new Vector2(showStudy ? -250 : -220, text.offsetMax.y);
                if (state == ItemState.Studying)
                {
                    bar.SetValueInstantly(0);
                }
            }
        }

        private void StartStudy(ResearchItem item, RectTransform from)
        {
            if (economy.TryStartResearch(item))
            {
                shell.ShowFloatingText(from.position, "Studying!", Theme.Sun, Theme.Body);
            }
        }

        // ─── text, static so the tests can check it ──────────────────────

        public static string FormatButtonText(ResearchLab lab, ColonyEconomyModel model)
        {
            if (!lab.IsOpen(model))
            {
                return $"Research Lab opens at {model.GetLevel(lab.Settings.RequiredLevel).displayName}";
            }

            if (lab.Current != null)
            {
                string left = ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(lab.GetSecondsLeft(model.Modifiers.ResearchSpeedMultiplier)));
                return $"Research Lab: {lab.Current.displayName} {lab.CurrentFraction * 100:0}%, {left} left";
            }

            return lab.GetCommunityOffer().Count > 0 ? "Research Lab: choose a community building!" : "Research Lab: pick something to study";
        }

        public static string FormatIntroText(ResearchLab lab, ColonyEconomyModel model)
        {
            double speed = model.Modifiers.ResearchSpeedMultiplier;
            string pace = speed > 1.0001 ? $" Research speed x{speed:0.00}." : "";
            return $"Colonists study one thing at a time, even while you're away. Research starts over when you drift.{pace}";
        }

        public static string FormatBranchTitle(ResearchLab lab, ResearchBranch branch)
        {
            int total = lab.Settings.GetItemsInBranch(branch).Count();
            int done = lab.Settings.GetItemsInBranch(branch).Count(i => lab.IsDone(i.id));
            string reward;
            switch (branch)
            {
                case ResearchBranch.Nature:
                    reward = lab.IsBranchDone(branch) ? $"built: {lab.Settings.NatureBuilding.displayName}" : $"finish to build the {lab.Settings.NatureBuilding.displayName}";
                    break;
                case ResearchBranch.Discovery:
                    reward = lab.IsBranchDone(branch) ? $"built: {lab.Settings.DiscoveryBuilding.displayName}" : $"finish to build the {lab.Settings.DiscoveryBuilding.displayName}";
                    break;
                default:
                    reward = lab.CommunityBuilding != null ? $"built: {lab.CommunityBuilding.displayName}"
                        : lab.IsBranchDone(branch) ? "choose one below" : "finish to choose 1 of 3 community buildings";
                    break;
            }

            return $"{branch} {done}/{total}  <size=24><color=#555555>{reward}</color></size>";
        }

        /*
        ┌─ ResearchPanel ─────────────────────────────────
        │  writes an item row: state, name, effects, cost when next
        ├─ example ───────────────────────────────────────
        │      studied item  →  a done row without cost or time
        */
        public static string FormatItemLabel(ResearchLab lab, ResearchItem item, ColonyEconomyModel model)
        {
            string effects = string.Join(", ", item.effects.Select(e => e.Describe()));
            if (lab.IsDone(item.id))
            {
                return $"<b>{item.displayName}</b>  done: {effects}";
            }

            if (lab.Current == item)
            {
                string left = ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(lab.GetSecondsLeft(model.Modifiers.ResearchSpeedMultiplier)));
                return $"<b>{item.displayName}</b>  studying {lab.CurrentFraction * 100:0}%, {left} left: {effects}";
            }

            string time = ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(item.StudySeconds / model.Modifiers.ResearchSpeedMultiplier));
            return $"<b>{item.displayName}</b>  {ColonyHUD.FormatNumber(item.cost)} credits, {time}: {effects}";
        }

        public static string FormatBuildingChoiceText(SpecialBuilding building) =>
            $"<b>{building.displayName}</b>\n{string.Join(", ", building.effects.Select(e => e.Describe()))}";
    }
}
