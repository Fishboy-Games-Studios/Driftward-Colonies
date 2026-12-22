/*
╔═ DriftPanel.cs ═══════════════════════════════════════════════════════════════════════
║  ui · drifting
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  Drift and Road So Far buttons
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
    ┃      GetRarityColor(Rarity)                                  →  Color
    ┃      GetRarityIcon(Rarity)                                   →  Icon, never color alone
    ┃      FormatLeaderCardText(Leader)                            →  string
    ┃      FormatDriftIntroText(…)                                 →  string
    ┃      FormatRoadSoFarText(DriftProgress, ColonyEconomyModel)  →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class DriftPanel : MonoBehaviour
    {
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

            road = shell.AddSection(UITab.Drift, 20, "RoadSoFar");
            council = shell.AddSection(UITab.Drift, 30, "Council");
        }

        private void BuildHero(RectTransform parent)
        {
            RectTransform card = UIKit.Child(parent, "NextPlanet", 360);
            UIKit.Card(card, Theme.CardRaised, 36f, Theme.WithAlpha(Theme.Coral, 0.7f));
            RectTransform tile = UIKit.Pinned(card, "Planet", new Vector2(0, 1), new Vector2(140, 140), new Vector2(28, -28));
            UIKit.Dot(tile, Theme.WithAlpha(Theme.Mint, 0.18f));
            UIKit.IconImage(UIKit.Fill(tile, "Icon", 14), Icon.Planet);
            Tween.Run(tile, "bob", 2f, k => tile.anchoredPosition = new Vector2(28, -28 + Mathf.Sin(k * Mathf.PI * 2) * 4f), Ease.ApplyLinear);
            heroTitle = UIKit.Label(UIKit.Anchored(card, "Title", new Vector2(0, 1), new Vector2(1, 1), 194, -96, 30, 34), "", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            heroBody = UIKit.Label(UIKit.Anchored(card, "Body", new Vector2(0, 0), new Vector2(1, 1), 194, 150, 30, 98), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
            driftRect = UIKit.Anchored(card, "DriftButton", new Vector2(0, 0), new Vector2(1, 0), 28, 28, 28, -136);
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

            string key = $"{drift.PastColonies.Count}|{drift.Council.Count}|{model.LevelName}|{model.ProjectsDone}|{(int)(model.SecondsPlayed / 60)}";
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
            RectTransform bonus = UIKit.Child(road, "LastingBonus", 150);
            UIKit.Card(bonus, Theme.Card, 32f, Theme.WithAlpha(Theme.Sun, 0.5f));
            UIKit.IconImage(UIKit.Pinned(bonus, "Icon", new Vector2(0, 0.5f), new Vector2(76, 76), new Vector2(28, 0)), Icon.Sparkle);
            UIKit.Label(UIKit.Anchored(bonus, "Title", new Vector2(0, 0.5f), Vector2.one, 128, 0, 28, 20), "Lasting bonus from past colonies",
                Theme.Body, Theme.Sun, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(bonus, "Effects", Vector2.zero, new Vector2(1, 0.5f), 128, 16, 28, 4),
                legacy.Count > 0 ? string.Join(", ", legacy.Select(e => e.Describe())) : "None yet. Drift to start one.", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
        }

        private static void BuildPastColonyCard(RectTransform parent, string title, string line)
        {
            BuildColonyCard(parent, title, line, Theme.Card, Theme.Line, Icon.Planet, Theme.Mint, 28);
        }

        private static void BuildCurrentColonyCard(RectTransform parent, string title, string line)
        {
            RectTransform card = BuildColonyCard(parent, title, line, Theme.CardRaised, Theme.Coral, Icon.Home, Theme.Coral, 190);
            RectTransform tag = UIKit.Pinned(card, "Here", new Vector2(1, 1), new Vector2(150, 46), new Vector2(-22, -18));
            UIKit.Rounded(tag, Theme.Coral, 23f);
            UIKit.Label(UIKit.Fill(tag, "Text", 4), "You're here", Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center, heading: true,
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
            RectTransform card = UIKit.Child(parent, "Colony", 130);
            UIKit.Card(card, back, 32f, border);
            UIKit.IconTile(UIKit.Pinned(card, "Tile", new Vector2(0, 0.5f), new Vector2(90, 90), new Vector2(22, 0)), icon,
                iconColor, 24f, 14f);
            UIKit.Label(UIKit.Anchored(card, "Title", new Vector2(0, 0.5f), Vector2.one, 132, 0, titleRight, 14), title, Theme.Body,
                Theme.Cream, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(card, "Line", Vector2.zero, new Vector2(1, 0.5f), 132, 14, 28, 4), line, Theme.Small, Theme.SoftText,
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
                RectTransform empty = UIKit.Child(council, "Empty", 120);
                UIKit.Card(empty, Theme.Card, 32f);
                UIKit.Label(UIKit.Fill(empty, "Text", 28), "No leaders yet. When you drift, you pick leaders for the new council.", Theme.Body,
                    Theme.SoftText, TextAlignmentOptions.Center);
                return;
            }

            foreach (Leader leader in drift.Council)
            {
                BuildLeaderCard(council, leader, null);
            }
        }

        private static Button BuildLeaderCard(RectTransform parent, Leader leader, System.Action onTap)
        {
            Color rarityColor = GetRarityColor(leader.Rarity);
            RectTransform card = UIKit.Child(parent, leader.ID, 168);
            Button button = null;
            if (onTap != null)
            {
                button = UIKit.Button(card, null, 0, Theme.Card, onTap);
                card.GetComponent<Image>().pixelsPerUnitMultiplier = UISprites.GetRadiusMultiplier(32f);
                UIKit.Border(card, rarityColor, 32f);
            }
            else
            {
                UIKit.Card(card, Theme.Card, 32f, Theme.WithAlpha(rarityColor, 0.8f));
            }

            if (leader.Rarity == Rarity.Legendary)
            {
                RectTransform glow = UIKit.Fill(card, "Glow", -6);
                glow.SetAsFirstSibling();
                Image glowImage = UIKit.Rounded(glow, Theme.WithAlpha(Theme.Sun, 0.35f), 38f);
                glow.gameObject.AddComponent<Pulse>().Target = glowImage;
            }

            RectTransform stripe = UIKit.Anchored(card, "Stripe", Vector2.zero, new Vector2(0, 1), 0, 0, -16, 0);
            UIKit.Rounded(stripe, rarityColor, 8f);
            UIKit.IconTile(UIKit.Pinned(card, "Tile", new Vector2(0, 0.5f), new Vector2(96, 96), new Vector2(34, 0)), GetRarityIcon(leader.Rarity), rarityColor, 26f, 16f);
            UIKit.Label(UIKit.Anchored(card, "Name", new Vector2(0, 1), new Vector2(1, 1), 150, -62, 230, 16), leader.Archetype.displayName,
                Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(card, "Bonus", new Vector2(0, 0), new Vector2(1, 1), 150, 50, 28, 66),
                string.Join(", ", leader.Bonus.Select(e => e.Describe())), Theme.Small, Theme.Mint, TextAlignmentOptions.MidlineLeft);
            UIKit.Label(UIKit.Anchored(card, "Drawback", new Vector2(0, 0), new Vector2(1, 0), 150, 14, 28, -46),
                leader.HasDrawback ? "Drawback: " + string.Join(", ", leader.Drawback.Select(e => e.Describe())) : "No drawback",
                Theme.Small, leader.HasDrawback ? Theme.Rose : Theme.FaintText, TextAlignmentOptions.MidlineLeft, wrap: false);

            RectTransform tag = UIKit.Pinned(card, "Rarity", new Vector2(1, 1), new Vector2(196, 46), new Vector2(-22, -18));
            UIKit.Rounded(tag, rarityColor, 23f);
            UIKit.Label(UIKit.Fill(tag, "Text", 4), leader.Rarity.ToString(), Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center,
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
            (RectTransform root, RectTransform card) = shell.OpenPopup("DriftPopup", 1000f);
            popup = root;
            UIKit.Label(UIKit.Child(card, "Title", 76), $"Drift to {drift.Settings.GetPlanetName(drift.PlanetIndex + 1)}", Theme.Title, Theme.Cream,
                TextAlignmentOptions.Center, heading: true);
            double[] odds = drift.Settings.Council.GetRarityOdds(drift.GetProgressPoints(economy.Model));
            string legendary = (100 * odds[(int)Rarity.Legendary]).ToString("0.#", CultureInfo.InvariantCulture);
            UIKit.Label(UIKit.Child(card, "Intro", 116),
                $"Pick up to {seats} leaders for the new council. Credits and buildings start over; Crystals come with you. " +
                $"<color={Theme.Tag(Theme.Sun)}>{legendary}% Legendary chance each.</color>", Theme.Small, Theme.SoftText, TextAlignmentOptions.Center);

            foreach (Leader leader in draw)
            {
                Leader cardLeader = leader;
                Button cardButton = null;
                cardButton = BuildLeaderCard(card, leader, () => OnLeaderTapped(cardLeader, cardButton, seats));
                RectTransform check = UIKit.Pinned(cardButton.transform, "Picked", new Vector2(1, 0), new Vector2(64, 64), new Vector2(-22, 18));
                UIKit.IconImage(check, Icon.Check);
                check.gameObject.SetActive(false);
            }

            pickedText = UIKit.Label(UIKit.Child(card, "Picked", 50), "", Theme.Body, Theme.Cream, TextAlignmentOptions.Center, heading: true);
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
            RectTransform row = UIKit.Child(parent, "Title", 80);
            UIKit.IconImage(UIKit.Pinned(row, "Icon", new Vector2(0, 0), new Vector2(56, 56), new Vector2(4, 6)), icon);
            UIKit.Label(UIKit.Anchored(row, "Text", Vector2.zero, Vector2.one, 76, 0, 0, 0), text, Theme.Heading, Theme.Cream,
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
            string legendary = (100 * odds[(int)Rarity.Legendary]).ToString("0.#", CultureInfo.InvariantCulture);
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
