using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /// <summary>The Pipe Leak rules, apart from the screen, so they can be tested.</summary>
    public static class PipeLeakRules
    {
        /// <summary>Leaks that spring in a round.</summary>
        public const int Leaks = 10;

        /// <summary>Share of the tank one open leak drains each second.</summary>
        public const float DrainPerSecond = 0.06f;

        /// <summary>When leak i (0 to Leaks-1) springs. The last one springs at 11.7 s, leaving time to patch it.</summary>
        public static float SpringTime(int i) => 0.5f + i * 1.25f;

        /// <summary>The tank after some seconds with this many leaks open. Never below empty.</summary>
        public static float Drain(float tank, int openLeaks, float seconds) =>
            Mathf.Max(0f, tank - openLeaks * DrainPerSecond * seconds);

        /// <summary>Water left in the tank at the end, 0 to 1.</summary>
        public static float Score(float tank) => Mathf.Clamp01(tank);
    }

    /// <summary>
    /// Pipe Leak: the colony's water pipe springs leaks one after another.
    /// Tap each leak to patch it; every open leak drains the tank. Score is
    /// the water left at the end.
    /// </summary>
    public sealed class PipeLeakMinigame : MinigameBase
    {
        private const float LeakSize = 140f;

        private readonly List<RectTransform> open = new List<RectTransform>();
        private RectTransform tankFill;
        private float tank = 1f;
        private int sprung;
        private int patched;
        private float lastElapsed;

        public override string Status => $"Tank {tank * 100:0}%  Patched {patched}";

        protected override void OnBegin()
        {
            tank = 1f;
            sprung = patched = 0;
            lastElapsed = 0;
            open.Clear();
            UiKit.Panel(UiKit.Fill(Area, "Wall"), new Color(0.9f, 0.86f, 0.78f), false);
            // A long pipe across the middle and a tank gauge at the bottom.
            UiKit.Panel(UiKit.Box(Area, "Pipe", new Vector2(Area.rect.width - 40, 70), new Vector2(0, 80)), new Color(0.55f, 0.6f, 0.65f), false);
            RectTransform gauge = UiKit.Box(Area, "Tank", new Vector2(Area.rect.width - 80, 50), new Vector2(0, -Area.rect.height / 2 + 50));
            UiKit.Panel(gauge, new Color(0.3f, 0.3f, 0.35f), false);
            tankFill = UiKit.Fill(gauge, "Water", 4);
            UiKit.Panel(tankFill, new Color(0.2f, 0.55f, 0.9f), false);
            tankFill.pivot = new Vector2(0, 0.5f);
        }

        protected override void OnTick(float secondsLeft)
        {
            // Drain by the time since the last tick, as the runner measures it.
            tank = PipeLeakRules.Drain(tank, open.Count, Elapsed - lastElapsed);
            lastElapsed = Elapsed;
            while (sprung < PipeLeakRules.Leaks && Elapsed >= PipeLeakRules.SpringTime(sprung))
            {
                Spring();
            }

            tankFill.anchorMax = new Vector2(tank, 1);
            if (tank <= 0f || (sprung >= PipeLeakRules.Leaks && open.Count == 0))
            {
                Finish();
            }
        }

        private void Spring()
        {
            float half = (Area.rect.width - LeakSize) / 2 - 20;
            float x = Mathf.Lerp(-half, half, (float)Random.NextDouble());
            // Leaks spray above or below the pipe, alternately.
            float y = sprung % 2 == 0 ? 80 + 110 : 80 - 110;
            RectTransform leak = UiKit.Box(Area, "Leak", Vector2.one * LeakSize, new Vector2(x, y));
            UiKit.Button(leak, "~", 60, new Color(0.25f, 0.6f, 0.95f), () => Patch(leak));
            open.Add(leak);
            sprung++;
        }

        private void Patch(RectTransform leak)
        {
            if (IsFinished || !open.Remove(leak))
            {
                return;
            }

            Destroy(leak.gameObject);
            patched++;
        }

        protected override float Score() => PipeLeakRules.Score(tank);
    }
}
