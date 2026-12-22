/*
╔═ UpgradePopup.cs ═════════════════════════════════════════════════════════════════════
║  ui · upgrades
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      BuildingRow  →  upgrade pill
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
    ┃      Open(UiShell, ColonyEconomy, int)  →  void
    ┃      FormatSummary(BuildingUpgrade)     →  string
    */
    public static class UpgradePopup
    {
        public static void Open(UiShell shell, ColonyEconomy economy, int index)
        {
            ColonyEconomyModel model = economy.Model;
            if (model == null || !model.IsUpgradeReady(index))
            {
                return;
            }

            BuildingDefinition building = model.GetDefinition(index);
            (RectTransform root, RectTransform card) = shell.OpenPopup("UpgradePopup", 960f);

            RectTransform head = UiKit.Child(card, "Head", 130);
            UiKit.IconTile(UiKit.Pinned(head, "Tile", new Vector2(0, 0.5f), new Vector2(120, 120), Vector2.zero),
                Icons.ForBuilding(building.id), Icons.BuildingTint(building.id));
            UiKit.Label(UiKit.Anchored(head, "Title", Vector2.zero, Vector2.one, 140, 0, 0, 0),
                $"Upgrade your {ColonyGoals.FormatPlural(building.displayName, 2)}", Theme.Title, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true);

            UiKit.Label(UiKit.Child(card, "Intro", 110),
                $"Pick one for this colony. It changes all {model.GetOwned(index)} of them, and can't be swapped. Your next colony picks again.",
                Theme.Body, Theme.SoftText, TextAlignmentOptions.Center);

            for (int choice = 0; choice < model.GetUpgradeCount(index); choice++)
            {
                BuildOption(shell, economy, root, card, index, choice);
            }

            RectTransform later = UiKit.Child(card, "Later", Theme.ButtonHeight);
            UiKit.Secondary(later, "Decide later", () => shell.ClosePopup(root));
        }

        private static void BuildOption(UiShell shell, ColonyEconomy economy, RectTransform root, RectTransform card, int index, int choice)
        {
            ColonyEconomyModel model = economy.Model;
            BuildingUpgrade upgrade = model.GetUpgrade(index, choice);
            RectTransform box = UiKit.Child(card, $"Option{choice}", 300);
            UiKit.Card(box, Theme.CardRaised, 34f, Theme.WithAlpha(Theme.Violet, 0.5f));
            UiKit.Label(UiKit.Anchored(box, "Name", new Vector2(0, 1), new Vector2(1, 1), 28, -74, 28, 20), upgrade.displayName, Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UiKit.Label(UiKit.Anchored(box, "Description", new Vector2(0, 1), new Vector2(1, 1), 28, -158, 28, 78), upgrade.description, Theme.Body,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
            UiKit.Label(UiKit.Anchored(box, "Effect", new Vector2(0, 0), new Vector2(1, 0), 28, 22, 330, -110), FormatSummary(upgrade), Theme.Small,
                Theme.Mint, TextAlignmentOptions.MidlineLeft);

            double cost = model.GetUpgradeCost(index, choice);
            RectTransform buttonRect = UiKit.Pinned(box, "Choose", new Vector2(1, 0), new Vector2(290, 96), new Vector2(-24, 22));
            Button button = UiKit.Primary(buttonRect, $"Choose  {ColonyHUD.FormatNumber(cost)}", () =>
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
            if (System.Math.Abs(upgrade.outputMultiplier - 1) > 1e-6)
            {
                parts.Add($"{FormatPercent(upgrade.outputMultiplier)} output");
            }

            if (upgrade.useMultiplier <= 1e-6)
            {
                parts.Add("needs nothing to run");
            }
            else if (System.Math.Abs(upgrade.useMultiplier - 1) > 1e-6)
            {
                parts.Add($"{FormatPercent(upgrade.useMultiplier)} inputs");
            }

            if (System.Math.Abs(upgrade.cheersMultiplier - 1) > 1e-6)
            {
                parts.Add($"{FormatPercent(upgrade.cheersMultiplier)} cheer");
            }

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

            if (parts.Count == 0)
            {
                return "";
            }

            string text = string.Join("  ·  ", parts);
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string FormatPercent(double multiplier)
        {
            double percent = (multiplier - 1) * 100;
            return (percent >= 0 ? "+" : "-") + System.Math.Abs(percent).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatDecimal(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
