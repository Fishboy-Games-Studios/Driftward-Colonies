/*
╔═ DailyPanel.cs ═══════════════════════════════════════════════════════════════════════
║  ui · daily rewards
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      DailyPanel    MonoBehaviour
║      MissionCard   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      FullGame and MoneyLoopTest scenes  →  Daily tab
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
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
    ┃  builds the Daily tab: login gift, streak and missions
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MonoBehaviour
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      economy        ColonyEconomy
    ┃      canvas         RectTransform                  the shell is built on it
    ┃      shell          UiShell
    ┃      missionCards   Dictionary<int, MissionCard>   by mission index
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      GetTimeUntilNewDay()          →  TimeSpan, to local midnight
    ┃      FormatButtonText(…)           →  string
    ┃      FormatGiftText(…)             →  string
    ┃      FormatWeekText(DailyRewards)  →  string
    ┃      FormatMissionText(…)          →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      one scene object   lives for the scene
    */
    public sealed class DailyPanel : MonoBehaviour
    {
        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private UiShell shell;
        private RectTransform section;
        private RectTransform giftCard;
        private RectTransform giftDone;
        private TextMeshProUGUI giftDoneText;
        private RectTransform missionsHeader;
        private TextMeshProUGUI missionsCount;
        private RectTransform missionList;
        private RectTransform allDone;
        private TextMeshProUGUI allDoneText;
        private readonly Dictionary<int, MissionCard> missionCards = new Dictionary<int, MissionCard>();
        private int builtDay = int.MinValue;
        private DailyRewards builtFor;

        private void Start()
        {
            if (canvas == null || economy == null || economy.Daily == null)
            {
                enabled = false;
                return;
            }

            shell = UiShell.GetOrCreate(canvas);
            section = shell.AddSection(UITab.Daily, 0, "Daily");
            ResearchPanel.BuildHeader(section, "Daily", Icon.Gift);
            BuildCards();
        }

        // Builds the gift and mission cards for the current day.
        private void BuildCards()
        {
            DailyRewards daily = economy.Daily;
            builtDay = daily.Today;
            builtFor = daily;
            for (int i = section.childCount - 1; i >= 1; i--)
            {
                Destroy(section.GetChild(i).gameObject);
            }

            missionCards.Clear();
            if (daily.IsGiftReady)
            {
                BuildGift(daily);
            }

            giftDone = UiKit.Child(section, "GiftClaimed", 104);
            UiKit.Card(giftDone, Theme.Card, 52f, Theme.WithAlpha(Theme.Mint, 0.4f));
            UiKit.IconImage(UiKit.Pinned(giftDone, "Icon", new Vector2(0, 0.5f), new Vector2(64, 64), new Vector2(24, 0)), Icon.Check);
            giftDoneText = UiKit.Label(UiKit.Anchored(giftDone, "Text", Vector2.zero, Vector2.one, 108, 10, 30, 10), "", Theme.Body,
                Theme.SoftText, TextAlignmentOptions.MidlineLeft);
            giftDone.gameObject.SetActive(!daily.IsGiftReady);

            missionsHeader = UiKit.Child(section, "MissionsTitle", 72);
            UiKit.Label(UiKit.Anchored(missionsHeader, "Title", Vector2.zero, Vector2.one, 4, 0, 200, 0), "Today's missions", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            missionsCount = UiKit.Label(UiKit.Anchored(missionsHeader, "Count", new Vector2(1, 0), new Vector2(1, 1), -200, 0, 4, 0), "",
                Theme.Small, Theme.FaintText, TextAlignmentOptions.BottomRight, heading: true, wrap: false);

            missionList = UiKit.Child(section, "Missions");
            UiKit.Column(missionList, 14f, null, fitHeight: false);
            for (int i = 0; i < daily.Missions.Count; i++)
            {
                if (!daily.Missions[i].IsClaimed)
                {
                    missionCards[i] = new MissionCard(missionList, daily.Missions[i], i, this);
                }
            }

            allDone = UiKit.Child(section, "AllDone", 300);
            UiKit.Card(allDone, Theme.CardRaised, 36f, Theme.WithAlpha(Theme.Sun, 0.6f));
            UiKit.IconImage(UiKit.Pinned(allDone, "Icon", new Vector2(0.5f, 1), new Vector2(110, 110), new Vector2(0, -32)), Icon.Sparkle);
            UiKit.Label(UiKit.Anchored(allDone, "Title", new Vector2(0, 1), new Vector2(1, 1), 30, -210, 30, 150), "All done for today!",
                Theme.Heading, Theme.Sun, TextAlignmentOptions.Center, heading: true);
            allDoneText = UiKit.Label(UiKit.Anchored(allDone, "Text", Vector2.zero, new Vector2(1, 1), 40, 28, 40, 214), "", Theme.Body,
                Theme.SoftText, TextAlignmentOptions.Center);
            allDone.gameObject.SetActive(missionCards.Count == 0);
        }

        private void BuildGift(DailyRewards daily)
        {
            giftCard = UiKit.Child(section, "Gift", 430);
            UiKit.Card(giftCard, Theme.CardRaised, 36f, Theme.WithAlpha(Theme.Coral, 0.8f));
            RectTransform tile = UiKit.Pinned(giftCard, "Tile", new Vector2(0, 1), new Vector2(104, 104), new Vector2(28, -26));
            UiKit.IconTile(tile, Icon.Gift, Theme.Coral, 30f, 16f);
            Tween.Run(tile, "wiggle", 1.2f, k => tile.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 4) * 6f * (1 - k)), Ease.ApplyLinear);
            UiKit.Label(UiKit.Anchored(giftCard, "Title", new Vector2(0, 1), new Vector2(1, 1), 156, -84, 30, 28), "Login gift", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true);
            UiKit.Label(UiKit.Anchored(giftCard, "Day", new Vector2(0, 1), new Vector2(1, 1), 156, -130, 30, 86),
                $"Day {daily.NextStreakDay} of {daily.Settings.GiftByDay.Count}: come back each day for bigger gifts", Theme.Small, Theme.SoftText,
                TextAlignmentOptions.MidlineLeft);

            // The week: one bubble per day with its Crystals.
            RectTransform week = UiKit.Anchored(giftCard, "Week", new Vector2(0, 0), new Vector2(1, 0), 28, 156, 28, -280);
            HorizontalLayoutGroup row = UiKit.Row(week, 10, null, TextAnchor.MiddleCenter);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            int today = daily.NextStreakDay;
            for (int day = 1; day <= daily.Settings.GiftByDay.Count; day++)
            {
                RectTransform cell = UiKit.Child(week, $"Day{day}");
                bool past = day < today, now = day == today;
                UiKit.Rounded(cell, now ? Theme.Coral : past ? Theme.WithAlpha(Theme.Mint, 0.3f) : Theme.WithAlpha(Theme.NightDeep, 0.7f), 26f);
                UiKit.Label(UiKit.Anchored(cell, "Day", new Vector2(0, 0.6f), Vector2.one, 2, 0, 2, 6), $"Day {day}", Theme.Small,
                    now ? Theme.NightDeep : Theme.SoftText, TextAlignmentOptions.Center, heading: true, wrap: false);
                if (past)
                {
                    UiKit.IconImage(UiKit.Anchored(cell, "Icon", new Vector2(0.5f, 0), new Vector2(0.5f, 0.6f), -24, 12, -24, 6), Icon.Check);
                }
                else
                {
                    UiKit.IconImage(UiKit.Pinned(cell, "Icon", new Vector2(0.5f, 0), new Vector2(30, 30), new Vector2(-18, 14)), Icon.Crystal);
                    UiKit.Label(UiKit.Anchored(cell, "Amount", new Vector2(0.5f, 0), new Vector2(1, 0.6f), 0, 8, 4, 0), daily.Settings.GetGift(day).ToString(),
                        Theme.Small, now ? Theme.NightDeep : Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                }
            }

            RectTransform claim = UiKit.Anchored(giftCard, "Claim", new Vector2(0, 0), new Vector2(1, 0), 28, 26, 28, -130);
            UiKit.Primary(claim, $"Claim {daily.NextGift} Crystals", () => ClaimGift(claim));
            UiKit.IconImage(UiKit.Pinned(claim, "Icon", new Vector2(0, 0.5f), new Vector2(60, 60), new Vector2(28, 0)), Icon.Crystal);
        }

        private void ClaimGift(RectTransform from)
        {
            int crystals = economy.ClaimDailyGift();
            if (crystals <= 0)
            {
                return;
            }

            shell.ShowFloatingText(from.position, $"+{crystals} Crystals", Theme.Sky, Theme.Title);
            RectTransform card = giftCard;
            giftCard = null;
            Juice.PlaySlideOut(card, 0.4f, () =>
            {
                if (card != null)
                {
                    Destroy(card.gameObject);
                }

                if (giftDone != null)
                {
                    giftDone.gameObject.SetActive(true);
                    Juice.PlayPopIn(giftDone);
                }
            });
        }

        private void ClaimMission(int index, RectTransform from)
        {
            int crystals = economy.ClaimMission(index);
            if (crystals <= 0)
            {
                return;
            }

            shell.ShowFloatingText(from.position, $"+{crystals} Crystals", Theme.Sky, Theme.Title);
            if (missionCards.TryGetValue(index, out MissionCard card))
            {
                missionCards.Remove(index);
                card.Remove(() =>
                {
                    if (missionCards.Count == 0 && allDone != null)
                    {
                        allDone.gameObject.SetActive(true);
                        Juice.PlayPopIn(allDone);
                        shell.ShowCelebration("Missions complete!", "Every mission done for today. New ones tomorrow.", Icon.Sparkle);
                    }
                });
            }
        }

        private void Update()
        {
            DailyRewards daily = economy.Daily;
            if (daily == null || shell == null)
            {
                return;
            }

            if (daily != builtFor || daily.Today != builtDay)
            {
                BuildCards();
            }

            int ready = (daily.IsGiftReady ? 1 : 0) + daily.Missions.Count(m => m.CanClaim);
            shell.SetBadge(UITab.Daily, ready > 0 ? ready.ToString() : null);

            string tomorrow = ColonyHUD.FormatDuration(GetTimeUntilNewDay());
            int nextDay = daily.Settings.GiftByDay.Count > 0 ? (daily.Streak % daily.Settings.GiftByDay.Count) + 1 : 1;
            UiKit.TrySetText(giftDoneText, $"Gift collected. Day {nextDay} gift in {tomorrow}");
            UiKit.TrySetText(allDoneText, $"New missions in {tomorrow}. Your colony keeps growing meanwhile.");
            int left = missionCards.Count;
            UiKit.TrySetText(missionsCount, left > 0 ? $"{left} to go" : "");
            foreach (MissionCard card in missionCards.Values)
            {
                card.Refresh();
            }
        }

        public static System.TimeSpan GetTimeUntilNewDay()
        {
            System.DateTime now = System.DateTime.Now;
            return now.Date.AddDays(1) - now;
        }

        private static Icon GetMissionIcon(MissionKind kind)
        {
            switch (kind)
            {
                case MissionKind.BuyBuildings: return Icon.House;
                case MissionKind.PlayMinigames: return Icon.Star;
                case MissionKind.EarnCredits: return Icon.Credits;
                case MissionKind.StudyResearch: return Icon.Flask;
                case MissionKind.StartProject: return Icon.Planet;
                default: return Icon.Sunlight;
            }
        }

        // One mission: icon, what to do, a bar and the reward or a Claim button.
        /*
        ┏━ MissionCard ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  shows one mission's progress and Claim button
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Refresh()       →  void
        ┃      Remove(Action)  →  void, slides out then calls back
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      DailyPanel   one per mission today
        */
        private sealed class MissionCard
        {
            private readonly Mission mission;
            private readonly RectTransform cardRect;
            private readonly Image border;
            private readonly ProgressBar bar;
            private readonly TextMeshProUGUI progress;
            private readonly RectTransform claim;
            private readonly RectTransform reward;
            private bool isReadyShown;

            public MissionCard(RectTransform parent, Mission mission, int index, DailyPanel panel)
            {
                this.mission = mission;
                cardRect = UiKit.Child(parent, $"Mission{index}", 168);
                RectTransform body = UiKit.Fill(cardRect, "Body");
                UiKit.Card(body, Theme.Card, 32f);
                border = body.Find("Border").GetComponent<Image>();
                UiKit.IconTile(UiKit.Pinned(body, "Tile", new Vector2(0, 0.5f), new Vector2(104, 104), new Vector2(22, 0)),
                    GetMissionIcon(mission.Definition.kind), Theme.Sky, 26f, 18f);
                UiKit.Label(UiKit.Anchored(body, "Text", new Vector2(0, 0.42f), Vector2.one, 146, 0, 250, 16), mission.Definition.Describe(),
                    Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true);
                bar = UiKit.Bar(UiKit.Anchored(body, "Bar", new Vector2(0, 0), new Vector2(1, 0), 146, 30, 250, -48), Theme.Sky, null, 9f);
                progress = UiKit.Label(UiKit.Anchored(body, "Progress", new Vector2(0, 0), new Vector2(1, 0), 146, 50, 250, -88), "",
                    Theme.Small, Theme.FaintText, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);

                reward = UiKit.Pinned(body, "Reward", new Vector2(1, 0.5f), new Vector2(200, 84), new Vector2(-24, 0));
                UiKit.Rounded(reward, Theme.WithAlpha(Theme.Sky, 0.16f), 42f);
                UiKit.IconImage(UiKit.Pinned(reward, "Icon", new Vector2(0, 0.5f), new Vector2(48, 48), new Vector2(20, 0)), Icon.Crystal);
                UiKit.Label(UiKit.Anchored(reward, "Text", Vector2.zero, Vector2.one, 78, 6, 16, 6), $"+{mission.Definition.crystals}",
                    Theme.Heading, Theme.Sky, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);

                claim = UiKit.Pinned(body, "Claim", new Vector2(1, 0.5f), new Vector2(214, 112), new Vector2(-22, 0));
                RectTransform claimRect = claim;
                UiKit.Primary(claim, $"Claim +{mission.Definition.crystals}", () => panel.ClaimMission(index, claimRect), Theme.Body);
                Refresh();
            }

            public void Refresh()
            {
                bar.Value = (float)mission.Fraction;
                UiKit.TrySetText(progress, $"{ColonyHUD.FormatNumber(System.Math.Floor(mission.Progress))} / {ColonyHUD.FormatNumber(mission.Definition.target)}");
                bool ready = mission.CanClaim;
                if (ready != isReadyShown || !claim.gameObject.activeSelf && ready)
                {
                    isReadyShown = ready;
                    claim.gameObject.SetActive(ready);
                    reward.gameObject.SetActive(!ready);
                    border.color = ready ? Theme.Coral : Theme.Line;
                    bar.SetColor(ready ? Theme.Mint : Theme.Sky);
                    if (ready)
                    {
                        Juice.PlayPopIn(claim);
                    }
                }
            }

            public void Remove(System.Action done)
            {
                LayoutElement le = cardRect.GetComponent<LayoutElement>();
                float startHeight = le.preferredHeight;
                Juice.PlaySlideOut(cardRect, 0.32f, () =>
                {
                    Tween.Run(cardRect, "collapse", 0.22f, k =>
                    {
                        le.preferredHeight = le.minHeight = Mathf.Lerp(startHeight, 0, k);
                    }, Ease.ApplyOutCubic, () =>
                    {
                        if (cardRect != null)
                        {
                            Object.Destroy(cardRect.gameObject);
                        }

                        done?.Invoke();
                    });
                });
            }
        }

        // ─── text, static so the tests can check it ──────────────────────

        public static string FormatButtonText(DailyRewards daily)
        {
            if (daily.IsGiftReady)
            {
                return "Daily: gift ready!";
            }

            int ready = daily.Missions.Count(m => m.CanClaim);
            if (ready > 0)
            {
                return ready == 1 ? "Daily: 1 reward ready!" : $"Daily: {ready} rewards ready!";
            }

            return $"Daily: {daily.Missions.Count(m => m.IsClaimed)}/{daily.Missions.Count} missions";
        }

        public static string FormatGiftText(DailyRewards daily) => daily.IsGiftReady
            ? $"<b>Login gift</b>\nDay {daily.NextStreakDay} of the week: {daily.NextGift} Crystals"
            : $"<b>Login gift</b>\nCome back tomorrow for day {(daily.Streak % daily.Settings.GiftByDay.Count) + 1}";

        /*
        ┌─ DailyPanel ────────────────────────────────────
        │  lists the week's gifts, highlighting the days reached
        ├─ example ───────────────────────────────────────
        │      day 1 claimed  →  "<color=#7A5FD9><b>D1:3</b></color>  D2:3  D3:4 …"
        */
        public static string FormatWeekText(DailyRewards daily)
        {
            int reached = daily.IsGiftReady ? (daily.NextStreakDay - 1) % daily.Settings.GiftByDay.Count : ((daily.Streak - 1) % daily.Settings.GiftByDay.Count) + 1;
            return string.Join("  ", Enumerable.Range(1, daily.Settings.GiftByDay.Count).Select(day =>
            {
                string text = $"D{day}:{daily.Settings.GetGift(day)}";
                return day <= reached ? $"<color=#7A5FD9><b>{text}</b></color>" : text;
            }));
        }

        public static string FormatMissionText(Mission mission)
        {
            string progress = $"{ColonyHUD.FormatNumber(System.Math.Floor(mission.Progress))}/{ColonyHUD.FormatNumber(mission.Definition.target)}";
            return $"{mission.Definition.Describe()}\n<size=24>{progress}  ({mission.Definition.crystals} Crystals)</size>";
        }
    }
}
