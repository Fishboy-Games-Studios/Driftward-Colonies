/*
╔═ DriftPanel.cs ═══════════════════════════════════════════════════════════════════════
║  ui · drifting
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame and MoneyLoopTest scenes  →  Drift tab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Driftward.Drift;
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ DriftPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds the Drift tab: next planet, Road So Far, council
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy   ColonyEconomy
    ┃      canvas    RectTransform   the shell is built on it
    ┃      shell     UIShell
    ┃      picked    List<Leader>    chosen in the council draw
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FormatRoadSoFarText(DriftProgress, ColonyEconomyModel)  →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class DriftPanel : MonoBehaviour
    {
        private const int RoadSectionOrder = 20;
        private const int CouncilSectionOrder = 30;
        private const int SecondsPerMinute = 60;
        private const int PercentPerWhole = 100;
        private const int FullTurnInPi = 2;

        private const float MiddleAnchor = 0.5f;
        private const int CardPadding = 28;
        private const float CardRadius = 32f;
        private const int LineGapBelowMiddle = 4;

        private const int HeroCardHeight = 360;
        private const float HeroCardRadius = 36f;
        private const float HeroBorderAlpha = 0.7f;
        private const int PlanetTileSize = 140;
        private const float PlanetGlowAlpha = 0.18f;
        private const int PlanetIconMargin = 14;
        private const float BobSeconds = 2f;
        private const float BobHeight = 4f;
        private const int HeroTextLeft = 194;
        private const int HeroTextRight = 30;
        private const int HeroTitleBottom = -96;
        private const int HeroTitleTop = 34;
        private const int HeroBodyBottom = 150;
        private const int HeroBodyTop = 98;
        private const int DriftButtonTop = -136;

        private const int BonusCardHeight = 150;
        private const float BonusBorderAlpha = 0.5f;
        private const int BonusIconSize = 76;
        private const int BonusTextLeft = 128;
        private const int BonusTitleTop = 20;
        private const int BonusEffectsBottom = 16;

        private const int ColonyCardHeight = 130;
        private const int ColonyTileSize = 90;
        private const int ColonyTileLeft = 22;
        private const float ColonyTileRadius = 24f;
        private const float ColonyTileInset = 14f;
        private const int ColonyTextLeft = 132;
        private const int ColonyTitleTop = 14;
        private const int ColonyLineBottom = 14;
        private const int CurrentColonyTitleRight = 190;

        private const int HereTagWidth = 150;
        private const int RarityTagWidth = 196;
        private const int TagHeight = 46;
        private const float TagRadius = 23f;
        private const int TagTextMargin = 4;
        private const int CornerInsetX = 22;
        private const int CornerInsetY = 18;

        private const int EmptyCouncilHeight = 120;
        private const int LeaderCardHeight = 168;
        private const float LeaderBorderAlpha = 0.8f;
        private const int LegendaryGlowMargin = -6;
        private const float LegendaryGlowAlpha = 0.35f;
        private const float LegendaryGlowRadius = 38f;
        private const int StripeWidth = 16;
        private const float StripeRadius = 8f;
        private const int LeaderTileSize = 96;
        private const int LeaderTileLeft = 34;
        private const float LeaderTileRadius = 26f;
        private const float LeaderTileInset = 16f;
        private const int LeaderTextLeft = 150;
        private const int LeaderNameBottom = -62;
        private const int LeaderNameRight = 230;
        private const int LeaderNameTop = 16;
        private const int LeaderBonusBottom = 50;
        private const int LeaderBonusTop = 66;
        private const int LeaderDrawbackBottom = 14;
        private const int LeaderDrawbackTop = -46;

        private const float DrawPopupWidth = 1000f;
        private const int DrawTitleHeight = 76;
        private const int DrawIntroHeight = 116;
        private const int CheckSize = 64;
        private const int PickedTextHeight = 50;

        private const int SectionTitleHeight = 80;
        private const int SectionIconSize = 56;
        private const int SectionIconOffsetX = 4;
        private const int SectionIconOffsetY = 6;
        private const int SectionTextLeft = 76;

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private UIShell shell;
        private TextMeshProUGUI heroTitle;
        private TextMeshProUGUI heroBody;
        private Button driftButton;
        private RectTransform driftRect;
        private RectTransform road;
        private RectTransform council;
        private string shownRoad = "";
        private RectTransform popup;
        private readonly List<Leader> picked = new List<Leader>();
        private TextMeshProUGUI pickedText;

        private void Start()
        {
            if (canvas == null || economy == null || economy.Drift == null)
            {
                enabled = false;
                return;
            }

            shell = UIShell.GetOrCreate(canvas);
            RectTransform top = shell.AddSection(UITab.Drift, 0, "Drift");
            ResearchPanel.BuildHeader(top, "Drift", Icon.Planet);
            BuildHero(top);

            road = shell.AddSection(UITab.Drift, RoadSectionOrder, "RoadSoFar");
            council = shell.AddSection(UITab.Drift, CouncilSectionOrder, "Council");
        }

        private void BuildHero(RectTransform parent)
        {
            RectTransform card = UIKit.Child(parent, "NextPlanet", HeroCardHeight);
            UIKit.Card(card, Theme.CardRaised, HeroCardRadius, Theme.WithAlpha(Theme.Coral, HeroBorderAlpha));
            RectTransform tile = UIKit.Pinned(card, "Planet", new Vector2(0, 1), new Vector2(PlanetTileSize, PlanetTileSize), new Vector2(CardPadding, -CardPadding));
            UIKit.Dot(tile, Theme.WithAlpha(Theme.Mint, PlanetGlowAlpha));
            UIKit.IconImage(UIKit.Fill(tile, "Icon", PlanetIconMargin), Icon.Planet);
            Tween.Run(tile, "bob", BobSeconds, k => tile.anchoredPosition = new Vector2(CardPadding, -CardPadding + Mathf.Sin(k * Mathf.PI * FullTurnInPi) * BobHeight), Ease.ApplyLinear);
            heroTitle = UIKit.Label(UIKit.Anchored(card, "Title", new Vector2(0, 1), new Vector2(1, 1), HeroTextLeft, HeroTitleBottom, HeroTextRight, HeroTitleTop), "", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            heroBody = UIKit.Label(UIKit.Anchored(card, "Body", new Vector2(0, 0), new Vector2(1, 1), HeroTextLeft, HeroBodyBottom, HeroTextRight, HeroBodyTop), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
            driftRect = UIKit.Anchored(card, "DriftButton", new Vector2(0, 0), new Vector2(1, 0), CardPadding, CardPadding, CardPadding, DriftButtonTop);
            driftButton = UIKit.Primary(driftRect, "Drift", OpenDraw);
            driftButton.GetComponent<PressBounce>().OnRefused = () => shell.ShowToast(economy.Drift.DescribeDriftRequirement(economy.Model), Icon.Lock);
        }

        private void Update()
        {
            DriftProgress drift = economy.Drift;
            ColonyEconomyModel model = economy.Model;
            if (model == null || drift == null || shell == null)
            {
                return;
            }

            bool can = drift.CanDrift(model);
            string next = drift.Settings.GetPlanetName(drift.PlanetIndex + 1);
            UIKit.TrySetText(heroTitle, $"Next stop: {next}");
            UIKit.TrySetText(heroBody, can
                ? $"Found a new colony on {next}, {ColonyGoals.GetArticle(drift.NextPlanet.displayName)} {drift.NextPlanet.displayName} world. {model.LevelName} stays behind and gives a lasting bonus. Crystals come with you."
                : $"Reach {model.GetLevel(drift.Settings.MinLevelToDrift).displayName} to drift. Your colony is {ColonyGoals.GetArticle(model.LevelName)} {model.LevelName} now.");
            driftButton.interactable = can;
            UIKit.SetLabel(driftButton, can ? $"Drift to {next}" : drift.DescribeDriftRequirement(model).TrimEnd('.'));
            shell.SetBadge(UITab.Drift, can ? "!" : null);

            string key = $"{drift.PastColonies.Count}|{drift.Council.Count}|{model.LevelName}|{model.ProjectsDone}|{(int)(model.SecondsPlayed / SecondsPerMinute)}";
            if (key != shownRoad)
            {
                shownRoad = key;
                BuildRoad(drift, model);
                BuildCouncil(drift);
            }
        }

        // ─── the Road So Far ─────────────────────────────────────────────

        private void BuildRoad(DriftProgress drift, ColonyEconomyModel model)
        {
            RemoveChildren(road);
            BuildSectionTitle(road, "The Road So Far", Icon.Flag);
            int colonyNumber = 1;
            foreach (PastColony pastColony in drift.PastColonies)
            {
                string research = pastColony.ResearchDone > 0 ? $" · {pastColony.ResearchDone} research" : "";
                BuildPastColonyCard(road, $"Colony {colonyNumber++}: {pastColony.PlanetName}",
                    $"{model.GetLevel(pastColony.LevelReached).displayName} · {pastColony.ProjectsDone} terraformed{research} · {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(pastColony.SecondsPlayed))}");
            }

            BuildCurrentColonyCard(road, $"Colony {colonyNumber}: {drift.PlanetName}",
                $"{model.LevelName} · {model.ProjectsDone} terraformed · {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(model.SecondsPlayed))}");

            List<ColonyEffect> legacy = drift.GetLegacyBonus().GetEffects();
            RectTransform bonus = UIKit.Child(road, "LastingBonus", BonusCardHeight);
            UIKit.Card(bonus, Theme.Card, CardRadius, Theme.WithAlpha(Theme.Sun, BonusBorderAlpha));
            UIKit.IconImage(UIKit.Pinned(bonus, "Icon", new Vector2(0, MiddleAnchor), new Vector2(BonusIconSize, BonusIconSize), new Vector2(CardPadding, 0)), Icon.Sparkle);
            UIKit.Label(UIKit.Anchored(bonus, "Title", new Vector2(0, MiddleAnchor), Vector2.one, BonusTextLeft, 0, CardPadding, BonusTitleTop), "Lasting bonus from past colonies",
                Theme.Body, Theme.Sun, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(bonus, "Effects", Vector2.zero, new Vector2(1, MiddleAnchor), BonusTextLeft, BonusEffectsBottom, CardPadding, LineGapBelowMiddle),
                legacy.Count > 0 ? string.Join(", ", legacy.Select(e => e.Describe())) : "None yet. Drift to start one.", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
        }

        private static void BuildPastColonyCard(RectTransform parent, string title, string line)
        {
            BuildColonyCard(parent, title, line, Theme.Card, Theme.Line, Icon.Planet, Theme.Mint, CardPadding);
        }

        private static void BuildCurrentColonyCard(RectTransform parent, string title, string line)
        {
            RectTransform card = BuildColonyCard(parent, title, line, Theme.CardRaised, Theme.Coral, Icon.Home, Theme.Coral, CurrentColonyTitleRight);
            RectTransform tag = UIKit.Pinned(card, "Here", new Vector2(1, 1), new Vector2(HereTagWidth, TagHeight), new Vector2(-CornerInsetX, -CornerInsetY));
            UIKit.Rounded(tag, Theme.Coral, TagRadius);
            UIKit.Label(UIKit.Fill(tag, "Text", TagTextMargin), "You're here", Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center, heading: true,
                wrap: false);
        }

        /*
        ┌─ DriftPanel ────────────────────────────────────
        │  builds the card every colony on the road uses
        ├─ in ────────────────────────────────────────────
        │      parent           RectTransform
        │      title, line      string
        │      back, border     Color           card fill, edge
        │      icon             Icon
        │      iconColor        Color
        │      titleRight       float           room kept right of title
        ├─ out ───────────────────────────────────────────
        │      RectTransform                    the card
        */
        private static RectTransform BuildColonyCard(RectTransform parent, string title, string line, Color back, Color border, Icon icon,
            Color iconColor, float titleRight)
        {
            RectTransform card = UIKit.Child(parent, "Colony", ColonyCardHeight);
            UIKit.Card(card, back, CardRadius, border);
            UIKit.IconTile(UIKit.Pinned(card, "Tile", new Vector2(0, MiddleAnchor), new Vector2(ColonyTileSize, ColonyTileSize), new Vector2(ColonyTileLeft, 0)), icon,
                iconColor, ColonyTileRadius, ColonyTileInset);
            UIKit.Label(UIKit.Anchored(card, "Title", new Vector2(0, MiddleAnchor), Vector2.one, ColonyTextLeft, 0, titleRight, ColonyTitleTop), title, Theme.Body,
                Theme.Cream, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(card, "Line", Vector2.zero, new Vector2(1, MiddleAnchor), ColonyTextLeft, ColonyLineBottom, CardPadding, LineGapBelowMiddle), line, Theme.Small, Theme.SoftText,
                TextAlignmentOptions.TopLeft, wrap: false);
            return card;
        }

        // ─── council ─────────────────────────────────────────────────────

        private void BuildCouncil(DriftProgress drift)
        {
            RemoveChildren(council);
            BuildSectionTitle(council, $"Council  <color={Theme.Tag(Theme.FaintText)}><size={Theme.Body}>{drift.Council.Count} of {drift.Seats} seats</size></color>",
                Icon.Crown);
            if (drift.Council.Count == 0)
            {
                RectTransform empty = UIKit.Child(council, "Empty", EmptyCouncilHeight);
                UIKit.Card(empty, Theme.Card, CardRadius);
                UIKit.Label(UIKit.Fill(empty, "Text", CardPadding), "No leaders yet. When you drift, you pick leaders for the new council.", Theme.Body,
                    Theme.SoftText, TextAlignmentOptions.Center);
                return;
            }

            foreach (Leader leader in drift.Council)
            {
                BuildLeaderCard(council, leader, null);
            }
        }

        /*
        ┌─ DriftPanel ────────────────────────────────────
        │  builds a leader card, tappable only when onTap is given
        ├─ in ────────────────────────────────────────────
        │      parent   RectTransform
        │      leader   Leader
        │      onTap    Action          null for a council card
        ├─ out ───────────────────────────────────────────
        │      Button                   null when onTap is null
        */
        private static Button BuildLeaderCard(RectTransform parent, Leader leader, System.Action onTap)
        {
            Color rarityColor = GetRarityColor(leader.Rarity);
            RectTransform card = UIKit.Child(parent, leader.ID, LeaderCardHeight);
            Button button = null;
            if (onTap != null)
            {
                button = UIKit.Button(card, null, 0, Theme.Card, onTap);
                card.GetComponent<Image>().pixelsPerUnitMultiplier = UISprites.GetRadiusMultiplier(CardRadius);
                UIKit.Border(card, rarityColor, CardRadius);
            }
            else
            {
                UIKit.Card(card, Theme.Card, CardRadius, Theme.WithAlpha(rarityColor, LeaderBorderAlpha));
            }

            if (leader.Rarity == Rarity.Legendary)
            {
                RectTransform glow = UIKit.Fill(card, "Glow", LegendaryGlowMargin);
                glow.SetAsFirstSibling();
                Image glowImage = UIKit.Rounded(glow, Theme.WithAlpha(Theme.Sun, LegendaryGlowAlpha), LegendaryGlowRadius);
                glow.gameObject.AddComponent<Pulse>().Target = glowImage;
            }

            RectTransform stripe = UIKit.Anchored(card, "Stripe", Vector2.zero, new Vector2(0, 1), 0, 0, -StripeWidth, 0);
            UIKit.Rounded(stripe, rarityColor, StripeRadius);
            UIKit.IconTile(UIKit.Pinned(card, "Tile", new Vector2(0, MiddleAnchor), new Vector2(LeaderTileSize, LeaderTileSize), new Vector2(LeaderTileLeft, 0)), GetRarityIcon(leader.Rarity), rarityColor, LeaderTileRadius, LeaderTileInset);
            UIKit.Label(UIKit.Anchored(card, "Name", new Vector2(0, 1), new Vector2(1, 1), LeaderTextLeft, LeaderNameBottom, LeaderNameRight, LeaderNameTop), leader.Archetype.displayName,
                Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(card, "Bonus", new Vector2(0, 0), new Vector2(1, 1), LeaderTextLeft, LeaderBonusBottom, CardPadding, LeaderBonusTop),
                string.Join(", ", leader.Bonus.Select(e => e.Describe())), Theme.Small, Theme.Mint, TextAlignmentOptions.MidlineLeft);
            UIKit.Label(UIKit.Anchored(card, "Drawback", new Vector2(0, 0), new Vector2(1, 0), LeaderTextLeft, LeaderDrawbackBottom, CardPadding, LeaderDrawbackTop),
                leader.HasDrawback ? "Drawback: " + string.Join(", ", leader.Drawback.Select(e => e.Describe())) : "No drawback",
                Theme.Small, leader.HasDrawback ? Theme.Rose : Theme.FaintText, TextAlignmentOptions.MidlineLeft, wrap: false);

            RectTransform tag = UIKit.Pinned(card, "Rarity", new Vector2(1, 1), new Vector2(RarityTagWidth, TagHeight), new Vector2(-CornerInsetX, -CornerInsetY));
            UIKit.Rounded(tag, rarityColor, TagRadius);
            UIKit.Label(UIKit.Fill(tag, "Text", TagTextMargin), leader.Rarity.ToString(), Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center,
                heading: true, wrap: false);
            if (button != null)
            {
                button.GetComponent<ButtonLook>().Refresh();
            }

            return button;
        }

        // ─── the council draw ────────────────────────────────────────────

        private void OpenDraw()
        {
            DriftProgress drift = economy.Drift;
            if (!drift.CanDrift(economy.Model))
            {
                return;
            }

            picked.Clear();
            List<Leader> draw = drift.DrawFor(economy.Model);
            int seats = drift.Settings.Council.GetSeats(drift.ColonyNumber + 1);
            (RectTransform root, RectTransform card) = shell.OpenPopup("DriftPopup", DrawPopupWidth);
            popup = root;
            UIKit.Label(UIKit.Child(card, "Title", DrawTitleHeight), $"Drift to {drift.Settings.GetPlanetName(drift.PlanetIndex + 1)}", Theme.Title, Theme.Cream,
                TextAlignmentOptions.Center, heading: true);
            double[] odds = drift.Settings.Council.GetRarityOdds(drift.GetProgressPoints(economy.Model));
            string legendary = (PercentPerWhole * odds[(int)Rarity.Legendary]).ToString("0.#", CultureInfo.InvariantCulture);
            UIKit.Label(UIKit.Child(card, "Intro", DrawIntroHeight),
                $"Pick up to {seats} leaders for the new council. Credits and buildings start over; Crystals come with you. " +
                $"<color={Theme.Tag(Theme.Sun)}>{legendary}% Legendary chance each.</color>", Theme.Small, Theme.SoftText, TextAlignmentOptions.Center);

            foreach (Leader leader in draw)
            {
                Leader cardLeader = leader;
                Button cardButton = null;
                cardButton = BuildLeaderCard(card, leader, () => OnLeaderTapped(cardLeader, cardButton, seats));
                RectTransform check = UIKit.Pinned(cardButton.transform, "Picked", new Vector2(1, 0), new Vector2(CheckSize, CheckSize), new Vector2(-CornerInsetX, CornerInsetY));
                UIKit.IconImage(check, Icon.Check);
                check.gameObject.SetActive(false);
            }

            pickedText = UIKit.Label(UIKit.Child(card, "Picked", PickedTextHeight), "", Theme.Body, Theme.Cream, TextAlignmentOptions.Center, heading: true);
            UpdatePicked(seats);
            RectTransform buttons = UIKit.Child(card, "Buttons", Theme.ButtonHeight);
            HorizontalLayoutGroup row = UIKit.Row(buttons, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            UIKit.Secondary(UIKit.Child(buttons, "Cancel"), "Not yet", () => shell.ClosePopup(root), Theme.Heading);
            UIKit.Primary(UIKit.Child(buttons, "Confirm"), "Drift!", OnDriftConfirmed);
        }

        private void OnLeaderTapped(Leader leader, Button card, int seats)
        {
            Transform check = card.transform.Find("Picked");
            if (picked.Contains(leader))
            {
                picked.Remove(leader);
                check.gameObject.SetActive(false);
                card.GetComponent<ButtonLook>().SetFill(Theme.Card);
            }
            else if (picked.Count < seats)
            {
                picked.Add(leader);
                check.gameObject.SetActive(true);
                Juice.PlayPopIn(check);
                card.GetComponent<ButtonLook>().SetFill(Theme.Hex("#2a5246"));
            }
            else
            {
                Juice.PlayShake((RectTransform)card.transform);
                shell.ShowToast($"All {seats} seats are taken. Tap a chosen leader to swap.", Icon.Crown);
            }

            UpdatePicked(seats);
        }

        private void UpdatePicked(int seats) =>
            UIKit.TrySetText(pickedText, $"Chosen {picked.Count} of {seats}");

        private void OnDriftConfirmed()
        {
            if (economy.TryDrift(picked))
            {
                shell.ClosePopup(popup);
                popup = null;
                shell.ShowTab(UITab.Colony);
            }
        }

        // ─── helpers ─────────────────────────────────────────────────────

        private static void RemoveChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }

        private static void BuildSectionTitle(RectTransform parent, string text, Icon icon)
        {
            RectTransform row = UIKit.Child(parent, "Title", SectionTitleHeight);
            UIKit.IconImage(UIKit.Pinned(row, "Icon", new Vector2(0, 0), new Vector2(SectionIconSize, SectionIconSize), new Vector2(SectionIconOffsetX, SectionIconOffsetY)), icon);
            UIKit.Label(UIKit.Anchored(row, "Text", Vector2.zero, Vector2.one, SectionTextLeft, 0, 0, 0), text, Theme.Heading, Theme.Cream,
                TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
        }

        public static Color GetRarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return Theme.Mint;
                case Rarity.Rare: return Theme.Sky;
                case Rarity.Epic: return Theme.Violet;
                case Rarity.Legendary: return Theme.Sun;
                default: return Theme.SoftText;
            }
        }

        public static Icon GetRarityIcon(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return Icon.Leaf;
                case Rarity.Rare: return Icon.Crystal;
                case Rarity.Epic: return Icon.Sparkle;
                case Rarity.Legendary: return Icon.Crown;
                default: return Icon.Colonists;
            }
        }

        /*
        ┌─ DriftPanel ────────────────────────────────────
        │  writes a leader card: name, rarity, bonus, drawback
        ├─ example ───────────────────────────────────────
        │      Legendary Gardener  →  "<b>Legendary Gardener</b>\n+70% Harvest\n<size=24>No drawback</size>"
        */
        public static string FormatLeaderCardText(Leader leader)
        {
            string plus = string.Join(", ", leader.Bonus.Select(e => e.Describe()));
            string minus = leader.HasDrawback ? "Drawback: " + string.Join(", ", leader.Drawback.Select(e => e.Describe())) : "No drawback";
            // Describe() already carries the sign, so no extra +/- here.
            return $"<b>{leader.Name}</b>\n{plus}\n<size=24>{minus}</size>";
        }

        public static string FormatDriftIntroText(DriftProgress drift, ColonyEconomyModel model, int seats)
        {
            double[] odds = drift.Settings.Council.GetRarityOdds(drift.GetProgressPoints(model));
            string legendary = (PercentPerWhole * odds[(int)Rarity.Legendary]).ToString("0.#", CultureInfo.InvariantCulture);
            return $"A small group of colonists will leave to found a new home. {model.LevelName} stays on The Road So Far and gives a lasting bonus.\n" +
                   $"Pick up to {seats} leaders for the new council. Crystals come with you; credits and buildings start over.\n" +
                   $"<size=24>Each leader has a {legendary}% chance to be Legendary. Staying longer and growing bigger raises it.</size>";
        }

        /*
        ┌─ DriftPanel ────────────────────────────────────
        │  lists past colonies, their total bonus, the council
        ├─ example ───────────────────────────────────────
        │      no past colonies  →  "No colonies left behind yet. Reach Village to drift…" …
        */
        public static string FormatRoadSoFarText(DriftProgress drift, ColonyEconomyModel model)
        {
            StringBuilder text = new StringBuilder();
            WriteColonies(text, drift, model);
            WriteLegacyBonus(text, drift);
            WriteCouncil(text, drift);
            return text.ToString();
        }

        private static void WriteColonies(StringBuilder text, DriftProgress drift, ColonyEconomyModel model)
        {
            if (drift.PastColonies.Count == 0)
            {
                text.AppendLine("No colonies left behind yet. Reach Village to drift to the next planet.\n");
            }

            int colonyNumber = 1;
            foreach (PastColony pastColony in drift.PastColonies)
            {
                string level = model != null ? model.GetLevel(pastColony.LevelReached).displayName : $"level {pastColony.LevelReached}";
                text.AppendLine($"<b>Colony {colonyNumber++}: {pastColony.PlanetName}</b>");
                string research = pastColony.ResearchDone > 0 ? $", {pastColony.ResearchDone} research" : "";
                text.AppendLine($"   {level}, {pastColony.ProjectsDone} terraforming done{research}, {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(pastColony.SecondsPlayed))}");
            }

            if (model != null)
            {
                text.AppendLine($"<b>Colony {colonyNumber}: {drift.PlanetName}</b> (here now)");
                text.AppendLine($"   {model.LevelName}, {model.ProjectsDone} terraforming done, {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(model.SecondsPlayed))}");
            }
        }

        private static void WriteLegacyBonus(StringBuilder text, DriftProgress drift)
        {
            List<ColonyEffect> legacy = drift.GetLegacyBonus().GetEffects();
            text.AppendLine();
            text.AppendLine("<b>Lasting bonus from past colonies</b>");
            text.AppendLine(legacy.Count > 0 ? "   " + string.Join(", ", legacy.Select(e => e.Describe())) : "   None yet");
        }

        private static void WriteCouncil(StringBuilder text, DriftProgress drift)
        {
            text.AppendLine();
            text.AppendLine($"<b>Council</b> ({drift.Council.Count} of {drift.Seats} seats)");
            if (drift.Council.Count == 0)
            {
                text.AppendLine("   Empty. Leaders join when you drift.");
            }

            foreach (Leader leader in drift.Council)
            {
                text.AppendLine("   " + leader.Describe());
            }
        }
    }
}
