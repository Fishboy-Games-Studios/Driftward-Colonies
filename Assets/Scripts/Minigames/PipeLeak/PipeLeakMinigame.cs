/*
╔═ PipeLeakMinigame.cs ═════════════════════════════════════════════════════════════════
║  minigames · Pipe Leak
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Pipe Leak asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;

namespace Driftward.Minigames
{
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
        private const int LeakEdgeMargin = 20;
        private const int LeakSprayOffset = 110;
        private const int LeakSides = 2;
        private const float LeakPopInSeconds = 0.25f;

        private const int CenterDivisor = 2;
        private const int PercentScale = 100;

        private const int PipeSideMargin = 40;
        private const int PipeHeight = 70;
        private const int PipeY = 80;
        private const float PipeCornerRadius = 35f;
        private const float ShineBottom = 0.6f;
        private const float ShineTop = 0.8f;
        private const int ShineSideInset = 30;
        private const float ShineAlpha = 0.35f;
        private const float ShineCornerRadius = 6f;

        private const int GaugeSideMargin = 80;
        private const int GaugeHeight = 56;
        private const int GaugeRaise = 56;
        private const float GaugeCornerRadius = 28f;
        private const int WaterInset = 6;
        private const float WaterCornerRadius = 22f;
        private const float WaterPivotY = 0.5f;

        private readonly List<RectTransform> open = new List<RectTransform>();
        private RectTransform tankFill;
        private float tank = 1f;
        private int sprung;
        private int patched;
        private float lastElapsed;

        public override string Status => $"Tank {tank * PercentScale:0}%  Patched {patched}";

        protected override void OnBegin()
        {
            tank = 1f;
            sprung = patched = 0;
            lastElapsed = 0;
            open.Clear();
            MinigameLook.AddBackdrop(Area, "Wall", Theme.CardRaised);
            // A long pipe across the middle and a tank gauge at the bottom.
            RectTransform pipe = UIKit.Box(Area, "Pipe", new Vector2(Area.rect.width - PipeSideMargin, PipeHeight), new Vector2(0, PipeY));
            UIKit.Rounded(pipe, Theme.Hex("#8fb3b8"), PipeCornerRadius);
            UIKit.Rounded(UIKit.Anchored(pipe, "Shine", new Vector2(0, ShineBottom), new Vector2(1, ShineTop), ShineSideInset, 0, ShineSideInset, 0), Theme.WithAlpha(Color.white, ShineAlpha), ShineCornerRadius);
            RectTransform gauge = UIKit.Box(Area, "Tank", new Vector2(Area.rect.width - GaugeSideMargin, GaugeHeight), new Vector2(0, -Area.rect.height / CenterDivisor + GaugeRaise));
            UIKit.Rounded(gauge, Theme.NightDeep, GaugeCornerRadius);
            tankFill = UIKit.Fill(gauge, "Water", WaterInset);
            UIKit.Rounded(tankFill, Theme.Sky, WaterCornerRadius);
            tankFill.pivot = new Vector2(0, WaterPivotY);
        }

        protected override void OnTick(float secondsLeft)
        {
            // Drain by the time since the last tick, as the runner measures it.
            tank = PipeLeakRules.GetDrainedTank(tank, open.Count, Elapsed - lastElapsed);
            lastElapsed = Elapsed;
            while (sprung < PipeLeakRules.Leaks && Elapsed >= PipeLeakRules.GetSpringTime(sprung))
            {
                AddLeak();
            }

            tankFill.anchorMax = new Vector2(tank, 1);
            if (tank <= 0f || (sprung >= PipeLeakRules.Leaks && open.Count == 0))
            {
                StopRound();
            }
        }

        private void AddLeak()
        {
            float half = (Area.rect.width - LeakSize) / CenterDivisor - LeakEdgeMargin;
            float x = Mathf.Lerp(-half, half, (float)Random.NextDouble());
            // Leaks spray above or below the pipe, alternately.
            float y = sprung % LeakSides == 0 ? PipeY + LeakSprayOffset : PipeY - LeakSprayOffset;
            RectTransform leak = UIKit.Box(Area, "Leak", Vector2.one * LeakSize, new Vector2(x, y));
            MinigameLook.AddIconButton(leak, Icon.Drop, Theme.Hex("#cfeefb"), () => OnLeakTapped(leak));
            Juice.PlayPopIn(leak, LeakPopInSeconds);
            open.Add(leak);
            sprung++;
        }

        private void OnLeakTapped(RectTransform leak)
        {
            if (IsFinished || !open.Remove(leak))
            {
                return;
            }

            MinigameLook.ShowFloatingText(leak, "Patched!", Theme.Mint);
            Destroy(leak.gameObject);
            patched++;
        }

        protected override float Score() => PipeLeakRules.Score(tank);
    }
}
