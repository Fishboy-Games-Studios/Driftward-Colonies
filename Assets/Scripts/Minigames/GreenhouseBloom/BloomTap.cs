/*
╔═ BloomTap.cs ═════════════════════════════════════════════════════════════════════════
║  minigames · Greenhouse Bloom
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      GreenhouseBloomRules.ApplyTap  →  GreenhouseBloomMinigame
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Minigames
{
    /*
    ┏━ BloomTap ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  names what a tap in Greenhouse Bloom did
    ┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Ignored         buds still showing, or game over
    ┃      Correct
    ┃      RoundComplete   sequence done, a longer one starts
    ┃      Wrong           sequence over, the next starts
    */
    public enum BloomTap
    {
        Ignored,
        Correct,
        RoundComplete,
        Wrong,
    }
}
