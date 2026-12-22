/*
╔═ StoryIntroPanel.cs ══════════════════════════════════════════════════════════════════
║  ui · story intro
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      TutorialPanel  →  first launch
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
    ┏━ StoryIntroPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  covers the screen with the story, one line at a time
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy     ColonyEconomy   set by Init
    ┃      canvas      RectTransform   set by Init
    ┃      IsShowing   bool            story on screen
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SetUp(ColonyEconomy, RectTransform)  →  void
    ┃      ShowNextLine()                       →  void
    ┃      Skip()                               →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TutorialPanel.Start   added at runtime, scene unchanged
    */
    public sealed class StoryIntroPanel : MonoBehaviour
    {
        private const float MiddleAnchor = 0.5f;

        private const float FirstFadeSeconds = 0.6f;
        private const float LineFadeOutSeconds = 0.15f;
        private const float LineFadeInSeconds = 0.35f;
        private const float CloseFadeSeconds = 0.4f;

        private const float LineBottomAnchor = 0.3f;
        private const float LineTopAnchor = 0.78f;
        private const int LineSideMargin = 96;

        private const float DotSlotWidth = 40f;
        private const int DotSpacing = 40;
        private const int DotSize = 20;
        private const int DotCentreOffset = 10;
        private const int DotsRise = 340;

        private const int NextButtonWidth = 420;
        private const int NextButtonRise = 180;
        private const int SkipButtonWidth = 200;
        private const int SkipButtonHeight = 96;
        private const int SkipButtonInset = 32;

        private ColonyEconomy economy;
        private RectTransform canvas;
        private RectTransform root;
        private CanvasGroup textGroup;
        private TextMeshProUGUI text;
        private Button next;
        private Image[] dots;
        private bool isClosing;

        public bool IsShowing => root != null;

        public void SetUp(ColonyEconomy colony, RectTransform uiCanvas)
        {
            economy = colony;
            canvas = uiCanvas;
        }

        private void Update()
        {
            StoryIntro intro = economy != null ? economy.Intro : null;
            if (intro == null || canvas == null)
            {
                return;
            }

            if (intro.IsSeen)
            {
                if (root != null && !isClosing)
                {
                    Close();
                }

                return;
            }

            if (root == null)
            {
                Build(intro);
            }

            // Stay above anything the game builds later, such as popups.
            if (root.GetSiblingIndex() != root.parent.childCount - 1)
            {
                root.SetAsLastSibling();
            }
        }

        private void Build(StoryIntro intro)
        {
            isClosing = false;
            BuildBackdrop();
            // Text and buttons stay clear of notches and rounded corners.
            RectTransform safe = UIKit.Fill(root, "SafeArea");
            safe.gameObject.AddComponent<SafeAreaFit>();

            BuildLine(safe, intro);
            BuildDots(safe);
            BuildButtons(safe, intro);
            ShowDots(intro.Index);
            textGroup.alpha = 0;
            Juice.PlayFade(textGroup, 1f, FirstFadeSeconds);
        }

        private void BuildBackdrop()
        {
            root = UIKit.Fill(canvas, "StoryIntro");
            UIKit.GetOrAdd<CanvasGroup>(root.gameObject);
            Image back = UIKit.Panel(root, Theme.NightDeep);
            // A tap anywhere on the screen goes on, like the Next button.
            Button tapAnywhere = root.gameObject.AddComponent<Button>();
            tapAnywhere.targetGraphic = back;
            tapAnywhere.transition = Selectable.Transition.None;
            tapAnywhere.onClick.AddListener(ShowNextLine);
        }

        private void BuildLine(RectTransform safe, StoryIntro intro)
        {
            RectTransform textRect = UIKit.Anchored(safe, "Line", new Vector2(0, LineBottomAnchor), new Vector2(1, LineTopAnchor), LineSideMargin, 0, LineSideMargin, 0);
            textGroup = textRect.gameObject.AddComponent<CanvasGroup>();
            textGroup.blocksRaycasts = false;
            text = UIKit.Label(textRect, intro.Line, Theme.Title, Theme.Cream, TextAlignmentOptions.Center, heading: true);
        }

        // One dot per line, the current one lit.
        private void BuildDots(RectTransform safe)
        {
            RectTransform dotRow = UIKit.Pinned(safe, "Dots", new Vector2(MiddleAnchor, 0), new Vector2(StoryIntro.Lines.Length * DotSlotWidth, DotSize), new Vector2(0, DotsRise));
            dots = new Image[StoryIntro.Lines.Length];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = UIKit.Dot(UIKit.Pinned(dotRow, "Dot" + i, new Vector2(0, MiddleAnchor), new Vector2(DotSize, DotSize), new Vector2(DotCentreOffset + i * DotSpacing, 0)), Theme.Line);
            }
        }

        private void BuildButtons(RectTransform safe, StoryIntro intro)
        {
            RectTransform nextRect = UIKit.Pinned(safe, "Next", new Vector2(MiddleAnchor, 0), new Vector2(NextButtonWidth, Theme.ButtonHeight), new Vector2(0, NextButtonRise));
            next = UIKit.Primary(nextRect, intro.ButtonText, ShowNextLine);

            RectTransform skip = UIKit.Pinned(safe, "Skip", new Vector2(1, 1), new Vector2(SkipButtonWidth, SkipButtonHeight), new Vector2(-SkipButtonInset, -SkipButtonInset));
            UIKit.Button(skip, "Skip", Theme.Body, new Color(0, 0, 0, 0), Skip).GetComponentInChildren<TextMeshProUGUI>().color = Theme.SoftText;
        }

        public void ShowNextLine()
        {
            StoryIntro intro = economy != null ? economy.Intro : null;
            if (intro == null || intro.IsSeen || root == null || isClosing)
            {
                return;
            }

            if (intro.TryFinishStory())
            {
                economy.SaveNow();
                Close();
                return;
            }

            ShowDots(intro.Index);
            UIKit.SetLabel(next, intro.ButtonText);
            Juice.PlayFade(textGroup, 0f, LineFadeOutSeconds, () =>
            {
                if (text != null)
                {
                    text.text = economy.Intro.Line;
                    Juice.PlayFade(textGroup, 1f, LineFadeInSeconds);
                }
            });
        }

        public void Skip()
        {
            if (economy == null || economy.Intro == null || isClosing)
            {
                return;
            }

            economy.Intro.Skip();
            economy.SaveNow();
            Close();
        }

        private void ShowDots(int current)
        {
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].color = i == current ? Theme.Sun : Theme.Line;
            }
        }

        private void Close()
        {
            isClosing = true;
            GameObject going = root.gameObject;
            Juice.PlayFade(going.GetComponent<CanvasGroup>(), 0f, CloseFadeSeconds, () =>
            {
                Destroy(going);
                root = null;
                isClosing = false;
            });
        }
    }
}
