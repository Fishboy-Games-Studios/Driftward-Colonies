/*
╔═ ButtonLook.cs ═══════════════════════════════════════════════════════════════════════
║  ui · helpers
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      every UIKit.Button: the panels, MinigameRunner, MinigameLook
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Driftward.UI
{
    /*
    ┏━ ButtonLook ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  keeps a button's colors in step with whether it's tappable
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Fill              Color   while tappable
    ┃      ShouldDriveFill   bool    true, false when a minigame colors it
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      SetFill(Color)   →  void
    ┃      Refresh()        →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UIKit.Button   lives with the button
    */
    public sealed class ButtonLook : MonoBehaviour
    {
        private const float DisabledIconAlpha = 0.4f;

        public Color Fill;

        [FormerlySerializedAs("DriveFill")]
        public bool ShouldDriveFill = true;
        private Button button;
        private Image image;
        private TMP_Text[] labels;
        private Image[] icons;
        private Color[] labelColors;
        private Color[] iconColors;
        private int state = -1;

        private void Awake()
        {
            button = GetComponent<Button>();
            image = GetComponent<Image>();
        }

        public void SetFill(Color color)
        {
            if (Fill != color)
            {
                Fill = color;
                state = -1;
            }
        }

        /*
        ┌─ ButtonLook ────────────────────────────────────
        │  picks up labels or icons added after the button was built
        */
        public void Refresh()
        {
            if (labels != null && state == 0)
            {
                // Put the remembered colors back before looking again.
                RestoreColors();
            }

            labels = null;
            icons = null;
            state = -1;
        }

        private void LateUpdate()
        {
            bool on = button != null && button.IsInteractable();
            int now = on ? 1 : 0;
            if (now == state || image == null)
            {
                return;
            }

            state = now;
            if (labels == null)
            {
                ReadChildColors();
            }

            if (on)
            {
                ApplyTappableLook();
            }
            else
            {
                ApplyDisabledLook();
            }
        }

        private void ReadChildColors()
        {
            // Remember each label's and icon's own color, to put back when tappable again.
            labels = GetComponentsInChildren<TMP_Text>(true);
            labelColors = new Color[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                labelColors[i] = labels[i].color;
            }

            icons = GetIcons();
            iconColors = new Color[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                iconColors[i] = icons[i].color;
            }
        }

        private void ApplyTappableLook()
        {
            if (ShouldDriveFill)
            {
                image.color = Fill;
            }

            RestoreColors();
        }

        private void RestoreColors()
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null)
                {
                    labels[i].color = labelColors[i];
                }
            }

            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null)
                {
                    icons[i].color = iconColors[i];
                }
            }
        }

        private void ApplyDisabledLook()
        {
            if (ShouldDriveFill)
            {
                image.color = Theme.Disabled;
            }

            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null)
                {
                    labels[i].color = Theme.WithAlpha(Theme.FaintText, Mathf.Min(1f, labelColors[i].a));
                }
            }

            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] != null)
                {
                    icons[i].color = Theme.WithAlpha(iconColors[i], iconColors[i].a * DisabledIconAlpha);
                }
            }
        }

        private Image[] GetIcons()
        {
            System.Collections.Generic.List<Image> list = new System.Collections.Generic.List<Image>();
            foreach (Image i in GetComponentsInChildren<Image>(true))
            {
                if (i != image && i.name == "Icon")
                {
                    list.Add(i);
                }
            }

            return list.ToArray();
        }
    }
}
