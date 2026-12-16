using System.Collections.Generic;
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /// <summary>The Ice Vein rules, apart from the screen, so they can be tested.</summary>
    public static class IceVeinRules
    {
        /// <summary>Ice blocks along the vein.</summary>
        public const int Blocks = 8;

        /// <summary>Taps to crack block i: 2 or 3, so the rhythm changes along the vein.</summary>
        public static int HitsFor(int i) => i % 3 == 2 ? 3 : 2;

        /// <summary>Every tap a perfect round needs.</summary>
        public static int TotalHits()
        {
            int total = 0;
            for (int i = 0; i < Blocks; i++)
            {
                total += HitsFor(i);
            }

            return total;
        }

        /// <summary>
        /// Share of the vein freed. Each cracked block counts fully; a block
        /// part-cracked counts for the hits already on it, so every tap helps.
        /// </summary>
        public static float Score(int hits) => Mathf.Clamp01(hits / (float)TotalHits());
    }

    /// <summary>
    /// Ice Vein: a frozen vein runs down the screen in blocks. Tap the
    /// glowing block to crack it (two or three taps each) and free the
    /// water underneath; the next block lights up. Score is the share freed.
    /// </summary>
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
            MinigameLook.Backdrop(Area, "Rock", Theme.Hex("#4a3f44"));
            float h = Area.rect.height / IceVeinRules.Blocks;
            for (int i = 0; i < IceVeinRules.Blocks; i++)
            {
                // The vein zig-zags so the thumb has to move a little.
                float x = (i % 2 == 0 ? -1 : 1) * Area.rect.width * 0.15f;
                float y = Area.rect.height / 2 - h * (i + 0.5f);
                int index = i;
                Button block = UiKit.Button(UiKit.Box(Area, $"Ice{i}", new Vector2(Area.rect.width * 0.55f, h - 12), new Vector2(x, y)), "", Theme.Title, Ice,
                    () => Hit(index));
                block.GetComponent<ButtonLook>().DriveFill = false;
                blocks.Add(block);
            }

            Refresh();
        }

        protected override void OnTick(float secondsLeft)
        {
        }

        private void Hit(int index)
        {
            if (IsFinished || index != current)
            {
                return;
            }

            hits++;
            hitsOnCurrent++;
            if (hitsOnCurrent >= IceVeinRules.HitsFor(current))
            {
                current++;
                hitsOnCurrent = 0;
                if (current >= IceVeinRules.Blocks)
                {
                    Finish();
                }
            }

            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                var image = blocks[i].GetComponent<Image>();
                image.color = i < current ? Water : i == current ? Glow : Ice;
                int left = i == current ? IceVeinRules.HitsFor(i) - hitsOnCurrent : 0;
                UiKit.SetLabel(blocks[i], i == current ? new string('•', left) : "");
            }
        }

        protected override float Score() => IceVeinRules.Score(hits);
    }
}
