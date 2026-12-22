/*
╔═ FakeRewardedAds.cs ══════════════════════════════════════════════════════════════════
║  minigames · ads
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Double button
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Minigames
{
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
