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
    ┃  builds the Drift and Road So Far buttons and their popups
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy    ColonyEconomy
    ┃      canvas     RectTransform   built here with UiKit
    ┃      position   Vector2         (0, 60)
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      LeaderCardText(Leader)                             →  string
    ┃      DriftIntroText(…)                                  →  string
    ┃      RoadSoFarText(DriftProgress, ColonyEconomyModel)   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class DriftPanel : MonoBehaviour
    {
        private static readonly Color Coral = new Color(1f, 0.55f, 0.43f);
        private static readonly Color Teal = new Color(0.09f, 0.25f, 0.29f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to put the buttons and popups on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Where the middle of the two buttons sits on the canvas.")]
        [SerializeField] private Vector2 position = new Vector2(0, 60);

        private Button driftButton;
        private Button roadButton;
        private RectTransform popup;
        private readonly List<Leader> picked = new List<Leader>();

        private void Start()
        {
            if (canvas == null || economy == null || economy.Drift == null)
            {
                enabled = false;
                return;
            }

            driftButton = UiKit.Button(UiKit.Box(canvas, "DriftButton", new Vector2(480, 80), position + new Vector2(-250, 0)), "Drift", 30, Coral, OpenDraw);
            roadButton = UiKit.Button(UiKit.Box(canvas, "RoadSoFarButton", new Vector2(480, 80), position + new Vector2(250, 0)), "The Road So Far", 30, Teal, OpenRoad);
        }

        private void Update()
        {
            if (economy.Model == null || economy.Drift == null)
            {
                return;
            }

            bool can = economy.Drift.CanDrift(economy.Model);
            driftButton.interactable = can;
            UiKit.SetLabel(driftButton, can ? $"Drift to {economy.Drift.Settings.PlanetName(economy.Drift.PlanetIndex + 1)}" : economy.Drift.DriftRequirement(economy.Model));
        }

        // ─── popups ──────────────────────────────────────────────────────

        private RectTransform NewPopup(string title)
        {
            ClosePopup();
            popup = UiKit.Fill(canvas, "DriftPopup");
            UiKit.Panel(popup, Dim);
            RectTransform box = UiKit.Box(popup, "Box", new Vector2(980, 1560), Vector2.zero);
            UiKit.Panel(box, UiKit.Paper);
            UiKit.Text(UiKit.Box(box, "Title", new Vector2(900, 90), new Vector2(0, 710)), title, 52, UiKit.Ink).fontStyle = FontStyles.Bold;
            return box;
        }

        private void ClosePopup()
        {
            if (popup != null)
            {
                Destroy(popup.gameObject);
                popup = null;
            }
        }

        private void OpenRoad()
        {
            RectTransform box = NewPopup("The Road So Far");
            UiKit.Text(UiKit.Box(box, "Body", new Vector2(900, 1260), new Vector2(0, 0)),
                RoadSoFarText(economy.Drift, economy.Model), 30, UiKit.Ink, TextAlignmentOptions.TopLeft);
            UiKit.Button(UiKit.Box(box, "Close", new Vector2(400, 100), new Vector2(0, -700)), "Close", 34, UiKit.Green, ClosePopup);
        }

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
            RectTransform box = NewPopup($"Drift to {d.Settings.PlanetName(d.PlanetIndex + 1)}");
            UiKit.Text(UiKit.Box(box, "Intro", new Vector2(900, 220), new Vector2(0, 560)),
                DriftIntroText(d, economy.Model, seats), 28, UiKit.Ink, TextAlignmentOptions.Top);

            var cards = new List<Button>();
            for (int i = 0; i < draw.Count; i++)
            {
                Leader leader = draw[i];
                Button card = null;
                card = UiKit.Button(UiKit.Box(box, $"Leader{i}", new Vector2(900, 160), new Vector2(0, 360 - i * 175)), null, 28, RarityColor(leader.Rarity),
                    () => TogglePick(leader, card, seats));
                UiKit.Text(UiKit.Fill(card.transform, "Label", 12), LeaderCardText(leader), 28, Color.white, TextAlignmentOptions.Left);
                cards.Add(card);
            }

            UiKit.Button(UiKit.Box(box, "Cancel", new Vector2(380, 110), new Vector2(-220, -690)), "Not yet", 34, new Color(0.5f, 0.5f, 0.5f), ClosePopup);
            UiKit.Button(UiKit.Box(box, "Confirm", new Vector2(380, 110), new Vector2(220, -690)), "Drift!", 38, Coral, ConfirmDrift);
        }

        private void TogglePick(Leader leader, Button card, int seats)
        {
            Image image = card.GetComponent<Image>();
            if (picked.Contains(leader))
            {
                picked.Remove(leader);
                image.color = RarityColor(leader.Rarity);
            }
            else if (picked.Count < seats)
            {
                picked.Add(leader);
                image.color = Color.Lerp(RarityColor(leader.Rarity), Color.black, 0.45f);
            }
        }

        private void ConfirmDrift()
        {
            if (economy.TryDrift(picked))
            {
                ClosePopup();
            }
        }

        // ─── text, static so the tests can check it ──────────────────────

        public static Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return new Color(0.25f, 0.62f, 0.45f);
                case Rarity.Rare: return new Color(0.22f, 0.5f, 0.75f);
                case Rarity.Epic: return new Color(0.5f, 0.38f, 0.85f);
                case Rarity.Legendary: return new Color(0.85f, 0.6f, 0.1f);
                default: return new Color(0.45f, 0.5f, 0.58f);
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
            var s = new StringBuilder();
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
