/*
╔═ MinigameRunner.cs ═══════════════════════════════════════════════════════════════════
║  minigames · framework
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  minigame popup
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Economy;
using Driftward.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameRunner ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  offers pop-up minigames, plays them in a popup, pays Crystals
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy          ColonyEconomy
    ┃      canvas           RectTransform   popup and bubble built here
    ┃      minigames        List<MinigameDefinition>
    ┃      minWaitMinutes   float           8, min 1
    ┃      maxWaitMinutes   float           12, min 1
    ┃      offerSeconds     float           60, min 1
    ┃      Ads              IRewardedAds    fake in Editor and dev builds
    ┃      Schedule         MinigameSchedule
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      OfferNow()          →  void, also a context menu item
    ┃      ResultLine(float)   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class MinigameRunner : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to show the bubble and popup on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("The minigames that can be offered.")]
        [SerializeField] private List<MinigameDefinition> minigames = new List<MinigameDefinition>();

        [Header("How often (starting points to tune)")]
        [SerializeField, Min(1f)] private float minWaitMinutes = 8f;
        [SerializeField, Min(1f)] private float maxWaitMinutes = 12f;
        [Tooltip("How long the bubble stays if nobody taps it.")]
        [SerializeField, Min(1f)] private float offerSeconds = 60f;

        private MinigameSchedule schedule;
        private Button bubble;
        private RectTransform bubbleRect;
        private Image bubbleIcon;
        private TextMeshProUGUI bubbleTitle;
        private TextMeshProUGUI bubbleTime;
        private RectTransform popup;
        private Image titleIcon;
        private TextMeshProUGUI title;
        private TextMeshProUGUI howToPlay;
        private TextMeshProUGUI status;
        private ProgressBar timer;
        private TextMeshProUGUI timerText;
        private TextMeshProUGUI wonAmount;
        private RectTransform playArea;
        private RectTransform resultPanel;
        private TextMeshProUGUI resultText;
        private Button doubleButton;
        private MinigameDefinition playing;
        private MinigameBase game;
        private MinigameRound round;

        public IRewardedAds Ads { get; set; }

        public MinigameSchedule Schedule => schedule;

        private void Awake()
        {
            Ads ??= Application.isEditor || Debug.isDebugBuild ? new FakeRewardedAds() : (IRewardedAds)new NoAds();
            minigames.RemoveAll(m => m == null || m.prefab == null);
            schedule = new MinigameSchedule(minigames.Count, minWaitMinutes * 60f, maxWaitMinutes * 60f, offerSeconds, System.Environment.TickCount);
        }

        private void Update()
        {
            // Research such as Sky Watching makes the wait between bubbles
            // shorter; the offer and the round keep their own length.
            float dt = Time.unscaledDeltaTime;
            bool waiting = !schedule.IsOffering && !schedule.IsPlaying;
            if (waiting && economy != null && economy.Model != null)
            {
                dt /= (float)economy.Model.Modifiers.MinigameWaitMultiplier;
            }

            schedule.Tick(dt);
            UpdateBubble();

            if (game == null)
            {
                return;
            }

            game.Tick(Time.unscaledDeltaTime);
            float left = game.SecondsLeft / playing.durationSeconds;
            timer.Snap(left);
            timer.SetColor(left < 0.25f ? Theme.Rose : left < 0.5f ? Theme.Sun : Theme.Mint);
            UiKit.Set(timerText, $"{Mathf.CeilToInt(game.SecondsLeft)}s");
            UiKit.Set(status, game.Status);
            if (game.IsFinished && round == null)
            {
                ShowResult();
            }
        }

        private void UpdateBubble()
        {
            bool show = schedule.IsOffering && canvas != null;
            if (show && bubble == null)
            {
                BuildBubble();
            }

            if (bubble == null)
            {
                return;
            }

            if (bubbleRect.gameObject.activeSelf != show)
            {
                bubbleRect.gameObject.SetActive(show);
                if (show)
                {
                    Juice.PopIn(bubbleRect);
                }
            }

            if (show)
            {
                PlaceBubble();
                MinigameDefinition offered = minigames[schedule.OfferedGame];
                bubbleIcon.sprite = Icons.Get(Icons.ForMinigame(offered.id));
                UiKit.Set(bubbleTitle, offered.displayName);
                UiKit.Set(bubbleTime, $"Tap to play · {Mathf.CeilToInt(schedule.OfferSecondsLeft)}s");
                float t = Time.unscaledTime;
                bubbleRect.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 5f));
                bubbleIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3f) * 8f);
            }
        }

        // The bubble floats over every tab, just above the tab bar on the right.
        // Over the colony on the Colony tab, so it never covers the Buy buttons;
        // low in the corner on the others.
        private void PlaceBubble()
        {
            UiShell shell = UiShell.Instance;
            bool overColony = shell.Current == UiTab.Colony;
            bool coaching = overColony && shell.Window.Find("TutorialCard") != null;
            bubbleRect.anchorMin = bubbleRect.anchorMax = bubbleRect.pivot = new Vector2(1, overColony ? 1 : 0);
            bubbleRect.anchoredPosition = new Vector2(-Theme.Margin, !overColony ? 40 : coaching ? -410 : -145);
        }

        private void BuildBubble()
        {
            UiShell shell = UiShell.For(canvas);
            bubbleRect = UiKit.Pinned(shell.BubbleLayer, "MinigameBubble", new Vector2(1, 0), new Vector2(470, 150), new Vector2(-Theme.Margin, 40));
            bubble = UiKit.Button(bubbleRect, null, 0, Theme.Violet, Play);
            RectTransform tile = UiKit.Pinned(bubbleRect, "Tile", new Vector2(0, 0.5f), new Vector2(112, 112), new Vector2(18, 0));
            UiKit.Dot(tile, Theme.WithAlpha(Color.white, 0.5f));
            bubbleIcon = UiKit.IconImage(UiKit.Fill(tile, "Icon", 14), Icon.Star);
            bubbleTitle = UiKit.Label(UiKit.Anchored(bubbleRect, "Title", new Vector2(0, 0.5f), Vector2.one, 144, 0, 18, 12), "", Theme.Body,
                Theme.NightDeep, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            bubbleTime = UiKit.Label(UiKit.Anchored(bubbleRect, "Time", Vector2.zero, new Vector2(1, 0.5f), 144, 12, 18, 2), "", Theme.Small,
                Theme.NightDeep, TextAlignmentOptions.TopLeft, wrap: false);
            bubble.GetComponent<ButtonLook>().Refresh();
        }

        [ContextMenu("Offer a minigame now")]
        public void OfferNow()
        {
            schedule.SkipWait();
            schedule.Tick(0.01f);
        }

        private void Play()
        {
            int index = schedule.Accept();
            if (index < 0)
            {
                return;
            }

            playing = minigames[index];
            BuildPopup();
            UiKit.Set(title, playing.displayName);
            titleIcon.sprite = Icons.Get(Icons.ForMinigame(playing.id));
            game = Instantiate(playing.prefab, playArea);
            var rt = (RectTransform)game.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            game.Begin(playing.durationSeconds, System.Environment.TickCount);
        }

        private void ShowResult()
        {
            round = new MinigameRound(economy, playing.id, MinigameReward.Base(playing, game.FinalScore()));
            UiKit.Set(wonAmount, $"+{round.BaseReward}");
            UiKit.Set(resultText, ResultLine(game.FinalScore()));
            resultPanel.gameObject.SetActive(true);
            Juice.Fade(resultPanel.GetComponent<CanvasGroup>(), 1f, 0.15f);
            Juice.PopIn(wonAmount.transform.parent, 0.45f, 0.1f);
            doubleButton.gameObject.SetActive(round.CanDouble(Ads));
        }

        private void Collect()
        {
            round?.Collect();
            Close();
        }

        private void Double()
        {
            if (round == null || !round.CanDouble(Ads))
            {
                return;
            }

            doubleButton.gameObject.SetActive(false);
            round.Double(Ads, paid =>
            {
                UiKit.Set(wonAmount, $"+{paid}");
                Juice.Pop(wonAmount.transform.parent, 0.2f);
                UiKit.Set(resultText, paid > round.BaseReward ? "Doubled! Thanks for watching." : "No ad this time. The Crystals are yours.");
                Invoke(nameof(Close), 1.2f);
            });
        }

        private void Close()
        {
            if (round != null && !round.IsPaid && !round.IsWaitingForAd)
            {
                round.Collect(); // Closing never loses the Crystals.
            }

            if (game != null)
            {
                Destroy(game.gameObject);
            }

            game = null;
            round = null;
            playing = null;
            if (popup != null)
            {
                popup.gameObject.SetActive(false);
            }

            schedule.RoundOver();
        }

        /*
        ┌─ MinigameRunner ────────────────────────────────
        │  cheers the round on by score
        ├─ example ───────────────────────────────────────
        │      0.65  →  "Great job!"
        */
        public static string ResultLine(float score) =>
            score >= 0.9f ? "Amazing round!" : score >= 0.6f ? "Great job!" : score >= 0.3f ? "Nice work!" : "Every Crystal counts!";

        // The popup frame, built once: dimmed background, a card with the
        // title, how to play, a timer bar, the play area and the result panel.
        private void BuildPopup()
        {
            if (popup == null)
            {
                popup = UiKit.Fill(canvas, "MinigamePopup");
                UiKit.Panel(popup, Theme.Scrim);
                RectTransform safe = UiKit.Fill(popup, "Safe");
                safe.gameObject.AddComponent<SafeAreaFit>();
                RectTransform card = UiKit.Box(safe, "Card", new Vector2(1020, 1420), Vector2.zero);
                UiKit.Card(card, Theme.Card, 48f, Theme.WithAlpha(Theme.Violet, 0.6f));

                RectTransform head = UiKit.Anchored(card, "Head", new Vector2(0, 1), new Vector2(1, 1), 40, -150, 40, 36);
                titleIcon = UiKit.IconTile(UiKit.Pinned(head, "Tile", new Vector2(0, 0.5f), new Vector2(110, 110), Vector2.zero), Icon.Star,
                    Theme.Violet, 30f, 16f);
                title = UiKit.Label(UiKit.Anchored(head, "Title", Vector2.zero, Vector2.one, 134, 0, 0, 0), "", Theme.Title, Theme.Cream,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                howToPlay = UiKit.Label(UiKit.Anchored(card, "HowToPlay", new Vector2(0, 1), new Vector2(1, 1), 40, -240, 40, 156), "",
                    Theme.Body, Theme.SoftText, TextAlignmentOptions.MidlineLeft);

                RectTransform bar = UiKit.Anchored(card, "TimerBar", new Vector2(0, 1), new Vector2(1, 1), 40, -282, 150, 254);
                timer = UiKit.Bar(bar, Theme.Mint, null, 14f);
                timerText = UiKit.Label(UiKit.Anchored(card, "TimerText", new Vector2(1, 1), new Vector2(1, 1), -140, -296, 40, 240), "",
                    Theme.Heading, Theme.Cream, TextAlignmentOptions.MidlineRight, heading: true, wrap: false);

                RectTransform areaBack = UiKit.Box(card, "PlayAreaBack", new Vector2(924, 924), new Vector2(0, -80));
                UiKit.Rounded(areaBack, Theme.NightDeep, 36f);
                playArea = UiKit.Box(card, "PlayArea", new Vector2(900, 900), new Vector2(0, -80));
                status = UiKit.Label(UiKit.Anchored(card, "Status", new Vector2(0, 0), new Vector2(1, 0), 40, 26, 40, -90), "", Theme.Heading,
                    Theme.Cream, TextAlignmentOptions.Center, heading: true, wrap: false);

                resultPanel = UiKit.Fill(card, "Result");
                UiKit.Rounded(resultPanel, Theme.Card, 48f, catchTaps: true);
                resultPanel.gameObject.AddComponent<CanvasGroup>();
                UiKit.Label(UiKit.Box(resultPanel, "Title", new Vector2(900, 90), new Vector2(0, 420)), "Round over!", Theme.Display, Theme.Cream,
                    TextAlignmentOptions.Center, heading: true, wrap: false);
                RectTransform won = UiKit.Box(resultPanel, "Won", new Vector2(460, 200), new Vector2(0, 180));
                UiKit.Rounded(won, Theme.WithAlpha(Theme.Sky, 0.16f), 60f);
                UiKit.IconImage(UiKit.Pinned(won, "Icon", new Vector2(0, 0.5f), new Vector2(150, 150), new Vector2(40, 0)), Icon.Crystal);
                wonAmount = UiKit.Label(UiKit.Anchored(won, "Amount", Vector2.zero, Vector2.one, 200, 10, 30, 10), "", Theme.Display, Theme.Sky,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                resultText = UiKit.Label(UiKit.Box(resultPanel, "Line", new Vector2(900, 80), new Vector2(0, -10)), "", Theme.Heading, Theme.SoftText,
                    TextAlignmentOptions.Center, heading: true, wrap: false);
                UiKit.Primary(UiKit.Box(resultPanel, "Collect", new Vector2(640, 136), new Vector2(0, -190)), "Collect", Collect, Theme.Title, Theme.Mint);
                RectTransform dbl = UiKit.Box(resultPanel, "Double", new Vector2(640, 136), new Vector2(0, -360));
                doubleButton = UiKit.Primary(dbl, "Watch ad: x2", Double, Theme.Heading, Theme.Violet);
            }

            popup.gameObject.SetActive(true);
            popup.SetAsLastSibling();
            resultPanel.gameObject.SetActive(false);
            resultPanel.GetComponent<CanvasGroup>().alpha = 0;
            timer.Snap(1);
            timer.SetColor(Theme.Mint);
            UiKit.Set(status, "");
            UiKit.Set(howToPlay, playing.howToPlay);
            Juice.PopIn(popup.Find("Safe/Card"), 0.35f);
        }
    }
}
