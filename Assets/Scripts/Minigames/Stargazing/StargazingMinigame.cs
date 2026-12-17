/*
╔═ StargazingMinigame.cs ═══════════════════════════════════════════════════════════════
║  minigames · Stargazing
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      StargazingRules      static class
║      StargazingMinigame   MinigameBase
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Stargazing asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ StargazingRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Stargazing star counts and scoring
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Constellations   const int     4, one after another
    ┃      StarsEach        const int     3 twinkling
    ┃      Decoys           const int     6 plain stars each
    ┃      MissCost         const float   0.5 of a found star
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      TotalStars        →  int, 12
    ┃      Score(int, int)   →  float
    */
    public static class StargazingRules
    {
        public const int Constellations = 4;

        public const int StarsEach = 3;

        public const int Decoys = 6;

        public const float MissCost = 0.5f;

        public static int TotalStars => Constellations * StarsEach;

        /*
        ┌─ StargazingRules ───────────────────────────────
        │  share of stars found, less a little per plain star tapped
        ├─ example ───────────────────────────────────────
        │      12 found, 2 misses  →  (12 - 1) / 12 ≈ 0.92
        */
        public static float Score(int found, int misses) => Mathf.Clamp01((found - MissCost * misses) / TotalStars);
    }

    /*
    ┏━ StargazingMinigame ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows twinkling constellations for the player to find
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameBase
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Status   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   from the minigame asset's prefab, one round
    */
    public sealed class StargazingMinigame : MinigameBase
    {
        private const float StarSize = 120f;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        private static readonly Color Pale = new Color(0.85f, 0.88f, 1f, 0.85f);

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
            UiKit.Panel(UiKit.Fill(Area, "Night"), new Color(0.06f, 0.07f, 0.18f), false);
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
                star.localRotation = Quaternion.Euler(0, 0, 45);
                Button button = UiKit.Button(star, null, 0, real ? Gold : Pale, null);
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
                star.GetComponent<Image>().color = new Color(0.4f, 0.4f, 0.5f, 0.6f);
                star.GetComponent<Button>().interactable = false;
                return;
            }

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
