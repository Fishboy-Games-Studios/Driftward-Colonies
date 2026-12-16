using System;

namespace Driftward.Minigames
{
    /// <summary>The shared reward rules: a score from 0 to 1 becomes Crystals. No losing.</summary>
    public static class MinigameReward
    {
        /// <summary>Crystals for a score from 0 to 1. A bad round still pays the minimum.</summary>
        public static int Base(int minReward, int maxReward, float score)
        {
            float s = float.IsNaN(score) ? 0f : Math.Max(0f, Math.Min(1f, score));
            return (int)Math.Round(minReward + (maxReward - minReward) * s, MidpointRounding.AwayFromZero);
        }

        public static int Base(MinigameDefinition definition, float score) =>
            Base(definition.minReward, definition.maxReward, score);

        public static int Doubled(int baseReward) => baseReward * 2;
    }

    /// <summary>
    /// The payout for one finished round. It pays exactly once: either
    /// Collect, or Double (watch an ad for twice the Crystals). If the ad
    /// isn't watched to the end, the player still gets the base payout.
    /// </summary>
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

        /// <summary>True once the round has paid out.</summary>
        public bool IsPaid { get; private set; }

        /// <summary>Crystals actually paid, 0 until then.</summary>
        public int Paid { get; private set; }

        /// <summary>True while an ad for Double is showing.</summary>
        public bool IsWaitingForAd { get; private set; }

        /// <summary>Double is offered only before paying, and only when an ad is ready.</summary>
        public bool CanDouble(IRewardedAds ads) => !IsPaid && !IsWaitingForAd && ads != null && ads.IsReady;

        /// <summary>Takes the base payout.</summary>
        public void Collect() => Pay(BaseReward);

        /// <summary>
        /// Shows an ad; pays double if it was watched to the end, otherwise
        /// the base payout. Calls back with what was paid.
        /// </summary>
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
