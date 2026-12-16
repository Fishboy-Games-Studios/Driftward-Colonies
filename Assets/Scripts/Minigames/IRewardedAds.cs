using System;

namespace Driftward.Minigames
{
    /// <summary>
    /// Rewarded ads, the kind a player chooses to watch for a reward. The ad
    /// company isn't chosen yet (see AGENTS.md), so game code only ever
    /// talks to this interface. When one is picked, it gets its own class
    /// here and nothing else changes.
    /// </summary>
    public interface IRewardedAds
    {
        /// <summary>False offline, before an ad has loaded, and whenever ads shouldn't be offered.</summary>
        bool IsReady { get; }

        /// <summary>Shows an ad. Calls back true only if the player watched it to the end.</summary>
        void Show(Action<bool> onDone);
    }

    /// <summary>
    /// Never ready, so the Double button stays hidden. Used in release
    /// builds until an ad company is chosen.
    /// </summary>
    public sealed class NoAds : IRewardedAds
    {
        public bool IsReady => false;

        public void Show(Action<bool> onDone) => onDone?.Invoke(false);
    }

    /// <summary>
    /// A pretend ad for the Editor, development builds and tests: no SDK,
    /// no network. It "plays" instantly and reports whatever it's set to,
    /// so the Double flow can be tried before a real ad company is chosen.
    /// </summary>
    public sealed class FakeRewardedAds : IRewardedAds
    {
        /// <summary>Set false to act as if no ad has loaded (for example offline).</summary>
        public bool Ready { get; set; } = true;

        /// <summary>Set false to act as if the player closed the ad early.</summary>
        public bool WatchToEnd { get; set; } = true;

        /// <summary>How many ads were shown.</summary>
        public int Shown { get; private set; }

        public bool IsReady => Ready;

        public void Show(Action<bool> onDone)
        {
            Shown++;
            onDone?.Invoke(Ready && WatchToEnd);
        }
    }
}
