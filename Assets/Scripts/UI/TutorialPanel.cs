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
        private const float RefreshSeconds = 0.25f;
        private const float TextChangePop = 0.04f;

        private const int CardBottom = 262;
        private const int CardTopOverhang = 12;
        private const float CardAlpha = 0.94f;
        private const float CardRadius = 36f;
        private const float CardBorderAlpha = 0.7f;
        private const int CardInset = 22;

        private const int GuideSize = 96;
        private const float GuideTileRadius = 48f;
        private const float GuideIconInset = 14f;
        private const int NameLeft = 14;
        private const int NameBottom = 82;
        private const int NameRight = 126;
        private const int NameTop = 30;

        private const int TextLeft = 136;
        private const int TextRight = 270;
        private const int TextVerticalMargin = 20;

        private const int ButtonWidth = 230;
        private const int SkipHeight = 96;
        private const int SkipRise = 10;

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

            nextRefresh = Time.unscaledTime + RefreshSeconds;
            RefreshText(tutorial);
            RefreshNextButton(tutorial);
        }

        private void RefreshText(Tutorial tutorial)
        {
            string now = tutorial.GetText(ColonyGoals.GetNextGoal(economy.Model).Text);
            if (UIKit.TrySetText(text, now) && shownText != null)
            {
                Juice.PlayPop(card, TextChangePop);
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
            card = UIKit.Anchored(shell.Window, "TutorialCard", new Vector2(0, 1), new Vector2(1, 1), 0, -CardBottom, 0, -CardTopOverhang);
            UIKit.Card(card, Theme.WithAlpha(Theme.NightDeep, CardAlpha), CardRadius, Theme.WithAlpha(Theme.Sky, CardBorderAlpha));
            RectTransform face = UIKit.Pinned(card, "Guide", new Vector2(0, 1), new Vector2(GuideSize, GuideSize), new Vector2(CardInset, -CardInset));
            UIKit.IconTile(face, Icon.Colonists, Theme.Sky, GuideTileRadius, GuideIconInset);
            UIKit.Label(UIKit.Anchored(card, "Name", new Vector2(0, 0), new Vector2(0, 0), NameLeft, NameBottom, NameRight, NameTop), "Guide", Theme.Small, Theme.Sky,
                TextAlignmentOptions.Center, heading: true, wrap: false);
            textRect = UIKit.Anchored(card, "Text", Vector2.zero, Vector2.one, TextLeft, TextVerticalMargin, TextRight, TextVerticalMargin);
            text = UIKit.Label(textRect, "", Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft);

            nextRect = UIKit.Pinned(card, "Next", new Vector2(1, 1), new Vector2(ButtonWidth, Theme.ButtonHeight), new Vector2(-CardInset, -CardInset));
            next = UIKit.Primary(nextRect, "", OnAcknowledgeClicked, Theme.Body);
            RectTransform skip = UIKit.Pinned(card, "Skip", new Vector2(1, 0), new Vector2(ButtonWidth, SkipHeight), new Vector2(-CardInset, SkipRise));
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
