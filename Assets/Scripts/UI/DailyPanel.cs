/*
╔═ DailyPanel.cs ═══════════════════════════════════════════════════════════════════════
║  ui · daily rewards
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
    ┃      shell          UIShell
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
        private const float CenterAnchor = 0.5f;
        private const float LargeCardRadius = 36f;

        private const int GiftDoneHeight = 104;
        private const float GiftDoneRadius = 52f;
        private const float GiftDoneBorderAlpha = 0.4f;
        private const int GiftDoneIconSize = 64;
        private const int GiftDoneIconLeft = 24;
        private const int GiftDoneTextLeft = 108;
        private const int GiftDoneTextRight = 30;
        private const int GiftDoneTextVerticalMargin = 10;

        private const int MissionsHeaderHeight = 72;
        private const int MissionsHeaderSideInset = 4;
        private const int MissionsCountWidth = 200;
        private const float MissionSpacing = 14f;

        private const int AllDoneHeight = 300;
        private const float AllDoneBorderAlpha = 0.6f;
        private const int AllDoneIconSize = 110;
        private const int AllDoneIconTop = 32;
        private const int AllDoneTitleSideMargin = 30;
        private const int AllDoneTitleTop = 150;
        private const int AllDoneTitleBottom = 210;
        private const int AllDoneTextSideMargin = 40;
        private const int AllDoneTextBottom = 28;
        private const int AllDoneTextTop = 214;

        private const int GiftCardHeight = 430;
        private const float GiftBorderAlpha = 0.8f;
        private const int GiftCardPadding = 28;
        private const int GiftTileSize = 104;
        private const int GiftTileTop = 26;
        private const float GiftTileRadius = 30f;
        private const float GiftTileInset = 16f;
        private const float WiggleSeconds = 1.2f;
        private const int WiggleSwings = 4;
        private const float WiggleDegrees = 6f;
        private const int GiftTextLeft = 156;
        private const int GiftTextRight = 30;
        private const int GiftTitleTop = 28;
        private const int GiftTitleBottom = 84;
        private const int GiftDayTop = 86;
        private const int GiftDayBottom = 130;
        private const float GiftSlideOutSeconds = 0.4f;

        private const int WeekBottom = 156;
        private const int WeekTop = 280;
        private const int WeekSpacing = 10;
        private const float PastDayAlpha = 0.3f;
        private const float FutureDayAlpha = 0.7f;
        private const float DayCellRadius = 26f;
        private const float DayLabelSplit = 0.6f;
        private const int DayLabelSideMargin = 2;
        private const int DayLabelTop = 6;
        private const int CheckSideOverhang = 24;
        private const int CheckBottom = 12;
        private const int CheckSplitGap = 6;
        private const int CrystalIconSize = 30;
        private const int CrystalIconLeft = 18;
        private const int CrystalIconBottom = 14;
        private const int AmountBottom = 8;
        private const int AmountRight = 4;

        private const int ClaimBottom = 26;
        private const int ClaimTop = 130;
        private const int ClaimIconSize = 60;

        [SerializeField] private ColonyEconomy economy;

        [Tooltip("The canvas the game's UI is built on.")]
        [SerializeField] private RectTransform canvas;

        private UIShell shell;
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

            shell = UIShell.GetOrCreate(canvas);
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

            giftDone = UIKit.Child(section, "GiftClaimed", GiftDoneHeight);
            UIKit.Card(giftDone, Theme.Card, GiftDoneRadius, Theme.WithAlpha(Theme.Mint, GiftDoneBorderAlpha));
            UIKit.IconImage(UIKit.Pinned(giftDone, "Icon", new Vector2(0, CenterAnchor), new Vector2(GiftDoneIconSize, GiftDoneIconSize), new Vector2(GiftDoneIconLeft, 0)), Icon.Check);
            giftDoneText = UIKit.Label(UIKit.Anchored(giftDone, "Text", Vector2.zero, Vector2.one, GiftDoneTextLeft, GiftDoneTextVerticalMargin, GiftDoneTextRight, GiftDoneTextVerticalMargin), "", Theme.Body,
                Theme.SoftText, TextAlignmentOptions.MidlineLeft);
            giftDone.gameObject.SetActive(!daily.IsGiftReady);

            missionsHeader = UIKit.Child(section, "MissionsTitle", MissionsHeaderHeight);
            UIKit.Label(UIKit.Anchored(missionsHeader, "Title", Vector2.zero, Vector2.one, MissionsHeaderSideInset, 0, MissionsCountWidth, 0), "Today's missions", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.BottomLeft, heading: true, wrap: false);
            missionsCount = UIKit.Label(UIKit.Anchored(missionsHeader, "Count", new Vector2(1, 0), new Vector2(1, 1), -MissionsCountWidth, 0, MissionsHeaderSideInset, 0), "",
                Theme.Small, Theme.FaintText, TextAlignmentOptions.BottomRight, heading: true, wrap: false);

            missionList = UIKit.Child(section, "Missions");
            UIKit.Column(missionList, MissionSpacing, null, fitHeight: false);
            for (int i = 0; i < daily.Missions.Count; i++)
            {
                if (!daily.Missions[i].IsClaimed)
                {
                    missionCards[i] = new MissionCard(missionList, daily.Missions[i], i, this);
                }
            }

            allDone = UIKit.Child(section, "AllDone", AllDoneHeight);
            UIKit.Card(allDone, Theme.CardRaised, LargeCardRadius, Theme.WithAlpha(Theme.Sun, AllDoneBorderAlpha));
            UIKit.IconImage(UIKit.Pinned(allDone, "Icon", new Vector2(CenterAnchor, 1), new Vector2(AllDoneIconSize, AllDoneIconSize), new Vector2(0, -AllDoneIconTop)), Icon.Sparkle);
            UIKit.Label(UIKit.Anchored(allDone, "Title", new Vector2(0, 1), new Vector2(1, 1), AllDoneTitleSideMargin, -AllDoneTitleBottom, AllDoneTitleSideMargin, AllDoneTitleTop), "All done for today!",
                Theme.Heading, Theme.Sun, TextAlignmentOptions.Center, heading: true);
            allDoneText = UIKit.Label(UIKit.Anchored(allDone, "Text", Vector2.zero, new Vector2(1, 1), AllDoneTextSideMargin, AllDoneTextBottom, AllDoneTextSideMargin, AllDoneTextTop), "", Theme.Body,
                Theme.SoftText, TextAlignmentOptions.Center);
            allDone.gameObject.SetActive(missionCards.Count == 0);
        }

        private void BuildGift(DailyRewards daily)
        {
            giftCard = UIKit.Child(section, "Gift", GiftCardHeight);
            UIKit.Card(giftCard, Theme.CardRaised, LargeCardRadius, Theme.WithAlpha(Theme.Coral, GiftBorderAlpha));
            RectTransform tile = UIKit.Pinned(giftCard, "Tile", new Vector2(0, 1), new Vector2(GiftTileSize, GiftTileSize), new Vector2(GiftCardPadding, -GiftTileTop));
            UIKit.IconTile(tile, Icon.Gift, Theme.Coral, GiftTileRadius, GiftTileInset);
            Tween.Run(tile, "wiggle", WiggleSeconds, k => tile.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * WiggleSwings) * WiggleDegrees * (1 - k)), Ease.ApplyLinear);
            UIKit.Label(UIKit.Anchored(giftCard, "Title", new Vector2(0, 1), new Vector2(1, 1), GiftTextLeft, -GiftTitleBottom, GiftTextRight, GiftTitleTop), "Login gift", Theme.Heading,
                Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true);
            UIKit.Label(UIKit.Anchored(giftCard, "Day", new Vector2(0, 1), new Vector2(1, 1), GiftTextLeft, -GiftDayBottom, GiftTextRight, GiftDayTop),
                $"Day {daily.NextStreakDay} of {daily.Settings.GiftByDay.Count}: come back each day for bigger gifts", Theme.Small, Theme.SoftText,
                TextAlignmentOptions.MidlineLeft);

            // The week: one bubble per day with its Crystals.
            RectTransform week = UIKit.Anchored(giftCard, "Week", new Vector2(0, 0), new Vector2(1, 0), GiftCardPadding, WeekBottom, GiftCardPadding, -WeekTop);
            HorizontalLayoutGroup row = UIKit.Row(week, WeekSpacing, null, TextAnchor.MiddleCenter);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            int today = daily.NextStreakDay;
            for (int day = 1; day <= daily.Settings.GiftByDay.Count; day++)
            {
                RectTransform cell = UIKit.Child(week, $"Day{day}");
                bool past = day < today, now = day == today;
                UIKit.Rounded(cell, now ? Theme.Coral : past ? Theme.WithAlpha(Theme.Mint, PastDayAlpha) : Theme.WithAlpha(Theme.NightDeep, FutureDayAlpha), DayCellRadius);
                UIKit.Label(UIKit.Anchored(cell, "Day", new Vector2(0, DayLabelSplit), Vector2.one, DayLabelSideMargin, 0, DayLabelSideMargin, DayLabelTop), $"Day {day}", Theme.Small,
                    now ? Theme.NightDeep : Theme.SoftText, TextAlignmentOptions.Center, heading: true, wrap: false);
                if (past)
                {
                    UIKit.IconImage(UIKit.Anchored(cell, "Icon", new Vector2(CenterAnchor, 0), new Vector2(CenterAnchor, DayLabelSplit), -CheckSideOverhang, CheckBottom, -CheckSideOverhang, CheckSplitGap), Icon.Check);
                }
                else
                {
                    UIKit.IconImage(UIKit.Pinned(cell, "Icon", new Vector2(CenterAnchor, 0), new Vector2(CrystalIconSize, CrystalIconSize), new Vector2(-CrystalIconLeft, CrystalIconBottom)), Icon.Crystal);
                    UIKit.Label(UIKit.Anchored(cell, "Amount", new Vector2(CenterAnchor, 0), new Vector2(1, DayLabelSplit), 0, AmountBottom, AmountRight, 0), daily.Settings.GetGift(day).ToString(),
                        Theme.Small, now ? Theme.NightDeep : Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);
                }
            }

            RectTransform claim = UIKit.Anchored(giftCard, "Claim", new Vector2(0, 0), new Vector2(1, 0), GiftCardPadding, ClaimBottom, GiftCardPadding, -ClaimTop);
            UIKit.Primary(claim, $"Claim {daily.NextGift} Crystals", () => ClaimGift(claim));
            UIKit.IconImage(UIKit.Pinned(claim, "Icon", new Vector2(0, CenterAnchor), new Vector2(ClaimIconSize, ClaimIconSize), new Vector2(GiftCardPadding, 0)), Icon.Crystal);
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
            Juice.PlaySlideOut(card, GiftSlideOutSeconds, () =>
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
            UIKit.TrySetText(giftDoneText, $"Gift collected. Day {nextDay} gift in {tomorrow}");
            UIKit.TrySetText(allDoneText, $"New missions in {tomorrow}. Your colony keeps growing meanwhile.");
            int left = missionCards.Count;
            UIKit.TrySetText(missionsCount, left > 0 ? $"{left} to go" : "");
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
            private const int CardHeight = 168;
            private const float CardRadius = 32f;
            private const int TileSize = 104;
            private const int TileLeft = 22;
            private const float TileRadius = 26f;
            private const float TileInset = 18f;

            private const float TextBottomAnchor = 0.42f;
            private const int TextLeft = 146;
            private const int TextRight = 250;
            private const int TextTop = 16;
            private const int BarBottom = 30;
            private const int BarTop = 48;
            private const float BarRadius = 9f;
            private const int ProgressBottom = 50;
            private const int ProgressTop = 88;

            private const int RewardWidth = 200;
            private const int RewardHeight = 84;
            private const int RewardRight = 24;
            private const float RewardAlpha = 0.16f;
            private const float RewardRadius = 42f;
            private const int RewardIconSize = 48;
            private const int RewardIconLeft = 20;
            private const int RewardTextLeft = 78;
            private const int RewardTextRight = 16;
            private const int RewardTextVerticalMargin = 6;

            private const int ClaimWidth = 214;
            private const int ClaimHeight = 112;
            private const int ClaimRight = 22;

            private const float SlideOutSeconds = 0.32f;
            private const float CollapseSeconds = 0.22f;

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
                cardRect = UIKit.Child(parent, $"Mission{index}", CardHeight);
                RectTransform body = UIKit.Fill(cardRect, "Body");
                UIKit.Card(body, Theme.Card, CardRadius);
                border = body.Find("Border").GetComponent<Image>();
                UIKit.IconTile(UIKit.Pinned(body, "Tile", new Vector2(0, CenterAnchor), new Vector2(TileSize, TileSize), new Vector2(TileLeft, 0)),
                    GetMissionIcon(mission.Definition.kind), Theme.Sky, TileRadius, TileInset);
                UIKit.Label(UIKit.Anchored(body, "Text", new Vector2(0, TextBottomAnchor), Vector2.one, TextLeft, 0, TextRight, TextTop), mission.Definition.Describe(),
                    Theme.Body, Theme.Cream, TextAlignmentOptions.MidlineLeft, heading: true);
                bar = UIKit.Bar(UIKit.Anchored(body, "Bar", new Vector2(0, 0), new Vector2(1, 0), TextLeft, BarBottom, TextRight, -BarTop), Theme.Sky, null, BarRadius);
                progress = UIKit.Label(UIKit.Anchored(body, "Progress", new Vector2(0, 0), new Vector2(1, 0), TextLeft, ProgressBottom, TextRight, -ProgressTop), "",
                    Theme.Small, Theme.FaintText, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);

                reward = UIKit.Pinned(body, "Reward", new Vector2(1, CenterAnchor), new Vector2(RewardWidth, RewardHeight), new Vector2(-RewardRight, 0));
                UIKit.Rounded(reward, Theme.WithAlpha(Theme.Sky, RewardAlpha), RewardRadius);
                UIKit.IconImage(UIKit.Pinned(reward, "Icon", new Vector2(0, CenterAnchor), new Vector2(RewardIconSize, RewardIconSize), new Vector2(RewardIconLeft, 0)), Icon.Crystal);
                UIKit.Label(UIKit.Anchored(reward, "Text", Vector2.zero, Vector2.one, RewardTextLeft, RewardTextVerticalMargin, RewardTextRight, RewardTextVerticalMargin), $"+{mission.Definition.crystals}",
                    Theme.Heading, Theme.Sky, TextAlignmentOptions.MidlineLeft, heading: true, wrap: false);

                claim = UIKit.Pinned(body, "Claim", new Vector2(1, CenterAnchor), new Vector2(ClaimWidth, ClaimHeight), new Vector2(-ClaimRight, 0));
                RectTransform claimRect = claim;
                UIKit.Primary(claim, $"Claim +{mission.Definition.crystals}", () => panel.ClaimMission(index, claimRect), Theme.Body);
                Refresh();
            }

            public void Refresh()
            {
                bar.Value = (float)mission.Fraction;
                UIKit.TrySetText(progress, $"{ColonyHUD.FormatNumber(System.Math.Floor(mission.Progress))} / {ColonyHUD.FormatNumber(mission.Definition.target)}");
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
                Juice.PlaySlideOut(cardRect, SlideOutSeconds, () =>
                {
                    Tween.Run(cardRect, "collapse", CollapseSeconds, k =>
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
