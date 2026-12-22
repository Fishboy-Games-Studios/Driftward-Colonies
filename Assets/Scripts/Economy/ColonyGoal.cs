/*
╔═ ColonyGoal.cs ═══════════════════════════════════════════════════════════════════════
║  game logic · goal line
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyGoals.GetNextGoal  →  ColonyHUD goal line, TutorialPanel, BalanceSimulator
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Economy
{
    /*
    ┏━ ColonyGoal ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  holds one suggested next step and its building
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Kind            GoalKind
    ┃      BuildingIndex   int      -1 when none
    ┃      Text            string   "Goal: build your first Hab Dome"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyGoals.GetNextGoal   recomputed as the colony changes
    */
    public readonly struct ColonyGoal
    {
        public ColonyGoal(GoalKind kind, int buildingIndex, string text)
        {
            Kind = kind;
            BuildingIndex = buildingIndex;
            Text = text;
        }

        public GoalKind Kind { get; }

        public int BuildingIndex { get; }

        public string Text { get; }

        public static ColonyGoal None => new ColonyGoal(GoalKind.None, -1, "");
    }
}
