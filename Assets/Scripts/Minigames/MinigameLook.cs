using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /// <summary>
    /// Shared pieces for drawing the minigames in the game's style: a
    /// rounded backdrop, round icon buttons, and a little "+1" pop when
    /// something is tapped. Looks only; the rules live in each minigame.
    /// </summary>
    public static class MinigameLook
    {
        /// <summary>The play area's background, rounded to match the popup.</summary>
        public static Image Backdrop(RectTransform area, string name, Color color)
        {
            RectTransform rt = UiKit.Fill(area, name);
            return UiKit.Rounded(rt, color, 32f);
        }

        /// <summary>A soft round glow or blob, not tappable.</summary>
        public static Image Blob(RectTransform area, string name, Vector2 size, Vector2 position, Color color)
        {
            Image image = UiKit.Dot(UiKit.Box(area, name, size, position), color);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// A round button with an icon on it. colorByGame leaves the fill to
        /// the minigame (it recolors it as play goes on).
        /// </summary>
        public static Button IconButton(RectTransform rt, Icon icon, Color fill, System.Action onClick, bool colorByGame = false, float inset = 0.2f)
        {
            Button button = UiKit.Button(rt, null, 0, fill, onClick);
            Image image = (Image)button.targetGraphic;
            image.sprite = UiSprites.Circle;
            image.type = Image.Type.Simple;
            float pad = Mathf.Min(rt.rect.width, rt.rect.height) * inset;
            Image i = UiKit.IconImage(UiKit.Fill(rt, "Icon", pad), icon);
            i.raycastTarget = false;
            ButtonLook look = button.GetComponent<ButtonLook>();
            if (look != null)
            {
                look.DriveFill = !colorByGame;
                look.Refresh();
            }

            return button;
        }

        /// <summary>A small floating word or number where something was tapped.</summary>
        public static void Pop(Transform at, string text, Color color)
        {
            UiShell shell = UiShell.Instance;
            if (shell != null && at != null)
            {
                shell.Float(at.position, text, color, Theme.Heading);
            }
        }
    }
}
