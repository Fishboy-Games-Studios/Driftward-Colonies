/*
╔═ UpgradePopup.cs ═════════════════════════════════════════════════════════════════════
║  ui · upgrades
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingRow  →  upgrade pill
║      UIShots      →  upgrade popup screenshot
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Globalization;
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ UpgradePopup ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  opens the popup to pick one of a building's two upgrades
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Open(UIShell, ColonyEconomy, int)  →  void
    ┃      FormatSummary(BuildingUpgrade)     →  string
    */
    public static class UpgradePopup
    {
        private const float PopupWidth = 960f;
        private const float MiddleAnchor = 0.5f;

        private const int HeadHeight = 130;
        private const int TileSize = 120;
        private const int TitleLeft = 140;
        private const int PluralCount = 2;
        private const int IntroHeight = 110;

        private const int OptionHeight = 300;
        private const float OptionRadius = 34f;
        private const float OptionBorderAlpha = 0.5f;
        private const int OptionInset = 28;
        private const int BottomInset = 22;
        private const int NameBottom = 74;
        private const int NameTop = 20;
        private const int DescriptionBottom = 158;
        private const int DescriptionTop = 78;
        private const int EffectRight = 330;
        private const int EffectTop = 110;
        private const int ChooseWidth = 290;
        private const int ChooseHeight = 96;
        private const int ChooseRightInset = 24;

        private const double MultiplierTolerance = 1e-6;
        private const int PercentScale = 100;

        public static void Open(UIShell shell, ColonyEconomy economy, int index)
        {
            ColonyEconomyModel model = economy.Model;
            if (model == null || !model.IsUpgradeReady(index))
            {
                return;
            }

            BuildingDefinition building = model.GetDefinition(index);
            (RectTransform root, RectTransform card) = shell.OpenPopup("UpgradePopup", PopupWidth);

            RectTransform head = UIKit.Child(card, "Head", HeadHeight);
            UIKit.IconTile(UIKit.Pinned(head, "Tile", new Vector2(0, MiddleAnchor), new Vector2(TileSize, TileSize), Vector2.zero),
                Icons.ForBuilding(building.id), Icons.BuildingTint(building.id));
            UIKit.Label(UIKit.Anchored(head, "Title", Vector2.zero, Vector2.one, TitleLeft, 0, 0, 0),
                $"Upgrade your {ColonyGoals.FormatPlural(building.displayName, PluralCount)}", Theme.Title, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true);

            UIKit.Label(UIKit.Child(card, "Intro", IntroHeight),
                $"Pick one for this colony. It changes all {model.GetOwned(index)} of them, and can't be swapped. Your next colony picks again.",
                Theme.Body, Theme.SoftText, TextAlignmentOptions.Center);

            for (int choice = 0; choice < model.GetUpgradeCount(index); choice++)
            {
                BuildOption(shell, economy, root, card, index, choice);
            }

            RectTransform later = UIKit.Child(card, "Later", Theme.ButtonHeight);
            UIKit.Secondary(later, "Decide later", () => shell.ClosePopup(root));
        }

        private static void BuildOption(UIShell shell, ColonyEconomy economy, RectTransform root, RectTransform card, int index, int choice)
        {
            ColonyEconomyModel model = economy.Model;
            BuildingUpgrade upgrade = model.GetUpgrade(index, choice);
            RectTransform box = UIKit.Child(card, $"Option{choice}", OptionHeight);
            UIKit.Card(box, Theme.CardRaised, OptionRadius, Theme.WithAlpha(Theme.Violet, OptionBorderAlpha));
            UIKit.Label(UIKit.Anchored(box, "Name", new Vector2(0, 1), new Vector2(1, 1), OptionInset, -NameBottom, OptionInset, NameTop), upgrade.displayName, Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(box, "Description", new Vector2(0, 1), new Vector2(1, 1), OptionInset, -DescriptionBottom, OptionInset, DescriptionTop), upgrade.description, Theme.Body,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
            UIKit.Label(UIKit.Anchored(box, "Effect", new Vector2(0, 0), new Vector2(1, 0), OptionInset, BottomInset, EffectRight, -EffectTop), FormatSummary(upgrade), Theme.Small,
                Theme.Mint, TextAlignmentOptions.MidlineLeft);

            double cost = model.GetUpgradeCost(index, choice);
            RectTransform buttonRect = UIKit.Pinned(box, "Choose", new Vector2(1, 0), new Vector2(ChooseWidth, ChooseHeight), new Vector2(-ChooseRightInset, BottomInset));
            Button button = UIKit.Primary(buttonRect, $"Choose  {ColonyHUD.FormatNumber(cost)}", () =>
            {
                if (economy.TryChooseUpgrade(index, choice))
                {
                    shell.ClosePopup(root);
                    shell.ShowCelebration(upgrade.displayName, $"Every {model.GetDefinition(index).displayName} is now {ColonyGoals.GetArticle(upgrade.displayName)} {upgrade.displayName}.",
                        Icons.ForBuilding(model.GetDefinition(index).id));
                }
            }, Theme.Body);
            button.interactable = model.Credits >= cost;
            PressBounce bounce = button.GetComponent<PressBounce>();
            if (bounce != null)
            {
                bounce.OnRefused = () => shell.ShowToast($"Need {ColonyHUD.FormatNumber(System.Math.Ceiling(cost - economy.Model.Credits))} more credits.", Icon.Credits);
            }
        }

        /*
        ┌─ UpgradePopup ──────────────────────────────────
        │  says in short what an upgrade changes
        ├─ example ───────────────────────────────────────
        │      ×1.6 output  →  "+60% output"
        */
        public static string FormatSummary(BuildingUpgrade upgrade)
        {
            List<string> parts = new List<string>();
            AddMultiplierParts(parts, upgrade);
            AddExtraParts(parts, upgrade);
            if (parts.Count == 0)
            {
                return "";
            }

            string text = string.Join("  ·  ", parts);
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static void AddMultiplierParts(List<string> parts, BuildingUpgrade upgrade)
        {
            if (System.Math.Abs(upgrade.outputMultiplier - 1) > MultiplierTolerance)
            {
                parts.Add($"{FormatPercent(upgrade.outputMultiplier)} output");
            }

            if (upgrade.useMultiplier <= MultiplierTolerance)
            {
                parts.Add("needs nothing to run");
            }
            else if (System.Math.Abs(upgrade.useMultiplier - 1) > MultiplierTolerance)
            {
                parts.Add($"{FormatPercent(upgrade.useMultiplier)} inputs");
            }

            if (System.Math.Abs(upgrade.cheersMultiplier - 1) > MultiplierTolerance)
            {
                parts.Add($"{FormatPercent(upgrade.cheersMultiplier)} cheer");
            }
        }

        private static void AddExtraParts(List<string> parts, BuildingUpgrade upgrade)
        {
            if (upgrade.extraCheers > 0)
            {
                parts.Add($"cheers up {FormatDecimal(upgrade.extraCheers)} each");
            }

            if (upgrade.extraCredits > 0)
            {
                parts.Add($"+{FormatDecimal(upgrade.extraCredits)} credits/sec each");
            }

            if (upgrade.extraMakes != null)
            {
                foreach (ResourceAmount made in upgrade.extraMakes)
                {
                    if (made != null && made.amount > 0)
                    {
                        parts.Add($"+{FormatDecimal(made.amount)} {made.resource}/sec each");
                    }
                }
            }

            if (upgrade.isGlowingAtNight)
            {
                parts.Add("glows at night");
            }
        }

        private static string FormatPercent(double multiplier)
        {
            double percent = (multiplier - 1) * PercentScale;
            return (percent >= 0 ? "+" : "-") + System.Math.Abs(percent).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatDecimal(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
