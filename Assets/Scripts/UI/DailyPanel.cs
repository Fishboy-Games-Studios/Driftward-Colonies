/*
╔═ DailyPanel.cs ═══════════════════════════════════════════════════════════════════════
║  ui · daily rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MoneyLoopTest scene  →  Daily button
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Linq;
using Driftward.Daily;
using Driftward.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.UI
{
    /*
    ┏━ DailyPanel ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds the Daily button and popup: gift, streak and missions
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy    ColonyEconomy
    ┃      canvas     RectTransform   built here with UiKit
    ┃      position   Vector2         (-250, 250)
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ButtonText(…)            →  string
    ┃      GiftText(…)              →  string
    ┃      WeekText(DailyRewards)   →  string
    ┃      MissionText(…)           →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class DailyPanel : MonoBehaviour
    {
        private static readonly Color Daily = new Color(0.85f, 0.45f, 0.6f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color Grey = new Color(0.6f, 0.6f, 0.6f);

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas to put the button and popup on.")]
        [SerializeField] private RectTransform canvas;

        [Tooltip("Where the Daily button sits on the canvas.")]
        [SerializeField] private Vector2 position = new Vector2(-250, 250);

        private Button button;
        private RectTransform popup;
        private string shownState = "";

        private void Start()
        {
            if (canvas == null || economy == null || economy.Daily == null)
            {
                enabled = false;
                return;
            }

            button = UiKit.Button(UiKit.Box(canvas, "DailyButton", new Vector2(480, 70), position), "Daily", 30, Daily, Open);
        }

        private void Update()
        {
            DailyRewards d = economy.Daily;
            if (d == null)
            {
                return;
            }

            UiKit.SetLabel(button, ButtonText(d));
            if (popup != null && State(d) != shownState)
            {
                Open();
            }
        }

        private void Close()
        {
            if (popup != null)
            {
                Destroy(popup.gameObject);
                popup = null;
            }
        }

        private void Open()
        {
            DailyRewards d = economy.Daily;
            Close();
            shownState = State(d);
            popup = UiKit.Fill(canvas, "DailyPopup");
            UiKit.Panel(popup, Dim);
            RectTransform box = UiKit.Box(popup, "Box", new Vector2(980, 1200), Vector2.zero);
            UiKit.Panel(box, UiKit.Paper);
            UiKit.Text(UiKit.Box(box, "Title", new Vector2(900, 80), new Vector2(0, 540)), "Daily", 52, UiKit.Ink).fontStyle = FontStyles.Bold;

            // The login gift and the week.
            UiKit.Text(UiKit.Box(box, "GiftText", new Vector2(560, 160), new Vector2(-180, 380)), GiftText(d), 30, UiKit.Ink, TextAlignmentOptions.Left);
            Button gift = UiKit.Button(UiKit.Box(box, "Gift", new Vector2(300, 120), new Vector2(300, 380)),
                d.GiftReady ? $"Claim {d.NextGift}" : "Claimed", 32, d.GiftReady ? UiKit.Crystal : Grey, () => { economy.ClaimDailyGift(); Open(); });
            gift.interactable = d.GiftReady;
            UiKit.Text(UiKit.Box(box, "Week", new Vector2(900, 60), new Vector2(0, 260)), WeekText(d), 28, UiKit.Ink);

            UiKit.Text(UiKit.Box(box, "MissionsTitle", new Vector2(900, 60), new Vector2(0, 170)), "Today's missions", 36, UiKit.Ink).fontStyle = FontStyles.Bold;
            for (int i = 0; i < d.Missions.Count; i++)
            {
                int index = i;
                Mission m = d.Missions[i];
                float y = 60 - i * 150;
                UiKit.Text(UiKit.Box(box, $"Mission{i}", new Vector2(580, 130), new Vector2(-170, y)), MissionText(m), 30, UiKit.Ink, TextAlignmentOptions.Left);
                Button claim = UiKit.Button(UiKit.Box(box, $"Claim{i}", new Vector2(300, 110), new Vector2(300, y)),
                    m.Claimed ? "Done" : $"Claim {m.Definition.crystals}", 30, m.CanClaim ? UiKit.Crystal : Grey, () => { economy.ClaimMission(index); Open(); });
                claim.interactable = m.CanClaim;
            }

            UiKit.Button(UiKit.Box(box, "Close", new Vector2(400, 100), new Vector2(0, -520)), "Close", 34, UiKit.Green, Close);
        }

        private static string State(DailyRewards d) =>
            $"{d.Today}|{d.GiftReady}|" + string.Join(",", d.Missions.Select(m => $"{(int)(m.Fraction * 100)}{m.Claimed}"));

        // ─── text, static so the tests can check it ──────────────────────

        public static string ButtonText(DailyRewards d)
        {
            if (d.GiftReady)
            {
                return "Daily: gift ready!";
            }

            int ready = d.Missions.Count(m => m.CanClaim);
            if (ready > 0)
            {
                return ready == 1 ? "Daily: 1 reward ready!" : $"Daily: {ready} rewards ready!";
            }

            return $"Daily: {d.Missions.Count(m => m.Claimed)}/{d.Missions.Count} missions";
        }

        public static string GiftText(DailyRewards d) => d.GiftReady
            ? $"<b>Login gift</b>\nDay {d.NextStreakDay} of the week: {d.NextGift} Crystals"
            : $"<b>Login gift</b>\nCome back tomorrow for day {(d.Streak % d.Settings.GiftByDay.Count) + 1}";

        /*
        ┌─ DailyPanel ────────────────────────────────────
        │  lists the week's gifts, highlighting the days reached
        ├─ example ───────────────────────────────────────
        │      day 1 claimed  →  "<color=#7A5FD9><b>D1:3</b></color>  D2:3  D3:4 …"
        */
        public static string WeekText(DailyRewards d)
        {
            int reached = d.GiftReady ? (d.NextStreakDay - 1) % d.Settings.GiftByDay.Count : ((d.Streak - 1) % d.Settings.GiftByDay.Count) + 1;
            return string.Join("  ", Enumerable.Range(1, d.Settings.GiftByDay.Count).Select(day =>
            {
                string text = $"D{day}:{d.Settings.GiftFor(day)}";
                return day <= reached ? $"<color=#7A5FD9><b>{text}</b></color>" : text;
            }));
        }

        public static string MissionText(Mission m)
        {
            string progress = $"{ColonyHUD.FormatNumber(System.Math.Floor(m.Progress))}/{ColonyHUD.FormatNumber(m.Definition.target)}";
            return $"{m.Definition.Describe()}\n<size=24>{progress}  ({m.Definition.crystals} Crystals)</size>";
        }
    }
}
