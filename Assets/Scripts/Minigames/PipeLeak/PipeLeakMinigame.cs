/*
╔═ PipeLeakMinigame.cs ═════════════════════════════════════════════════════════════════
║  minigames · Pipe Leak
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      PipeLeakRules      static class
║      PipeLeakMinigame   MinigameBase
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Pipe Leak asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ PipeLeakRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Pipe Leak timing, draining and scoring
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Leaks            const int     10 a round
    ┃      DrainPerSecond   const float   0.06 of the tank per open leak
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SpringTime(int)            →  float, 0.5 + 1.25 × i, last at 11.75 s
    ┃      Drain(float, int, float)   →  float
    ┃      Score(float)               →  float, water left
    */
    public static class PipeLeakRules
    {
        public const int Leaks = 10;

        public const float DrainPerSecond = 0.06f;

        public static float SpringTime(int i) => 0.5f + i * 1.25f;

        /*
        ┌─ PipeLeakRules ─────────────────────────────────
        │  the tank after some seconds with leaks open, never below 0
        ├─ example ───────────────────────────────────────
        │      tank 1, 2 leaks, 1 s  →  0.88
        */
        public static float Drain(float tank, int openLeaks, float seconds) =>
            Mathf.Max(0f, tank - openLeaks * DrainPerSecond * seconds);

        public static float Score(float tank) => Mathf.Clamp01(tank);
    }

    /*
    ┏━ PipeLeakMinigame ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  springs leaks in the pipe for the player to patch
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameBase
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Status   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   from the minigame asset's prefab, one round
    */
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
            MinigameLook.Backdrop(Area, "Wall", Theme.CardRaised);
            // A long pipe across the middle and a tank gauge at the bottom.
            RectTransform pipe = UiKit.Box(Area, "Pipe", new Vector2(Area.rect.width - 40, 70), new Vector2(0, 80));
            UiKit.Rounded(pipe, Theme.Hex("#8fb3b8"), 35f);
            UiKit.Rounded(UiKit.Anchored(pipe, "Shine", new Vector2(0, 0.6f), new Vector2(1, 0.8f), 30, 0, 30, 0), Theme.WithAlpha(Color.white, 0.35f), 6f);
            RectTransform gauge = UiKit.Box(Area, "Tank", new Vector2(Area.rect.width - 80, 56), new Vector2(0, -Area.rect.height / 2 + 56));
            UiKit.Rounded(gauge, Theme.NightDeep, 28f);
            tankFill = UiKit.Fill(gauge, "Water", 6);
            UiKit.Rounded(tankFill, Theme.Sky, 22f);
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
            MinigameLook.IconButton(leak, Icon.Drop, Theme.Hex("#cfeefb"), () => Patch(leak));
            Juice.PopIn(leak, 0.25f);
            open.Add(leak);
            sprung++;
        }

        private void Patch(RectTransform leak)
        {
            if (IsFinished || !open.Remove(leak))
            {
                return;
            }

            MinigameLook.Pop(leak, "Patched!", Theme.Mint);
            Destroy(leak.gameObject);
            patched++;
        }

        protected override float Score() => PipeLeakRules.Score(tank);
    }
}
