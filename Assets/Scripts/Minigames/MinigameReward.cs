/*
╔═ MinigameReward.cs ═══════════════════════════════════════════════════════════════════
║  minigames · rewards
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      MinigameReward   static class
║      MinigameRound    class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  result panel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameReward ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  turns a 0 to 1 score into Crystals, never below the minimum
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Base(int, int, float)             →  int
    ┃      Base(MinigameDefinition, float)   →  int
    ┃      Doubled(int)                      →  int
    */
    public static class MinigameReward
    {
        /*
        ┌─ MinigameReward ────────────────────────────────
        │  Crystals for a score, from min to max
        ├─ example ───────────────────────────────────────
        │      2, 8, score 0.5  →  5
        */
        public static int Base(int minReward, int maxReward, float score)
        {
            float s = float.IsNaN(score) ? 0f : Math.Max(0f, Math.Min(1f, score));
            return (int)Math.Round(minReward + (maxReward - minReward) * s, MidpointRounding.AwayFromZero);
        }

        public static int Base(MinigameDefinition definition, float score) =>
            Base(definition.minReward, definition.maxReward, score);

        public static int Doubled(int baseReward) => baseReward * 2;
    }

    /*
    ┏━ MinigameRound ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  pays a finished round exactly once: Collect, or Double via an ad
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BaseReward       int
    ┃      IsPaid           bool
    ┃      Paid             int   0 until paid
    ┃      IsWaitingForAd   bool
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CanDouble(IRewardedAds)             →  bool
    ┃      Collect()                           →  void
    ┃      Double(IRewardedAds, Action<int>)   →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   one per finished round
    */
    public sealed class MinigameRound
    {
        private readonly ICrystalWallet wallet;
        private readonly string reason;

        public MinigameRound(ICrystalWallet wallet, string minigameId, int baseReward)
        {
            this.wallet = wallet;
            reason = "minigame:" + minigameId;
            BaseReward = Math.Max(0, baseReward);
        }

        public int BaseReward { get; }

        public bool IsPaid { get; private set; }

        public int Paid { get; private set; }

        public bool IsWaitingForAd { get; private set; }

        public bool CanDouble(IRewardedAds ads) => !IsPaid && !IsWaitingForAd && ads != null && ads.IsReady;

        public void Collect() => Pay(BaseReward);

        /*
        ┌─ MinigameRound ─────────────────────────────────
        │  shows an ad; pays double if watched to the end
        ├─ in ────────────────────────────────────────────
        │      ads      IRewardedAds
        │      onPaid   Action<int>   optional, gets what was paid
        ├─ example ───────────────────────────────────────
        │      base 5, ad closed early  →  pays 5
        */
        public void Double(IRewardedAds ads, Action<int> onPaid = null)
        {
            if (!CanDouble(ads))
            {
                return;
            }

            IsWaitingForAd = true;
            ads.Show(watched =>
            {
                IsWaitingForAd = false;
                Pay(watched ? MinigameReward.Doubled(BaseReward) : BaseReward);
                onPaid?.Invoke(Paid);
            });
        }

        private void Pay(int crystals)
        {
            if (IsPaid)
            {
                return;
            }

            IsPaid = true;
            Paid = crystals;
            wallet?.AddCrystals(crystals, reason);
        }
    }
}
