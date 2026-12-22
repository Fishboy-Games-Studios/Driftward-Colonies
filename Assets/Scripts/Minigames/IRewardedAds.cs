/*
╔═ IRewardedAds.cs ═════════════════════════════════════════════════════════════════════
║  minigames · ads
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      IRewardedAds      interface
║      NoAds             IRewardedAds
║      FakeRewardedAds   IRewardedAds
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Double button
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Minigames
{
    /*
    ┏━ IRewardedAds ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  shows opt-in rewarded ads; hides which ad company is used
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      IsReady              →  bool, false offline or before loading
    ┃      Show(Action<bool>)   →  void, true only if watched to the end
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      NoAds, FakeRewardedAds   a real one once a company is chosen
    */
    public interface IRewardedAds
    {
        bool IsReady { get; }

        void Show(Action<bool> onDone);
    }

    /*
    ┏━ NoAds ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  never ready, so Double stays hidden in release builds
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      IRewardedAds
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner   release builds, until an ad company is chosen
    */
    public sealed class NoAds : IRewardedAds
    {
        public bool IsReady => false;

        public void Show(Action<bool> onDone) => onDone?.Invoke(false);
    }

    /*
    ┏━ FakeRewardedAds ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  pretends to play an ad instantly, with no SDK or network
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      IRewardedAds
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      HasAdReady         bool   true, false acts offline
    ┃      ShouldWatchToEnd   bool   true, false acts closed early
    ┃      Shown              int    ads shown so far
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      MinigameRunner, tests   Editor and development builds
    */
    public sealed class FakeRewardedAds : IRewardedAds
    {
        public bool HasAdReady { get; set; } = true;

        public bool ShouldWatchToEnd { get; set; } = true;

        public int Shown { get; private set; }

        public bool IsReady => HasAdReady;

        public void Show(Action<bool> onDone)
        {
            Shown++;
            onDone?.Invoke(HasAdReady && ShouldWatchToEnd);
        }
    }
}
