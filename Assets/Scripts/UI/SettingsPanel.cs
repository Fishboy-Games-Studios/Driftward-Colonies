/*
╔═ SettingsPanel.cs ════════════════════════════════════════════════════════════════════
║  ui · settings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame, MoneyLoopTest scenes  →  Settings tab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using Driftward.Economy;
using Driftward.Minigames;
using Driftward.Save;
using Driftward.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ SettingsPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds the Settings tab: volumes, version, playtest tools, reset
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy                   ColonyEconomy
    ┃      canvas                    RectTransform   the shell is built on it
    ┃      shell                     UIShell
    ┃      shouldShowPlaytestTools   bool            true, editor and dev builds only
    ┃      IsConfirmingReset         bool            "are you sure?" showing
    ┃      ResetWarning              const string
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FormatVolumeText(AudioChannel, float)  →  string
    ┃      FormatVersionText(string, int)         →  string
    ┃      SkipText(TimeSpan, double)             →  string
    ┃      Open()                                 →  void
    ┃      ShouldShowPlaytestTools(bool, bool)    →  bool
    ┃      ShowResetConfirm()                     →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class SettingsPanel : MonoBehaviour
    {
        public const string ResetWarning =
            "This erases everything: this colony, every past colony, your council, research, Crystals and daily streak. " +
            "It can't be undone.\n\nYour volume settings are kept.";

        private const float PlaytestRowHeight = 104f;
        private const float PlaytestGap = 14f;
        private const int ToolRows = 4;

        private const float MiddleAnchor = 0.5f;
        private const float CardRadius = 36f;
        private const float CardBorderAlpha = 0.5f;
        private const int CardPadding = 28;
        private const int BothEdges = 2;
        private const int PercentPerWhole = 100;
        private const int HoursPerDay = 24;

        private const int AudioCardHeight = 330;
        private const int AudioRowsMargin = 24;
        private const float AudioRowSpacing = 18f;

        private const int AboutCardHeight = 150;
        private const int AboutIconSize = 84;
        private const int AboutTextLeft = 136;
        private const int AboutTextInsetY = 16;

        private const int DangerCardHeight = 250;
        private const int DangerPadding = 30;
        private const int DangerTitleLine = 76;
        private const int DangerTitleTop = 24;
        private const int DangerBodyBottom = -118;
        private const int ResetButtonTop = -132;

        private const int PlanetsPerRow = 2;
        private const float PlanetsPerRowFloat = 2f;
        private const int PlaytestTitleHeight = 56;
        private const int PlaytestBodyHeight = 64;
        private const int PlaytestCreditsGift = 100000;
        private const int PlaytestCrystalsGift = 500;
        private const int NightHours = 8;

        private const float ResetPopupWidth = 900f;
        private const int ResetIconRowHeight = 120;
        private const int ResetIconSize = 110;
        private const int ResetTitleHeight = 70;
        private const int ResetWarningHeight = 290;

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Shows playtest tools: jump to a planet, add credits or Crystals, skip time, show a minigame, replay the intro. " +
                 "Only ever shown in the editor and development builds.")]
        [FormerlySerializedAs("showPlaytestTools")]
        [SerializeField] private bool shouldShowPlaytestTools = true;

        private UIShell shell;
        private RectTransform popup;

        public bool IsConfirmingReset { get; private set; }

        private void Start()
        {
            if (canvas == null || economy == null)
            {
                enabled = false;
                return;
            }

            shell = UIShell.GetOrCreate(canvas);
            RectTransform section = shell.AddSection(UITab.Settings, 0, "Settings");
            ResearchPanel.BuildHeader(section, "Settings", Icon.Gear);

            RectTransform audio = UIKit.Child(section, "Audio", AudioCardHeight);
            UIKit.Card(audio, Theme.Card, CardRadius);
            RectTransform rows = UIKit.Fill(audio, "Rows", AudioRowsMargin);
            UIKit.Column(rows, AudioRowSpacing, null, fitHeight: false);
            new VolumeRow(rows, AudioChannel.Music);
            new VolumeRow(rows, AudioChannel.Sound);

            RectTransform about = UIKit.Child(section, "About", AboutCardHeight);
            UIKit.Card(about, Theme.Card, CardRadius);
            UIKit.IconImage(UIKit.Pinned(about, "Icon", new Vector2(0, MiddleAnchor), new Vector2(AboutIconSize, AboutIconSize), new Vector2(CardPadding, 0)), Icon.Planet);
            UIKit.Label(UIKit.Anchored(about, "Version", Vector2.zero, Vector2.one, AboutTextLeft, AboutTextInsetY, CardPadding, AboutTextInsetY),
                FormatVersionText(Application.version, ColonySaveData.CurrentVersion), Theme.Body, Theme.SoftText, TextAlignmentOptions.MidlineLeft);

            if (ShouldShowPlaytestTools(shouldShowPlaytestTools, Debug.isDebugBuild) && economy.Drift != null)
            {
                BuildPlaytestTools(section);
            }

            RectTransform danger = UIKit.Child(section, "Danger", DangerCardHeight);
            UIKit.Card(danger, Theme.Card, CardRadius, Theme.WithAlpha(Theme.Rose, CardBorderAlpha));
            UIKit.Label(UIKit.Anchored(danger, "Title", new Vector2(0, 1), new Vector2(1, 1), DangerPadding, -DangerTitleLine, DangerPadding, DangerTitleTop), "Start over", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
            UIKit.Label(UIKit.Anchored(danger, "Body", new Vector2(0, 1), new Vector2(1, 1), DangerPadding, DangerBodyBottom, DangerPadding, DangerTitleLine), "Erase this save and begin again.",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.MidlineLeft, wrap: false);
            RectTransform reset = UIKit.Anchored(danger, "Reset", Vector2.zero, new Vector2(1, 0), DangerPadding, CardPadding, DangerPadding, ResetButtonTop);
            UIKit.Secondary(reset, "Reset progress", ShowResetConfirm, Theme.Body, Theme.Rose);
        }

        // ─── playtest tools ──────────────────────────────────────────────

        // Release builds never show these, whatever the Inspector says.
        public static bool ShouldShowPlaytestTools(bool wanted, bool debugBuild) => wanted && debugBuild;

        // One button per kind of planet: starts a fresh colony on the first
        // planet of that kind in the set order. Then shortcuts for testing
        // without waiting: currency, skipping time, a minigame, the intro.
        private void BuildPlaytestTools(RectTransform section)
        {
            IReadOnlyList<PlanetRules> types = economy.Drift.Settings.PlanetTypes;
            int count = Mathf.Max(1, types.Count);
            int planetRows = Mathf.CeilToInt(count / PlanetsPerRowFloat);
            float height = PlaytestTitleHeight + PlaytestBodyHeight + BothEdges * CardPadding + (planetRows + ToolRows) * (PlaytestRowHeight + PlaytestGap) + PlaytestGap + BothEdges * CardPadding;
            RectTransform card = UIKit.Child(section, "Playtest", height);
            UIKit.Card(card, Theme.Card, CardRadius, Theme.WithAlpha(Theme.Violet, CardBorderAlpha));
            RectTransform column = UIKit.Fill(card, "Column", CardPadding);
            UIKit.Column(column, PlaytestGap, null, fitHeight: false);
            UIKit.Label(UIKit.Child(column, "Title", PlaytestTitleHeight), "Playtest tools", Theme.Heading, Theme.Cream, TextAlignmentOptions.MidlineLeft,
                heading: true, wrap: false);
            UIKit.Label(UIKit.Child(column, "Body", PlaytestBodyHeight), "Planet buttons start a fresh colony there. Only development builds show this card.",
                Theme.Small, Theme.SoftText, TextAlignmentOptions.TopLeft);

            for (int row = 0; row * PlanetsPerRow < count; row++)
            {
                RectTransform line = AddPlaytestRow(column);
                for (int i = row * PlanetsPerRow; i < row * PlanetsPerRow + PlanetsPerRow && i < count; i++)
                {
                    int planetIndex = i;
                    string name = i < types.Count && types[i] != null ? types[i].displayName : $"Planet {i + 1}";
                    UIKit.Secondary(UIKit.Child(line, name), name, () => StartColonyOn(planetIndex), Theme.Body, Theme.Sky);
                }
            }

            RectTransform gifts = AddPlaytestRow(column);
            UIKit.Secondary(UIKit.Child(gifts, "Credits"), "+100K credits", () =>
            {
                economy.AddPlaytestCredits(PlaytestCreditsGift);
                shell.ShowToast("Added 100K credits for testing.", Icon.Credits);
            }, Theme.Body, Theme.Sun);
            UIKit.Secondary(UIKit.Child(gifts, "Crystals"), "+500 Crystals", () =>
            {
                economy.AddPlaytestCrystals(PlaytestCrystalsGift);
                shell.ShowToast("Added 500 Crystals for testing.", Icon.Crystal);
            }, Theme.Body, Theme.Violet);

            RectTransform hours = AddPlaytestRow(column);
            UIKit.Secondary(UIKit.Child(hours, "Hour"), "Skip 1 hour", () => Skip(TimeSpan.FromHours(1)), Theme.Body, Theme.Mint);
            UIKit.Secondary(UIKit.Child(hours, "Night"), "Skip 8 hours", () => Skip(TimeSpan.FromHours(NightHours)), Theme.Body, Theme.Mint);

            RectTransform day = AddPlaytestRow(column);
            UIKit.Secondary(UIKit.Child(day, "Day"), "Skip 1 day", () => Skip(TimeSpan.FromDays(1)), Theme.Body, Theme.Mint);
            UIKit.Secondary(UIKit.Child(day, "Minigame"), "Minigame now", ShowMinigame, Theme.Body, Theme.Sky);

            RectTransform story = AddPlaytestRow(column);
            UIKit.Secondary(UIKit.Child(story, "Intro"), "Replay the intro", () =>
            {
                economy.ShowIntroAgain();
                shell.ShowTab(UITab.Colony);
            }, Theme.Body, Theme.Sky);
        }

        private static RectTransform AddPlaytestRow(RectTransform column)
        {
            RectTransform line = UIKit.Child(column, "Row", PlaytestRowHeight);
            HorizontalLayoutGroup row = UIKit.Row(line, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            return line;
        }

        private void StartColonyOn(int planetIndex)
        {
            economy.SkipToPlanet(planetIndex);
            shell.ShowTab(UITab.Colony);
        }

        private void Skip(TimeSpan time)
        {
            double earned = economy.SkipPlaytestTime(time);
            shell.ShowToast(SkipText(time, earned), Icon.Clock);
        }

        private void ShowMinigame()
        {
            MinigameRunner runner = FindAnyObjectByType<MinigameRunner>();
            if (runner == null)
            {
                shell.ShowToast("This scene has no minigames.", Icon.Play);
                return;
            }

            runner.SkipToOffer();
            shell.ShowTab(UITab.Colony);
        }

        /*
        ┌─ SettingsPanel ─────────────────────────────────
        │  writes the toast text after skipping time
        ├─ example ───────────────────────────────────────
        │      8 h, 72000  →  "Skipped 8 hours: +72.0K credits."
        */
        public static string SkipText(TimeSpan time, double earned)
        {
            string span = time.TotalHours >= HoursPerDay ? $"{time.TotalDays:0.#} day{(time.TotalDays == 1 ? "" : "s")}"
                : $"{time.TotalHours:0.#} hour{(time.TotalHours == 1 ? "" : "s")}";
            return $"Skipped {span}: +{ColonyHUD.FormatNumber(earned)} credits.";
        }

        // ─── text ────────────────────────────────────────────────────────

        public static string FormatVolumeText(AudioChannel channel, float volume) =>
            $"{(channel == AudioChannel.Music ? "Music" : "Sound")}: {(volume <= 0 ? "Off" : $"{Mathf.RoundToInt(volume * PercentPerWhole)}%")}";

        public static string FormatVersionText(string appVersion, int saveVersion) =>
            $"Driftward Colonies {(string.IsNullOrEmpty(appVersion) ? "?" : appVersion)}\nSave format {saveVersion}";

        // ─── showing ─────────────────────────────────────────────────────

        public void Open()
        {
            Close();
            if (shell != null)
            {
                shell.ShowTab(UITab.Settings);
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
        public void ShowResetConfirm()
        {
            Close();
            if (shell == null)
            {
                return;
            }

            IsConfirmingReset = true;
            (RectTransform root, RectTransform card) = shell.OpenPopup("ResetConfirm", ResetPopupWidth, tapOutsideCloses: false);
            popup = root;
            RectTransform icon = UIKit.Child(card, "Icon", ResetIconRowHeight);
            UIKit.IconImage(UIKit.Pinned(icon, "Image", new Vector2(MiddleAnchor, MiddleAnchor), new Vector2(ResetIconSize, ResetIconSize), Vector2.zero), Icon.Flame);
            UIKit.Label(UIKit.Child(card, "Title", ResetTitleHeight), "Start over?", Theme.Title, Theme.Rose, TextAlignmentOptions.Center, heading: true);
            UIKit.Label(UIKit.Child(card, "Warning", ResetWarningHeight), ResetWarning, Theme.Body, Theme.Cream, TextAlignmentOptions.Center);
            RectTransform buttons = UIKit.Child(card, "Buttons", Theme.ButtonHeight);
            HorizontalLayoutGroup row = UIKit.Row(buttons, Theme.Gap);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            UIKit.Primary(UIKit.Child(buttons, "Keep"), "Keep playing", Close, Theme.Body, Theme.Mint);
            UIKit.Secondary(UIKit.Child(buttons, "Erase"), "Erase all", RunReset, Theme.Body, Theme.Rose);
        }

        private void RunReset()
        {
            if (!IsConfirmingReset)
            {
                return;
            }

            economy.StartOver();
            Close();
            shell.ShowTab(UITab.Colony);
            shell.ShowToast("A fresh start. Welcome to your new colony!", Icon.Home);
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
            private const int RowHeight = 132;
            private const int IconSize = 64;
            private const int IconLeft = 6;
            private const float BarTopAnchor = 0.45f;
            private const int TextLeft = 90;
            private const int TextRight = 260;
            private const int BarBottom = 20;
            private const int BarTop = 14;
            private const float BarRadius = 10f;
            private const int StepButtonSize = 112;
            private const int DownButtonInset = 128;
            private const int StepIconMargin = 30;
            private const float PopAmount = 0.1f;
            private const float NearSilent = 0.001f;
            private const float NearFull = 0.999f;

            private readonly AudioChannel channel;
            private readonly TextMeshProUGUI label;
            private readonly ProgressBar bar;
            private readonly Button down;
            private readonly Button up;

            public VolumeRow(RectTransform parent, AudioChannel channel)
            {
                this.channel = channel;
                RectTransform rowRect = UIKit.Child(parent, $"{channel}Volume", RowHeight);
                UIKit.IconImage(UIKit.Pinned(rowRect, "Icon", new Vector2(0, MiddleAnchor), new Vector2(IconSize, IconSize), new Vector2(IconLeft, 0)),
                    channel == AudioChannel.Music ? Icon.Star : Icon.Sparkle);
                label = UIKit.Label(UIKit.Anchored(rowRect, "Label", new Vector2(0, BarTopAnchor), Vector2.one, TextLeft, 0, TextRight, 0), "", Theme.Body, Theme.Cream,
                    TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                bar = UIKit.Bar(UIKit.Anchored(rowRect, "Bar", Vector2.zero, new Vector2(1, BarTopAnchor), TextLeft, BarBottom, TextRight, BarTop), Theme.Mint, null, BarRadius);
                down = UIKit.Secondary(UIKit.Pinned(rowRect, "Down", new Vector2(1, MiddleAnchor), new Vector2(StepButtonSize, StepButtonSize), new Vector2(-DownButtonInset, 0)), null, () => UpdateVolume(-1));
                up = UIKit.Secondary(UIKit.Pinned(rowRect, "Up", new Vector2(1, MiddleAnchor), new Vector2(StepButtonSize, StepButtonSize), new Vector2(0, 0)), null, () => UpdateVolume(1));
                UIKit.IconImage(UIKit.Fill(down.transform, "Icon", StepIconMargin), Icon.Minus, true, Theme.Cream);
                UIKit.IconImage(UIKit.Fill(up.transform, "Icon", StepIconMargin), Icon.Plus, true, Theme.Cream);
                down.GetComponent<ButtonLook>().Refresh();
                up.GetComponent<ButtonLook>().Refresh();
                Refresh();
            }

            private void UpdateVolume(int steps)
            {
                DeviceSettings.Current.AddVolumeSteps(channel, steps);
                Refresh();
                Juice.PlayPop(label.rectTransform, PopAmount);
            }

            private void Refresh()
            {
                float volume = DeviceSettings.Current.GetVolume(channel);
                UIKit.TrySetText(label, FormatVolumeText(channel, volume));
                bar.Value = volume;
                down.interactable = volume > NearSilent;
                up.interactable = volume < NearFull;
            }
        }
    }
}
