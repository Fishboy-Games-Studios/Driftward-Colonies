/*
╔═ DailyRewards.cs ═════════════════════════════════════════════════════════════════════
║  game logic · daily rewards
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      Mission        class
║      DailyRewards   class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  lasts across drifts
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Save;

namespace Driftward.Daily
{
    /*
    ┏━ Mission ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  tracks one of today's missions and its progress
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Definition   MissionDefinition
    ┃      Progress     double   toward Definition.target
    ┃      IsClaimed    bool
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      DailyRewards   drawn each day, saved with the colony
    */
    public sealed class Mission
    {
        public Mission(MissionDefinition definition, double progress = 0, bool claimed = false)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Progress = Math.Max(0, progress);
            IsClaimed = claimed;
        }

        public MissionDefinition Definition { get; }
        public double Progress { get; internal set; }
        public bool IsClaimed { get; internal set; }
        public bool IsComplete => Progress >= Definition.target - 1e-9;
        public bool CanClaim => IsComplete && !IsClaimed;
        public double Fraction => Math.Min(1, Progress / Math.Max(1e-9, Definition.target));
    }

    /*
    ┏━ DailyRewards ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  runs the login gift and missions by local day, guarding the clock
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      settings            DailySettings
    ┃      missions            List<Mission>   today's
    ┃      LatestSeenUtc       DateTime        never trusted to go back past this
    ┃      HasClockMovedBack   bool            beyond the slack, day held
    ┃      Today               int             days since 0001-01-01 local, -1 before Observe
    ┃      GiftClaimedDay      int             -1 if never
    ┃      Streak              int             days in a row, counting the last claim
    ┃      MissionDay          int             day the missions were drawn
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      UpdateClock(DateTime, TimeSpan)          →  void
    ┃      ClaimGift()                              →  int
    ┃      AddMissionProgress(MissionKind, double)  →  void
    ┃      ClaimMission(int)                        →  int
    ┃      WriteTo(ColonySaveData)                  →  void
    ┃      ReadFrom(ColonySaveData)                 →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy   lasts across drifts
    */
    public sealed class DailyRewards
    {
        private readonly DailySettings settings;
        private readonly List<Mission> missions = new List<Mission>();

        public DailyRewards(DailySettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public DailySettings Settings => settings;

        public DateTime LatestSeenUtc { get; private set; } = DateTime.MinValue;

        public bool HasClockMovedBack { get; private set; }

        public int Today { get; private set; } = -1;

        public int GiftClaimedDay { get; private set; } = -1;

        public int Streak { get; private set; }

        public int MissionDay { get; private set; } = -1;

        public IReadOnlyList<Mission> Missions => missions;

        public bool IsGiftReady => Today >= 0 && Today > GiftClaimedDay;

        /*
        ┌─ DailyRewards ──────────────────────────────────
        │  the streak day the next gift counts as
        ├─ example ───────────────────────────────────────
        │      claimed yesterday on day 3  →  4; missed a day  →  1
        */
        public int NextStreakDay => GiftClaimedDay >= 0 && Today == GiftClaimedDay + 1 ? Streak + 1 : 1;

        public int NextGift => settings.GetGift(NextStreakDay);

        public bool HasAnythingToClaim => IsGiftReady || missions.Any(m => m.CanClaim);

        /*
        ┌─ DailyRewards ──────────────────────────────────
        │  moves the day forward; a new day draws new missions
        ├─ in ────────────────────────────────────────────
        │      nowUtc        DateTime
        │      localOffset   TimeSpan   time zone's offset from UTC now
        ├─ example ───────────────────────────────────────
        │      clock set back 2 h  →  ClockMovedBack, day held
        */
        public void UpdateClock(DateTime nowUtc, TimeSpan localOffset)
        {
            HasClockMovedBack = LatestSeenUtc != DateTime.MinValue && nowUtc < LatestSeenUtc - settings.ClockSlack;
            DateTime trusted = nowUtc > LatestSeenUtc ? nowUtc : LatestSeenUtc;
            LatestSeenUtc = trusted;
            Today = Math.Max(Today, GetDayNumber(trusted, localOffset));
            if (Today != MissionDay)
            {
                DrawMissions(Today);
            }
        }

        public static int GetDayNumber(DateTime utc, TimeSpan localOffset) => (int)((utc + localOffset).Ticks / TimeSpan.TicksPerDay);

        /*
        ┌─ DailyRewards ──────────────────────────────────
        │  claims today's gift and moves the streak on
        ├─ out ───────────────────────────────────────────
        │      int   Crystals to pay, 0 if none
        ├─ example ───────────────────────────────────────
        │      streak day 7  →  15
        */
        public int ClaimGift()
        {
            if (!IsGiftReady)
            {
                return 0;
            }

            Streak = NextStreakDay;
            GiftClaimedDay = Today;
            return settings.GetGift(Streak);
        }

        public void AddMissionProgress(MissionKind kind, double amount = 1)
        {
            if (amount <= 0)
            {
                return;
            }

            foreach (Mission mission in missions.Where(m => m.Definition.kind == kind && !m.IsClaimed))
            {
                mission.Progress = Math.Min(mission.Definition.target, mission.Progress + amount);
            }
        }

        /*
        ┌─ DailyRewards ──────────────────────────────────
        │  claims a finished mission
        ├─ out ───────────────────────────────────────────
        │      int   Crystals to pay, 0 if not claimable
        ├─ example ───────────────────────────────────────
        │      "Buy 10 buildings" done, 5 Crystals  →  5
        */
        public int ClaimMission(int index)
        {
            if (index < 0 || index >= missions.Count || !missions[index].CanClaim)
            {
                return 0;
            }

            missions[index].IsClaimed = true;
            return missions[index].Definition.crystals;
        }

        /*
        ┌─ DailyRewards ──────────────────────────────────
        │  draws a day's missions, one per kind where possible
        ├─ example ───────────────────────────────────────
        │      same day number twice  →  same missions
        */
        private void DrawMissions(int day)
        {
            missions.Clear();
            MissionDay = day;
            Random random = new Random(day * 7919 + 17);
            List<MissionDefinition> pool = settings.MissionPool.Where(m => m != null).OrderBy(_ => random.Next()).ToList();
            HashSet<MissionKind> kinds = new HashSet<MissionKind>();
            foreach (MissionDefinition definition in pool)
            {
                if (missions.Count >= settings.MissionsPerDay)
                {
                    break;
                }

                if (kinds.Add(definition.kind))
                {
                    missions.Add(new Mission(definition));
                }
            }

            // A small pool may not have enough kinds: fill up with anything left.
            foreach (MissionDefinition definition in pool.Where(m => missions.All(x => x.Definition != m)))
            {
                if (missions.Count >= settings.MissionsPerDay)
                {
                    break;
                }

                missions.Add(new Mission(definition));
            }
        }

        // ─── saving ──────────────────────────────────────────────────────

        public void WriteTo(ColonySaveData data)
        {
            data.dailyLatestSeenUtcTicks = LatestSeenUtc.Ticks;
            data.dailyToday = Today;
            data.giftClaimedDay = GiftClaimedDay;
            data.giftStreak = Streak;
            data.missionDay = MissionDay;
            data.missions = missions.Select(m => new MissionSave { id = m.Definition.id, progress = m.Progress, isClaimed = m.IsClaimed }).ToList();
        }

        /*
        ┌─ DailyRewards ──────────────────────────────────
        │  restores the gift, streak, missions and clock guard
        ├─ example ───────────────────────────────────────
        │      version 6 save  →  no gift claimed, no missions
        */
        public void ReadFrom(ColonySaveData data)
        {
            missions.Clear();
            LatestSeenUtc = DateTime.MinValue;
            Today = -1;
            GiftClaimedDay = -1;
            Streak = 0;
            MissionDay = -1;
            if (data == null || data.version < 7)
            {
                return;
            }

            LatestSeenUtc = data.dailyLatestSeenUtcTicks > 0 && data.dailyLatestSeenUtcTicks <= DateTime.MaxValue.Ticks
                ? new DateTime(data.dailyLatestSeenUtcTicks, DateTimeKind.Utc)
                : DateTime.MinValue;
            Today = data.dailyToday;
            GiftClaimedDay = data.giftClaimedDay;
            Streak = Math.Max(0, data.giftStreak);
            MissionDay = data.missionDay;
            foreach (MissionSave savedMission in data.missions ?? new List<MissionSave>())
            {
                MissionDefinition definition = savedMission == null ? null : settings.FindMission(savedMission.id);
                if (definition != null)
                {
                    missions.Add(new Mission(definition, Math.Min(definition.target, savedMission.progress), savedMission.isClaimed));
                }
            }
        }
    }
}
