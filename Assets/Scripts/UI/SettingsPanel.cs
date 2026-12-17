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
    ┃  builds the Settings tab: volumes, versions, guarded reset
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy             ColonyEconomy
    ┃      canvas              RectTransform   the shell is built on it
    ┃      shell               UiShell
    ┃      showPlaytestTools   bool            true, turn off before release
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
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Shows buttons to jump to each kind of planet and to add credits, for playtesting. Turn off before release.")]
        [SerializeField] private bool showPlaytestTools = true;

        private UiShell shell;
        private RectTransform popup;

        public bool IsConfirmingReset { get; private set; }

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            shell = UiShell.For(canvas);
            RectTransform section = shell.Section(UiTab.Settings, 0, "Settings");
            ResearchPanel.Header(section, "Settings", Icon.Gear);

            RectTransform audio = UiKit.Child(section, "Audio", 330);
            UiKit.Card(audio, Theme.Card, 36f);
            RectTransform rows = UiKit.Fill(audio, "Rows", 24);
            UiKit.Column(rows, 18f, null, fitHeight: false);
            new VolumeRow(rows, AudioChannel.Music);
            new VolumeRow(rows, AudioChannel.Sound);

            RectTransform about = UiKit.Child(section, "About", 150);
            UiKit.Card(about, Theme.Card, 36f);
            UiKit.IconImage(UiKit.Pinned(about, "Icon", new Vector2(0, 0.5f), new Vector2(84, 84), new Vector2(28, 0)), Icon.Planet);
            UiKit.Label(UiKit.Anchored(about, "Version", Vector2.zero, Vector2.one, 136, 16, 28, 16),
                VersionText(Application.version, ColonySaveData.CurrentVersion), Theme.Body, Theme.SoftText, TextAlignmentOptions.MidlineLeft);

            if (showPlaytestTools && economy.Drift != null)
            {
                BuildPlaytestTools(section);
            }

            RectTransform danger = UiKit.Child(section, "Danger", 250);
            UiKit.Card(danger, Theme.Card, 36f, Theme.WithAlpha(Theme.Rose, 0.5f));
            UiKit.Label(UiKit.Anchored(danger, "Title", new Vector2(0, 1), new Vector2(1, 1), 30, -76, 30, 24), "Start over", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UiKit.Label(UiKit.Anchored(danger, "Body", new Vector2(0, 1), new Vector2(1, 1), 30, -118, 30, 76), "Erase this save and begin again.",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft, wrap: false);
            RectTransform reset = UiKit.Anchored(danger, "Reset", Vector2.zero, new Vector2(1, 0), 30, 28, 30, -132);
            UiKit.Secondary(reset, "Reset progress", ConfirmReset, Theme.Body, Theme.Rose);
        }

        // ─── playtest tools ──────────────────────────────────────────────

        // One button per kind of planet: starts a fresh colony on the first
        // planet of that kind in the set order. And a credit gift, to reach
        // later buildings and upgrades quickly.
        private void BuildPlaytestTools(RectTransform section)
        {
            var types = economy.Drift.Settings.PlanetTypes;
            int count = Mathf.Max(1, types.Count);
            RectTransform card = UiKit.Child(section, "Playtest", 194 + 120 * Mathf.CeilToInt(count / 2f) + 130);
            UiKit.Card(card, Theme.Card, 36f, Theme.WithAlpha(Theme.Violet, 0.5f));
            RectTransform column = UiKit.Fill(card, "Column", 28);
            UiKit.Column(column, 14f, null, fitHeight: false);
            UiKit.Label(UiKit.Child(column, "Title", 56), "Playtest: try a planet", Theme.Heading, Theme.Cream, TextAlignmentOptions.MidlineLeft,
                heading: true, wrap: false);
            UiKit.Label(UiKit.Child(column, "Body", 64), "Starts a fresh colony on that kind of planet. This colony's buildings and credits are lost.",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.TopLeft);

            for (int row = 0; row * 2 < count; row++)
            {
                RectTransform line = UiKit.Child(column, "Row", 104);
                HorizontalLayoutGroup h = UiKit.Row(line, Theme.Gap);
                h.childForceExpandWidth = true;
                h.childForceExpandHeight = true;
                for (int i = row * 2; i < row * 2 + 2 && i < count; i++)
                {
                    int planetIndex = i;
                    string name = i < types.Count && types[i] != null ? types[i].displayName : $"Planet {i + 1}";
                    UiKit.Secondary(UiKit.Child(line, name), name, () => JumpTo(planetIndex), Theme.Body, Theme.Sky);
                }
            }

            RectTransform gift = UiKit.Child(column, "Gift", 104);
            UiKit.Secondary(gift, "Add 100K credits", () =>
            {
                economy.PlaytestGiftCredits(100000);
                shell.Toast("Added 100K credits for testing.", Icon.Credits);
            }, Theme.Body, Theme.Sun);
        }

        private void JumpTo(int planetIndex)
        {
            economy.PlaytestJumpToPlanet(planetIndex);
            shell.ShowTab(UiTab.Colony);
        }

        // ─── text ────────────────────────────────────────────────────────

        public static string VolumeText(AudioChannel channel, float volume) =>
            $"{(channel == AudioChannel.Music ? "Music" : "Sound")}: {(volume <= 0 ? "Off" : $"{Mathf.RoundToInt(volume * 100)}%")}";

        public static string VersionText(string appVersion, int saveVersion) =>
            $"Driftward Colonies {(string.IsNullOrEmpty(appVersion) ? "?" : appVersion)}\nSave format {saveVersion}";

        public const string ResetWarning =
            "This erases everything: this colony, every past colony, your council, research, Crystals and daily streak. " +
            "It can't be undone.\n\nYour volume settings are kept.";

        // ─── showing ─────────────────────────────────────────────────────

        public void Open()
        {
            Close();
            if (shell != null)
            {
                shell.ShowTab(UiTab.Settings);
            }
        }

        public void Close()
        {
            if (popup != null)
            {
                if (shell != null)
                {
                    shell.ClosePopup(popup);
                }
                else
                {
                    Destroy(popup.gameObject);
                }

                popup = null;
            }

            IsConfirmingReset = false;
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
            if (shell == null)
            {
                return;
            }

            IsConfirmingReset = true;
            (RectTransform root, RectTransform card) = shell.Popup("ResetConfirm", 900f, tapOutsideCloses: false);
            popup = root;
            RectTransform icon = UiKit.Child(card, "Icon", 120);
            UiKit.IconImage(UiKit.Pinned(icon, "Image", new Vector2(0.5f, 0.5f), new Vector2(110, 110), Vector2.zero), Icon.Flame);
            UiKit.Label(UiKit.Child(card, "Title", 70), "Start over?", Theme.Title, Theme.Rose, TextAlignmentOptions.Center, heading: true);
            UiKit.Label(UiKit.Child(card, "Warning", 290), ResetWarning, Theme.Body, Theme.Cream, TextAlignmentOptions.Center);
            RectTransform buttons = UiKit.Child(card, "Buttons", Theme.ButtonHeight);
            HorizontalLayoutGroup row = UiKit.Row(buttons, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            UiKit.Primary(UiKit.Child(buttons, "Keep"), "Keep playing", Close, Theme.Body, Theme.Mint);
            UiKit.Secondary(UiKit.Child(buttons, "Erase"), "Erase all", DoReset, Theme.Body, Theme.Rose);
        }

        private void DoReset()
        {
            if (!IsConfirmingReset)
            {
                return;
            }

            economy.ResetProgress();
            Close();
            shell.ShowTab(UiTab.Colony);
            shell.Toast("A fresh start. Welcome to your new colony!", Icon.Home);
        }

        // One volume line: icon, name and value, a bar, and big minus and plus buttons.
        /*
        ┏━ VolumeRow ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  shows one volume with minus and plus buttons
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      channel   AudioChannel
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      SettingsPanel   one for Music, one for Sound
        */
        private sealed class VolumeRow
        {
            private readonly AudioChannel channel;
            private readonly TextMeshProUGUI label;
            private readonly ProgressBar bar;
            private readonly Button down;
            private readonly Button up;

            public VolumeRow(RectTransform parent, AudioChannel channel)
            {
                this.channel = channel;
                RectTransform rt = UiKit.Child(parent, $"{channel}Volume", 132);
                UiKit.IconImage(UiKit.Pinned(rt, "Icon", new Vector2(0, 0.5f), new Vector2(64, 64), new Vector2(6, 0)),
                    channel == AudioChannel.Music ? Icon.Star : Icon.Sparkle);
                label = UiKit.Label(UiKit.Anchored(rt, "Label", new Vector2(0, 0.45f), Vector2.one, 90, 0, 260, 0), "", Theme.Body, Theme.Cream,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                bar = UiKit.Bar(UiKit.Anchored(rt, "Bar", Vector2.zero, new Vector2(1, 0.45f), 90, 20, 260, 14), Theme.Mint, null, 10f);
                down = UiKit.Secondary(UiKit.Pinned(rt, "Down", new Vector2(1, 0.5f), new Vector2(112, 112), new Vector2(-128, 0)), null, () => Nudge(-1));
                up = UiKit.Secondary(UiKit.Pinned(rt, "Up", new Vector2(1, 0.5f), new Vector2(112, 112), new Vector2(0, 0)), null, () => Nudge(1));
                UiKit.IconImage(UiKit.Fill(down.transform, "Icon", 30), Icon.Minus, true, Theme.Cream);
                UiKit.IconImage(UiKit.Fill(up.transform, "Icon", 30), Icon.Plus, true, Theme.Cream);
                down.GetComponent<ButtonLook>().Refresh();
                up.GetComponent<ButtonLook>().Refresh();
                Refresh(false);
            }

            private void Nudge(int steps)
            {
                DeviceSettings.Current.Nudge(channel, steps);
                Refresh(true);
            }

            private void Refresh(bool pop)
            {
                float volume = DeviceSettings.Current.Volume(channel);
                UiKit.Set(label, VolumeText(channel, volume));
                bar.Value = volume;
                down.interactable = volume > 0.001f;
                up.interactable = volume < 0.999f;
                if (pop)
                {
                    Juice.Pop(label.rectTransform, 0.1f);
                }
            }
        }
    }
}
