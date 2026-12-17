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
    ┃      Backdrop(RectTransform, string, Color)                 →  Image
    ┃      Blob(RectTransform, string, Vector2, Vector2, Color)   →  Image
    ┃      IconButton(…)                                          →  Button
    ┃      Pop(Transform, string, Color)                          →  void
    */
    public static class MinigameLook
    {
        public static Image Backdrop(RectTransform area, string name, Color color)
        {
            RectTransform rt = UiKit.Fill(area, name);
            return UiKit.Rounded(rt, color, 32f);
        }

        public static Image Blob(RectTransform area, string name, Vector2 size, Vector2 position, Color color)
        {
            Image image = UiKit.Dot(UiKit.Box(area, name, size, position), color);
            image.raycastTarget = false;
            return image;
        }

        /*
        ┌─ MinigameLook ──────────────────────────────────
        │  adds a round icon button; colorByGame leaves its fill alone
        */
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
