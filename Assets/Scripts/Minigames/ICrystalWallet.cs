namespace Driftward.Minigames
{
    /// <summary>Where minigame Crystals go. ColonyEconomy is the real one; tests use a fake.</summary>
    public interface ICrystalWallet
    {
        /// <summary>Adds Crystals. The reason, such as "minigame:meteor_shower", is for logs and analytics later.</summary>
        void AddCrystals(int crystals, string reason);
    }
}
