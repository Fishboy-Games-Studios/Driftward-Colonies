/*
╔═ Tween.cs ════════════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Juice, PressBounce, UIShell, DriftPanel, DailyPanel  →  UI animation
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.UI
{
    /*
    ┏━ Tween ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs UI tweens on unscaled time, one per target and channel
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      runner    Tween           hidden, kept across scenes
    ┃      running   List<Running>   ends when the target is destroyed
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Count                                         →  int, for tests
    ┃      Run(Object, string, float, Action<float>, …)  →  void
    ┃      StopTween(Object, string)                     →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Tween.Run   on the first tween, lives for the app
    */
    public sealed class Tween : MonoBehaviour
    {
        private const float MinimumDurationSeconds = 0.0001f;

        /*
        ┏━ Running ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  holds one running tween
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Target                  Object
        ┃      Channel                 string
        ┃      Delay, Duration, Time   float           seconds
        ┃      Ease                    Func<float, float>
        ┃      Step                    Action<float>   gets eased 0..1
        ┃      Done                    Action          may be null
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Tween.Run   until it ends or StopTween drops it
        */
        private struct Running
        {
            public UnityEngine.Object Target;
            public string Channel;
            public float Delay;
            public float Duration;
            public float Time;
            public Func<float, float> Ease;
            public Action<float> Step;
            public Action Done;
        }

        private static Tween runner;
        private readonly List<Running> running = new List<Running>();

        public static int Count => runner != null ? runner.running.Count : 0;

        /*
        ┌─ Tween ─────────────────────────────────────────
        │  steps eased 0..1 over duration, replacing this channel's tween
        ├─ example ───────────────────────────────────────
        │      PlayPop on a label twice  →  only the second runs
        */
        public static void Run(UnityEngine.Object target, string channel, float duration, Action<float> step,
            Func<float, float> ease = null, Action done = null, float delay = 0f)
        {
            if (target == null)
            {
                return;
            }

            if (!Application.isPlaying)
            {
                // Outside play mode (tests), jump straight to the end.
                step?.Invoke(1f);
                done?.Invoke();
                return;
            }

            Tween activeRunner = GetRunner();
            activeRunner.Stop(target, channel);
            activeRunner.running.Add(new Running
            {
                Target = target, Channel = channel, Delay = delay, Duration = Mathf.Max(MinimumDurationSeconds, duration),
                Ease = ease ?? Ease.ApplyOutCubic, Step = step, Done = done,
            });
        }

        public static void StopTween(UnityEngine.Object target, string channel)
        {
            if (runner != null)
            {
                runner.Stop(target, channel);
            }
        }

        private void Stop(UnityEngine.Object target, string channel)
        {
            for (int i = running.Count - 1; i >= 0; i--)
            {
                if (running[i].Target == target && running[i].Channel == channel)
                {
                    running.RemoveAt(i);
                }
            }
        }

        private static Tween GetRunner()
        {
            if (runner == null)
            {
                GameObject runnerObject = new GameObject("Tweens") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(runnerObject);
                runner = runnerObject.AddComponent<Tween>();
            }

            return runner;
        }

        private void Update()
        {
            float dt = UnityEngine.Time.unscaledDeltaTime;
            for (int i = 0; i < running.Count; i++)
            {
                Running tween = running[i];
                if (tween.Target == null)
                {
                    running.RemoveAt(i--);
                    continue;
                }

                if (tween.Delay > 0)
                {
                    tween.Delay -= dt;
                    running[i] = tween;
                    continue;
                }

                tween.Time += dt;
                float k = Mathf.Clamp01(tween.Time / tween.Duration);
                running[i] = tween;
                try
                {
                    tween.Step?.Invoke(tween.Ease(k));
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    k = 1f;
                }

                if (k >= 1f)
                {
                    // Remove before Done, which may start a new tween on the same target.
                    int index = running.IndexOf(tween);
                    if (index >= 0)
                    {
                        running.RemoveAt(index);
                    }

                    i--;
                    tween.Done?.Invoke();
                }
            }
        }
    }
}
