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
    ┃      shell     UiShell
    ┃      picked    List<Leader>    chosen in the council draw
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      RarityColor(Rarity)                                →  Color
    ┃      RarityIcon(Rarity)                                 →  Icon, never color alone
    ┃      LeaderCardText(Leader)                             →  string
    ┃      DriftIntroText(…)                                  →  string
    ┃      RoadSoFarText(DriftProgress, ColonyEconomyModel)   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class DriftPanel : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private UiShell shell;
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

            shell = UiShell.For(canvas);
            RectTransform top = shell.Section(UiTab.Drift, 0, "Drift");
            ResearchPanel.Header(top, "Drift", Icon.Planet);
            BuildHero(top);

            road = shell.Section(UiTab.Drift, 20, "RoadSoFar");
            council = shell.Section(UiTab.Drift, 30, "Council");
        }

        private void BuildHero(RectTransform parent)
        {
            RectTransform card = UiKit.Child(parent, "NextPlanet", 360);
            UiKit.Card(card, Theme.CardRaised, 36f, Theme.WithAlpha(Theme.Coral, 0.7f));
            RectTransform tile = UiKit.Pinned(card, "Planet", new Vector2(0, 1), new Vector2(140, 140), new Vector2(28, -28));
            UiKit.Dot(tile, Theme.WithAlpha(Theme.Mint, 0.18f));
            UiKit.IconImage(UiKit.Fill(tile, "Icon", 14), Icon.Planet);
            Tween.Run(tile, "bob", 2f, k => tile.anchoredPosition = new Vector2(28, -28 + Mathf.Sin(k * Mathf.PI * 2) * 4f), Ease.Linear);
            heroTitle = UiKit.Label(UiKit.Anchored(card, "Title", new Vector2(0, 1), new Vector2(1, 1), 194, -96, 30, 34), "", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            heroBody = UiKit.Label(UiKit.Anchored(card, "Body", new Vector2(0, 0), new Vector2(1, 1), 194, 150, 30, 98), "", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
            driftRect = UiKit.Anchored(card, "DriftButton", new Vector2(0, 0), new Vector2(1, 0), 28, 28, 28, -136);
            driftButton = UiKit.Primary(driftRect, "Drift", OpenDraw);
            driftButton.GetComponent<PressBounce>().OnRefused = () => shell.Toast(economy.Drift.DriftRequirement(economy.Model), Icon.Lock);
        }

        private void Update()
        {
            DriftProgress d = economy.Drift;
            ColonyEconomyModel m = economy.Model;
            if (m == null || d == null || shell == null)
            {
                return;
            }

            bool can = d.CanDrift(m);
            string next = d.Settings.PlanetName(d.PlanetIndex + 1);
            UiKit.Set(heroTitle, $"Next stop: {next}");
            UiKit.Set(heroBody, can
                ? $"Found a new colony on {next}, {ColonyGoals.Article(d.NextPlanet.displayName)} {d.NextPlanet.displayName} world. {m.LevelName} stays behind and gives a lasting bonus. Crystals come with you."
                : $"Reach {m.GetLevel(d.Settings.MinLevelToDrift).displayName} to drift. Your colony is {ColonyGoals.Article(m.LevelName)} {m.LevelName} now.");
            driftButton.interactable = can;
            UiKit.SetLabel(driftButton, can ? $"Drift to {next}" : d.DriftRequirement(m).TrimEnd('.'));
            shell.SetBadge(UiTab.Drift, can ? "!" : null);

            string key = $"{d.PastColonies.Count}|{d.Council.Count}|{m.LevelName}|{m.ProjectsDone}|{(int)(m.SecondsPlayed / 60)}";
            if (key != shownRoad)
            {
                shownRoad = key;
                BuildRoad(d, m);
                BuildCouncil(d);
            }
        }

        // ─── the Road So Far ─────────────────────────────────────────────

        private void BuildRoad(DriftProgress d, ColonyEconomyModel m)
        {
            Clear(road);
            SectionTitle(road, "The Road So Far", Icon.Flag);
            int n = 1;
            foreach (PastColony p in d.PastColonies)
            {
                string research = p.ResearchDone > 0 ? $" · {p.ResearchDone} research" : "";
                ColonyCard(road, $"Colony {n++}: {p.PlanetName}",
                    $"{m.GetLevel(p.LevelReached).displayName} · {p.ProjectsDone} terraformed{research} · {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(p.SecondsPlayed))}",
                    false);
            }

            ColonyCard(road, $"Colony {n}: {d.PlanetName}",
                $"{m.LevelName} · {m.ProjectsDone} terraformed · {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(m.SecondsPlayed))}", true);

            List<ColonyEffect> legacy = d.LegacyBonus().ToEffects();
            RectTransform bonus = UiKit.Child(road, "LastingBonus", 150);
            UiKit.Card(bonus, Theme.Card, 32f, Theme.WithAlpha(Theme.Sun, 0.5f));
            UiKit.IconImage(UiKit.Pinned(bonus, "Icon", new Vector2(0, 0.5f), new Vector2(76, 76), new Vector2(28, 0)), Icon.Sparkle);
            UiKit.Label(UiKit.Anchored(bonus, "Title", new Vector2(0, 0.5f), Vector2.one, 128, 0, 28, 20), "Lasting bonus from past colonies",
                Theme.Body, Theme.Sun, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UiKit.Label(UiKit.Anchored(bonus, "Effects", Vector2.zero, new Vector2(1, 0.5f), 128, 16, 28, 4),
                legacy.Count > 0 ? string.Join(", ", legacy.Select(e => e.Describe())) : "None yet. Drift to start one.", Theme.Small,
                Theme.SoftText, TextAlignmentOptions.TopLeft);
        }

        private static void ColonyCard(RectTransform parent, string title, string line, bool here)
        {
            RectTransform card = UiKit.Child(parent, "Colony", 130);
            UiKit.Card(card, here ? Theme.CardRaised : Theme.Card, 32f, here ? Theme.Coral : Theme.Line);
            UiKit.IconTile(UiKit.Pinned(card, "Tile", new Vector2(0, 0.5f), new Vector2(90, 90), new Vector2(22, 0)), here ? Icon.Home : Icon.Planet,
                here ? Theme.Coral : Theme.Mint, 24f, 14f);
            UiKit.Label(UiKit.Anchored(card, "Title", new Vector2(0, 0.5f), Vector2.one, 132, 0, here ? 190 : 28, 14), title, Theme.Body,
                Theme.Cream, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            UiKit.Label(UiKit.Anchored(card, "Line", Vector2.zero, new Vector2(1, 0.5f), 132, 14, 28, 4), line, Theme.Small, Theme.SoftText,
                TextAlignmentOptions.TopLeft, wrap: false);
            if (here)
            {
                RectTransform tag = UiKit.Pinned(card, "Here", new Vector2(1, 1), new Vector2(150, 46), new Vector2(-22, -18));
                UiKit.Rounded(tag, Theme.Coral, 23f);
                UiKit.Label(UiKit.Fill(tag, "Text", 4), "You're here", Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center, heading: true,
                    wrap: false);
            }
        }

        // ─── council ─────────────────────────────────────────────────────

        private void BuildCouncil(DriftProgress d)
        {
            Clear(council);
            SectionTitle(council, $"Council  <color={Theme.Tag(Theme.FaintText)}><size={Theme.Body}>{d.Council.Count} of {d.Seats} seats</size></color>",
                Icon.Crown);
            if (d.Council.Count == 0)
            {
                RectTransform empty = UiKit.Child(council, "Empty", 120);
                UiKit.Card(empty, Theme.Card, 32f);
                UiKit.Label(UiKit.Fill(empty, "Text", 28), "No leaders yet. When you drift, you pick leaders for the new council.", Theme.Body,
                    Theme.SoftText, TextAlignmentOptions.Center);
                return;
            }

            foreach (Leader leader in d.Council)
            {
                LeaderCard(council, leader, null);
            }
        }

        private static Button LeaderCard(RectTransform parent, Leader leader, System.Action onTap)
        {
            Color c = RarityColor(leader.Rarity);
            RectTransform card = UiKit.Child(parent, leader.Id, 168);
            Button button = null;
            if (onTap != null)
            {
                button = UiKit.Button(card, null, 0, Theme.Card, onTap);
                card.GetComponent<Image>().pixelsPerUnitMultiplier = UiSprites.RadiusMultiplier(32f);
                UiKit.Border(card, c, 32f);
            }
            else
            {
                UiKit.Card(card, Theme.Card, 32f, Theme.WithAlpha(c, 0.8f));
            }

            if (leader.Rarity == Rarity.Legendary)
            {
                RectTransform glow = UiKit.Fill(card, "Glow", -6);
                glow.SetAsFirstSibling();
                Image g = UiKit.Rounded(glow, Theme.WithAlpha(Theme.Sun, 0.35f), 38f);
                glow.gameObject.AddComponent<Pulse>().Target = g;
            }

            RectTransform stripe = UiKit.Anchored(card, "Stripe", Vector2.zero, new Vector2(0, 1), 0, 0, -16, 0);
            UiKit.Rounded(stripe, c, 8f);
            UiKit.IconTile(UiKit.Pinned(card, "Tile", new Vector2(0, 0.5f), new Vector2(96, 96), new Vector2(34, 0)), RarityIcon(leader.Rarity), c, 26f, 16f);
            UiKit.Label(UiKit.Anchored(card, "Name", new Vector2(0, 1), new Vector2(1, 1), 150, -62, 230, 16), leader.Archetype.displayName,
                Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UiKit.Label(UiKit.Anchored(card, "Bonus", new Vector2(0, 0), new Vector2(1, 1), 150, 50, 28, 66),
                string.Join(", ", leader.Bonus.Select(e => e.Describe())), Theme.Small, Theme.Mint, TextAlignmentOptions.MidlineLeft);
            UiKit.Label(UiKit.Anchored(card, "Drawback", new Vector2(0, 0), new Vector2(1, 0), 150, 14, 28, -46),
                leader.HasDrawback ? "Drawback: " + string.Join(", ", leader.Drawback.Select(e => e.Describe())) : "No drawback",
                Theme.Small, leader.HasDrawback ? Theme.Rose : Theme.FaintText, TextAlignmentOptions.MidlineLeft, wrap: false);

            RectTransform tag = UiKit.Pinned(card, "Rarity", new Vector2(1, 1), new Vector2(196, 46), new Vector2(-22, -18));
            UiKit.Rounded(tag, c, 23f);
            UiKit.Label(UiKit.Fill(tag, "Text", 4), leader.Rarity.ToString(), Theme.Small, Theme.NightDeep, TextAlignmentOptions.Center,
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
            DriftProgress d = economy.Drift;
            if (!d.CanDrift(economy.Model))
            {
                return;
            }

            picked.Clear();
            List<Leader> draw = d.DrawFor(economy.Model);
            int seats = d.Settings.Council.SeatsFor(d.ColonyNumber + 1);
            (RectTransform root, RectTransform card) = shell.Popup("DriftPopup", 1000f);
            popup = root;
            UiKit.Label(UiKit.Child(card, "Title", 76), $"Drift to {d.Settings.PlanetName(d.PlanetIndex + 1)}", Theme.Title, Theme.Cream,
                TextAlignmentOptions.Center, heading: true);
            double[] odds = d.Settings.Council.RarityOdds(d.ProgressPoints(economy.Model));
            string legendary = (100 * odds[(int)Rarity.Legendary]).ToString("0.#", CultureInfo.InvariantCulture);
            UiKit.Label(UiKit.Child(card, "Intro", 116),
                $"Pick up to {seats} leaders for the new council. Credits and buildings start over; Crystals come with you. " +
                $"<color={Theme.Tag(Theme.Sun)}>{legendary}% Legendary chance each.</color>", Theme.Small, Theme.SoftText, TextAlignmentOptions.Center);

            foreach (Leader leader in draw)
            {
                Leader l = leader;
                Button b = null;
                b = LeaderCard(card, leader, () => TogglePick(l, b, seats));
                RectTransform check = UiKit.Pinned(b.transform, "Picked", new Vector2(1, 0), new Vector2(64, 64), new Vector2(-22, 18));
                UiKit.IconImage(check, Icon.Check);
                check.gameObject.SetActive(false);
            }

            pickedText = UiKit.Label(UiKit.Child(card, "Picked", 50), "", Theme.Body, Theme.Cream, TextAlignmentOptions.Center, heading: true);
            UpdatePicked(seats);
            RectTransform buttons = UiKit.Child(card, "Buttons", Theme.ButtonHeight);
            HorizontalLayoutGroup row = UiKit.Row(buttons, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            UiKit.Secondary(UiKit.Child(buttons, "Cancel"), "Not yet", () => shell.ClosePopup(root), Theme.Heading);
            UiKit.Primary(UiKit.Child(buttons, "Confirm"), "Drift!", ConfirmDrift);
        }

        private void TogglePick(Leader leader, Button card, int seats)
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
                Juice.PopIn(check);
                card.GetComponent<ButtonLook>().SetFill(Theme.Hex("#2a5246"));
            }
            else
            {
                Juice.Shake((RectTransform)card.transform);
                shell.Toast($"All {seats} seats are taken. Tap a chosen leader to swap.", Icon.Crown);
            }

            UpdatePicked(seats);
        }

        private void UpdatePicked(int seats) =>
            UiKit.Set(pickedText, $"Chosen {picked.Count} of {seats}");

        private void ConfirmDrift()
        {
            if (economy.TryDrift(picked))
            {
                shell.ClosePopup(popup);
                popup = null;
                shell.ShowTab(UiTab.Colony);
            }
        }

        // ─── helpers ─────────────────────────────────────────────────────

        private static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                Destroy(rt.GetChild(i).gameObject);
            }
        }

        private static void SectionTitle(RectTransform parent, string text, Icon icon)
        {
            RectTransform row = UiKit.Child(parent, "Title", 80);
            UiKit.IconImage(UiKit.Pinned(row, "Icon", new Vector2(0, 0), new Vector2(56, 56), new Vector2(4, 6)), icon);
            UiKit.Label(UiKit.Anchored(row, "Text", Vector2.zero, Vector2.one, 76, 0, 0, 0), text, Theme.Heading, Theme.Cream,
                TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
        }

        public static Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return Theme.Mint;
                case Rarity.Rare: return Theme.Sky;
                case Rarity.Epic: return Theme.Violet;
                case Rarity.Legendary: return Theme.Sun;
                default: return Theme.SoftText;
            }
        }

        public static Icon RarityIcon(Rarity r)
        {
            switch (r)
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
        public static string LeaderCardText(Leader leader)
        {
            string plus = string.Join(", ", leader.Bonus.Select(e => e.Describe()));
            string minus = leader.HasDrawback ? "Drawback: " + string.Join(", ", leader.Drawback.Select(e => e.Describe())) : "No drawback";
            // Describe() already carries the sign, so no extra +/- here.
            return $"<b>{leader.Name}</b>\n{plus}\n<size=24>{minus}</size>";
        }

        public static string DriftIntroText(DriftProgress d, ColonyEconomyModel model, int seats)
        {
            double[] odds = d.Settings.Council.RarityOdds(d.ProgressPoints(model));
            string legendary = (100 * odds[(int)Rarity.Legendary]).ToString("0.#", CultureInfo.InvariantCulture);
            return $"A small group of colonists will leave to found a new home. {model.LevelName} stays on The Road So Far and gives a lasting bonus.\n" +
                   $"Pick up to {seats} leaders for the new council. Crystals come with you; credits and buildings start over.\n" +
                   $"<size=24>Each leader has a {legendary}% chance to be Legendary. Staying longer and growing bigger raises it.</size>";
        }

        /*
        ┌─ DriftPanel ────────────────────────────────────
        │  lists past colonies, their total bonus and the council
        ├─ example ───────────────────────────────────────
        │      no past colonies  →  "No colonies left behind yet. Reach Village to drift…" …
        */
        public static string RoadSoFarText(DriftProgress d, ColonyEconomyModel model)
        {
            StringBuilder s = new StringBuilder();
            if (d.PastColonies.Count == 0)
            {
                s.AppendLine("No colonies left behind yet. Reach Village to drift to the next planet.\n");
            }

            int n = 1;
            foreach (PastColony p in d.PastColonies)
            {
                string level = model != null ? model.GetLevel(p.LevelReached).displayName : $"level {p.LevelReached}";
                s.AppendLine($"<b>Colony {n++}: {p.PlanetName}</b>");
                string research = p.ResearchDone > 0 ? $", {p.ResearchDone} research" : "";
                s.AppendLine($"   {level}, {p.ProjectsDone} terraforming done{research}, {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(p.SecondsPlayed))}");
            }

            if (model != null)
            {
                s.AppendLine($"<b>Colony {n}: {d.PlanetName}</b> (here now)");
                s.AppendLine($"   {model.LevelName}, {model.ProjectsDone} terraforming done, {ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(model.SecondsPlayed))}");
            }

            List<ColonyEffect> legacy = d.LegacyBonus().ToEffects();
            s.AppendLine();
            s.AppendLine("<b>Lasting bonus from past colonies</b>");
            s.AppendLine(legacy.Count > 0 ? "   " + string.Join(", ", legacy.Select(e => e.Describe())) : "   None yet");

            s.AppendLine();
            s.AppendLine($"<b>Council</b> ({d.Council.Count} of {d.Seats} seats)");
            if (d.Council.Count == 0)
            {
                s.AppendLine("   Empty. Leaders join when you drift.");
            }

            foreach (Leader leader in d.Council)
            {
                s.AppendLine("   " + leader.Describe());
            }

            return s.ToString();
        }
    }
}
