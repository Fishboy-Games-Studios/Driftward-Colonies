using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Save;

namespace Driftward.Daily
{
    /// <summary>One of today's missions and how far along it is.</summary>
    public sealed class Mission
    {
        public Mission(MissionDefinition definition, double progress = 0, bool claimed = false)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Progress = Math.Max(0, progress);
            Claimed = claimed;
        }

        public MissionDefinition Definition { get; }
        public double Progress { get; internal set; }
        public bool Claimed { get; internal set; }
        public bool IsComplete => Progress >= Definition.target - 1e-9;
        public bool CanClaim => IsComplete && !Claimed;
        public double Fraction => Math.Min(1, Progress / Math.Max(1e-9, Definition.target));
    }

    /// <summary>
    /// The daily login gift and daily missions. Pure C#: ColonyEconomy keeps
    /// one, tells it the time and what the player did, and pays the Crystals
    /// it hands out. It lasts across drifts.
    ///
    /// Days follow the player's local calendar. The clock guard: the latest
    /// time ever seen is remembered, and while the device clock reads earlier
    /// than that (moved back), the day is held where it was, so going back
    /// and forth can't hand out a gift or new missions twice. Moving the
    /// clock forward does give the next day, but then the real date is
    /// "in the past" and nothing new comes until it catches up.
    /// </summary>
    public sealed class DailyRewards
    {
        private readonly DailySettings settings;
        private readonly List<Mission> missions = new List<Mission>();

        public DailyRewards(DailySettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public DailySettings Settings => settings;

        /// <summary>The latest UTC time ever seen. The clock is never trusted to go back past this.</summary>
        public DateTime LatestSeenUtc { get; private set; } = DateTime.MinValue;

        /// <summary>True when the last Observe saw the clock earlier than LatestSeenUtc (beyond the slack).</summary>
        public bool ClockMovedBack { get; private set; }

        /// <summary>The current day number (days since 0001-01-01 in local time), as of the last Observe.</summary>
        public int Today { get; private set; } = -1;

        /// <summary>The day the gift was last claimed, -1 if never.</summary>
        public int GiftClaimedDay { get; private set; } = -1;

        /// <summary>Days in a row the gift has been claimed, counting the last claim.</summary>
        public int Streak { get; private set; }

        /// <summary>The day today's missions were drawn for.</summary>
        public int MissionDay { get; private set; } = -1;

        public IReadOnlyList<Mission> Missions => missions;

        public bool GiftReady => Today >= 0 && Today > GiftClaimedDay;

        /// <summary>The streak day the next gift counts as: one more if the last was yesterday, else 1.</summary>
        public int NextStreakDay => GiftClaimedDay >= 0 && Today == GiftClaimedDay + 1 ? Streak + 1 : 1;

        public int NextGift => settings.GiftFor(NextStreakDay);

        public bool AnythingToClaim => GiftReady || missions.Any(m => m.CanClaim);

        /// <summary>
        /// Tells the clock what time it is. Call on start and every so often.
        /// A new day draws new missions. The local offset is the time zone's
        /// offset from UTC at that moment.
        /// </summary>
        public void Observe(DateTime nowUtc, TimeSpan localOffset)
        {
            ClockMovedBack = LatestSeenUtc != DateTime.MinValue && nowUtc < LatestSeenUtc - settings.ClockSlack;
            DateTime trusted = nowUtc > LatestSeenUtc ? nowUtc : LatestSeenUtc;
            LatestSeenUtc = trusted;
            Today = Math.Max(Today, DayNumber(trusted, localOffset));
            if (Today != MissionDay)
            {
                DrawMissions(Today);
            }
        }

        public static int DayNumber(DateTime utc, TimeSpan localOffset) => (int)((utc + localOffset).Ticks / TimeSpan.TicksPerDay);

        /// <summary>Claims today's gift. Returns the Crystals to pay, 0 if there is none.</summary>
        public int ClaimGift()
        {
            if (!GiftReady)
            {
                return 0;
            }

            Streak = NextStreakDay;
            GiftClaimedDay = Today;
            return settings.GiftFor(Streak);
        }

        /// <summary>Counts something the player did toward today's missions.</summary>
        public void Record(MissionKind kind, double amount = 1)
        {
            if (amount <= 0)
            {
                return;
            }

            foreach (Mission m in missions.Where(m => m.Definition.kind == kind && !m.Claimed))
            {
                m.Progress = Math.Min(m.Definition.target, m.Progress + amount);
            }
        }

        /// <summary>Claims a finished mission. Returns the Crystals to pay, 0 if it can't be claimed.</summary>
        public int ClaimMission(int index)
        {
            if (index < 0 || index >= missions.Count || !missions[index].CanClaim)
            {
                return 0;
            }

            missions[index].Claimed = true;
            return missions[index].Definition.crystals;
        }

        /// <summary>The same day always draws the same missions, one of each kind where the pool allows.</summary>
        private void DrawMissions(int day)
        {
            missions.Clear();
            MissionDay = day;
            var random = new Random(day * 7919 + 17);
            var pool = settings.MissionPool.Where(m => m != null).OrderBy(_ => random.Next()).ToList();
            var kinds = new HashSet<MissionKind>();
            foreach (MissionDefinition m in pool)
            {
                if (missions.Count >= settings.MissionsPerDay)
                {
                    break;
                }

                if (kinds.Add(m.kind))
                {
                    missions.Add(new Mission(m));
                }
            }

            // A small pool may not have enough kinds: fill up with anything left.
            foreach (MissionDefinition m in pool.Where(m => missions.All(x => x.Definition != m)))
            {
                if (missions.Count >= settings.MissionsPerDay)
                {
                    break;
                }

                missions.Add(new Mission(m));
            }
        }

        // ---------- Saving ----------

        public void WriteTo(ColonySaveData data)
        {
            data.dailyLatestSeenUtcTicks = LatestSeenUtc.Ticks;
            data.dailyToday = Today;
            data.giftClaimedDay = GiftClaimedDay;
            data.giftStreak = Streak;
            data.missionDay = MissionDay;
            data.missions = missions.Select(m => new MissionSave { id = m.Definition.id, progress = m.Progress, claimed = m.Claimed }).ToList();
        }

        /// <summary>Restores from a save. Saves before version 7 start with no gift claimed and no missions.</summary>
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
            foreach (MissionSave m in data.missions ?? new List<MissionSave>())
            {
                MissionDefinition d = m == null ? null : settings.FindMission(m.id);
                if (d != null)
                {
                    missions.Add(new Mission(d, Math.Min(d.target, m.progress), m.claimed));
                }
            }
        }
    }
}
