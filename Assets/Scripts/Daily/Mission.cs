/*
╔═ Mission.cs ══════════════════════════════════════════════════════════════════════════
║  game logic · daily rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      DailyRewards  →  today's missions
║      DailyPanel    →  mission cards
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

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
        private const double CompletionTolerance = 1e-9;
        private const double SmallestTarget = 1e-9;

        public Mission(MissionDefinition definition, double progress = 0, bool claimed = false)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Progress = Math.Max(0, progress);
            IsClaimed = claimed;
        }

        public MissionDefinition Definition { get; }
        public double Progress { get; internal set; }
        public bool IsClaimed { get; internal set; }
        public bool IsComplete => Progress >= Definition.target - CompletionTolerance;
        public bool CanClaim => IsComplete && !IsClaimed;
        public double Fraction => Math.Min(1, Progress / Math.Max(SmallestTarget, Definition.target));
    }
}
