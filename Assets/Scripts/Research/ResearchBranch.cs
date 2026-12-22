/*
╔═ ResearchBranch.cs ═══════════════════════════════════════════════════════════════════
║  data · research
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ResearchSettings, ResearchLab  →  branch of each item
║      ResearchPanel                  →  one card list per branch
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Research
{
    /*
    ┏━ ResearchBranch ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names the Research Lab's three branches
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Nature      0   unlocks the Seed Vault
    ┃      Community   1   unlocks a community building choice
    ┃      Discovery   2   unlocks the Observatory
    */
    public enum ResearchBranch
    {
        Nature = 0,
        Community = 1,
        Discovery = 2,
    }
}
