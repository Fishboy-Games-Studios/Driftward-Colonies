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
    ┃      Count                                          →  int, for tests
    ┃      Run(Object, string, float, Action<float>, …)   →  void
    ┃      Kill(Object, string)                           →  void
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

            Tween r = Runner();
            r.Stop(target, channel);
            r.running.Add(new Running
            {
                Target = target, Channel = channel, Delay = delay, Duration = Mathf.Max(0.0001f, duration),
                Ease = ease ?? Ease.OutCubic, Step = step, Done = done,
            });
        }

        public static void Kill(UnityEngine.Object target, string channel)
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

        private static Tween Runner()
        {
            if (runner == null)
            {
                GameObject go = new GameObject("Tweens") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                runner = go.AddComponent<Tween>();
            }

            return runner;
        }

        private void Update()
        {
            float dt = UnityEngine.Time.unscaledDeltaTime;
            for (int i = 0; i < running.Count; i++)
            {
                Running t = running[i];
                if (t.Target == null)
                {
                    running.RemoveAt(i--);
                    continue;
                }

                if (t.Delay > 0)
                {
                    t.Delay -= dt;
                    running[i] = t;
                    continue;
                }

                t.Time += dt;
                float k = Mathf.Clamp01(t.Time / t.Duration);
                running[i] = t;
                try
                {
                    t.Step?.Invoke(t.Ease(k));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    k = 1f;
                }

                if (k >= 1f)
                {
                    // Remove before Done, which may start a new tween on the same target.
                    int index = running.IndexOf(t);
                    if (index >= 0)
                    {
                        running.RemoveAt(index);
                    }

                    i--;
                    t.Done?.Invoke();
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
    ┃      Linear(float)       →  float
    ┃      OutCubic(float)     →  float
    ┃      InCubic(float)      →  float
    ┃      InOutSine(float)    →  float
    ┃      OutBack(float)      →  float
    ┃      OutElastic(float)   →  float
    */
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float InCubic(float t) => t * t * t;
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float OutElastic(float t)
        {
            if (t <= 0f || t >= 1f)
            {
                return t;
            }

            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
        }
    }
}
