using System.Collections.Generic;
using Driftward.Economy;
using Driftward.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /// <summary>
    /// Runs the pop-up minigames. Every 8 to 12 minutes a bubble offers one
    /// (MinigameSchedule); tapping it opens a popup over the colony with the
    /// minigame, a timer bar and, at the end, the Crystals won with Collect
    /// and "Watch ad: x2" buttons. The colony keeps earning the whole time.
    ///
    /// The popup and bubble are built from code (UiKit), so the only scene
    /// setup is this component on one object: drag in the Colony, the
    /// Canvas and the minigame assets.
    /// </summary>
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

        [Tooltip("Where the bubble sits on the canvas: over the planet, above the building list.")]
        [SerializeField] private Vector2 bubblePosition = new Vector2(260, 200);

        private MinigameSchedule schedule;
        private Button bubble;
        private RectTransform popup;
        private TextMeshProUGUI title;
        private TextMeshProUGUI status;
        private RectTransform timerFill;
        private RectTransform playArea;
        private RectTransform resultPanel;
        private TextMeshProUGUI resultText;
        private Button doubleButton;
        private MinigameDefinition playing;
        private MinigameBase game;
        private MinigameRound round;

        /// <summary>
        /// The rewarded ads to offer Double with. A pretend one in the Editor
        /// and development builds, none in release builds until an ad
        /// company is chosen (AGENTS.md). Set this when one is.
        /// </summary>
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
            timerFill.anchorMax = new Vector2(game.SecondsLeft / playing.durationSeconds, 1);
            status.text = game.Status;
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
                bubble = UiKit.Button(UiKit.Box(canvas, "MinigameBubble", new Vector2(380, 170), bubblePosition), "", 34, UiKit.Crystal, Play);
            }

            if (bubble != null)
            {
                bubble.gameObject.SetActive(show);
                if (show)
                {
                    MinigameDefinition offered = minigames[schedule.OfferedGame];
                    UiKit.SetLabel(bubble, $"{offered.displayName}!\n<size=26>Tap to play  {Mathf.CeilToInt(schedule.OfferSecondsLeft)}s</size>");
                    float pulse = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 5f);
                    bubble.transform.localScale = Vector3.one * pulse;
                }
            }
        }

        /// <summary>Offers a minigame right away. Handy for testing in the Editor.</summary>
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
            title.text = playing.displayName;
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
            resultText.text = $"You won <b>{round.BaseReward} Crystals</b>!";
            resultPanel.gameObject.SetActive(true);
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
                resultText.text = paid > round.BaseReward ? $"Doubled! <b>{paid} Crystals</b>" : $"No ad this time. <b>{paid} Crystals</b>";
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

        // The popup frame, built once: dimmed background, a card with the
        // title, how to play, a timer bar, the play area and the result panel.
        private void BuildPopup()
        {
            if (popup == null)
            {
                popup = UiKit.Fill(canvas, "MinigamePopup");
                UiKit.Panel(popup, new Color(0, 0, 0, 0.55f));
                RectTransform card = UiKit.Box(popup, "Card", new Vector2(1000, 1380), Vector2.zero);
                UiKit.Panel(card, UiKit.Paper);
                title = UiKit.Text(UiKit.Box(card, "Title", new Vector2(940, 90), new Vector2(0, 620)), "", 64, UiKit.Ink);
                title.fontStyle = FontStyles.Bold;
                UiKit.Text(UiKit.Box(card, "HowToPlay", new Vector2(940, 80), new Vector2(0, 540)), "", 34, UiKit.Ink).name = "HowToPlay";
                RectTransform bar = UiKit.Box(card, "TimerBar", new Vector2(900, 24), new Vector2(0, 480));
                UiKit.Panel(bar, new Color(0.85f, 0.85f, 0.85f), false);
                timerFill = UiKit.Fill(bar, "Fill");
                UiKit.Panel(timerFill, UiKit.Green, false);
                timerFill.anchorMin = Vector2.zero;
                playArea = UiKit.Box(card, "PlayArea", new Vector2(900, 900), new Vector2(0, -10));
                status = UiKit.Text(UiKit.Box(card, "Status", new Vector2(940, 80), new Vector2(0, -540)), "", 40, UiKit.Ink);

                resultPanel = UiKit.Fill(card, "Result");
                UiKit.Panel(resultPanel, new Color(1, 1, 1, 0.97f));
                resultText = UiKit.Text(UiKit.Box(resultPanel, "Won", new Vector2(900, 200), new Vector2(0, 200)), "", 64, UiKit.Crystal);
                UiKit.Button(UiKit.Box(resultPanel, "Collect", new Vector2(600, 140), new Vector2(0, -60)), "Collect", 52, UiKit.Green, Collect);
                doubleButton = UiKit.Button(UiKit.Box(resultPanel, "Double", new Vector2(600, 140), new Vector2(0, -240)), "Watch ad: x2", 52, UiKit.Crystal, Double);
            }

            popup.gameObject.SetActive(true);
            popup.SetAsLastSibling();
            resultPanel.gameObject.SetActive(false);
            timerFill.anchorMax = Vector2.one;
            status.text = "";
            popup.Find("Card/HowToPlay").GetComponent<TextMeshProUGUI>().text = playing.howToPlay;
        }
    }
}
