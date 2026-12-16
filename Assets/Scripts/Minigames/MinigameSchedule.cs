using System;

namespace Driftward.Minigames
{
    /// <summary>
    /// When minigames are offered. Every so often (8 to 12 minutes by
    /// default) a bubble offers one; if the player ignores it, it goes away
    /// after a minute and the wait starts again. Playing is never required.
    /// The wait only runs while the game is open. Pure C#, so it can be
    /// tested without a scene.
    /// </summary>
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
            ScheduleNext();
        }

        public float MinWaitSeconds { get; }

        public float MaxWaitSeconds { get; }

        /// <summary>How long a bubble stays before it goes away.</summary>
        public float OfferSeconds { get; }

        /// <summary>Seconds until the next bubble, while waiting.</summary>
        public float SecondsUntilOffer { get; private set; }

        /// <summary>True while a bubble is up.</summary>
        public bool IsOffering { get; private set; }

        /// <summary>Seconds before the bubble goes away, while it's up.</summary>
        public float OfferSecondsLeft { get; private set; }

        /// <summary>True from accepting a bubble until the round is over.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>Which minigame the bubble offers (an index into the list), or -1.</summary>
        public int OfferedGame { get; private set; }

        /// <summary>Raised when a bubble appears, with the minigame's index.</summary>
        public event Action<int> Offered;

        /// <summary>Raised when a bubble goes away because nobody tapped it.</summary>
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
                    ScheduleNext();
                    Expired?.Invoke();
                }

                return;
            }

            SecondsUntilOffer -= deltaSeconds;
            if (SecondsUntilOffer <= 0)
            {
                IsOffering = true;
                OfferSecondsLeft = OfferSeconds;
                OfferedGame = PickGame();
                lastGame = OfferedGame;
                Offered?.Invoke(OfferedGame);
            }
        }

        /// <summary>Ends the wait now, so the next Tick offers a minigame. For testing in the Editor.</summary>
        public void SkipWait()
        {
            if (!IsOffering && !IsPlaying)
            {
                SecondsUntilOffer = 0;
            }
        }

        /// <summary>The player tapped the bubble. Returns the minigame to play, or -1 if none is offered.</summary>
        public int Accept()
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

        /// <summary>The round is over (paid or closed): start waiting for the next bubble.</summary>
        public void RoundOver()
        {
            if (!IsPlaying)
            {
                return;
            }

            IsPlaying = false;
            ScheduleNext();
        }

        private void ScheduleNext() =>
            SecondsUntilOffer = MinWaitSeconds + (float)random.NextDouble() * (MaxWaitSeconds - MinWaitSeconds);

        // A different minigame from last time, when there's more than one.
        private int PickGame()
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
