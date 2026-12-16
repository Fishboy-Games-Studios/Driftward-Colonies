using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /// <summary>The Stargazing rules, apart from the screen, so they can be tested.</summary>
    public static class StargazingRules
    {
        /// <summary>Constellations shown in a round, one after another.</summary>
        public const int Constellations = 4;

        /// <summary>Twinkling stars in each constellation.</summary>
        public const int StarsEach = 3;

        /// <summary>Plain stars mixed in with each constellation.</summary>
        public const int Decoys = 6;

        /// <summary>A wrong tap costs this much of a found star.</summary>
        public const float MissCost = 0.5f;

        public static int TotalStars => Constellations * StarsEach;

        /// <summary>Stars found, less a little for each plain star tapped, as a share of all of them.</summary>
        public static float Score(int found, int misses) => Mathf.Clamp01((found - MissCost * misses) / TotalStars);
    }

    /// <summary>
    /// Stargazing: a night sky full of stars. A few of them twinkle gold:
    /// that's a constellation. Tap its twinkling stars; once all are found,
    /// the next constellation appears. Plain stars cost a little.
    /// </summary>
    public sealed class StargazingMinigame : MinigameBase
    {
        private const float StarSize = 120f;
        private static readonly Color Gold = Theme.Sun;
        private static readonly Color Pale = Theme.WithAlpha(Theme.Hex("#dbe6ff"), 0.85f);

        private readonly List<GameObject> stars = new List<GameObject>();
        private readonly List<Image> twinkling = new List<Image>();
        private int shown;
        private int foundHere;
        private int found;
        private int misses;

        public override string Status => $"Constellation {Mathf.Min(shown, StargazingRules.Constellations)} of {StargazingRules.Constellations}";

        protected override void OnBegin()
        {
            shown = foundHere = found = misses = 0;
            MinigameLook.Backdrop(Area, "Night", Theme.Hex("#111c38"));
            ShowNext();
        }

        protected override void OnTick(float secondsLeft)
        {
            // Constellation stars pulse so they stand out from the plain ones.
            float pulse = 0.75f + 0.25f * Mathf.Sin(Elapsed * 8f);
            foreach (Image image in twinkling)
            {
                if (image != null)
                {
                    image.color = Color.Lerp(Pale, Gold, pulse);
                }
            }
        }

        private void ShowNext()
        {
            foreach (GameObject s in stars)
            {
                Destroy(s);
            }

            stars.Clear();
            twinkling.Clear();
            foundHere = 0;
            if (shown >= StargazingRules.Constellations)
            {
                Finish();
                return;
            }

            shown++;
            // Spread stars on a loose grid so none overlap.
            var cells = new List<Vector2>();
            const int cols = 3, rows = 4;
            float cw = Area.rect.width / cols, ch = (Area.rect.height - 40) / rows;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float jx = ((float)Random.NextDouble() - 0.5f) * (cw - StarSize) * 0.6f;
                    float jy = ((float)Random.NextDouble() - 0.5f) * (ch - StarSize) * 0.6f;
                    cells.Add(new Vector2(-Area.rect.width / 2 + cw * (c + 0.5f) + jx, Area.rect.height / 2 - 20 - ch * (r + 0.5f) + jy));
                }
            }

            for (int i = 0; i < StargazingRules.StarsEach + StargazingRules.Decoys && cells.Count > 0; i++)
            {
                int pick = Random.Next(cells.Count);
                Vector2 at = cells[pick];
                cells.RemoveAt(pick);
                bool real = i < StargazingRules.StarsEach;
                RectTransform star = UiKit.Box(Area, real ? "Star" : "Decoy", Vector2.one * (real ? StarSize : StarSize * 0.8f), at);
                Button button = UiKit.Button(star, null, 0, real ? Gold : Pale, null);
                Image look = (Image)button.targetGraphic;
                look.sprite = Icons.Get(Icon.Star, true);
                look.type = Image.Type.Simple;
                button.GetComponent<ButtonLook>().DriveFill = false;
                button.GetComponent<Shadow>().enabled = false;
                button.onClick.AddListener(() => Tap(star.gameObject, real));
                stars.Add(star.gameObject);
                if (real)
                {
                    twinkling.Add(star.GetComponent<Image>());
                }
            }
        }

        private void Tap(GameObject star, bool real)
        {
            if (IsFinished || star == null)
            {
                return;
            }

            if (!real)
            {
                misses++;
                star.GetComponent<Image>().color = Theme.WithAlpha(Theme.Rose, 0.5f);
                star.GetComponent<Button>().interactable = false;
                return;
            }

            MinigameLook.Pop(star.transform, "+1", Theme.Sun);
            twinkling.Remove(star.GetComponent<Image>());
            stars.Remove(star);
            Destroy(star);
            found++;
            foundHere++;
            if (foundHere >= StargazingRules.StarsEach)
            {
                ShowNext();
            }
        }

        protected override float Score() => StargazingRules.Score(found, misses);
    }
}
