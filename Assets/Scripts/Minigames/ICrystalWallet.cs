/*
╔═ ICrystalWallet.cs ═══════════════════════════════════════════════════════════════════
║  minigames · rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRound  →  pays into ColonyEconomy
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
namespace Driftward.Minigames
{
    /*
    ┏━ ICrystalWallet ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  receives minigame Crystals; ColonyEconomy is the real one
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      AddCrystals(int, string)   →  void, reason "minigame:meteor_shower"
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ColonyEconomy, test fakes
    */
    public interface ICrystalWallet
    {
        void AddCrystals(int crystals, string reason);
    }
}
