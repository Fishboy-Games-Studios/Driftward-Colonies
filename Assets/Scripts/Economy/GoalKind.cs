/*
╔═ GoalKind.cs ═════════════════════════════════════════════════════════════════════════
║  game logic · goal line
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyGoals.GetNextGoal  →  ColonyHUD goal line, TutorialPanel, BalanceSimulator
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Economy
{
    /*
    ┏━ GoalKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the kind of next step the goal line suggests
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      None            nothing to suggest
    ┃      FixShortage     build what makes a short resource
    ┃      BuildFirst      unlocked, none owned yet
    ┃      Unlock          buy more to unlock the next
    ┃      EarnMore        best credits per credit
    ┃      Milestone       EarnMore, a few from ×2
    ┃      LevelUp         colonists or Happiness for the next level
    ┃      StartProject    pay to start the next project, index -1
    ┃      FeedProject     build what feeds the running project
    ┃      ChooseUpgrade   upgrades ready, one affordable
    */
    public enum GoalKind
    {
        None,
        FixShortage,
        BuildFirst,
        Unlock,
        EarnMore,
        Milestone,
        LevelUp,
        StartProject,
        FeedProject,
        ChooseUpgrade,
    }
}
