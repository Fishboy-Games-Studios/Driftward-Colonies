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
        private const float SecondsPerMinute = 60f;
        private const float OfferNudgeSeconds = 0.01f;

        private const float AmazingScore = 0.9f;
        private const float GreatScore = 0.6f;
        private const float NiceScore = 0.3f;

        private const float TimerDangerShare = 0.25f;
        private const float TimerWarningShare = 0.5f;

        private const float MiddleAnchor = 0.5f;

        private const int BubbleWidth = 470;
        private const int BubbleHeight = 150;
        private const int BubbleRaise = 40;
        private const int BubbleSideInset = 18;
        private const int BubbleTileSize = 112;
        private const float BubbleTileAlpha = 0.5f;
        private const int BubbleIconInset = 14;
        private const int BubbleTextLeft = 144;
        private const int BubbleTextEdgeInset = 12;
        private const int BubbleTimeTop = 2;
        private const float BubblePulseDepth = 0.035f;
        private const float BubblePulseSpeed = 5f;
        private const float BubbleIconWobbleSpeed = 3f;
        private const float BubbleIconWobbleDegrees = 8f;

        private const int CardWidth = 1020;
        private const int CardHeight = 1420;
        private const float CardCornerRadius = 48f;
        private const float CardBorderAlpha = 0.6f;
        private const int CardPadding = 40;
        private const int HeadBottom = -150;
        private const int HeadTop = 36;
        private const int TitleTileSize = 110;
        private const float TitleTileRadius = 30f;
        private const float TitleTileInset = 16f;
        private const int TitleTextLeft = 134;
        private const int HowToPlayBottom = -240;
        private const int HowToPlayTop = 156;
        private const int TimerBarBottom = -282;
        private const int TimerBarRight = 150;
        private const int TimerBarTop = 254;
        private const float TimerBarRadius = 14f;
        private const int TimerTextLeft = -140;
        private const int TimerTextBottom = -296;
        private const int TimerTextTop = 240;
        private const int PlayAreaBackSize = 924;
        private const float PlayAreaBackRadius = 36f;
        private const int PlayAreaSize = 900;
        private const int PlayAreaY = -80;
        private const int StatusBottom = 26;
        private const int StatusTop = -90;

        private const int ResultRowWidth = 900;
        private const int ResultTitleHeight = 90;
        private const int ResultTitleY = 420;
        private const int WonWidth = 460;
        private const int WonHeight = 200;
        private const int WonY = 180;
        private const float WonFillAlpha = 0.16f;
        private const float WonCornerRadius = 60f;
        private const int WonIconSize = 150;
        private const int WonIconLeft = 40;
        private const int WonAmountLeft = 200;
        private const int WonAmountVerticalInset = 10;
        private const int WonAmountRight = 30;
        private const int ResultLineHeight = 80;
        private const int ResultLineY = -10;
        private const int ResultButtonWidth = 640;
        private const int ResultButtonHeight = 136;
        private const int CollectButtonY = -190;
        private const int DoubleButtonY = -360;

        private const float PopupPopInSeconds = 0.35f;
        private const float ResultFadeSeconds = 0.15f;
        private const float WonPopInSeconds = 0.45f;
        private const float WonPopInDelaySeconds = 0.1f;
        private const float PaidPopAmount = 0.2f;
        private const float CloseDelaySeconds = 1.2f;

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
            schedule = new MinigameSchedule(minigames.Count, minWaitMinutes * SecondsPerMinute, maxWaitMinutes * SecondsPerMinute, offerSeconds, System.Environment.TickCount);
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
            timer.SetColor(left < TimerDangerShare ? Theme.Rose : left < TimerWarningShare ? Theme.Sun : Theme.Mint);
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
                bubbleRect.localScale = Vector3.one * (1f + BubblePulseDepth * Mathf.Sin(now * BubblePulseSpeed));
                bubbleIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(now * BubbleIconWobbleSpeed) * BubbleIconWobbleDegrees);
            }
        }

        // The bubble floats over every tab, just above the tab bar on the right.
        private void BuildBubble()
        {
            UIShell shell = UIShell.GetOrCreate(canvas);
            bubbleRect = UIKit.Pinned(shell.BubbleLayer, "MinigameBubble", new Vector2(1, 0), new Vector2(BubbleWidth, BubbleHeight), new Vector2(-Theme.Margin, BubbleRaise));
            bubble = UIKit.Button(bubbleRect, null, 0, Theme.Violet, Play);
            RectTransform tile = UIKit.Pinned(bubbleRect, "Tile", new Vector2(0, MiddleAnchor), new Vector2(BubbleTileSize, BubbleTileSize), new Vector2(BubbleSideInset, 0));
            UIKit.Dot(tile, Theme.WithAlpha(Color.white, BubbleTileAlpha));
            bubbleIcon = UIKit.IconImage(UIKit.Fill(tile, "Icon", BubbleIconInset), Icon.Star);
            bubbleTitle = UIKit.Label(UIKit.Anchored(bubbleRect, "Title", new Vector2(0, MiddleAnchor), Vector2.one, BubbleTextLeft, 0, BubbleSideInset, BubbleTextEdgeInset), "", Theme.Body,
                Theme.NightDeep, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            bubbleTime = UIKit.Label(UIKit.Anchored(bubbleRect, "Time", Vector2.zero, new Vector2(1, MiddleAnchor), BubbleTextLeft, BubbleTextEdgeInset, BubbleSideInset, BubbleTimeTop), "", Theme.Small,
                Theme.NightDeep, TextAlignmentOptions.TopLeft, wrap: false);
            bubble.GetComponent<ButtonLook>().Refresh();
        }

        [ContextMenu("Offer a minigame now")]
        public void SkipToOffer()
        {
            schedule.SkipWait();
            schedule.Tick(OfferNudgeSeconds);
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
            Juice.PlayFade(resultPanel.GetComponent<CanvasGroup>(), 1f, ResultFadeSeconds);
            Juice.PlayPopIn(wonAmount.transform.parent, WonPopInSeconds, WonPopInDelaySeconds);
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
                Juice.PlayPop(wonAmount.transform.parent, PaidPopAmount);
                UIKit.TrySetText(resultText, paid > round.BaseReward ? "Doubled! Thanks for watching." : "No ad this time. The Crystals are yours.");
                Invoke(nameof(Close), CloseDelaySeconds);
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
            score >= AmazingScore ? "Amazing round!" : score >= GreatScore ? "Great job!" : score >= NiceScore ? "Nice work!" : "Every Crystal counts!";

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
                RectTransform card = UIKit.Box(safe, "Card", new Vector2(CardWidth, CardHeight), Vector2.zero);
                UIKit.Card(card, Theme.Card, CardCornerRadius, Theme.WithAlpha(Theme.Violet, CardBorderAlpha));

                RectTransform head = UIKit.Anchored(card, "Head", new Vector2(0, 1), new Vector2(1, 1), CardPadding, HeadBottom, CardPadding, HeadTop);
                titleIcon = UIKit.IconTile(UIKit.Pinned(head, "Tile", new Vector2(0, MiddleAnchor), new Vector2(TitleTileSize, TitleTileSize), Vector2.zero), Icon.Star,
                    Theme.Violet, TitleTileRadius, TitleTileInset);
                title = UIKit.Label(UIKit.Anchored(head, "Title", Vector2.zero, Vector2.one, TitleTextLeft, 0, 0, 0), "", Theme.Title, Theme.Cream,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                howToPlay = UIKit.Label(UIKit.Anchored(card, "HowToPlay", new Vector2(0, 1), new Vector2(1, 1), CardPadding, HowToPlayBottom, CardPadding, HowToPlayTop), "",
                    Theme.Body, Theme.SoftText, TextAlignmentOptions.MidlineLeft);

                RectTransform bar = UIKit.Anchored(card, "TimerBar", new Vector2(0, 1), new Vector2(1, 1), CardPadding, TimerBarBottom, TimerBarRight, TimerBarTop);
                timer = UIKit.Bar(bar, Theme.Mint, null, TimerBarRadius);
                timerText = UIKit.Label(UIKit.Anchored(card, "TimerText", new Vector2(1, 1), new Vector2(1, 1), TimerTextLeft, TimerTextBottom, CardPadding, TimerTextTop), "",
                    Theme.Heading, Theme.Cream, TextAlignmentOptions.MidlineRight, heading: true, wrap: false);

                RectTransform areaBack = UIKit.Box(card, "PlayAreaBack", new Vector2(PlayAreaBackSize, PlayAreaBackSize), new Vector2(0, PlayAreaY));
                UIKit.Rounded(areaBack, Theme.NightDeep, PlayAreaBackRadius);
                playArea = UIKit.Box(card, "PlayArea", new Vector2(PlayAreaSize, PlayAreaSize), new Vector2(0, PlayAreaY));
                status = UIKit.Label(UIKit.Anchored(card, "Status", new Vector2(0, 0), new Vector2(1, 0), CardPadding, StatusBottom, CardPadding, StatusTop), "", Theme.Heading,
                    Theme.Cream, TextAlignmentOptions.Center, heading: true, wrap: false);

                resultPanel = UIKit.Fill(card, "Result");
                UIKit.Rounded(resultPanel, Theme.Card, CardCornerRadius, catchTaps: true);
                resultPanel.gameObject.AddComponent<CanvasGroup>();
                UIKit.Label(UIKit.Box(resultPanel, "Title", new Vector2(ResultRowWidth, ResultTitleHeight), new Vector2(0, ResultTitleY)), "Round over!", Theme.Display, Theme.Cream,
                    TextAlignmentOptions.Center, heading: true, wrap: false);
                RectTransform won = UIKit.Box(resultPanel, "Won", new Vector2(WonWidth, WonHeight), new Vector2(0, WonY));
                UIKit.Rounded(won, Theme.WithAlpha(Theme.Sky, WonFillAlpha), WonCornerRadius);
                UIKit.IconImage(UIKit.Pinned(won, "Icon", new Vector2(0, MiddleAnchor), new Vector2(WonIconSize, WonIconSize), new Vector2(WonIconLeft, 0)), Icon.Crystal);
                wonAmount = UIKit.Label(UIKit.Anchored(won, "Amount", Vector2.zero, Vector2.one, WonAmountLeft, WonAmountVerticalInset, WonAmountRight, WonAmountVerticalInset), "", Theme.Display, Theme.Sky,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                resultText = UIKit.Label(UIKit.Box(resultPanel, "Line", new Vector2(ResultRowWidth, ResultLineHeight), new Vector2(0, ResultLineY)), "", Theme.Heading, Theme.SoftText,
                    TextAlignmentOptions.Center, heading: true, wrap: false);
                UIKit.Primary(UIKit.Box(resultPanel, "Collect", new Vector2(ResultButtonWidth, ResultButtonHeight), new Vector2(0, CollectButtonY)), "Collect", OnCollectClicked, Theme.Title, Theme.Mint);
                RectTransform dbl = UIKit.Box(resultPanel, "Double", new Vector2(ResultButtonWidth, ResultButtonHeight), new Vector2(0, DoubleButtonY));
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
            Juice.PlayPopIn(popup.Find("Safe/Card"), PopupPopInSeconds);
        }
    }
}
