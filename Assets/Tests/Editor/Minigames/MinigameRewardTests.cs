/*
╔═ MinigameRewardTests.cs ══════════════════════════════════════════════════════════════
║  tests · minigames
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      MinigameRewardTests   class
║      Wallet                ICrystalWallet
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using Driftward.Minigames;
using NUnit.Framework;

namespace Driftward.Tests.Minigames
{
    // The shared payout rules every minigame uses.
    public class MinigameRewardTests
    {
        private sealed class Wallet : ICrystalWallet
        {
            public readonly List<(int crystals, string reason)> Paid = new List<(int, string)>();

            public void AddCrystals(int crystals, string reason) => Paid.Add((crystals, reason));
        }

        [Test]
        public void Score_0_pays_the_minimum_and_score_1_the_maximum()
        {
            Assert.That(MinigameReward.Base(2, 8, 0f), Is.EqualTo(2));
            Assert.That(MinigameReward.Base(2, 8, 1f), Is.EqualTo(8));
            Assert.That(MinigameReward.Base(2, 8, 0.5f), Is.EqualTo(5));
        }

        [Test]
        public void Scores_outside_0_to_1_are_clamped()
        {
            Assert.That(MinigameReward.Base(2, 8, -3f), Is.EqualTo(2));
            Assert.That(MinigameReward.Base(2, 8, 7f), Is.EqualTo(8));
            Assert.That(MinigameReward.Base(2, 8, float.NaN), Is.EqualTo(2));
        }

        [Test]
        public void Double_pays_exactly_twice()
        {
            Wallet wallet = new Wallet();
            MinigameRound round = new MinigameRound(wallet, "meteor_shower", 5);
            FakeRewardedAds ads = new FakeRewardedAds();
            int paid = -1;
            round.Double(ads, p => paid = p);
            Assert.That(paid, Is.EqualTo(10));
            Assert.That(wallet.Paid, Is.EqualTo(new[] { (10, "minigame:meteor_shower") }));
        }

        [Test]
        public void A_round_pays_only_once()
        {
            Wallet wallet = new Wallet();
            MinigameRound round = new MinigameRound(wallet, "solar_flare", 4);
            FakeRewardedAds ads = new FakeRewardedAds();
            round.Double(ads);
            round.Double(ads);
            round.Collect();
            Assert.That(wallet.Paid.Count, Is.EqualTo(1));
            Assert.That(ads.Shown, Is.EqualTo(1), "the second Double doesn't show another ad");
            Assert.That(round.CanDouble(ads), Is.False);

            MinigameRound collected = new MinigameRound(wallet, "solar_flare", 4);
            collected.Collect();
            Assert.That(collected.CanDouble(ads), Is.False, "no Double after Collect");
            collected.Collect();
            Assert.That(wallet.Paid.Count, Is.EqualTo(2));
        }

        [Test]
        public void An_ad_closed_early_still_pays_the_base()
        {
            Wallet wallet = new Wallet();
            MinigameRound round = new MinigameRound(wallet, "greenhouse_bloom", 6);
            round.Double(new FakeRewardedAds { WatchToEnd = false });
            Assert.That(wallet.Paid, Is.EqualTo(new[] { (6, "minigame:greenhouse_bloom") }));
        }

        [Test]
        public void No_ad_ready_means_no_Double()
        {
            Wallet wallet = new Wallet();
            MinigameRound round = new MinigameRound(wallet, "meteor_shower", 3);
            Assert.That(round.CanDouble(new NoAds()), Is.False);
            Assert.That(round.CanDouble(new FakeRewardedAds { Ready = false }), Is.False, "offline");
            Assert.That(round.CanDouble(null), Is.False);
            round.Double(new NoAds());
            Assert.That(wallet.Paid, Is.Empty, "nothing happens, the player can still Collect");
            round.Collect();
            Assert.That(wallet.Paid, Is.EqualTo(new[] { (3, "minigame:meteor_shower") }));
        }
    }
}
