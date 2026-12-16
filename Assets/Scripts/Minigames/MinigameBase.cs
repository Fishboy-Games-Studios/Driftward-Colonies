using UnityEngine;

namespace Driftward.Minigames
{
    /// <summary>
    /// What every minigame inherits. A minigame only writes its own play:
    /// OnBegin (set up), OnTick (each frame) and Score (0 to 1). The
    /// MinigameRunner starts it, runs the clock, and pays out; a minigame
    /// never touches Crystals itself.
    ///
    /// The minigame draws inside its own RectTransform, which the runner
    /// sizes to the popup's play area.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public abstract class MinigameBase : MonoBehaviour
    {
        /// <summary>True once time is up or the game ended itself.</summary>
        public bool IsFinished { get; private set; }

        /// <summary>Seconds left in the round.</summary>
        public float SecondsLeft { get; private set; }

        /// <summary>Seconds since the round began.</summary>
        protected float Elapsed { get; private set; }

        /// <summary>The play area to draw in.</summary>
        protected RectTransform Area => (RectTransform)transform;

        /// <summary>Random numbers for this round. The runner can seed it, so tests are repeatable.</summary>
        protected System.Random Random { get; private set; } = new System.Random();

        /// <summary>Called by MinigameRunner only.</summary>
        public void Begin(float durationSeconds, int seed)
        {
            SecondsLeft = durationSeconds;
            Elapsed = 0f;
            IsFinished = false;
            Random = new System.Random(seed);
            OnBegin();
        }

        /// <summary>Called by MinigameRunner every frame, with unscaled time.</summary>
        public void Tick(float deltaSeconds)
        {
            if (IsFinished)
            {
                return;
            }

            SecondsLeft -= deltaSeconds;
            Elapsed += deltaSeconds;
            if (SecondsLeft <= 0f)
            {
                SecondsLeft = 0f;
                IsFinished = true;
                return;
            }

            OnTick(SecondsLeft);
        }

        /// <summary>Ends the round early, for example when every try is used.</summary>
        protected void Finish() => IsFinished = true;

        /// <summary>The round's score, 0 to 1. Read once the round is over.</summary>
        public float FinalScore() => Mathf.Clamp01(Score());

        /// <summary>A short line under the title while playing, such as "Caught 4".</summary>
        public virtual string Status => "";

        protected abstract void OnBegin();

        protected abstract void OnTick(float secondsLeft);

        protected abstract float Score();
    }
}
