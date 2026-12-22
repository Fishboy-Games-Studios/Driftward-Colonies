/*
╔═ IceVeinMinigame.cs ══════════════════════════════════════════════════════════════════
║  minigames · Ice Vein
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      IceVeinRules      static class
║      IceVeinMinigame   MinigameBase
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Ice Vein asset's prefab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ IceVeinRules ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds the Ice Vein block taps and scoring
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Blocks   const int   8
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetHitsFor(int)  →  int
    ┃      GetTotalHits()   →  int
    ┃      Score(int)       →  float
    */
    public static class IceVeinRules
    {
        public const int Blocks = 8;

        /*
        ┌─ IceVeinRules ──────────────────────────────────
        │  taps to crack a block, varying the rhythm
        ├─ example ───────────────────────────────────────
        │      block 0  →  2; block 2  →  3
        */
        public static int GetHitsFor(int i) => i % 3 == 2 ? 3 : 2;

        public static int GetTotalHits()
        {
            int total = 0;
            for (int i = 0; i < Blocks; i++)
            {
                total += GetHitsFor(i);
            }

            return total;
        }

        /*
        ┌─ IceVeinRules ──────────────────────────────────
        │  share of the vein freed; every tap counts
        ├─ example ───────────────────────────────────────
        │      9 of 18 taps  →  0.5
        */
        public static float Score(int hits) => Mathf.Clamp01(hits / (float)GetTotalHits());
    }

    /*
    ┏━ IceVeinMinigame ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  lights ice blocks in turn for the player to crack open
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameBase
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Status   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   from the minigame asset's prefab, one round
    */
    public sealed class IceVeinMinigame : MinigameBase
    {
        private static readonly Color Ice = Theme.Hex("#cfeefb");
        private static readonly Color Glow = Theme.Sky;
        private static readonly Color Water = Theme.Hex("#3d86b8");

        private readonly List<Button> blocks = new List<Button>();
        private int current;
        private int hitsOnCurrent;
        private int hits;

        public override string Status => $"Freed {current} of {IceVeinRules.Blocks}";

        protected override void OnBegin()
        {
            current = hitsOnCurrent = hits = 0;
            blocks.Clear();
            MinigameLook.AddBackdrop(Area, "Rock", Theme.Hex("#4a3f44"));
            float blockHeight = Area.rect.height / IceVeinRules.Blocks;
            for (int i = 0; i < IceVeinRules.Blocks; i++)
            {
                // The vein zig-zags so the thumb has to move a little.
                float x = (i % 2 == 0 ? -1 : 1) * Area.rect.width * 0.15f;
                float y = Area.rect.height / 2 - blockHeight * (i + 0.5f);
                int index = i;
                Button block = UiKit.Button(UiKit.Box(Area, $"Ice{i}", new Vector2(Area.rect.width * 0.55f, blockHeight - 12), new Vector2(x, y)), "", Theme.Title, Ice,
                    () => OnBlockTapped(index));
                block.GetComponent<ButtonLook>().ShouldDriveFill = false;
                blocks.Add(block);
            }

            Refresh();
        }

        protected override void OnTick(float secondsLeft)
        {
        }

        private void OnBlockTapped(int index)
        {
            if (IsFinished || index != current)
            {
                return;
            }

            hits++;
            hitsOnCurrent++;
            if (hitsOnCurrent >= IceVeinRules.GetHitsFor(current))
            {
                current++;
                hitsOnCurrent = 0;
                if (current >= IceVeinRules.Blocks)
                {
                    StopRound();
                }
            }

            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                Image image = blocks[i].GetComponent<Image>();
                image.color = i < current ? Water : i == current ? Glow : Ice;
                int left = i == current ? IceVeinRules.GetHitsFor(i) - hitsOnCurrent : 0;
                UiKit.SetLabel(blocks[i], i == current ? new string('•', left) : "");
            }
        }

        protected override float Score() => IceVeinRules.Score(hits);
    }
}
