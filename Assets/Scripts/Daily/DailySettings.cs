/*
╔═ DailySettings.cs ════════════════════════════════════════════════════════════════════
║  data · daily rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  Daily Settings asset
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Driftward.Daily
{
    /*
    ┏━ DailySettings ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tunes daily missions and the seven-day login gift
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ScriptableObject
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      missionsPerDay      int     3, min 1
    ┃      missionPool         List<MissionDefinition>
    ┃      giftByDay           int[]   3, 3, 4, 4, 5, 5, 15
    ┃      clockSlackMinutes   float   10, min 0
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      FindMission(string)  →  MissionDefinition
    ┃      GetGift(int)         →  int
    ┃      Create(…)            →  DailySettings
    ┃      CreateDefault()      →  DailySettings
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Assets > Create > Driftward > Daily Settings   asset file
    */
    [CreateAssetMenu(menuName = "Driftward/Daily Settings", fileName = "DailySettings")]
    public class DailySettings : ScriptableObject
    {
        [Tooltip("Missions offered each day, drawn from the pool below.")]
        [SerializeField, Min(1)] private int missionsPerDay = 3;

        [SerializeField] private List<MissionDefinition> missionPool = new List<MissionDefinition>();

        [Tooltip("Crystals for day 1 to day 7 of a login streak. After day 7 the week starts again.")]
        [SerializeField] private int[] giftByDay = { 3, 3, 4, 4, 5, 5, 15 };

        [Tooltip("Minutes the clock may go backwards (for example a small sync) before it counts as moved back.")]
        [SerializeField, Min(0)] private float clockSlackMinutes = 10;

        public int MissionsPerDay => missionsPerDay;
        public IReadOnlyList<MissionDefinition> MissionPool => missionPool;
        public IReadOnlyList<int> GiftByDay => giftByDay;
        public TimeSpan ClockSlack => TimeSpan.FromMinutes(clockSlackMinutes);

        public MissionDefinition FindMission(string id) => missionPool.Find(m => m != null && m.id == id);

        /*
        ┌─ DailySettings ─────────────────────────────────
        │  Crystals for a streak day; the week repeats after day 7
        ├─ example ───────────────────────────────────────
        │      day 1  →  3; day 7  →  15; day 8  →  3
        */
        public int GetGift(int streakDay)
        {
            if (giftByDay == null || giftByDay.Length == 0)
            {
                return 0;
            }

            int i = (Math.Max(1, streakDay) - 1) % giftByDay.Length;
            return Math.Max(0, giftByDay[i]);
        }

        public static DailySettings Create(int missionsPerDay, IEnumerable<MissionDefinition> pool, int[] gifts, float slackMinutes = 10)
        {
            DailySettings settings = CreateInstance<DailySettings>();
            settings.missionsPerDay = missionsPerDay;
            settings.missionPool = new List<MissionDefinition>(pool ?? Array.Empty<MissionDefinition>());
            settings.giftByDay = gifts ?? new int[0];
            settings.clockSlackMinutes = slackMinutes;
            return settings;
        }

        // check:allow named-numbers default missions per day and gift for each streak day
        public static DailySettings CreateDefault() => Create(3, CreateDefaultMissions(), new[] { 3, 3, 4, 4, 5, 5, 15 });

        // check:allow named-numbers default missions; each number sits in its constructor slot
        public static List<MissionDefinition> CreateDefaultMissions() => new List<MissionDefinition>
        {
            new MissionDefinition("buy_10", "Buy {0} buildings", MissionKind.BuyBuildings, 10, 5),
            new MissionDefinition("buy_25", "Buy {0} buildings", MissionKind.BuyBuildings, 25, 8),
            new MissionDefinition("play_2", "Play {0} minigames", MissionKind.PlayMinigames, 2, 6),
            new MissionDefinition("play_4", "Play {0} minigames", MissionKind.PlayMinigames, 4, 10),
            new MissionDefinition("earn_5k", "Earn {0} credits", MissionKind.EarnCredits, 5000, 5),
            new MissionDefinition("earn_50k", "Earn {0} credits", MissionKind.EarnCredits, 50000, 8),
            new MissionDefinition("study_1", "Study {0} research", MissionKind.StudyResearch, 1, 5),
            new MissionDefinition("study_3", "Study {0} research", MissionKind.StudyResearch, 3, 8),
            new MissionDefinition("boost_1", "Use {0} Crystal boost", MissionKind.BuyBoost, 1, 4),
        };
    }
}
