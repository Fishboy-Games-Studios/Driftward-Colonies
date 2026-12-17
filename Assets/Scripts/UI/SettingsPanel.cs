/*
╔═ SettingsPanel.cs ════════════════════════════════════════════════════════════════════
║  ui · settings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  Settings button
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.Economy;
using Driftward.Save;
using Driftward.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ SettingsPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds the Settings popup: volumes, versions, guarded reset
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy             ColonyEconomy
    ┃      canvas              RectTransform   built here with UiKit
    ┃      position            Vector2         (0, 340)
    ┃      IsConfirmingReset   bool            "are you sure?" showing
    ┃      ResetWarning        const string
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      VolumeText(AudioChannel, float)   →  string
    ┃      VersionText(string, int)          →  string
    ┃      Open()                            →  void
    ┃      Close()                           →  void
    ┃      ConfirmReset()                    →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class SettingsPanel : MonoBehaviour
    {
        private static readonly Color Slate = new Color(0.33f, 0.36f, 0.42f);
        private static readonly Color Danger = new Color(0.8f, 0.25f, 0.22f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to put the button and popup on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Where the Settings button sits on the canvas.")]
        [SerializeField] private Vector2 position = new Vector2(0, 340);

        private RectTransform popup;
        private TextMeshProUGUI musicText;
        private TextMeshProUGUI soundText;

        public bool IsConfirmingReset { get; private set; }

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            UiKit.Button(UiKit.Box(canvas, "SettingsButton", new Vector2(300, 60), position), "Settings", 28, Slate, Open);
        }

        // ─── text ────────────────────────────────────────────────────────

        public static string VolumeText(AudioChannel channel, float volume) =>
            $"{(channel == AudioChannel.Music ? "Music" : "Sound")}: {(volume <= 0 ? "Off" : $"{Mathf.RoundToInt(volume * 100)}%")}";

        public static string VersionText(string appVersion, int saveVersion) =>
            $"Driftward Colonies {(string.IsNullOrEmpty(appVersion) ? "?" : appVersion)}\nSave format {saveVersion}";

        public const string ResetWarning =
            "This erases everything: this colony, every past colony, your council, research, Crystals and daily streak. " +
            "It can't be undone.\n\nYour volume settings are kept.";

        // ─── popup ───────────────────────────────────────────────────────

        public void Open()
        {
            Close();
            IsConfirmingReset = false;
            popup = UiKit.Fill(canvas, "SettingsPopup");
            UiKit.Panel(popup, Dim);
            RectTransform box = UiKit.Box(popup, "Box", new Vector2(900, 1000), Vector2.zero);
            UiKit.Panel(box, UiKit.Paper);
            UiKit.Text(UiKit.Box(box, "Title", new Vector2(800, 80), new Vector2(0, 420)), "Settings", 52, UiKit.Ink).fontStyle = FontStyles.Bold;

            musicText = VolumeRow(box, AudioChannel.Music, 260);
            soundText = VolumeRow(box, AudioChannel.Sound, 120);

            UiKit.Text(UiKit.Box(box, "Version", new Vector2(800, 100), new Vector2(0, -40)),
                VersionText(Application.version, ColonySaveData.CurrentVersion), 28, new Color(0.4f, 0.4f, 0.45f));

            UiKit.Button(UiKit.Box(box, "Reset", new Vector2(500, 90), new Vector2(0, -200)), "Reset progress", 32, Danger, ConfirmReset);
            UiKit.Button(UiKit.Box(box, "Close", new Vector2(400, 100), new Vector2(0, -400)), "Close", 34, UiKit.Green, Close);
        }

        public void Close()
        {
            if (popup != null)
            {
                Destroy(popup.gameObject);
                popup = null;
            }

            IsConfirmingReset = false;
        }

        private TextMeshProUGUI VolumeRow(RectTransform box, AudioChannel channel, float y)
        {
            DeviceSettings device = DeviceSettings.Current;
            TextMeshProUGUI label = UiKit.Text(UiKit.Box(box, $"{channel}Volume", new Vector2(400, 90), new Vector2(0, y)),
                VolumeText(channel, device.Volume(channel)), 36, UiKit.Ink);
            UiKit.Button(UiKit.Box(box, $"{channel}Down", new Vector2(130, 100), new Vector2(-300, y)), "-", 52, Slate, () => Nudge(channel, -1));
            UiKit.Button(UiKit.Box(box, $"{channel}Up", new Vector2(130, 100), new Vector2(300, y)), "+", 52, Slate, () => Nudge(channel, 1));
            return label;
        }

        private void Nudge(AudioChannel channel, int steps)
        {
            DeviceSettings device = DeviceSettings.Current;
            device.Nudge(channel, steps);
            TextMeshProUGUI label = channel == AudioChannel.Music ? musicText : soundText;
            if (label != null)
            {
                label.text = VolumeText(channel, device.Volume(channel));
            }
        }

        /*
        ┌─ SettingsPanel ─────────────────────────────────
        │  shows the "are you sure?" step; nothing is erased yet
        ├─ example ───────────────────────────────────────
        │      tap Reset progress  →  IsConfirmingReset true
        */
        public void ConfirmReset()
        {
            Close();
            IsConfirmingReset = true;
            popup = UiKit.Fill(canvas, "ResetConfirm");
            UiKit.Panel(popup, Dim);
            RectTransform box = UiKit.Box(popup, "Box", new Vector2(900, 760), Vector2.zero);
            UiKit.Panel(box, UiKit.Paper);
            UiKit.Text(UiKit.Box(box, "Title", new Vector2(800, 80), new Vector2(0, 290)), "Start over?", 52, Danger).fontStyle = FontStyles.Bold;
            UiKit.Text(UiKit.Box(box, "Warning", new Vector2(800, 320), new Vector2(0, 70)), ResetWarning, 32, UiKit.Ink);
            UiKit.Button(UiKit.Box(box, "Keep", new Vector2(380, 110), new Vector2(-200, -260)), "Keep playing", 32, UiKit.Green, Open);
            UiKit.Button(UiKit.Box(box, "Erase", new Vector2(380, 110), new Vector2(200, -260)), "Erase everything", 32, Danger, DoReset);
        }

        private void DoReset()
        {
            if (!IsConfirmingReset)
            {
                return;
            }

            economy.ResetProgress();
            Close();
        }
    }
}
