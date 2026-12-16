using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;

namespace Driftward.Minigames
{
    /// <summary>The Meteor Shower rules, apart from the screen, so they can be tested.</summary>
    public static class MeteorShowerRules
    {
        /// <summary>How many meteors fall in a round.</summary>
        public const int Meteors = 12;

        /// <summary>Seconds a meteor takes to fall from the top to the ground.</summary>
        public const float FallSeconds = 2.4f;

        /// <summary>When meteor i (0 to Meteors-1) appears. All have landed by about 9.3 s.</summary>
        public static float SpawnTime(int i) => 0.3f + i * 0.6f;

        /// <summary>Share of the meteors tapped before they landed.</summary>
        public static float Score(int caught) => Mathf.Clamp01(caught / (float)Meteors);
    }

    /// <summary>
    /// Meteor Shower: meteors fall toward the colony; tap each one before
    /// it lands. Score is the share caught.
    /// </summary>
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
            UiKit.Panel(UiKit.Fill(Area, "Sky"), new Color(0.16f, 0.14f, 0.3f), false);
            UiKit.Panel(UiKit.Box(Area, "Ground", new Vector2(Area.rect.width, 60), new Vector2(0, -Area.rect.height / 2 + 30)),
                new Color(0.55f, 0.38f, 0.28f), false);
        }

        protected override void OnTick(float secondsLeft)
        {
            while (spawned < MeteorShowerRules.Meteors && Elapsed >= MeteorShowerRules.SpawnTime(spawned))
            {
                Spawn();
            }

            float top = Area.rect.height / 2 - MeteorSize / 2;
            float bottom = -Area.rect.height / 2 + 60 + MeteorSize / 2;
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                float t = 1f - (landsAt[i] - Elapsed) / MeteorShowerRules.FallSeconds;
                if (t >= 1f)
                {
                    Destroy(falling[i].gameObject);
                    falling.RemoveAt(i);
                    landsAt.RemoveAt(i);
                    landed++;
                    continue;
                }

                Vector2 p = falling[i].anchoredPosition;
                falling[i].anchoredPosition = new Vector2(p.x, Mathf.Lerp(top, bottom, t));
                falling[i].localRotation = Quaternion.Euler(0, 0, 45 + Elapsed * 90);
            }

            if (caught + landed >= MeteorShowerRules.Meteors)
            {
                Finish();
            }
        }

        private void Spawn()
        {
            float half = Area.rect.width / 2 - MeteorSize;
            float x = Mathf.Lerp(-half, half, (float)Random.NextDouble());
            RectTransform meteor = UiKit.Box(Area, "Meteor", Vector2.one * MeteorSize, new Vector2(x, Area.rect.height / 2));
            UiKit.Button(meteor, null, 0, new Color(1f, 0.55f, 0.2f), () => Catch(meteor));
            falling.Add(meteor);
            landsAt.Add(MeteorShowerRules.SpawnTime(spawned) + MeteorShowerRules.FallSeconds);
            spawned++;
        }

        private void Catch(RectTransform meteor)
        {
            int i = falling.IndexOf(meteor);
            if (i < 0 || IsFinished)
            {
                return;
            }

            falling.RemoveAt(i);
            landsAt.RemoveAt(i);
            Destroy(meteor.gameObject);
            caught++;
        }

        protected override float Score() => MeteorShowerRules.Score(caught);
    }
}
