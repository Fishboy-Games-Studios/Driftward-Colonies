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
    ┃      SkipToOffer()         →  void, also a context menu item
    ┃      GetResultLine(float)  →  string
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
            timer.SetValueInstantly(left);
            timer.SetColor(left < 0.25f ? Theme.Rose : left < 0.5f ? Theme.Sun : Theme.Mint);
            UIKit.TrySetText(timerText, $"{Mathf.CeilToInt(game.SecondsLeft)}s");
            UIKit.TrySetText(status, game.Status);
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
                    Juice.PlayPopIn(bubbleRect);
                }
            }

            if (show)
            {
                MinigameDefinition offered = minigames[schedule.OfferedGame];
                bubbleIcon.sprite = Icons.Get(Icons.ForMinigame(offered.id));
                UIKit.TrySetText(bubbleTitle, offered.displayName);
                UIKit.TrySetText(bubbleTime, $"Tap to play · {Mathf.CeilToInt(schedule.OfferSecondsLeft)}s");
                float now = Time.unscaledTime;
                bubbleRect.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(now * 5f));
                bubbleIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(now * 3f) * 8f);
            }
        }

        // The bubble floats over every tab, just above the tab bar on the right.
        private void BuildBubble()
        {
            UIShell shell = UIShell.GetOrCreate(canvas);
            bubbleRect = UIKit.Pinned(shell.BubbleLayer, "MinigameBubble", new Vector2(1, 0), new Vector2(470, 150), new Vector2(-Theme.Margin, 40));
            bubble = UIKit.Button(bubbleRect, null, 0, Theme.Violet, Play);
            RectTransform tile = UIKit.Pinned(bubbleRect, "Tile", new Vector2(0, 0.5f), new Vector2(112, 112), new Vector2(18, 0));
            UIKit.Dot(tile, Theme.WithAlpha(Color.white, 0.5f));
            bubbleIcon = UIKit.IconImage(UIKit.Fill(tile, "Icon", 14), Icon.Star);
            bubbleTitle = UIKit.Label(UIKit.Anchored(bubbleRect, "Title", new Vector2(0, 0.5f), Vector2.one, 144, 0, 18, 12), "", Theme.Body,
                Theme.NightDeep, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            bubbleTime = UIKit.Label(UIKit.Anchored(bubbleRect, "Time", Vector2.zero, new Vector2(1, 0.5f), 144, 12, 18, 2), "", Theme.Small,
                Theme.NightDeep, TextAlignmentOptions.TopLeft, wrap: false);
            bubble.GetComponent<ButtonLook>().Refresh();
        }

        [ContextMenu("Offer a minigame now")]
        public void SkipToOffer()
        {
            schedule.SkipWait();
            schedule.Tick(0.01f);
        }

        private void Play()
        {
            int index = schedule.StartOfferedGame();
            if (index < 0)
            {
                return;
            }

            playing = minigames[index];
            BuildPopup();
            UIKit.TrySetText(title, playing.displayName);
            titleIcon.sprite = Icons.Get(Icons.ForMinigame(playing.id));
            game = Instantiate(playing.prefab, playArea);
            RectTransform gameRect = (RectTransform)game.transform;
            gameRect.anchorMin = Vector2.zero;
            gameRect.anchorMax = Vector2.one;
            gameRect.offsetMin = gameRect.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            game.StartRound(playing.durationSeconds, System.Environment.TickCount);
        }

        private void ShowResult()
        {
            round = new MinigameRound(economy, playing.id, MinigameReward.GetBaseReward(playing, game.GetFinalScore()));
            UIKit.TrySetText(wonAmount, $"+{round.BaseReward}");
            UIKit.TrySetText(resultText, GetResultLine(game.GetFinalScore()));
            resultPanel.gameObject.SetActive(true);
            Juice.PlayFade(resultPanel.GetComponent<CanvasGroup>(), 1f, 0.15f);
            Juice.PlayPopIn(wonAmount.transform.parent, 0.45f, 0.1f);
            doubleButton.gameObject.SetActive(round.CanDouble(Ads));
        }

        private void OnCollectClicked()
        {
            round?.ClaimBaseReward();
            Close();
        }

        private void OnDoubleClicked()
        {
            if (round == null || !round.CanDouble(Ads))
            {
                return;
            }

            doubleButton.gameObject.SetActive(false);
            round.ShowAdToDouble(Ads, paid =>
            {
                UIKit.TrySetText(wonAmount, $"+{paid}");
                Juice.PlayPop(wonAmount.transform.parent, 0.2f);
                UIKit.TrySetText(resultText, paid > round.BaseReward ? "Doubled! Thanks for watching." : "No ad this time. The Crystals are yours.");
                Invoke(nameof(Close), 1.2f);
            });
        }

        private void Close()
        {
            if (round != null && !round.IsPaid && !round.IsWaitingForAd)
            {
                round.ClaimBaseReward(); // Closing never loses the Crystals.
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

            schedule.StopPlaying();
        }

        /*
        ┌─ MinigameRunner ────────────────────────────────
        │  cheers the round on by score
        ├─ example ───────────────────────────────────────
        │      0.65  →  "Great job!"
        */
        public static string GetResultLine(float score) =>
            score >= 0.9f ? "Amazing round!" : score >= 0.6f ? "Great job!" : score >= 0.3f ? "Nice work!" : "Every Crystal counts!";

        // The popup frame, built once: dimmed background, a card with the
        // title, how to play, a timer bar, the play area and the result panel.
        private void BuildPopup()
        {
            if (popup == null)
            {
                popup = UIKit.Fill(canvas, "MinigamePopup");
                UIKit.Panel(popup, Theme.Scrim);
                RectTransform safe = UIKit.Fill(popup, "Safe");
                safe.gameObject.AddComponent<SafeAreaFit>();
                RectTransform card = UIKit.Box(safe, "Card", new Vector2(1020, 1420), Vector2.zero);
                UIKit.Card(card, Theme.Card, 48f, Theme.WithAlpha(Theme.Violet, 0.6f));

                RectTransform head = UIKit.Anchored(card, "Head", new Vector2(0, 1), new Vector2(1, 1), 40, -150, 40, 36);
                titleIcon = UIKit.IconTile(UIKit.Pinned(head, "Tile", new Vector2(0, 0.5f), new Vector2(110, 110), Vector2.zero), Icon.Star,
                    Theme.Violet, 30f, 16f);
                title = UIKit.Label(UIKit.Anchored(head, "Title", Vector2.zero, Vector2.one, 134, 0, 0, 0), "", Theme.Title, Theme.Cream,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                howToPlay = UIKit.Label(UIKit.Anchored(card, "HowToPlay", new Vector2(0, 1), new Vector2(1, 1), 40, -240, 40, 156), "",
                    Theme.Body, Theme.SoftText, TextAlignmentOptions.MidlineLeft);

                RectTransform bar = UIKit.Anchored(card, "TimerBar", new Vector2(0, 1), new Vector2(1, 1), 40, -282, 150, 254);
                timer = UIKit.Bar(bar, Theme.Mint, null, 14f);
                timerText = UIKit.Label(UIKit.Anchored(card, "TimerText", new Vector2(1, 1), new Vector2(1, 1), -140, -296, 40, 240), "",
                    Theme.Heading, Theme.Cream, TextAlignmentOptions.MidlineRight, heading: true, wrap: false);

                RectTransform areaBack = UIKit.Box(card, "PlayAreaBack", new Vector2(924, 924), new Vector2(0, -80));
                UIKit.Rounded(areaBack, Theme.NightDeep, 36f);
                playArea = UIKit.Box(card, "PlayArea", new Vector2(900, 900), new Vector2(0, -80));
                status = UIKit.Label(UIKit.Anchored(card, "Status", new Vector2(0, 0), new Vector2(1, 0), 40, 26, 40, -90), "", Theme.Heading,
                    Theme.Cream, TextAlignmentOptions.Center, heading: true, wrap: false);

                resultPanel = UIKit.Fill(card, "Result");
                UIKit.Rounded(resultPanel, Theme.Card, 48f, catchTaps: true);
                resultPanel.gameObject.AddComponent<CanvasGroup>();
                UIKit.Label(UIKit.Box(resultPanel, "Title", new Vector2(900, 90), new Vector2(0, 420)), "Round over!", Theme.Display, Theme.Cream,
                    TextAlignmentOptions.Center, heading: true, wrap: false);
                RectTransform won = UIKit.Box(resultPanel, "Won", new Vector2(460, 200), new Vector2(0, 180));
                UIKit.Rounded(won, Theme.WithAlpha(Theme.Sky, 0.16f), 60f);
                UIKit.IconImage(UIKit.Pinned(won, "Icon", new Vector2(0, 0.5f), new Vector2(150, 150), new Vector2(40, 0)), Icon.Crystal);
                wonAmount = UIKit.Label(UIKit.Anchored(won, "Amount", Vector2.zero, Vector2.one, 200, 10, 30, 10), "", Theme.Display, Theme.Sky,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                resultText = UIKit.Label(UIKit.Box(resultPanel, "Line", new Vector2(900, 80), new Vector2(0, -10)), "", Theme.Heading, Theme.SoftText,
                    TextAlignmentOptions.Center, heading: true, wrap: false);
                UIKit.Primary(UIKit.Box(resultPanel, "Collect", new Vector2(640, 136), new Vector2(0, -190)), "Collect", OnCollectClicked, Theme.Title, Theme.Mint);
                RectTransform dbl = UIKit.Box(resultPanel, "Double", new Vector2(640, 136), new Vector2(0, -360));
                doubleButton = UIKit.Primary(dbl, "Watch ad: x2", OnDoubleClicked, Theme.Heading, Theme.Violet);
            }

            popup.gameObject.SetActive(true);
            popup.SetAsLastSibling();
            resultPanel.gameObject.SetActive(false);
            resultPanel.GetComponent<CanvasGroup>().alpha = 0;
            timer.SetValueInstantly(1);
            timer.SetColor(Theme.Mint);
            UIKit.TrySetText(status, "");
            UIKit.TrySetText(howToPlay, playing.howToPlay);
            Juice.PlayPopIn(popup.Find("Safe/Card"), 0.35f);
        }
    }
}
