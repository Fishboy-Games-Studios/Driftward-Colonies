using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.UI
{
    /// <summary>
    /// A tiny tween runner for UI juice: one hidden object steps every
    /// running tween once a frame with unscaled time, so tweens keep going
    /// in menus. A tween stops by itself when its target is destroyed. A new
    /// tween on the same target and channel replaces the old one, so a
    /// number that changes every frame doesn't stack pops.
    /// </summary>
    public sealed class Tween : MonoBehaviour
    {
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

        /// <summary>How many tweens are running, for tests.</summary>
        public static int Count => runner != null ? runner.running.Count : 0;

        /// <summary>
        /// Calls step with 0..1 (eased) every frame for duration seconds, then done.
        /// Replaces any tween already running on the same target and channel.
        /// </summary>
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

        /// <summary>Stops a tween without finishing it.</summary>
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
                var go = new GameObject("Tweens") { hideFlags = HideFlags.HideInHierarchy };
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

    /// <summary>Easing curves: 0..1 in, 0..1 out (Back and Elastic overshoot).</summary>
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
