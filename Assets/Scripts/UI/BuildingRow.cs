/*
╔═ BuildingRow.cs ══════════════════════════════════════════════════════════════════════
║  ui · buildings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyHUD  →  one card per building
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ BuildingRow ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows one building card: icon, flows, status, bonus bar, Buy
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Height         const float       236
    ┃      economy        ColonyEconomy     set by Create or SetBuilding
    ┃      shell          UIShell
    ┃      index          int               -1 until bound
    ┃      nameText       TextMeshProUGUI   "???" while locked
    ┃      statusText     TextMeshProUGUI
    ┃      milestoneBar   ProgressBar       hidden while locked
    ┃      buyButton      Button            price and caption on it
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Create(RectTransform, ColonyEconomy, UIShell, int)  →  BuildingRow
    ┃      FormatFlowLine(BuildingDefinition)                  →  string
    ┃      FormatNeededByLine(ColonyEconomyModel, int)         →  string
    ┃      FormatLockedLine(ColonyEconomyModel, int)           →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyHUD   one per building, through Create
    */
    public class BuildingRow : MonoBehaviour
    {
        public const float Height = 236f;

        private const float CardRadius = 34f;
        private const float MiddleAnchor = 0.5f;

        private const int TileSize = 136;
        private const int TileOffsetX = 22;
        private const int TileOffsetY = 6;
        private const float TileRadius = 30f;
        private const int TileIconMargin = 18;

        private const int CountBadgeWidth = 112;
        private const int CountBadgeHeight = 46;
        private const int CountBadgeOffsetX = 34;
        private const int CountBadgeOffsetY = 18;
        private const float CountBadgeRadius = 23f;
        private const int CountTextMargin = 4;

        private const int UpgradePillWidth = 156;
        private const int UpgradePillHeight = 54;
        private const int UpgradePillOffsetX = 12;
        private const int UpgradePillOffsetY = -4;

        private const int TextAreaLeft = 180;
        private const int TextAreaInset = 18;
        private const int TextAreaRightBesideBuy = 272;
        private const int TextAreaRightAlone = 28;
        private const int NameBottomDepth = 50;
        private const int FlowRowTopDepth = 56;
        private const int FlowRowBottomDepth = 104;
        private const int FlowChipSpacing = 6;
        private const int StatusTopDepth = 106;
        private const int StatusBottomDepth = 148;
        private const int MilestoneBottomHeight = 18;
        private const int MilestoneTopHeight = 50;
        private const int MilestoneBarHeight = 14;
        private const float MilestoneBarRadius = 7f;

        private const int BuyWidth = 236;
        private const int BuyHeight = 168;
        private const int BuyOffsetX = -20;
        private const int BuyOffsetY = 3;
        private const int BuySideInset = 12;
        private const int CaptionBottomInset = 6;
        private const int CaptionTopInset = 18;
        private const int PriceBottomInset = 20;
        private const int PriceTopInset = 4;
        private const int PriceIconSize = 42;
        private const int PriceIconOffsetX = 8;
        private const int PriceTextLeft = 54;
        private const int PriceTextRight = 4;

        private const int FlowLabelHeight = 40;
        private const int EachLabelWidth = 110;
        private const int ArrowWidth = 34;
        private const int ChipHeight = 42;
        private const int ChipIconSpace = 46;
        private const int ChipCharacterWidth = 16;
        private const int ChipEndPadding = 14;
        private const float ChipBackAlpha = 0.6f;
        private const float ChipRadius = 21f;
        private const int ChipIconSize = 32;
        private const int ChipIconOffsetX = 7;
        private const int ChipTextLeft = 42;
        private const int ChipTextVerticalInset = 2;
        private const int ChipTextRight = 8;

        private const int NotForSaleState = 2;
        private const float TileBackAlpha = 0.22f;
        private const float LockedAlpha = 0.62f;
        private const float LockedTileBackAlpha = 0.12f;
        private const float UpgradePopAmount = 0.08f;
        private const float TilePopAmount = 0.14f;
        private const float CountBadgePopAmount = 0.3f;
        private const float BonusPopAmount = 0.05f;
        private const int BonusTextRiseY = 40;

        private const double FullEfficiency = 0.999;
        private const int PercentScale = 100;
        private const int OneDecimalLimit = 100;
        private const double WholeNumberTolerance = 0.05;
        private const double RoundingNudge = 1e-9;

        private const int CreditEarnerMaxNames = 2;
        private const int MaxNames = 3;

        private ColonyEconomy economy;
        private UIShell shell;
        private int index = -1;

        private CanvasGroup group;
        private RectTransform tile;
        private Image tileIcon;
        private Image tileBack;
        private RectTransform countBadge;
        private TextMeshProUGUI countText;
        private TextMeshProUGUI nameText;
        private RectTransform flowRow;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI milestoneText;
        private ProgressBar milestoneBar;
        private RectTransform buyRect;
        private Button buyButton;
        private TextMeshProUGUI buyPrice;
        private TextMeshProUGUI buyCaption;
        private RectTransform textArea;
        private RectTransform upgradePill;
        private BuildingUpgrade shownUpgrade;

        private int shownOwned = -1;
        private int shownState = -1; // 0 locked, 1 unlocked, 2 not for sale
        private double shownMultiplier = -1;

        public static BuildingRow Create(RectTransform list, ColonyEconomy economy, UIShell shell, int index)
        {
            RectTransform rowRect = UIKit.Child(list, $"Row_{economy.Model.GetDefinition(index).id}", Height);
            BuildingRow row = rowRect.gameObject.AddComponent<BuildingRow>();
            row.economy = economy;
            row.shell = shell;
            row.index = index;
            row.Build(rowRect);
            row.Refresh();
            return row;
        }

        public void SetBuilding(ColonyEconomy colony, int buildingIndex)
        {
            economy = colony;
            index = buildingIndex;
            Refresh();
        }

        private void Build(RectTransform rowRect)
        {
            group = rowRect.gameObject.AddComponent<CanvasGroup>();
            UIKit.Card(rowRect, Theme.Card, CardRadius);

            tile = UIKit.Pinned(rowRect, "Tile", new Vector2(0, MiddleAnchor), new Vector2(TileSize, TileSize), new Vector2(TileOffsetX, TileOffsetY));
            tileBack = UIKit.Rounded(tile, Color.white, TileRadius);
            tileIcon = UIKit.IconImage(UIKit.Fill(tile, "Icon", TileIconMargin), Icon.House);

            countBadge = UIKit.Pinned(rowRect, "Count", new Vector2(0, 0), new Vector2(CountBadgeWidth, CountBadgeHeight), new Vector2(CountBadgeOffsetX, CountBadgeOffsetY));
            UIKit.Rounded(countBadge, Theme.Sun, CountBadgeRadius);
            countText = UIKit.Label(UIKit.Fill(countBadge, "Text", CountTextMargin), "x0", Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center,
                heading: true, wrap: false);

            // Shown once the player owns enough to choose one of its two upgrades.
            upgradePill = UIKit.Pinned(rowRect, "Upgrade", new Vector2(0, 1), new Vector2(UpgradePillWidth, UpgradePillHeight), new Vector2(UpgradePillOffsetX, UpgradePillOffsetY));
            UIKit.Button(upgradePill, "Upgrade!", Theme.Small, Theme.Violet, OpenUpgrades);
            upgradePill.gameObject.SetActive(false);

            textArea = UIKit.Anchored(rowRect, "Text", Vector2.zero, Vector2.one, TextAreaLeft, TextAreaInset, TextAreaRightBesideBuy, TextAreaInset);
            nameText = UIKit.Label(UIKit.Anchored(textArea, "Name", new Vector2(0, 1), new Vector2(1, 1), 0, -NameBottomDepth, 0, 0), "", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            flowRow = UIKit.Anchored(textArea, "Flow", new Vector2(0, 1), new Vector2(1, 1), 0, -FlowRowBottomDepth, 0, FlowRowTopDepth);
            UIKit.Row(flowRow, FlowChipSpacing, null, TextAnchor.MiddleLeft);
            statusText = UIKit.Label(UIKit.Anchored(textArea, "Status", new Vector2(0, 1), new Vector2(1, 1), 0, -StatusBottomDepth, 0, StatusTopDepth), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.MidlineLeft, wrap: false);
            milestoneText = UIKit.Label(UIKit.Anchored(textArea, "Milestone", new Vector2(0, 0), new Vector2(1, 0), 0, MilestoneBottomHeight, 0, -MilestoneTopHeight), "", Theme.Small,
                Theme.FaintText, TextAlignmentOptions.BottomLeft, wrap: false);
            milestoneBar = UIKit.Bar(UIKit.Anchored(textArea, "Bar", new Vector2(0, 0), new Vector2(1, 0), 0, 0, 0, -MilestoneBarHeight), Theme.Sun, null, MilestoneBarRadius);

            buyRect = UIKit.Pinned(rowRect, "Buy", new Vector2(1, MiddleAnchor), new Vector2(BuyWidth, BuyHeight), new Vector2(BuyOffsetX, BuyOffsetY));
            buyButton = UIKit.Button(buyRect, null, 0, Theme.Coral, OnBuyClicked);
            buyCaption = UIKit.Label(UIKit.Anchored(buyRect, "Caption", new Vector2(0, MiddleAnchor), new Vector2(1, 1), BuySideInset, CaptionBottomInset, BuySideInset, CaptionTopInset), "Buy",
                Theme.Heading, Theme.NightDeep, TextAlignmentOptions.Bottom, heading: true, wrap: false);
            RectTransform price = UIKit.Anchored(buyRect, "Price", Vector2.zero, new Vector2(1, MiddleAnchor), BuySideInset, PriceBottomInset, BuySideInset, PriceTopInset);
            UIKit.IconImage(UIKit.Pinned(price, "Icon", new Vector2(0, MiddleAnchor), new Vector2(PriceIconSize, PriceIconSize), new Vector2(PriceIconOffsetX, 0)), Icon.Credits);
            buyPrice = UIKit.Label(UIKit.Anchored(price, "Text", Vector2.zero, Vector2.one, PriceTextLeft, 0, PriceTextRight, 0), "", Theme.Heading, Theme.NightDeep,
                TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            buyButton.GetComponent<ButtonLook>().Refresh();
            buyButton.GetComponent<PressBounce>().OnRefused = OnRefused;
        }

        private void OnEnable() => shownState = -1;

        private void Update() => Refresh();

        private void Refresh()
        {
            if (economy == null || economy.Model == null || index < 0 || nameText == null)
            {
                return;
            }

            ColonyEconomyModel model = economy.Model;
            if (!model.IsUnlocked(index))
            {
                ShowLocked(model);
            }
            else
            {
                ShowUnlocked(model);
            }
        }

        private void ShowUnlocked(ColonyEconomyModel model)
        {
            BuildingDefinition building = model.GetDefinition(index);
            int owned = model.GetOwned(index);
            bool forSale = model.IsPurchasable(index);
            int state = forSale ? 1 : NotForSaleState;
            BuildingUpgrade upgrade = model.GetChosenUpgrade(index);
            RefreshShownUpgrade(upgrade, state);
            RefreshLook(model, building, upgrade, state);
            RefreshOwnedCount(owned);
            RefreshStatus(model, owned);
            RefreshUpgradePill(model);
            if (!forSale)
            {
                UIKit.TrySetText(milestoneText, FormatNeededByLine(model, index));
                return;
            }

            RefreshMilestone(model, owned);
            RefreshBuyButton(model);
        }

        // A newly chosen upgrade forces the look to be redrawn, with a pop.
        private void RefreshShownUpgrade(BuildingUpgrade upgrade, int state)
        {
            if (upgrade != shownUpgrade)
            {
                shownUpgrade = upgrade;
                if (shownState == state)
                {
                    shownState = -1;
                    Juice.PlayPop(transform, UpgradePopAmount);
                }
            }
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  redraws the card's look when its sale state changes
        ├─ in ────────────────────────────────────────────
        │      model      ColonyEconomyModel
        │      building   BuildingDefinition
        │      upgrade    BuildingUpgrade      null for none
        │      state      int                  1 for sale, 2 not for sale
        */
        private void RefreshLook(ColonyEconomyModel model, BuildingDefinition building, BuildingUpgrade upgrade, int state)
        {
            bool forSale = state == 1;
            if (shownState != state)
            {
                bool wasLocked = shownState == 0;
                shownState = state;
                group.alpha = 1f;
                Color tint = Icons.BuildingTint(building.id);
                tileBack.color = Theme.WithAlpha(tint, TileBackAlpha);
                tileIcon.sprite = Icons.Get(Icons.ForBuilding(building.id));
                UIKit.TrySetText(nameText, upgrade != null ? upgrade.displayName : building.displayName);
                BuildFlow(model);
                buyRect.gameObject.SetActive(forSale);
                textArea.offsetMax = new Vector2(forSale ? -TextAreaRightBesideBuy : -TextAreaRightAlone, textArea.offsetMax.y);
                milestoneBar.gameObject.SetActive(forSale);
                countBadge.gameObject.SetActive(true);
                if (wasLocked)
                {
                    Juice.PlayPopIn(transform);
                    shell?.ShowToast($"New building: {building.displayName}!", Icons.ForBuilding(building.id));
                }
            }
        }

        private void RefreshOwnedCount(int owned)
        {
            if (owned != shownOwned)
            {
                if (shownOwned >= 0 && owned > shownOwned)
                {
                    Juice.PlayPop(tile, TilePopAmount);
                    Juice.PlayPop(countBadge, CountBadgePopAmount);
                    shell?.ShowFloatingText(tile.position, $"+{owned - shownOwned}", Theme.Mint);
                }

                shownOwned = owned;
                UIKit.TrySetText(countText, $"x{owned}");
            }
        }

        private void RefreshStatus(ColonyEconomyModel model, int owned)
        {
            // How well it runs: limited by its scarcest input.
            double efficiency = model.GetEfficiency(index);
            double multiplier = model.GetMultiplier(index);
            if (shownMultiplier >= 0 && multiplier > shownMultiplier)
            {
                shell?.ShowFloatingText(tile.position + new Vector3(0, BonusTextRiseY, 0), $"x{multiplier:0} output!", Theme.Sun, Theme.Body);
                Juice.PlayPop(transform, BonusPopAmount);
            }

            shownMultiplier = multiplier;
            UIKit.TrySetText(statusText, FormatStatusLine(model, index, owned, efficiency, multiplier));
        }

        private void RefreshUpgradePill(ColonyEconomyModel model)
        {
            bool ready = model.IsUpgradeReady(index);
            if (upgradePill.gameObject.activeSelf != ready)
            {
                upgradePill.gameObject.SetActive(ready);
                if (ready)
                {
                    Juice.PlayPopIn(upgradePill);
                }
            }
        }

        private void RefreshMilestone(ColonyEconomyModel model, int owned)
        {
            int next = model.GetNextMilestone(index);
            UIKit.TrySetText(milestoneText, next > 0 ? $"{owned}/{next} to the next x2 bonus" : "Every bonus earned!");
            milestoneBar.Value = next > 0 ? model.GetMilestoneProgress(index) : 1f;
        }

        private void RefreshBuyButton(ColonyEconomyModel model)
        {
            if (model.IsWaitingForPlot(index))
            {
                UIKit.TrySetText(buyCaption, "No plot");
                UIKit.TrySetText(buyPrice, "--");
            }
            else if (model.IsAtLimit(index))
            {
                UIKit.TrySetText(buyCaption, "Full");
                UIKit.TrySetText(buyPrice, "--");
            }
            else
            {
                UIKit.TrySetText(buyPrice, ColonyHUD.FormatNumber(model.GetCost(index)));
                UIKit.TrySetText(buyCaption, "Buy");
            }

            buyButton.interactable = model.CanAfford(index);
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  writes a building card's status line
        ├─ example ───────────────────────────────────────
        │      short of Water, 64%  →  Short of Water · 64%
        */
        public static string FormatStatusLine(ColonyEconomyModel model, int index, int owned, double efficiency, double multiplier)
        {
            BuildingDefinition building = model.GetDefinition(index);
            if (owned <= 0)
            {
                return FormatUnownedLine(model, index, building);
            }

            List<string> parts = new List<string>();
            parts.Add(FormatEfficiencyPart(model, building, efficiency));
            if (building.creditsPerSecond > 0)
            {
                parts.Add($"<color={Theme.Tag(Theme.Sun)}>+{ColonyHUD.FormatNumber(model.GetCreditsPerSecond(index))}/sec</color>");
            }

            if (multiplier > 1)
            {
                parts.Add($"x{multiplier:0} bonus");
            }

            int limit = model.GetLimit(index);
            if (limit >= 0)
            {
                parts.Add(FormatLimitPart(model, index, owned, limit));
            }

            if (model.IsNight && !model.IsGlowingAtNight(index) && HasSunlightOutput(model, index))
            {
                parts.Add($"<color={Theme.Tag(Theme.Sky)}>Dim at night</color>");
            }

            return string.Join("  ·  ", parts);
        }

        // Status for a building with none owned yet: plot room, or its description.
        private static string FormatUnownedLine(ColonyEconomyModel model, int index, BuildingDefinition building)
        {
            if (model.IsWaitingForPlot(index))
            {
                return $"<color={Theme.Tag(Theme.Rose)}>Every {model.Planet.plotName.TrimEnd('s')} is taken ({model.PlotsUsed}/{model.PlotsTotal})</color>";
            }

            if (model.HasPlotLimit && model.IsPurchasable(index))
            {
                return $"Takes a new {model.Planet.plotName.TrimEnd('s')} ({model.PlotsUsed}/{model.PlotsTotal} used)";
            }

            return building.description;
        }

        private static string FormatEfficiencyPart(ColonyEconomyModel model, BuildingDefinition building, double efficiency)
        {
            if (efficiency >= FullEfficiency)
            {
                return $"<color={Theme.Tag(Theme.Mint)}>Running 100%</color>";
            }

            string scarce = FindScarcestInput(model, building);
            return $"<color={Theme.Tag(Theme.Rose)}>{(scarce != null ? $"Short of {scarce}" : "Slowed")} · {efficiency * PercentScale:0}%</color>";
        }

        private static string FormatLimitPart(ColonyEconomyModel model, int index, int owned, int limit)
        {
            Color limitColor = owned >= limit ? Theme.Rose : Theme.Sky;
            return $"<color={Theme.Tag(limitColor)}>{owned}/{limit} {model.GetLimitName(index)}</color>";
        }

        private static bool HasSunlightOutput(ColonyEconomyModel model, int index)
        {
            foreach (ResourceAmount made in model.GetMakes(index))
            {
                if (made.resource == ResourceType.Sunlight && made.amount > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static string FindScarcestInput(ColonyEconomyModel model, BuildingDefinition building)
        {
            string worst = null;
            double lowest = FullEfficiency;
            int index = -1;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.GetDefinition(i) == building)
                {
                    index = i;
                }
            }

            if (index < 0)
            {
                return null;
            }

            foreach (ResourceAmount used in model.GetUses(index))
            {
                double satisfaction = model.GetSatisfaction(used.resource);
                if (used.amount > 0 && satisfaction < lowest)
                {
                    lowest = satisfaction;
                    worst = used.resource.ToString();
                }
            }

            return worst;
        }

        // The uses -> makes line as small icon chips: [sun 2][water 2] > [leaf 3].
        private void BuildFlow(ColonyEconomyModel model)
        {
            RemoveFlowChips();
            AddUsedChips(model);
            AddMadeChips(model);
            RectTransform each = UIKit.Child(flowRow, "Each", FlowLabelHeight, EachLabelWidth);
            UIKit.Label(UIKit.Fill(each, "Text"), "/sec each", Theme.Small, Theme.FaintText, TextAlignmentOptions.MidlineLeft, wrap: false);
        }

        private void RemoveFlowChips()
        {
            for (int i = flowRow.childCount - 1; i >= 0; i--)
            {
                Destroy(flowRow.GetChild(i).gameObject);
            }
        }

        // Input chips, then the ">" arrow if there were any.
        private void AddUsedChips(ColonyEconomyModel model)
        {
            bool any = false;
            foreach (ResourceAmount used in model.GetUses(index))
            {
                AddFlowChip(Icons.For(used.resource), $"-{FormatAmount(used.amount)}", Theme.Rose);
                any = true;
            }

            if (any)
            {
                RectTransform arrow = UIKit.Child(flowRow, "Arrow", FlowLabelHeight, ArrowWidth);
                UIKit.Label(UIKit.Fill(arrow, "Text"), ">", Theme.Body, Theme.FaintText, TextAlignmentOptions.Center, heading: true);
            }
        }

        private void AddMadeChips(ColonyEconomyModel model)
        {
            foreach (ResourceAmount made in model.GetMakes(index))
            {
                AddFlowChip(Icons.For(made.resource), $"+{FormatAmount(made.amount)}", Theme.Mint);
            }

            if (model.GetBaseCredits(index) > 0)
            {
                AddFlowChip(Icon.Credits, $"+{FormatAmount(model.GetBaseCredits(index))}", Theme.Sun);
            }

            if (model.GetBaseCheers(index) > 0)
            {
                AddFlowChip(Icon.Happiness, $"{FormatAmount(model.GetBaseCheers(index))}", Theme.Coral);
            }
        }

        // Upgrades make amounts like 6.4, so keep one decimal under 100.
        public static string FormatAmount(double value) =>
            value < OneDecimalLimit && System.Math.Abs(value - System.Math.Round(value)) > WholeNumberTolerance
                ? value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                : ColonyHUD.FormatNumber(value + RoundingNudge);

        private void AddFlowChip(Icon icon, string amount, Color color)
        {
            float width = ChipIconSpace + ChipCharacterWidth * amount.Length + ChipEndPadding;
            RectTransform chip = UIKit.Child(flowRow, "Chip", ChipHeight, width);
            UIKit.Rounded(chip, Theme.WithAlpha(Theme.NightDeep, ChipBackAlpha), ChipRadius);
            UIKit.IconImage(UIKit.Pinned(chip, "Icon", new Vector2(0, MiddleAnchor), new Vector2(ChipIconSize, ChipIconSize), new Vector2(ChipIconOffsetX, 0)), icon);
            UIKit.Label(UIKit.Anchored(chip, "Amount", Vector2.zero, Vector2.one, ChipTextLeft, ChipTextVerticalInset, ChipTextRight, ChipTextVerticalInset), amount, Theme.Small, color,
                TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
        }

        private void ShowLocked(ColonyEconomyModel model)
        {
            if (shownState != 0)
            {
                shownState = 0;
                group.alpha = LockedAlpha;
                tileBack.color = Theme.WithAlpha(Theme.SoftText, LockedTileBackAlpha);
                tileIcon.sprite = Icons.Get(Icon.Lock);
                UIKit.TrySetText(nameText, "???");
                for (int i = flowRow.childCount - 1; i >= 0; i--)
                {
                    Destroy(flowRow.GetChild(i).gameObject);
                }

                milestoneBar.gameObject.SetActive(false);
                countBadge.gameObject.SetActive(false);
                buyRect.gameObject.SetActive(true);
                textArea.offsetMax = new Vector2(-TextAreaRightBesideBuy, textArea.offsetMax.y);
                UIKit.TrySetText(milestoneText, "");
                shownOwned = -1;
            }

            UIKit.TrySetText(statusText, FormatLockedLine(model, index));
            UIKit.TrySetText(buyCaption, "Locked");
            UIKit.TrySetText(buyPrice, "???");
            buyButton.interactable = false;
        }

        private void OnRefused()
        {
            ColonyEconomyModel model = economy.Model;
            if (!model.IsUnlocked(index))
            {
                shell?.ShowToast(FormatLockedLine(model, index) + ".", Icon.Lock);
                return;
            }

            if (model.IsWaitingForPlot(index))
            {
                shell?.ShowToast($"No free {model.Planet.plotName.TrimEnd('s')}. Grow the colony to raise a new island.", Icon.Planet);
                return;
            }

            if (model.IsAtLimit(index))
            {
                shell?.ShowToast($"Every {model.GetLimitName(index).TrimEnd('s')} is in use. Terraforming opens more.", Icon.Planet);
                return;
            }

            double missing = model.GetCost(index) - model.Credits;
            shell?.ShowToast($"Need {ColonyHUD.FormatNumber(System.Math.Ceiling(missing))} more credits for a {model.GetDefinition(index).displayName}.", Icon.Credits);
        }

        private void OpenUpgrades()
        {
            if (economy != null && shell != null)
            {
                UpgradePopup.Open(shell, economy, index);
            }
        }

        private void OnBuyClicked()
        {
            if (economy != null)
            {
                economy.TryBuyBuilding(index);
            }
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  describes one building's resource flow per second
        ├─ example ───────────────────────────────────────
        │      Hydroponics Farm  →  "Uses 2 Sunlight, 2 Water  ->  Makes 3 Harvest /sec each"
        */
        public static string FormatFlowLine(BuildingDefinition building)
        {
            string uses = FormatAmounts(building.uses);
            string makes = FormatAmounts(building.makes);
            if (building.creditsPerSecond > 0)
            {
                string credits = $"{ColonyHUD.FormatNumber(building.creditsPerSecond)} credits";
                makes = string.IsNullOrEmpty(makes) ? credits : $"{makes}, {credits}";
            }

            string result = string.IsNullOrEmpty(makes) ? "" : $"Makes {makes} /sec";
            if (building.cheers > 0)
            {
                string cheers = $"Cheers up {ColonyHUD.FormatNumber(building.cheers)} colonists";
                result = result.Length == 0 ? cheers : $"{result}, cheers up {ColonyHUD.FormatNumber(building.cheers)} colonists";
            }

            result += " each";
            return string.IsNullOrEmpty(uses) ? result : $"Uses {uses}  ->  {result}";
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  lists which buildings use this one's output; locked ones only counted
        ├─ example ───────────────────────────────────────
        │      Sun Catcher  →  "Needed by: Ice Extractor, Hydroponics Farm +3 more"
        */
        public static string FormatNeededByLine(ColonyEconomyModel model, int index)
        {
            BuildingDefinition building = model.GetDefinition(index);
            string neededBy = FormatNeededBy(model, index, building);
            if (building.cheers > 0 && neededBy.Length == 0)
            {
                return "Raises Happiness, so colonists earn more";
            }

            if (building.creditsPerSecond <= 0)
            {
                return neededBy;
            }

            return neededBy.Length == 0 ? "Earns credits for the colony" : $"Earns credits. {neededBy}";
        }

        // Unlocked users of the output by name, up to a few; the rest only counted.
        private static string FormatNeededBy(ColonyEconomyModel model, int index, BuildingDefinition building)
        {
            List<string> shown = new System.Collections.Generic.List<string>();
            int hidden = 0;
            // Credit earners start with "Earns credits.", so they list one name fewer to fit the row.
            int maxShown = building.creditsPerSecond > 0 ? CreditEarnerMaxNames : MaxNames;
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (i == index || !IsUsingAny(model.GetDefinition(i), building.makes))
                {
                    continue;
                }

                if (model.IsUnlocked(i) && shown.Count < maxShown)
                {
                    shown.Add(model.GetDefinition(i).displayName);
                }
                else
                {
                    hidden++;
                }
            }

            return FormatNeededByNames(shown, hidden);
        }

        private static string FormatNeededByNames(List<string> shown, int hidden)
        {
            string neededBy = "";
            if (shown.Count > 0)
            {
                neededBy = "Needed by: " + string.Join(", ", shown) + (hidden > 0 ? $" +{hidden} more" : "");
            }
            else if (hidden > 0)
            {
                neededBy = hidden == 1 ? "Needed by a building you haven't unlocked yet" : $"Needed by {hidden} buildings you haven't unlocked yet";
            }

            return neededBy;
        }

        // True when the building uses any of the given resources.
        private static bool IsUsingAny(BuildingDefinition building, System.Collections.Generic.List<ResourceAmount> resources)
        {
            if (resources == null || building.uses == null)
            {
                return false;
            }

            foreach (ResourceAmount made in resources)
            {
                if (made.amount > 0 && ColonyGoals.GetTotalAmount(building.uses, made.resource) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static string FormatAmounts(System.Collections.Generic.List<ResourceAmount> list)
        {
            if (list == null || list.Count == 0)
            {
                return "";
            }

            List<string> parts = new System.Collections.Generic.List<string>();
            foreach (ResourceAmount entry in list)
            {
                parts.Add($"{ColonyHUD.FormatNumber(entry.amount)} {entry.resource}");
            }

            return string.Join(", ", parts);
        }

        /*
        ┌─ BuildingRow ───────────────────────────────────
        │  says what unlocks a locked building
        ├─ example ───────────────────────────────────────
        │      needs Village  →  "Reach Village to unlock"; else  →  "Own 3 Sun Catchers to unlock"
        */
        public static string FormatLockedLine(ColonyEconomyModel model, int index)
        {
            if (model.IsWaitingForLevel(index))
            {
                return $"Reach {model.GetLevel(model.GetDefinition(index).requiredLevel).displayName} to unlock";
            }

            int previousIndex = model.FindPreviousPurchasable(index);
            string previous = previousIndex >= 0 ? model.GetDefinition(previousIndex).displayName : "";
            int needed = model.UnlockAtPreviousCount;
            return $"Own {needed} {(needed == 1 ? previous : ColonyGoals.FormatPlural(previous, needed))} to unlock";
        }

    }
}
