/*
╔═ DailySettings.cs ════════════════════════════════════════════════════════════════════
║  data · daily rewards
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      MissionKind         enum
║      MissionDefinition   class
║      DailySettings       ScriptableObject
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
    ┏━ MissionKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names what a daily mission counts
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BuyBuildings
    ┃      PlayMinigames
    ┃      EarnCredits
    ┃      StudyResearch
    ┃      StartProject
    ┃      BuyBoost
    */
    public enum MissionKind
    {
        BuyBuildings = 0,
        PlayMinigames = 1,
        EarnCredits = 2,
        StudyResearch = 3,
        StartProject = 4,
        BuyBoost = 5,
    }

    /*
    ┏━ MissionDefinition ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  describes one mission that can come up, like "Buy 10 buildings"
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      id         string
    ┃      text       string   "Buy {0} buildings", {0} = target
    ┃      kind       MissionKind
    ┃      target     double   1, min 1
    ┃      crystals   int      5, min 1
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Describe()   →  string
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DailySettings.missionPool   serialized in the asset
    */
    [Serializable]
    public class MissionDefinition
    {
        public string id;

        [Tooltip("Shown to the player. {0} is replaced by the target, for example \"Buy {0} buildings\".")]
        public string text;

        public MissionKind kind;

        [Min(1)] public double target = 1;

        [Min(1)] public int crystals = 5;

        public MissionDefinition() { }

        public MissionDefinition(string id, string text, MissionKind kind, double target, int crystals)
        {
            this.id = id;
            this.text = text;
            this.kind = kind;
            this.target = target;
            this.crystals = crystals;
        }

        public string Describe() => string.Format(text, Driftward.UI.ColonyHUD.FormatNumber(target));
    }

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

        public static DailySettings CreateDefault() => Create(3, CreateDefaultMissions(), new[] { 3, 3, 4, 4, 5, 5, 15 });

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
