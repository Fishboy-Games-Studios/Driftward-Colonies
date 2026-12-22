/*
╔═ MinigameSchedule.cs ═════════════════════════════════════════════════════════════════
║  minigames · framework
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  offer bubble
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameSchedule ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  times minigame bubbles: wait, offer for a minute, repeat
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinWaitSeconds      float          480
    ┃      MaxWaitSeconds      float          720
    ┃      OfferSeconds        float          60, bubble lifetime
    ┃      SecondsUntilOffer   float          while waiting
    ┃      IsOffering          bool           bubble up
    ┃      OfferSecondsLeft    float          while offering
    ┃      IsPlaying           bool           accepted until round over
    ┃      OfferedGame         int            index, -1 if none
    ┃      Offered             event Action<int>
    ┃      Expired             event Action   bubble ignored
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Tick(float)         →  void
    ┃      SkipWait()          →  void
    ┃      StartOfferedGame()  →  int
    ┃      StopPlaying()       →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   open-game time only
    */
    public sealed class MinigameSchedule
    {
        private readonly Random random;
        private readonly int gameCount;

        public MinigameSchedule(int gameCount, float minWaitSeconds = 480, float maxWaitSeconds = 720, float offerSeconds = 60, int seed = 0)
        {
            this.gameCount = Math.Max(0, gameCount);
            MinWaitSeconds = Math.Max(1f, minWaitSeconds);
            MaxWaitSeconds = Math.Max(MinWaitSeconds, maxWaitSeconds);
            OfferSeconds = Math.Max(1f, offerSeconds);
            random = new Random(seed);
            OfferedGame = -1;
            StartNextWait();
        }

        public float MinWaitSeconds { get; }

        public float MaxWaitSeconds { get; }

        public float OfferSeconds { get; }

        public float SecondsUntilOffer { get; private set; }

        public bool IsOffering { get; private set; }

        public float OfferSecondsLeft { get; private set; }

        public bool IsPlaying { get; private set; }

        public int OfferedGame { get; private set; }

        public event Action<int> Offered;

        public event Action Expired;

        private int lastGame = -1;

        public void Tick(float deltaSeconds)
        {
            if (IsPlaying || gameCount == 0 || deltaSeconds <= 0)
            {
                return;
            }

            if (IsOffering)
            {
                OfferSecondsLeft -= deltaSeconds;
                if (OfferSecondsLeft <= 0)
                {
                    IsOffering = false;
                    OfferedGame = -1;
                    StartNextWait();
                    Expired?.Invoke();
                }

                return;
            }

            SecondsUntilOffer -= deltaSeconds;
            if (SecondsUntilOffer <= 0)
            {
                IsOffering = true;
                OfferSecondsLeft = OfferSeconds;
                OfferedGame = GetNextGame();
                lastGame = OfferedGame;
                Offered?.Invoke(OfferedGame);
            }
        }

        public void SkipWait()
        {
            if (!IsOffering && !IsPlaying)
            {
                SecondsUntilOffer = 0;
            }
        }

        /*
        ┌─ MinigameSchedule ──────────────────────────────
        │  takes the offered bubble when the player taps it
        ├─ example ───────────────────────────────────────
        │      bubble for game 2 up  →  2; no bubble  →  -1
        */
        public int StartOfferedGame()
        {
            if (!IsOffering)
            {
                return -1;
            }

            int game = OfferedGame;
            IsOffering = false;
            IsPlaying = true;
            OfferedGame = -1;
            return game;
        }

        public void StopPlaying()
        {
            if (!IsPlaying)
            {
                return;
            }

            IsPlaying = false;
            StartNextWait();
        }

        private void StartNextWait() =>
            SecondsUntilOffer = MinWaitSeconds + (float)random.NextDouble() * (MaxWaitSeconds - MinWaitSeconds);

        // A different minigame from last time, when there's more than one.
        private int GetNextGame()
        {
            if (gameCount == 1 || lastGame < 0)
            {
                return random.Next(gameCount);
            }

            int pick = random.Next(gameCount - 1);
            return pick >= lastGame ? pick + 1 : pick;
        }
    }
}
