/*
╔═ NoAds.cs ════════════════════════════════════════════════════════════════════════════
║  minigames · ads
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      MinigameRunner  →  Double button
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;

namespace Driftward.Minigames
{
    /*
    ┏━ NoAds ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  reports no ad ready, so Double stays hidden in release builds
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
}
