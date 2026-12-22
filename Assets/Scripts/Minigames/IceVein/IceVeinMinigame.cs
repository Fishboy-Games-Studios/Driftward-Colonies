/*
╔═ IceVeinMinigame.cs ══════════════════════════════════════════════════════════════════
║  minigames · Ice Vein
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
        private const int ZigZagSides = 2;
        private const float ZigZagShare = 0.15f;
        private const int CenterDivisor = 2;
        private const float BlockCenter = 0.5f;
        private const float BlockWidthShare = 0.55f;
        private const int BlockGap = 12;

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
                float x = (i % ZigZagSides == 0 ? -1 : 1) * Area.rect.width * ZigZagShare;
                float y = Area.rect.height / CenterDivisor - blockHeight * (i + BlockCenter);
                int index = i;
                Button block = UIKit.Button(UIKit.Box(Area, $"Ice{i}", new Vector2(Area.rect.width * BlockWidthShare, blockHeight - BlockGap), new Vector2(x, y)), "", Theme.Title, Ice,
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
                UIKit.SetLabel(blocks[i], i == current ? new string('•', left) : "");
            }
        }

        protected override float Score() => IceVeinRules.Score(hits);
    }
}
