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
    ┃  builds the Research Lab button and popup of branches and items
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy    ColonyEconomy
    ┃      canvas     RectTransform   built here with UiKit
    ┃      position   Vector2         (0, 160)
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ButtonText(…)                                              →  string
    ┃      IntroText(…)                                               →  string
    ┃      BranchTitle(…)                                             →  string
    ┃      ItemLabel(ResearchLab, ResearchItem, ColonyEconomyModel)   →  string
    ┃      BuildingChoiceText(…)                                      →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class ResearchPanel : MonoBehaviour
    {
        private static readonly Color Lab = new Color(0.27f, 0.45f, 0.62f);
        private static readonly Color DoneColor = new Color(0.82f, 0.9f, 0.82f);
        private static readonly Color Locked = new Color(0.78f, 0.78f, 0.78f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to put the button and popup on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Where the Research Lab button sits on the canvas.")]
        [SerializeField] private Vector2 position = new Vector2(0, 160);

        private Button labButton;
        private RectTransform popup;
        private string shownState = "";

        private void Start()
        {
            if (canvas == null || economy == null || economy.Research == null)
            {
                enabled = false;
                return;
            }

            labButton = UiKit.Button(UiKit.Box(canvas, "ResearchButton", new Vector2(980, 70), position), "Research Lab", 30, Lab, Open);
        }

        private void Update()
        {
            ResearchLab lab = economy.Research;
            ColonyEconomyModel model = economy.Model;
            if (lab == null || model == null)
            {
                return;
            }

            labButton.interactable = lab.IsOpen(model);
            UiKit.SetLabel(labButton, ButtonText(lab, model));

            // Rebuild the open popup when something changes, such as the progress percent.
            if (popup != null && State(lab, model) != shownState)
            {
                Open();
            }
        }

        // ─── popup ───────────────────────────────────────────────────────

        private void Close()
        {
            if (popup != null)
            {
                Destroy(popup.gameObject);
                popup = null;
            }
        }

        private void Open()
        {
            ResearchLab lab = economy.Research;
            ColonyEconomyModel model = economy.Model;
            Close();
            shownState = State(lab, model);
            popup = UiKit.Fill(canvas, "ResearchPopup");
            UiKit.Panel(popup, Dim);
            RectTransform box = UiKit.Box(popup, "Box", new Vector2(1000, 1640), Vector2.zero);
            UiKit.Panel(box, UiKit.Paper);
            UiKit.Text(UiKit.Box(box, "Title", new Vector2(900, 80), new Vector2(0, 760)), "Research Lab", 52, UiKit.Ink).fontStyle = FontStyles.Bold;
            UiKit.Text(UiKit.Box(box, "Intro", new Vector2(940, 60), new Vector2(0, 700)), IntroText(lab, model), 26, UiKit.Ink);

            float y = 620;
            foreach (ResearchBranch branch in new[] { ResearchBranch.Nature, ResearchBranch.Community, ResearchBranch.Discovery })
            {
                UiKit.Text(UiKit.Box(box, $"{branch}Title", new Vector2(940, 50), new Vector2(0, y)), BranchTitle(lab, branch), 34, UiKit.Ink,
                    TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
                y -= 58;
                foreach (ResearchItem item in lab.Settings.InBranch(branch))
                {
                    ResearchItem it = item;
                    Button row = UiKit.Button(UiKit.Box(box, item.id, new Vector2(940, 60), new Vector2(0, y)), null, 24, RowColor(lab, it, model),
                        () => { if (economy.TryStartResearch(it)) Open(); });
                    row.interactable = lab.CanStart(it, model);
                    UiKit.Text(UiKit.Fill(row.transform, "Label", 8), ItemLabel(lab, it, model), 24, UiKit.Ink, TextAlignmentOptions.Left);
                    y -= 64;
                }

                if (branch == ResearchBranch.Community)
                {
                    IReadOnlyList<SpecialBuilding> offer = lab.CommunityOffer();
                    for (int i = 0; i < offer.Count; i++)
                    {
                        SpecialBuilding b = offer[i];
                        Button pick = UiKit.Button(UiKit.Box(box, b.id, new Vector2(300, 80), new Vector2(-320 + i * 320, y - 10)), null, 22, UiKit.Green,
                            () => { if (economy.TryChooseCommunityBuilding(b.id)) Open(); });
                        UiKit.Text(UiKit.Fill(pick.transform, "Label", 6), BuildingChoiceText(b), 22, Color.white);
                    }

                    y -= offer.Count > 0 ? 100 : 0;
                }

                y -= 20;
            }

            UiKit.Button(UiKit.Box(box, "Close", new Vector2(400, 100), new Vector2(0, -760)), "Close", 34, UiKit.Green, Close);
        }

        private static Color RowColor(ResearchLab lab, ResearchItem item, ColonyEconomyModel model)
        {
            if (lab.IsDone(item.id)) return DoneColor;
            if (lab.Current == item) return UiKit.Sun;
            return lab.CanStart(item, model) ? Color.white : Locked;
        }

        // A string that changes whenever the popup would look different.
        private static string State(ResearchLab lab, ColonyEconomyModel model) =>
            $"{lab.DoneCount}|{lab.Current?.id}|{(int)(lab.CurrentFraction * 100)}|{lab.CommunityBuildingId}|" +
            string.Concat(lab.Settings.Items.Select(i => lab.CanStart(i, model) ? "1" : "0"));

        // ─── text, static so the tests can check it ──────────────────────

        public static string ButtonText(ResearchLab lab, ColonyEconomyModel model)
        {
            if (!lab.IsOpen(model))
            {
                return $"Research Lab opens at {model.GetLevel(lab.Settings.RequiredLevel).displayName}";
            }

            if (lab.Current != null)
            {
                string left = ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(lab.SecondsLeft(model.Modifiers.ResearchSpeedMultiplier)));
                return $"Research Lab: {lab.Current.displayName} {lab.CurrentFraction * 100:0}%, {left} left";
            }

            return lab.CommunityOffer().Count > 0 ? "Research Lab: choose a community building!" : "Research Lab: pick something to study";
        }

        public static string IntroText(ResearchLab lab, ColonyEconomyModel model)
        {
            double speed = model.Modifiers.ResearchSpeedMultiplier;
            string pace = speed > 1.0001 ? $" Research speed x{speed:0.00}." : "";
            return $"Colonists study one thing at a time, even while you're away. Research starts over when you drift.{pace}";
        }

        public static string BranchTitle(ResearchLab lab, ResearchBranch branch)
        {
            int total = lab.Settings.InBranch(branch).Count();
            int done = lab.Settings.InBranch(branch).Count(i => lab.IsDone(i.id));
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
        │  writes an item row: state, name, effects, and cost when next
        ├─ example ───────────────────────────────────────
        │      studied item  →  a done row without cost or time
        */
        public static string ItemLabel(ResearchLab lab, ResearchItem item, ColonyEconomyModel model)
        {
            string effects = string.Join(", ", item.effects.Select(e => e.Describe()));
            if (lab.IsDone(item.id))
            {
                return $"<b>{item.displayName}</b>  done: {effects}";
            }

            if (lab.Current == item)
            {
                string left = ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(lab.SecondsLeft(model.Modifiers.ResearchSpeedMultiplier)));
                return $"<b>{item.displayName}</b>  studying {lab.CurrentFraction * 100:0}%, {left} left: {effects}";
            }

            string time = ColonyHUD.FormatDuration(System.TimeSpan.FromSeconds(item.StudySeconds / model.Modifiers.ResearchSpeedMultiplier));
            return $"<b>{item.displayName}</b>  {ColonyHUD.FormatNumber(item.cost)} credits, {time}: {effects}";
        }

        public static string BuildingChoiceText(SpecialBuilding b) =>
            $"<b>{b.displayName}</b>\n{string.Join(", ", b.effects.Select(e => e.Describe()))}";
    }
}
