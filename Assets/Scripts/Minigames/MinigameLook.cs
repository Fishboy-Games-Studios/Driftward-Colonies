/*
╔═ MinigameLook.cs ═════════════════════════════════════════════════════════════════════
║  minigames · look
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      every minigame's play area
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameLook ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  draws minigame pieces in the game's style; looks only
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      AddBackdrop(RectTransform, string, Color)                →  Image
    ┃      AddBlob(RectTransform, string, Vector2, Vector2, Color)  →  Image
    ┃      AddIconButton(…)                                         →  Button
    ┃      ShowFloatingText(Transform, string, Color)               →  void
    */
    public static class MinigameLook
    {
        public static Image AddBackdrop(RectTransform area, string name, Color color)
        {
            RectTransform backdropRect = UiKit.Fill(area, name);
            return UiKit.Rounded(backdropRect, color, 32f);
        }

        public static Image AddBlob(RectTransform area, string name, Vector2 size, Vector2 position, Color color)
        {
            Image image = UiKit.Dot(UiKit.Box(area, name, size, position), color);
            image.raycastTarget = false;
            return image;
        }

        /*
        ┌─ MinigameLook ──────────────────────────────────
        │  adds a round icon button; colorByGame leaves its fill alone
        */
        public static Button AddIconButton(RectTransform rect, Icon icon, Color fill, System.Action onClick, bool colorByGame = false, float inset = 0.2f)
        {
            Button button = UiKit.Button(rect, null, 0, fill, onClick);
            Image image = (Image)button.targetGraphic;
            image.sprite = UiSprites.Circle;
            image.type = Image.Type.Simple;
            float pad = Mathf.Min(rect.rect.width, rect.rect.height) * inset;
            Image i = UiKit.IconImage(UiKit.Fill(rect, "Icon", pad), icon);
            i.raycastTarget = false;
            ButtonLook look = button.GetComponent<ButtonLook>();
            if (look != null)
            {
                look.ShouldDriveFill = !colorByGame;
                look.Refresh();
            }

            return button;
        }

        public static void ShowFloatingText(Transform at, string text, Color color)
        {
            UiShell shell = UiShell.Instance;
            if (shell != null && at != null)
            {
                shell.ShowFloatingText(at.position, text, color, Theme.Heading);
            }
        }
    }
}
