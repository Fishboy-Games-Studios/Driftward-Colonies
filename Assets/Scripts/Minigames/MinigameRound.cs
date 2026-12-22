/*
╔═ MinigameRound.cs ════════════════════════════════════════════════════════════════════
║  minigames · rewards
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  result panel
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Minigames
{
    /*
    ┏━ MinigameRound ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  pays a finished round exactly once: Collect, or Double via an ad
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      BaseReward       int
    ┃      IsPaid           bool
    ┃      Paid             int   0 until paid
    ┃      IsWaitingForAd   bool
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      CanDouble(IRewardedAds)                    →  bool
    ┃      ClaimBaseReward()                          →  void
    ┃      ShowAdToDouble(IRewardedAds, Action<int>)  →  void
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   one per finished round
    */
    public sealed class MinigameRound
    {
        private readonly ICrystalWallet wallet;
        private readonly string reason;

        public MinigameRound(ICrystalWallet wallet, string minigameID, int baseReward)
        {
            this.wallet = wallet;
            reason = "minigame:" + minigameID;
            BaseReward = Math.Max(0, baseReward);
        }

        public int BaseReward { get; }

        public bool IsPaid { get; private set; }

        public int Paid { get; private set; }

        public bool IsWaitingForAd { get; private set; }

        public bool CanDouble(IRewardedAds ads) => !IsPaid && !IsWaitingForAd && ads != null && ads.IsReady;

        public void ClaimBaseReward() => AddPayment(BaseReward);

        /*
        ┌─ MinigameRound ─────────────────────────────────
        │  shows an ad; pays double if watched to the end
        ├─ in ────────────────────────────────────────────
        │      ads      IRewardedAds
        │      onPaid   Action<int>   optional, gets what was paid
        ├─ example ───────────────────────────────────────
        │      base 5, ad closed early  →  pays 5
        */
        public void ShowAdToDouble(IRewardedAds ads, Action<int> onPaid = null)
        {
            if (!CanDouble(ads))
            {
                return;
            }

            IsWaitingForAd = true;
            ads.Show(watched =>
            {
                IsWaitingForAd = false;
                AddPayment(watched ? MinigameReward.GetDoubledReward(BaseReward) : BaseReward);
                onPaid?.Invoke(Paid);
            });
        }

        private void AddPayment(int crystals)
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
