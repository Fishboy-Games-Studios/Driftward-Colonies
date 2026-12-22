/*
╔═ IRewardedAds.cs ═════════════════════════════════════════════════════════════════════
║  minigames · ads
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
}
