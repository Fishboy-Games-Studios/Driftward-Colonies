/*
╔═ MinigameBase.cs ═════════════════════════════════════════════════════════════════════
║  minigames · framework
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      every minigame prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameBase ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs a round's clock; subclasses write OnBegin, OnTick, Score
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour, needs RectTransform
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      IsFinished    bool            time up or StopRound()
    ┃      SecondsLeft   float
    ┃      Elapsed       float           protected
    ┃      Random        System.Random   seeded by the runner
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      StartRound(float, int)  →  void, runner only
    ┃      Tick(float)             →  void, runner only, unscaled time
    ┃      GetFinalScore()         →  float, 0 to 1
    ┃      Status                  →  string, "Caught 4"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   one per round, drawn in the popup's play area
    */
    [RequireComponent(typeof(RectTransform))]
    public abstract class MinigameBase : MonoBehaviour
    {
        public bool IsFinished { get; private set; }

        public float SecondsLeft { get; private set; }

        protected float Elapsed { get; private set; }

        protected RectTransform Area => (RectTransform)transform;

        protected System.Random Random { get; private set; } = new System.Random();

        public void StartRound(float durationSeconds, int seed)
        {
            SecondsLeft = durationSeconds;
            Elapsed = 0f;
            IsFinished = false;
            Random = new System.Random(seed);
            OnBegin();
        }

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

        protected void StopRound() => IsFinished = true;

        public float GetFinalScore() => Mathf.Clamp01(Score());

        public virtual string Status => "";

        protected abstract void OnBegin();

        protected abstract void OnTick(float secondsLeft);

        protected abstract float Score();
    }
}
