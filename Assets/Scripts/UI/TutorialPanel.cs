/*
╔═ TutorialPanel.cs ════════════════════════════════════════════════════════════════════
║  ui · tutorial
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  coach card
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
using Driftward.Onboarding;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ TutorialPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows the tutorial's coach card under the goal line
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy   ColonyEconomy
    ┃      canvas    RectTransform   the shell is built on it
    ┃      shell     UIShell
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      OnAcknowledgeClicked()  →  void
    ┃      Skip()                  →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class TutorialPanel : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private UIShell shell;
        private RectTransform card;
        private TextMeshProUGUI text;
        private Button next;
        private RectTransform nextRect;
        private RectTransform textRect;
        private float nextRefresh;
        private string shownText;

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            shell = UIShell.GetOrCreate(canvas);

            // The first-launch story plays before the coach card appears.
            UIKit.GetOrAdd<StoryIntroPanel>(gameObject).SetUp(economy, canvas);
        }

        private void Update()
        {
            Tutorial tutorial = economy.Tutorial;
            bool storyFirst = economy.Intro != null && !economy.Intro.IsSeen;
            if (tutorial == null || tutorial.IsDone || storyFirst || economy.Model == null || shell == null)
            {
                Hide();
                return;
            }

            if (card == null)
            {
                Build();
            }

            // The goal line changes a few times a second at most.
            if (Time.unscaledTime < nextRefresh)
            {
                return;
            }

            nextRefresh = Time.unscaledTime + 0.25f;
            RefreshText(tutorial);
            RefreshNextButton(tutorial);
        }

        private void RefreshText(Tutorial tutorial)
        {
            string now = tutorial.GetText(ColonyGoals.GetNextGoal(economy.Model).Text);
            if (UIKit.TrySetText(text, now) && shownText != null)
            {
                Juice.PlayPop(card, 0.04f);
            }

            shownText = now;
        }

        private void RefreshNextButton(Tutorial tutorial)
        {
            string label = tutorial.ButtonText;
            bool hasNext = label != null;
            if (nextRect.gameObject.activeSelf != hasNext)
            {
                nextRect.gameObject.SetActive(hasNext);
                if (hasNext)
                {
                    Juice.PlayPopIn(nextRect);
                }
            }

            if (hasNext)
            {
                UIKit.SetLabel(next, label);
            }
        }

        private void Build()
        {
            card = UIKit.Anchored(shell.Window, "TutorialCard", new Vector2(0, 1), new Vector2(1, 1), 0, -262, 0, -12);
            UIKit.Card(card, Theme.WithAlpha(Theme.NightDeep, 0.94f), 36f, Theme.WithAlpha(Theme.Sky, 0.7f));
            RectTransform face = UIKit.Pinned(card, "Guide", new Vector2(0, 1), new Vector2(96, 96), new Vector2(22, -22));
            UIKit.IconTile(face, Icon.Colonists, Theme.Sky, 48f, 14f);
            UIKit.Label(UIKit.Anchored(card, "Name", new Vector2(0, 0), new Vector2(0, 0), 14, 82, 126, 30), "Guide", Theme.Small, Theme.Sky,
                TextAlignmentOptions.Center, heading: true, wrap: false);
            textRect = UIKit.Anchored(card, "Text", Vector2.zero, Vector2.one, 136, 20, 270, 20);
            text = UIKit.Label(textRect, "", Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft);

            nextRect = UIKit.Pinned(card, "Next", new Vector2(1, 1), new Vector2(230, Theme.ButtonHeight), new Vector2(-22, -22));
            next = UIKit.Primary(nextRect, "", OnAcknowledgeClicked, Theme.Body);
            RectTransform skip = UIKit.Pinned(card, "Skip", new Vector2(1, 0), new Vector2(230, 96), new Vector2(-22, 10));
            UIKit.Button(skip, "Skip tutorial", Theme.Small, new Color(0, 0, 0, 0), Skip).GetComponentInChildren<TextMeshProUGUI>().color = Theme.SoftText;
            Juice.PlayPopIn(card);
            ShowLevelCard(false);
            nextRefresh = 0;
            shownText = null;
        }

        private void Hide()
        {
            if (card != null)
            {
                Destroy(card.gameObject);
                card = null;
                ShowLevelCard(true);
            }
        }

        // The coach card covers the level card over the colony view; the
        // tutorial says what to do next anyway.
        private void ShowLevelCard(bool show)
        {
            Transform level = shell != null && shell.Window != null ? shell.Window.Find("Level") : null;
            if (level != null)
            {
                level.gameObject.SetActive(show);
            }
        }

        public void OnAcknowledgeClicked()
        {
            if (economy.Tutorial != null && economy.Tutorial.TryAdvanceOnTap())
            {
                economy.SaveNow();
                nextRefresh = 0;
            }
        }

        public void Skip()
        {
            economy.Tutorial?.Skip();
            economy.SaveNow();
            Hide();
        }
    }
}
