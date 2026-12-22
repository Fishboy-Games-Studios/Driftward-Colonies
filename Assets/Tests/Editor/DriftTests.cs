/*
╔═ DriftTests.cs ═══════════════════════════════════════════════════════════════════════
║  tests · drifting
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests
{
    // Drifting, the past-colony bonus, the council draw and their save data.
    public class DriftTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";
        private const string DriftPath = "Assets/Data/DriftSettings.asset";

        private DriftSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = DriftSettings.Create(2, new[] { "Alpha", "Beta", "Gamma" }, DriftSettings.DefaultLeaders());
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(settings);
        }

        private static BuildingCatalog Catalog()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            return catalog;
        }

        // A colony from the real catalog at a given level, projects done and time played.
        private static ColonyEconomyModel Colony(int level, int projects = 0, double seconds = 0, ColonyModifiers modifiers = null, int crystals = 0)
        {
            BuildingCatalog c = Catalog();
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), c.Buildings, c.Rules, modifiers);
            model.LoadFrom(new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion, credits = 100, level = level, projectsDone = projects,
                secondsPlayed = seconds, crystals = crystals,
            });
            return model;
        }

        private Leader L(string id, Rarity r) => new Leader(settings.FindLeader(id), r, settings.Council);

        // ─── drifting ────────────────────────────────────────────────────

        [Test]
        public void Drifting_needs_Village()
        {
            DriftProgress drift = new DriftProgress(settings, 7);
            Assert.That(drift.CanDrift(Colony(1)), Is.False);
            Assert.That(drift.Drift(Colony(1), null), Is.False);
            Assert.That(drift.PastColonies, Is.Empty);
            Assert.That(drift.DriftRequirement(Colony(1)), Is.EqualTo("Reach Village to drift."));
            Assert.That(drift.CanDrift(Colony(2)), Is.True);
            Assert.That(drift.CanDrift(Colony(4)), Is.True);
        }

        [Test]
        public void Drifting_records_the_colony_and_moves_to_the_next_planet()
        {
            DriftProgress drift = new DriftProgress(settings, 7);
            Assert.That(drift.Drift(Colony(3, 2, 5400), new[] { L("gardener", Rarity.Rare) }), Is.True);

            Assert.That(drift.PlanetIndex, Is.EqualTo(1));
            Assert.That(drift.PlanetName, Is.EqualTo("Beta"));
            Assert.That(drift.ColonyNumber, Is.EqualTo(2));
            PastColony past = drift.PastColonies.Single();
            Assert.That((past.PlanetName, past.LevelReached, past.ProjectsDone, past.SecondsPlayed), Is.EqualTo(("Alpha", 3, 2, 5400.0)));
            Assert.That(drift.Council.Single().Name, Is.EqualTo("Rare Gardener"));
        }

        [Test]
        public void Planets_come_in_a_set_order_without_end()
        {
            Assert.That(Enumerable.Range(0, 7).Select(settings.PlanetName),
                Is.EqualTo(new[] { "Alpha", "Beta", "Gamma", "Alpha II", "Beta II", "Gamma II", "Alpha III" }));
        }

        [Test]
        public void A_new_colony_starts_from_scratch_with_its_bonuses()
        {
            DriftProgress drift = new DriftProgress(settings, 7);
            drift.Drift(Colony(4, 4, 7200), new[] { L("merchant", Rarity.Common) });
            ColonyEconomyModel fresh = Colony(0, 0, 0, drift.Modifiers());
            BuildingCatalog c = Catalog();
            ColonyEconomyModel brandNew = new ColonyEconomyModel(new EconomySettings(), c.Buildings, c.Rules, drift.Modifiers());

            Assert.That(brandNew.Level, Is.EqualTo(0));
            Assert.That(brandNew.ProjectsDone, Is.EqualTo(0));
            Assert.That(brandNew.SecondsPlayed, Is.EqualTo(0));
            // Thriving Colony with 4 projects: 4 x 25 starting credits on top of the usual 50.
            Assert.That(brandNew.Credits, Is.EqualTo(new EconomySettings().startingCredits + 100).Within(1e-6));
            // Past colony: 4 x 5% + 4 x 2.5% = +30%; Merchant +10%.
            Assert.That(fresh.Modifiers.Credits, Is.EqualTo(0.4).Within(1e-9));
        }

        // ─── past-colony bonus ───────────────────────────────────────────

        [Test]
        public void The_past_colony_bonus_scales_with_how_far_it_got()
        {
            ColonyModifiers village = new PastColony(0, "A", 2, 1, 3600).Bonus(settings.Legacy);
            ColonyModifiers thriving = new PastColony(0, "A", 4, 4, 3600).Bonus(settings.Legacy);
            Assert.That(village.Credits, Is.EqualTo(0.125).Within(1e-9));
            Assert.That(thriving.Credits, Is.EqualTo(0.3).Within(1e-9));
            Assert.That(thriving.ProjectSpeed, Is.GreaterThan(village.ProjectSpeed));
            Assert.That(thriving.StartingCredits, Is.GreaterThan(village.StartingCredits));
        }

        [Test]
        public void Past_colony_bonuses_add_up()
        {
            DriftProgress drift = new DriftProgress(settings, 7);
            drift.Drift(Colony(2, 1), null);
            drift.Drift(Colony(2, 1), null);
            Assert.That(drift.LegacyBonus().Credits, Is.EqualTo(0.25).Within(1e-9));
        }

        [Test]
        public void Modifiers_change_the_colony()
        {
            BuildingCatalog c = Catalog();
            ColonyEconomyModel plain = new ColonyEconomyModel(new EconomySettings(), c.Buildings, c.Rules);
            ColonyModifiers mods = new ColonyModifiers()
                .Add(new ColonyEffect(EffectKind.Credits, 0.5))
                .Add(new ColonyEffect(EffectKind.BuildingCost, -0.2))
                .Add(new ColonyEffect(EffectKind.OfflineHours, 2));
            ColonyEconomyModel boosted = new ColonyEconomyModel(new EconomySettings(), c.Buildings, c.Rules, mods);
            int first = Enumerable.Range(0, plain.BuildingCount).First(plain.IsPurchasable);

            Assert.That(boosted.GetCost(first), Is.EqualTo(plain.GetCost(first) * 0.8).Within(1e-9));
            Assert.That(boosted.CreditsBonus, Is.EqualTo(plain.CreditsBonus * 1.5).Within(1e-9));
            Assert.That(boosted.MaxOfflineHours, Is.EqualTo(plain.MaxOfflineHours + 2).Within(1e-9));
        }

        [Test]
        public void Drawbacks_can_never_push_a_multiplier_to_zero()
        {
            ColonyModifiers mods = new ColonyModifiers().Add(new ColonyEffect(EffectKind.Credits, -5)).Add(new ColonyEffect(EffectKind.BuildingCost, -5));
            Assert.That(mods.CreditsMultiplier, Is.GreaterThan(0));
            Assert.That(mods.CostMultiplier, Is.GreaterThan(0));
        }

        [Test]
        public void Time_played_counts_up_and_is_saved()
        {
            ColonyEconomyModel model = Colony(0);
            model.Tick(30);
            model.ApplyOfflineEarnings(TimeSpan.FromMinutes(10));
            Assert.That(model.SecondsPlayed, Is.EqualTo(630).Within(1e-6));
            Assert.That(model.ToSaveData(DateTime.UtcNow).secondsPlayed, Is.EqualTo(630).Within(1e-6));
        }

        // ─── leaders and the council ─────────────────────────────────────

        [Test]
        public void Legendary_leaders_have_no_drawback()
        {
            foreach (LeaderArchetype a in settings.Leaders)
            {
                Leader legendary = new Leader(a, Rarity.Legendary, settings.Council);
                Assert.That(legendary.HasDrawback, Is.False, a.id);
                Assert.That(legendary.Drawback, Is.Empty, a.id);
                Assert.That(legendary.Bonus, Is.Not.Empty, a.id);
            }
        }

        [Test]
        public void Legendary_has_no_drawback_even_if_the_table_says_otherwise()
        {
            CouncilSettings council = new CouncilSettings { drawbackScale = new double[] { 1, 1, 1, 1, 1 } };
            Leader leader = new Leader(settings.FindLeader("gardener"), Rarity.Legendary, council);
            Assert.That(leader.HasDrawback, Is.False);
        }

        [Test]
        public void Rarer_leaders_have_bigger_bonuses_and_smaller_drawbacks()
        {
            Leader common = L("gardener", Rarity.Common);
            Leader epic = L("gardener", Rarity.Epic);
            Assert.That(epic.Bonus[0].amount, Is.GreaterThan(common.Bonus[0].amount));
            Assert.That(epic.Drawback[0].amount, Is.LessThan(common.Drawback[0].amount));
            Assert.That(common.HasDrawback, Is.True);
        }

        [Test]
        public void Every_seed_leader_has_a_bonus_and_a_drawback_below_Legendary()
        {
            foreach (string id in new[] { "gardener", "engineer", "explorer", "elder" })
            {
                Assert.That(settings.FindLeader(id), Is.Not.Null, id);
            }

            Assert.That(settings.Leaders.Count, Is.GreaterThanOrEqualTo(6));
            foreach (LeaderArchetype a in settings.Leaders)
            {
                Assert.That(a.bonus, Is.Not.Empty, a.id);
                Assert.That(a.drawback, Is.Not.Empty, a.id);
            }
        }

        [Test]
        public void Odds_add_up_and_improve_with_progress()
        {
            CouncilSettings c = settings.Council;
            double[] start = c.RarityOdds(0);
            double[] village = c.RarityOdds(c.ProgressPoints(2, 3600));
            double[] thriving = c.RarityOdds(c.ProgressPoints(4, 3 * 3600));
            Assert.That(start.Sum(), Is.EqualTo(1).Within(1e-9));
            Assert.That(thriving.Sum(), Is.EqualTo(1).Within(1e-9));
            Assert.That(start[(int)Rarity.Legendary], Is.EqualTo(0.01).Within(1e-9));
            Assert.That(village[(int)Rarity.Legendary], Is.GreaterThan(start[(int)Rarity.Legendary]));
            Assert.That(thriving[(int)Rarity.Legendary], Is.GreaterThan(village[(int)Rarity.Legendary]));
            Assert.That(thriving[(int)Rarity.Common], Is.LessThan(start[(int)Rarity.Common]));
        }

        [Test]
        public void Legendary_stays_rare()
        {
            // A Thriving Colony after about 1.5 hours: some draws have a Legendary, most don't.
            CouncilSettings c = settings.Council;
            double chance = c.ChanceOfLegendaryInDraw(c.ProgressPoints(4, 1.5 * 3600));
            Assert.That(chance, Is.InRange(0.15, 0.4));
            Assert.That(c.ChanceOfLegendaryInDraw(c.ProgressPoints(2, 600)), Is.LessThan(0.15));
        }

        [Test]
        public void Staying_longer_helps_but_only_up_to_a_cap()
        {
            CouncilSettings c = settings.Council;
            Assert.That(c.ProgressPoints(2, 2 * 3600), Is.GreaterThan(c.ProgressPoints(2, 3600)));
            Assert.That(c.ProgressPoints(2, 100 * 3600), Is.EqualTo(c.ProgressPoints(2, 3 * 3600)));
        }

        [Test]
        public void A_draw_offers_different_leaders_and_is_the_same_when_reopened()
        {
            DriftProgress drift = new DriftProgress(settings, 1234);
            ColonyEconomyModel model = Colony(2, 1, 1800);
            List<Leader> first = drift.DrawFor(model);
            List<Leader> again = drift.DrawFor(model);
            Assert.That(first.Count, Is.EqualTo(settings.Council.drawSize));
            Assert.That(first.Select(l => l.Id).Distinct().Count(), Is.EqualTo(first.Count));
            Assert.That(again.Select(l => l.Describe()), Is.EqualTo(first.Select(l => l.Describe())));
        }

        [Test]
        public void Draw_rarities_follow_the_odds()
        {
            CouncilSettings c = settings.Council;
            int legendary = 0, total = 0;
            for (int seed = 1; seed <= 4000; seed++)
            {
                foreach (Leader l in CouncilDraw.Draw(settings.Leaders, c, 6, seed))
                {
                    total++;
                    legendary += l.Rarity == Rarity.Legendary ? 1 : 0;
                }
            }

            Assert.That(legendary / (double)total, Is.EqualTo(c.RarityOdds(6)[(int)Rarity.Legendary]).Within(0.01));
        }

        [Test]
        public void The_council_fills_at_most_its_seats_with_one_of_each_leader()
        {
            DriftProgress drift = new DriftProgress(settings, 7);
            Leader[] picks = new[] { L("gardener", Rarity.Common), L("gardener", Rarity.Rare), L("elder", Rarity.Common), L("explorer", Rarity.Common), L("merchant", Rarity.Common) };
            drift.Drift(Colony(2), picks);
            Assert.That(drift.Seats, Is.EqualTo(3));
            Assert.That(drift.Council.Select(l => l.Id), Is.EqualTo(new[] { "gardener", "elder", "explorer" }));
        }

        [Test]
        public void Seats_grow_from_3_to_5()
        {
            CouncilSettings c = settings.Council;
            Assert.That(c.SeatsFor(1), Is.EqualTo(3));
            Assert.That(c.SeatsFor(5), Is.EqualTo(4));
            Assert.That(c.SeatsFor(10), Is.EqualTo(5));
            Assert.That(c.SeatsFor(99), Is.EqualTo(5));
        }

        [Test]
        public void The_council_changes_the_colony()
        {
            DriftProgress drift = new DriftProgress(settings, 7);
            drift.Drift(Colony(2), new[] { L("engineer", Rarity.Common) });
            ColonyModifiers m = drift.Modifiers();
            Assert.That(m.BuildingCost, Is.EqualTo(-0.08).Within(1e-9));
            Assert.That(m.Happiness, Is.EqualTo(-0.05).Within(1e-9));
        }

        // ─── saving ──────────────────────────────────────────────────────

        [Test]
        public void Drift_progress_survives_save_and_load()
        {
            DriftProgress drift = new DriftProgress(settings, 99);
            drift.Drift(Colony(2, 1, 1000), new[] { L("elder", Rarity.Legendary), L("merchant", Rarity.Epic) });
            drift.Drift(Colony(3, 2, 2000), new[] { L("gardener", Rarity.Uncommon) });
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            drift.WriteTo(data);

            string json = JsonUtility.ToJson(data);
            DriftProgress loaded = new DriftProgress(settings, 5);
            loaded.ReadFrom(JsonUtility.FromJson<ColonySaveData>(json));

            Assert.That(loaded.PlanetIndex, Is.EqualTo(2));
            Assert.That(loaded.Seed, Is.EqualTo(99));
            Assert.That(loaded.PastColonies.Select(p => (p.PlanetName, p.LevelReached, p.ProjectsDone, p.SecondsPlayed)),
                Is.EqualTo(new[] { ("Alpha", 2, 1, 1000.0), ("Beta", 3, 2, 2000.0) }));
            Assert.That(loaded.Council.Select(l => l.Name), Is.EqualTo(new[] { "Uncommon Gardener" }));
            Assert.That(loaded.Modifiers().Credits, Is.EqualTo(drift.Modifiers().Credits).Within(1e-9));
        }

        [Test]
        public void A_version_4_save_migrates_to_colony_1_with_no_council()
        {
            // A DRIFT-11 save: no drift fields at all.
            const string v4 = "{\"version\":4,\"credits\":500,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":3}],\"level\":2,\"crystals\":12}";
            ColonySaveData data = JsonUtility.FromJson<ColonySaveData>(v4);
            DriftProgress drift = new DriftProgress(settings, 5);
            drift.ReadFrom(data);
            ColonyEconomyModel model = Colony(0);
            model.LoadFrom(data);

            Assert.That(drift.PlanetIndex, Is.Zero);
            Assert.That(drift.ColonyNumber, Is.EqualTo(1));
            Assert.That(drift.PastColonies, Is.Empty);
            Assert.That(drift.Council, Is.Empty);
            Assert.That(drift.Seed, Is.Not.Zero);
            Assert.That(model.Level, Is.EqualTo(2));
            Assert.That(model.Crystals, Is.EqualTo(12));
            Assert.That(model.SecondsPlayed, Is.Zero);
            Assert.That(drift.CanDrift(model), Is.True);
        }

        [Test]
        public void Unknown_leaders_in_a_save_are_dropped()
        {
            ColonySaveData data = new ColonySaveData { version = 5, driftSeed = 3 };
            data.council.Add(new LeaderSave { id = "retired_wizard", rarity = 2 });
            data.council.Add(new LeaderSave { id = "elder", rarity = 9 });
            DriftProgress drift = new DriftProgress(settings, 1);
            drift.ReadFrom(data);
            Assert.That(drift.Council.Single().Rarity, Is.EqualTo(Rarity.Legendary));
        }

        [Test]
        public void The_save_version_is_at_least_5()
        {
            Assert.That(ColonySaveData.CurrentVersion, Is.GreaterThanOrEqualTo(5));
        }

        // ─── text and the real asset ─────────────────────────────────────

        [Test]
        public void The_Road_So_Far_lists_past_colonies_with_level_terraforming_and_time()
        {
            DriftProgress drift = new DriftProgress(settings, 7);
            drift.Drift(Colony(2, 1, 3900), new[] { L("elder", Rarity.Legendary) });
            string text = DriftPanel.RoadSoFarText(drift, Colony(0));
            StringAssert.Contains("Colony 1: Alpha", text);
            StringAssert.Contains("Village, 1 terraforming done, 1h 5m", text);
            StringAssert.Contains("Colony 2: Beta</b> (here now)", text);
            StringAssert.Contains("+12.5% credits", text);
            StringAssert.Contains("Legendary Elder", text);
            StringAssert.Contains("no drawback", text);
        }

        [Test]
        public void The_real_drift_settings_asset_is_set_up()
        {
            DriftSettings asset = AssetDatabase.LoadAssetAtPath<DriftSettings>(DriftPath);
            Assert.That(asset, Is.Not.Null, $"No drift settings at {DriftPath}");
            Assert.That(asset.MinLevelToDrift, Is.EqualTo(2));
            Assert.That(asset.PlanetNames.Count, Is.GreaterThan(0));
            Assert.That(asset.Council.startingSeats, Is.EqualTo(3));
            Assert.That(asset.Leaders.Select(l => l.id), Is.SupersetOf(new[] { "gardener", "engineer", "explorer", "elder" }));
            foreach (LeaderArchetype a in asset.Leaders)
            {
                Assert.That(new Leader(a, Rarity.Legendary, asset.Council).HasDrawback, Is.False, a.id);
            }
        }
    }
}
