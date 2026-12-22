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
            for (int i = 0; i < 18; i++)
            {
                Vector2 at = new Vector2(Mathf.Lerp(-420f, 420f, (i * 0.618f) % 1f), Mathf.Lerp(-300f, 420f, (i * 0.377f) % 1f));
                MinigameLook.AddBlob(Area, "Star", Vector2.one * (6 + i % 3 * 3), at, Theme.WithAlpha(Theme.Cream, 0.5f));
            }

            RectTransform ground = UIKit.Box(Area, "Ground", new Vector2(Area.rect.width, 60), new Vector2(0, -Area.rect.height / 2 + 30));
            UIKit.Rounded(ground, Theme.Clay, 30f);
        }

        protected override void OnTick(float secondsLeft)
        {
            while (spawned < MeteorShowerRules.Meteors && Elapsed >= MeteorShowerRules.GetSpawnTime(spawned))
            {
                AddMeteor();
            }

            float top = Area.rect.height / 2 - MeteorSize / 2;
            float bottom = -Area.rect.height / 2 + 60 + MeteorSize / 2;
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
                falling[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Elapsed * 6f + i) * 8f);
            }

            if (caught + landed >= MeteorShowerRules.Meteors)
            {
                StopRound();
            }
        }

        private void AddMeteor()
        {
            float half = Area.rect.width / 2 - MeteorSize;
            float x = Mathf.Lerp(-half, half, (float)Random.NextDouble());
            RectTransform meteor = UIKit.Box(Area, "Meteor", Vector2.one * MeteorSize, new Vector2(x, Area.rect.height / 2));
            MinigameLook.AddIconButton(meteor, Icon.Meteor, Theme.WithAlpha(Theme.Coral, 0.35f), () => OnMeteorTapped(meteor), inset: 0.08f);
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
