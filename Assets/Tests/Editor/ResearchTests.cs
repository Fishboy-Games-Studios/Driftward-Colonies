/*
╔═ ResearchTests.cs ════════════════════════════════════════════════════════════════════
║  tests · research
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Linq;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Research;
using Driftward.Save;
using Driftward.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests
{
    // The Research Lab: study over time, branch order, special buildings, the
    // community choice, the past-colony bonus, and save data.
    public class ResearchTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";
        private const string ResearchPath = "Assets/Data/ResearchSettings.asset";

        private ResearchSettings settings;
        private DriftSettings driftSettings;

        [SetUp]
        public void SetUp()
        {
            settings = ResearchSettings.CreateDefault();
            driftSettings = DriftSettings.Create(2, new[] { "Alpha", "Beta" }, DriftSettings.DefaultLeaders());
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(settings);
            UnityEngine.Object.DestroyImmediate(driftSettings);
        }

        private static ColonyEconomyModel Colony(int level, double credits = 1e9)
        {
            BuildingCatalog c = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), c.Buildings, c.Rules);
            model.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits, level = level });
            return model;
        }

        private ResearchItem Item(string id) => settings.Find(id);

        // Studies every item in a branch, in order, as fast as possible.
        private void Finish(ResearchLab lab, ColonyEconomyModel model, ResearchBranch branch)
        {
            for (ResearchItem next = lab.NextIn(branch); next != null; next = lab.NextIn(branch))
            {
                Assert.That(lab.TryStart(next, model), Is.True, next.id);
                Assert.That(lab.Advance(next.StudySeconds), Is.SameAs(next));
            }
        }

        // ─── studying ────────────────────────────────────────────────────

        [Test]
        public void The_lab_opens_at_Outpost()
        {
            ResearchLab lab = new ResearchLab(settings);
            Assert.That(lab.IsOpen(Colony(0)), Is.False);
            Assert.That(lab.TryStart(Item("compost_beds"), Colony(0)), Is.False);
            StringAssert.Contains("opens at Outpost", lab.WhyNot(Item("compost_beds"), Colony(0)));
            Assert.That(lab.IsOpen(Colony(1)), Is.True);
        }

        [Test]
        public void Studying_takes_time_and_costs_credits()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1, 1000);
            ResearchItem compost = Item("compost_beds");
            Assert.That(lab.TryStart(compost, model), Is.True);
            Assert.That(model.Credits, Is.EqualTo(1000 - compost.cost).Within(1e-9));
            Assert.That(lab.Advance(compost.StudySeconds / 2), Is.Null);
            Assert.That(lab.CurrentFraction, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(lab.IsDone("compost_beds"), Is.False);
            Assert.That(lab.Advance(compost.StudySeconds / 2), Is.SameAs(compost));
            Assert.That(lab.IsDone("compost_beds"), Is.True);
            Assert.That(lab.Current, Is.Null);
        }

        [Test]
        public void Research_speed_makes_it_faster()
        {
            ResearchLab lab = new ResearchLab(settings);
            ResearchItem compost = Item("compost_beds");
            lab.TryStart(compost, Colony(1));
            Assert.That(lab.SecondsLeft(2), Is.EqualTo(compost.StudySeconds / 2).Within(1e-9));
            Assert.That(lab.Advance(compost.StudySeconds / 2, 2), Is.SameAs(compost));
        }

        [Test]
        public void Without_enough_credits_nothing_starts()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1, 10);
            Assert.That(lab.TryStart(Item("compost_beds"), model), Is.False);
            Assert.That(model.Credits, Is.EqualTo(10).Within(1e-9));
            Assert.That(lab.WhyNot(Item("compost_beds"), model), Is.EqualTo("Not enough credits."));
        }

        [Test]
        public void Items_in_a_branch_go_in_order_and_one_at_a_time()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            Assert.That(lab.TryStart(Item("rain_gardens"), model), Is.False);
            StringAssert.Contains("Compost Beds first", lab.WhyNot(Item("rain_gardens"), model));
            Assert.That(lab.TryStart(Item("compost_beds"), model), Is.True);
            Assert.That(lab.TryStart(Item("shared_kitchens"), model), Is.False, "only one study at a time");
            lab.Advance(1e6);
            Assert.That(lab.TryStart(Item("compost_beds"), model), Is.False, "already studied");
            Assert.That(lab.TryStart(Item("shared_kitchens"), model), Is.True, "other branches are free to start");
        }

        [Test]
        public void Each_branch_has_about_five_items()
        {
            foreach (ResearchBranch b in Enum.GetValues(typeof(ResearchBranch)))
            {
                Assert.That(settings.InBranch(b).Count(), Is.InRange(4, 6), b.ToString());
            }
        }

        // ─── effects and buildings ───────────────────────────────────────

        [Test]
        public void Finished_research_changes_the_colony()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            lab.TryStart(Item("compost_beds"), model);
            lab.Advance(1e6);
            model.SetExtraModifiers(lab.Modifiers());
            Assert.That(model.Modifiers.Output(ResourceType.Harvest), Is.EqualTo(0.15).Within(1e-9));
            Assert.That(model.Modifiers.OutputMultiplier(ResourceType.Harvest), Is.EqualTo(1.15).Within(1e-9));
        }

        [Test]
        public void Extra_modifiers_stack_on_the_council_and_past_colonies()
        {
            BuildingCatalog c = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            ColonyModifiers baseMods = new ColonyModifiers().Add(new ColonyEffect(EffectKind.Credits, 0.2));
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), c.Buildings, c.Rules, baseMods);
            model.SetExtraModifiers(new ColonyModifiers().Add(new ColonyEffect(EffectKind.Credits, 0.1)));
            Assert.That(model.Modifiers.Credits, Is.EqualTo(0.3).Within(1e-9));
            model.SetExtraModifiers(null);
            Assert.That(model.Modifiers.Credits, Is.EqualTo(0.2).Within(1e-9));
        }

        [Test]
        public void Finishing_Nature_and_Discovery_builds_their_buildings()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            Assert.That(lab.SpecialBuildings(), Is.Empty);
            Finish(lab, model, ResearchBranch.Nature);
            Assert.That(lab.IsBranchDone(ResearchBranch.Nature), Is.True);
            Assert.That(lab.SpecialBuildings().Select(b => b.displayName), Is.EqualTo(new[] { "Seed Vault" }));
            Finish(lab, model, ResearchBranch.Discovery);
            Assert.That(lab.SpecialBuildings().Select(b => b.displayName), Is.EqualTo(new[] { "Seed Vault", "Observatory" }));
            // Seed Vault +25% and the Nature items +25% terraforming speed.
            Assert.That(lab.Modifiers().ProjectSpeed, Is.EqualTo(0.5).Within(1e-9));
        }

        [Test]
        public void Star_Charts_unlocks_the_galaxy_map()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            Assert.That(lab.HasUnlock("galaxy_map"), Is.False);
            Finish(lab, model, ResearchBranch.Discovery);
            Assert.That(lab.HasUnlock("galaxy_map"), Is.True);
        }

        [Test]
        public void Community_offers_one_of_three_buildings_once()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            Assert.That(lab.CommunityOffer(), Is.Empty);
            Assert.That(lab.TryChooseCommunityBuilding("market_hall"), Is.False, "not before the branch is done");
            Finish(lab, model, ResearchBranch.Community);
            Assert.That(lab.CommunityOffer().Select(b => b.displayName), Is.EqualTo(new[] { "Festival Square", "Town Library", "Market Hall" }));
            Assert.That(lab.TryChooseCommunityBuilding("nope"), Is.False);
            Assert.That(lab.TryChooseCommunityBuilding("town_library"), Is.True);
            Assert.That(lab.CommunityOffer(), Is.Empty);
            Assert.That(lab.TryChooseCommunityBuilding("market_hall"), Is.False, "only one per colony");
            Assert.That(lab.Modifiers().ResearchSpeed, Is.EqualTo(0.3).Within(1e-9));
        }

        [Test]
        public void Each_community_building_has_its_own_bonus()
        {
            ColonyModifiers M(string id) => new ColonyModifiers().Add(settings.CommunityChoices.Single(b => b.id == id).effects);
            Assert.That(M("festival_square").Happiness, Is.GreaterThan(0));
            Assert.That(M("town_library").ResearchSpeed, Is.GreaterThan(0));
            Assert.That(M("market_hall").Credits, Is.GreaterThan(0));
        }

        [Test]
        public void Council_research_makes_leader_bonuses_bigger()
        {
            DriftProgress drift = new DriftProgress(driftSettings, 3);
            drift.Drift(Colony(2), new[] { new Leader(driftSettings.FindLeader("merchant"), Rarity.Common, driftSettings.Council) });
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            Assert.That(ColonyEconomy.ResearchModifiers(lab, drift).Credits, Is.EqualTo(0).Within(1e-9));
            for (int i = 0; i < 3; i++)
            {
                lab.TryStart(lab.NextIn(ResearchBranch.Community), model);
                lab.Advance(1e6);
            }

            // Town Meetings: +15% of the Merchant's +10% credits.
            Assert.That(ColonyEconomy.ResearchModifiers(lab, drift).Credits, Is.EqualTo(0.015).Within(1e-9));
        }

        [Test]
        public void Research_adds_minigame_frequency_and_research_speed_kinds()
        {
            ColonyModifiers m = new ColonyModifiers().Add(new ColonyEffect(EffectKind.MinigameFrequency, 0.25)).Add(new ColonyEffect(EffectKind.ResearchSpeed, 0.5));
            Assert.That(m.MinigameWaitMultiplier, Is.EqualTo(0.8).Within(1e-9));
            Assert.That(m.ResearchSpeedMultiplier, Is.EqualTo(1.5).Within(1e-9));
            Assert.That(new ColonyEffect(EffectKind.MinigameFrequency, 0.1).Describe(), Is.EqualTo("+10% more minigames"));
        }

        // ─── drifting ────────────────────────────────────────────────────

        [Test]
        public void Finished_research_feeds_the_past_colony_bonus()
        {
            ColonyModifiers none = new PastColony(0, "A", 2, 1, 600).Bonus(driftSettings.Legacy);
            ColonyModifiers studied = new PastColony(0, "A", 2, 1, 600, 10).Bonus(driftSettings.Legacy);
            Assert.That(studied.Credits - none.Credits, Is.EqualTo(0.1).Within(1e-9));
            Assert.That(studied.ResearchSpeed, Is.EqualTo(0.2).Within(1e-9));

            DriftProgress drift = new DriftProgress(driftSettings, 3);
            drift.Drift(Colony(2), null, 7);
            Assert.That(drift.PastColonies.Single().ResearchDone, Is.EqualTo(7));
        }

        [Test]
        public void Research_resets_on_drift_through_a_new_lab()
        {
            // ColonyEconomy makes a new ResearchLab for every colony; a new lab knows nothing.
            ResearchLab lab = new ResearchLab(settings);
            Finish(lab, Colony(1), ResearchBranch.Community);
            lab.TryChooseCommunityBuilding("festival_square");
            ResearchLab next = new ResearchLab(settings);
            Assert.That(next.DoneCount, Is.Zero);
            Assert.That(next.CommunityBuildingId, Is.Empty);
            Assert.That(next.CommunityOffer(), Is.Empty);
        }

        // ─── saving ──────────────────────────────────────────────────────

        [Test]
        public void Research_survives_save_and_load()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            Finish(lab, model, ResearchBranch.Community);
            lab.TryChooseCommunityBuilding("market_hall");
            lab.TryStart(Item("sky_watching"), model);
            lab.Advance(30);

            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            lab.WriteTo(data);
            ResearchLab loaded = new ResearchLab(settings);
            loaded.ReadFrom(JsonUtility.FromJson<ColonySaveData>(JsonUtility.ToJson(data)));

            Assert.That(loaded.DoneCount, Is.EqualTo(5));
            Assert.That(loaded.CommunityBuildingId, Is.EqualTo("market_hall"));
            Assert.That(loaded.Current, Is.SameAs(Item("sky_watching")));
            Assert.That(loaded.Progress, Is.EqualTo(30).Within(1e-9));
            Assert.That(loaded.Modifiers().Credits, Is.EqualTo(lab.Modifiers().Credits).Within(1e-9));
        }

        [Test]
        public void Past_colony_research_survives_save_and_load()
        {
            DriftProgress drift = new DriftProgress(driftSettings, 3);
            drift.Drift(Colony(2), null, 4);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            drift.WriteTo(data);
            DriftProgress loaded = new DriftProgress(driftSettings, 1);
            loaded.ReadFrom(JsonUtility.FromJson<ColonySaveData>(JsonUtility.ToJson(data)));
            Assert.That(loaded.PastColonies.Single().ResearchDone, Is.EqualTo(4));
        }

        [Test]
        public void A_version_5_save_loads_with_no_research()
        {
            const string v5 = "{\"version\":5,\"credits\":500,\"level\":2,\"planetIndex\":1,\"driftSeed\":4," +
                              "\"pastColonies\":[{\"planetIndex\":0,\"planetName\":\"Alpha\",\"levelReached\":3,\"projectsDone\":2,\"secondsPlayed\":900}]}";
            ColonySaveData data = JsonUtility.FromJson<ColonySaveData>(v5);
            ResearchLab lab = new ResearchLab(settings);
            lab.ReadFrom(data);
            DriftProgress drift = new DriftProgress(driftSettings, 1);
            drift.ReadFrom(data);
            Assert.That(lab.DoneCount, Is.Zero);
            Assert.That(lab.Current, Is.Null);
            Assert.That(drift.PastColonies.Single().ResearchDone, Is.Zero);
            Assert.That(drift.PastColonies.Single().LevelReached, Is.EqualTo(3));
        }

        [Test]
        public void Unknown_research_in_a_save_is_dropped()
        {
            ColonySaveData data = new ColonySaveData { version = 6, researchCurrent = "time_travel", communityBuilding = "market_hall" };
            data.researchDone.Add("compost_beds");
            data.researchDone.Add("old_item");
            ResearchLab lab = new ResearchLab(settings);
            lab.ReadFrom(data);
            Assert.That(lab.DoneCount, Is.EqualTo(1));
            Assert.That(lab.Current, Is.Null);
            Assert.That(lab.CommunityBuildingId, Is.Empty, "can't have a community building without finishing Community");
        }

        [Test]
        public void The_save_version_is_at_least_6()
        {
            Assert.That(ColonySaveData.CurrentVersion, Is.GreaterThanOrEqualTo(6));
        }

        // ─── text and the real asset ─────────────────────────────────────

        [Test]
        public void Panel_text_shows_state_cost_and_time()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = Colony(1);
            Assert.That(ResearchPanel.ItemLabel(lab, Item("compost_beds"), model), Is.EqualTo("<b>Compost Beds</b>  100 credits, 1m: +15% Harvest"));
            lab.TryStart(Item("compost_beds"), model);
            lab.Advance(45);
            StringAssert.Contains("studying 50%", ResearchPanel.ItemLabel(lab, Item("compost_beds"), model));
            StringAssert.Contains("Compost Beds 50%", ResearchPanel.ButtonText(lab, model));
            StringAssert.Contains("opens at Outpost", ResearchPanel.ButtonText(lab, Colony(0)));
            StringAssert.Contains("finish to build the Seed Vault", ResearchPanel.BranchTitle(lab, ResearchBranch.Nature));
        }

        [Test]
        public void The_real_research_asset_is_set_up()
        {
            ResearchSettings asset = AssetDatabase.LoadAssetAtPath<ResearchSettings>(ResearchPath);
            Assert.That(asset, Is.Not.Null, $"No research settings at {ResearchPath}");
            Assert.That(asset.Items.Select(i => i.id).Distinct().Count(), Is.EqualTo(asset.Items.Count), "ids are unique");
            Assert.That(asset.NatureBuilding.displayName, Is.EqualTo("Seed Vault"));
            Assert.That(asset.DiscoveryBuilding.displayName, Is.EqualTo("Observatory"));
            Assert.That(asset.CommunityChoices.Count, Is.EqualTo(3));
            foreach (ResearchItem i in asset.Items)
            {
                Assert.That(i.effects, Is.Not.Empty, i.id);
                Assert.That(i.studyMinutes, Is.GreaterThan(0), i.id);
            }
        }
    }
}
