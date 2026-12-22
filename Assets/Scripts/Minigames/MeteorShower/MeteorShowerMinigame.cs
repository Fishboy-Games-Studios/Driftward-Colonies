/*
╔═ MeteorShowerMinigame.cs ═════════════════════════════════════════════════════════════
║  minigames · Meteor Shower
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Meteor Shower asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;

namespace Driftward.Minigames
{
    /*
    ┏━ MeteorShowerMinigame ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  drops meteors for the player to tap before they land
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameBase
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MeteorSize   const float   150
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Status   →  string, "Caught 4 of 12"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   from the minigame asset's prefab, one round
    */
    public sealed class MeteorShowerMinigame : MinigameBase
    {
        private const float MeteorSize = 150f;
        private const float MeteorFillAlpha = 0.35f;
        private const float MeteorIconInset = 0.08f;
        private const float WobbleSpeed = 6f;
        private const float WobbleDegrees = 8f;

        private const int BackgroundStars = 18;
        private const float StarFieldHalfWidth = 420f;
        private const float StarFieldBottom = -300f;
        private const float StarFieldTop = 420f;
        private const float StarStepX = 0.618f;
        private const float StarStepY = 0.377f;
        private const int StarSmallestSize = 6;
        private const int StarSizeVariants = 3;
        private const int StarSizeStep = 3;
        private const float StarAlpha = 0.5f;

        private const int CenterDivisor = 2;
        private const int GroundHeight = 60;
        private const int GroundCenterRaise = 30;
        private const float GroundCornerRadius = 30f;

        private readonly List<RectTransform> falling = new List<RectTransform>();
        private readonly List<float> landsAt = new List<float>();
        private int spawned;
        private int caught;
        private int landed;

        public override string Status => $"Caught {caught} of {MeteorShowerRules.Meteors}";

        protected override void OnBegin()
        {
            spawned = caught = landed = 0;
            falling.Clear();
            landsAt.Clear();
            MinigameLook.AddBackdrop(Area, "Sky", Theme.Hex("#152a45"));
            for (int i = 0; i < BackgroundStars; i++)
            {
                Vector2 at = new Vector2(Mathf.Lerp(-StarFieldHalfWidth, StarFieldHalfWidth, (i * StarStepX) % 1f), Mathf.Lerp(StarFieldBottom, StarFieldTop, (i * StarStepY) % 1f));
                MinigameLook.AddBlob(Area, "Star", Vector2.one * (StarSmallestSize + i % StarSizeVariants * StarSizeStep), at, Theme.WithAlpha(Theme.Cream, StarAlpha));
            }

            RectTransform ground = UIKit.Box(Area, "Ground", new Vector2(Area.rect.width, GroundHeight), new Vector2(0, -Area.rect.height / CenterDivisor + GroundCenterRaise));
            UIKit.Rounded(ground, Theme.Clay, GroundCornerRadius);
        }

        protected override void OnTick(float secondsLeft)
        {
            while (spawned < MeteorShowerRules.Meteors && Elapsed >= MeteorShowerRules.GetSpawnTime(spawned))
            {
                AddMeteor();
            }

            float top = Area.rect.height / CenterDivisor - MeteorSize / CenterDivisor;
            float bottom = -Area.rect.height / CenterDivisor + GroundHeight + MeteorSize / CenterDivisor;
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                float progress = 1f - (landsAt[i] - Elapsed) / MeteorShowerRules.FallSeconds;
                if (progress >= 1f)
                {
                    Destroy(falling[i].gameObject);
                    falling.RemoveAt(i);
                    landsAt.RemoveAt(i);
                    landed++;
                    continue;
                }

                Vector2 position = falling[i].anchoredPosition;
                falling[i].anchoredPosition = new Vector2(position.x, Mathf.Lerp(top, bottom, progress));
                falling[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Elapsed * WobbleSpeed + i) * WobbleDegrees);
            }

            if (caught + landed >= MeteorShowerRules.Meteors)
            {
                StopRound();
            }
        }

        private void AddMeteor()
        {
            float half = Area.rect.width / CenterDivisor - MeteorSize;
            float x = Mathf.Lerp(-half, half, (float)Random.NextDouble());
            RectTransform meteor = UIKit.Box(Area, "Meteor", Vector2.one * MeteorSize, new Vector2(x, Area.rect.height / CenterDivisor));
            MinigameLook.AddIconButton(meteor, Icon.Meteor, Theme.WithAlpha(Theme.Coral, MeteorFillAlpha), () => OnMeteorTapped(meteor), inset: MeteorIconInset);
            falling.Add(meteor);
            landsAt.Add(MeteorShowerRules.GetSpawnTime(spawned) + MeteorShowerRules.FallSeconds);
            spawned++;
        }

        private void OnMeteorTapped(RectTransform meteor)
        {
            int i = falling.IndexOf(meteor);
            if (i < 0 || IsFinished)
            {
                return;
            }

            falling.RemoveAt(i);
            landsAt.RemoveAt(i);
            MinigameLook.ShowFloatingText(meteor, "+1", Theme.Sun);
            Destroy(meteor.gameObject);
            caught++;
        }

        protected override float Score() => MeteorShowerRules.Score(caught);
    }
}
