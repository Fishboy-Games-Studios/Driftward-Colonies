/*
╔═ PullUpSheetTests.cs ═════════════════════════════════════════════════════════════════
║  tests · colony tab
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections.Generic;
using System.Linq;
using Driftward.UI;
using NUnit.Framework;
using UnityEngine;

namespace Driftward.Tests
{
    public sealed class PullUpSheetTests
    {
        [TestCase(1516f)]
        [TestCase(1780f)]
        [TestCase(1996f)]
        public void The_resting_sheet_leaves_most_of_the_tab_to_the_colony(float area)
        {
            float rest = PullUpSheet.RestHeight(area), full = PullUpSheet.FullHeight(area);
            Assert.That(rest, Is.LessThan(area * 0.4f));
            Assert.That(full, Is.GreaterThan(rest * 1.8f));
            Assert.That(full, Is.LessThan(area), "the goal and some colony stay in view");
        }

        [Test]
        public void A_slow_release_goes_to_the_nearer_end()
        {
            Assert.That(PullUpSheet.SettlesUp(900, 500, 1100, 0), Is.True);
            Assert.That(PullUpSheet.SettlesUp(700, 500, 1100, 0), Is.False);
        }

        [Test]
        public void A_flick_wins_over_the_nearer_end()
        {
            Assert.That(PullUpSheet.SettlesUp(520, 500, 1100, 900), Is.True);
            Assert.That(PullUpSheet.SettlesUp(1080, 500, 1100, -900), Is.False);
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(10, 2)]
        [TestCase(9999, 3)]
        public void More_buildings_show_a_few_more_models(int owned, int models) =>
            Assert.That(ColonyModels.Copies(owned), Is.EqualTo(models));

        [Test]
        public void Models_never_share_a_spot_or_stand_on_a_rock()
        {
            var rock = new Vector3(0.5f, 0.15f, 17f);
            List<Vector3> spots = ColonyModels.Spots(new Vector3(0.5f, 0, 17f), 60, new[] { rock });
            Assert.That(spots.Count, Is.EqualTo(60));
            Assert.That(spots.All(s => Vector2.Distance(new Vector2(s.x, s.z), new Vector2(rock.x, rock.z)) >= 1.2f));
            for (int i = 0; i < spots.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    Assert.That(Vector3.Distance(spots[i], spots[j]), Is.GreaterThan(1.7f), $"spots {i} and {j}");
                }
            }
        }
    }
}
