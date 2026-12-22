/*
╔═ EffectKind.cs ═══════════════════════════════════════════════════════════════════════
║  game logic · lasting bonuses
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      ColonyEffect.kind  →  ColonyModifiers, ColonyHUD, ResearchSettings
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Economy
{
    /*
    ┏━ EffectKind ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names a lasting change from leaders, past colonies or research
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Credits             0    0.1 = +10% credits
    ┃      BuildingCost        1    -0.1 = 10% cheaper
    ┃      Happiness           2    0.05 = +5 points
    ┃      ResourceOutput      3    fraction, for one resource
    ┃      ProjectSpeed        4    fraction
    ┃      Crystals            5    fraction, from minigames
    ┃      OfflineHours        6    extra hours away
    ┃      StartingCredits     7    extra at a new colony
    ┃      ResearchSpeed       8    fraction
    ┃      MinigameFrequency   9    0.1 = waits 10% shorter
    ┃      CouncilBonus        10   0.1 = leader bonuses 10% bigger
    */
    public enum EffectKind
    {
        Credits = 0,
        BuildingCost = 1,
        Happiness = 2,
        ResourceOutput = 3,
        ProjectSpeed = 4,
        Crystals = 5,
        OfflineHours = 6,
        StartingCredits = 7,
        ResearchSpeed = 8,
        MinigameFrequency = 9,
        CouncilBonus = 10,
    }
}
