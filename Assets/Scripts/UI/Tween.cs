/*
╔═ Tween.cs ════════════════════════════════════════════════════════════════════════════
║  ui · animation
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      Tween     MonoBehaviour
║      Running   struct
║      Ease      static class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Juice and the panels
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
        ┃      Tween.Run   until it ends or is killed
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
        │      Pop on a label twice  →  only the second runs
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
                Target = target, Channel = channel, Delay = delay, Duration = Mathf.Max(0.0001f, duration),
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

    /*
    ┏━ Ease ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  eases 0..1 to 0..1; Back and Elastic overshoot
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ApplyLinear(float)      →  float
    ┃      ApplyOutCubic(float)    →  float
    ┃      ApplyInCubic(float)     →  float
    ┃      ApplyInOutSine(float)   →  float
    ┃      ApplyOutBack(float)     →  float
    ┃      ApplyOutElastic(float)  →  float
    */
    public static class Ease
    {
        public static float ApplyLinear(float progress) => progress;
        public static float ApplyOutCubic(float progress) => 1f - Mathf.Pow(1f - progress, 3f);
        public static float ApplyInCubic(float progress) => progress * progress * progress;
        public static float ApplyInOutSine(float progress) => -(Mathf.Cos(Mathf.PI * progress) - 1f) / 2f;

        public static float ApplyOutBack(float progress)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(progress - 1f, 3f) + c1 * Mathf.Pow(progress - 1f, 2f);
        }

        public static float ApplyOutElastic(float progress)
        {
            if (progress <= 0f || progress >= 1f)
            {
                return progress;
            }

            return Mathf.Pow(2f, -10f * progress) * Mathf.Sin((progress * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
        }
    }
}
