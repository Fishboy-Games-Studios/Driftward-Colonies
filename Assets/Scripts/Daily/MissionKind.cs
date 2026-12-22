/*
╔═ MissionKind.cs ══════════════════════════════════════════════════════════════════════
║  data · daily rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEconomy  →  counts mission progress
║      DailyPanel     →  mission icons
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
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
}
