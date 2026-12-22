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
    /*
    ┏━ ResearchTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the Research Lab: study, branches, special buildings, saves
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class ResearchTests
    {
        private const string CatalogPath = "Assets/Data/BuildingCatalog.asset";
        private const string ResearchPath = "Assets/Data/ResearchSettings.asset";
        private const string Version5Save = "{\"version\":5,\"credits\":500,\"level\":2,\"planetIndex\":1,\"driftSeed\":4," +
                                            "\"pastColonies\":[{\"planetIndex\":0,\"planetName\":\"Alpha\",\"levelReached\":3,\"projectsDone\":2,\"secondsPlayed\":900}]}";

        private ResearchSettings settings;
        private DriftSettings driftSettings;

        [SetUp]
        public void SetUp()
        {
            settings = ResearchSettings.CreateDefault();
            driftSettings = DriftSettings.Create(2, new[] { "Alpha", "Beta" }, DriftSettings.CreateDefaultLeaders());
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(settings);
            UnityEngine.Object.DestroyImmediate(driftSettings);
        }

        private static ColonyEconomyModel MakeColony(int level, double credits = 1e9)
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules);
            model.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = credits, level = level });
            return model;
        }

        private ResearchItem FindItem(string id) => settings.Find(id);

        // Studies every item in a branch, in order, as fast as possible.
        private void RunWholeBranch(ResearchLab lab, ColonyEconomyModel model, ResearchBranch branch)
        {
            for (ResearchItem next = lab.FindNextInBranch(branch); next != null; next = lab.FindNextInBranch(branch))
            {
                Assert.That(lab.TryStart(next, model), Is.True, next.id);
                Assert.That(lab.TickStudy(next.StudySeconds), Is.SameAs(next));
            }
        }

        // ─── studying ────────────────────────────────────────────────────

        [Test]
        public void The_lab_opens_at_Outpost()
        {
            ResearchLab lab = new ResearchLab(settings);
            Assert.That(lab.IsOpen(MakeColony(0)), Is.False);
            Assert.That(lab.TryStart(FindItem("compost_beds"), MakeColony(0)), Is.False);
            StringAssert.Contains("opens at Outpost", lab.DescribeWhyBlocked(FindItem("compost_beds"), MakeColony(0)));
            Assert.That(lab.IsOpen(MakeColony(1)), Is.True);
        }

        [Test]
        public void Studying_takes_time_and_costs_credits()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1, 1000);
            ResearchItem compost = FindItem("compost_beds");
            Assert.That(lab.TryStart(compost, model), Is.True);
            Assert.That(model.Credits, Is.EqualTo(1000 - compost.cost).Within(1e-9));
            Assert.That(lab.TickStudy(compost.StudySeconds / 2), Is.Null);
            Assert.That(lab.CurrentFraction, Is.EqualTo(0.5).Within(1e-9));
            Assert.That(lab.IsDone("compost_beds"), Is.False);
            Assert.That(lab.TickStudy(compost.StudySeconds / 2), Is.SameAs(compost));
            Assert.That(lab.IsDone("compost_beds"), Is.True);
            Assert.That(lab.Current, Is.Null);
        }

        [Test]
        public void Research_speed_makes_it_faster()
        {
            ResearchLab lab = new ResearchLab(settings);
            ResearchItem compost = FindItem("compost_beds");
            lab.TryStart(compost, MakeColony(1));
            Assert.That(lab.GetSecondsLeft(2), Is.EqualTo(compost.StudySeconds / 2).Within(1e-9));
            Assert.That(lab.TickStudy(compost.StudySeconds / 2, 2), Is.SameAs(compost));
        }

        [Test]
        public void Without_enough_credits_nothing_starts()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1, 10);
            Assert.That(lab.TryStart(FindItem("compost_beds"), model), Is.False);
            Assert.That(model.Credits, Is.EqualTo(10).Within(1e-9));
            Assert.That(lab.DescribeWhyBlocked(FindItem("compost_beds"), model), Is.EqualTo("Not enough credits."));
        }

        [Test]
        public void Items_in_a_branch_go_in_order_and_one_at_a_time()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1);
            Assert.That(lab.TryStart(FindItem("rain_gardens"), model), Is.False);
            StringAssert.Contains("Compost Beds first", lab.DescribeWhyBlocked(FindItem("rain_gardens"), model));
            Assert.That(lab.TryStart(FindItem("compost_beds"), model), Is.True);
            Assert.That(lab.TryStart(FindItem("shared_kitchens"), model), Is.False, "only one study at a time");
            lab.TickStudy(1e6);
            Assert.That(lab.TryStart(FindItem("compost_beds"), model), Is.False, "already studied");
            Assert.That(lab.TryStart(FindItem("shared_kitchens"), model), Is.True, "other branches are free to start");
        }

        [Test]
        public void Each_branch_has_about_five_items()
        {
            foreach (ResearchBranch branch in Enum.GetValues(typeof(ResearchBranch)))
            {
                Assert.That(settings.GetItemsInBranch(branch).Count(), Is.InRange(4, 6), branch.ToString());
            }
        }

        // ─── effects and buildings ───────────────────────────────────────

        [Test]
        public void Finished_research_changes_the_colony()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1);
            lab.TryStart(FindItem("compost_beds"), model);
            lab.TickStudy(1e6);
            model.SetExtraModifiers(lab.GetModifiers());
            Assert.That(model.Modifiers.GetOutput(ResourceType.Harvest), Is.EqualTo(0.15).Within(1e-9));
            Assert.That(model.Modifiers.GetOutputMultiplier(ResourceType.Harvest), Is.EqualTo(1.15).Within(1e-9));
        }

        [Test]
        public void Extra_modifiers_stack_on_the_council_and_past_colonies()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>(CatalogPath);
            ColonyModifiers baseMods = new ColonyModifiers().Add(new ColonyEffect(EffectKind.Credits, 0.2));
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules, baseMods);
            model.SetExtraModifiers(new ColonyModifiers().Add(new ColonyEffect(EffectKind.Credits, 0.1)));
            Assert.That(model.Modifiers.Credits, Is.EqualTo(0.3).Within(1e-9));
            model.SetExtraModifiers(null);
            Assert.That(model.Modifiers.Credits, Is.EqualTo(0.2).Within(1e-9));
        }

        [Test]
        public void Finishing_Nature_and_Discovery_builds_their_buildings()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1);
            Assert.That(lab.GetSpecialBuildings(), Is.Empty);
            RunWholeBranch(lab, model, ResearchBranch.Nature);
            Assert.That(lab.IsBranchDone(ResearchBranch.Nature), Is.True);
            Assert.That(lab.GetSpecialBuildings().Select(b => b.displayName), Is.EqualTo(new[] { "Seed Vault" }));
            RunWholeBranch(lab, model, ResearchBranch.Discovery);
            Assert.That(lab.GetSpecialBuildings().Select(b => b.displayName), Is.EqualTo(new[] { "Seed Vault", "Observatory" }));
            // Seed Vault +25% and the Nature items +25% terraforming speed.
            Assert.That(lab.GetModifiers().ProjectSpeed, Is.EqualTo(0.5).Within(1e-9));
        }

        [Test]
        public void Star_Charts_unlocks_the_galaxy_map()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1);
            Assert.That(lab.HasUnlock("galaxy_map"), Is.False);
            RunWholeBranch(lab, model, ResearchBranch.Discovery);
            Assert.That(lab.HasUnlock("galaxy_map"), Is.True);
        }

        [Test]
        public void Community_offers_one_of_three_buildings_once()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1);
            Assert.That(lab.GetCommunityOffer(), Is.Empty);
            Assert.That(lab.TryChooseCommunityBuilding("market_hall"), Is.False, "not before the branch is done");
            RunWholeBranch(lab, model, ResearchBranch.Community);
            Assert.That(lab.GetCommunityOffer().Select(b => b.displayName), Is.EqualTo(new[] { "Festival Square", "Town Library", "Market Hall" }));
            Assert.That(lab.TryChooseCommunityBuilding("nope"), Is.False);
            Assert.That(lab.TryChooseCommunityBuilding("town_library"), Is.True);
            Assert.That(lab.GetCommunityOffer(), Is.Empty);
            Assert.That(lab.TryChooseCommunityBuilding("market_hall"), Is.False, "only one per colony");
            Assert.That(lab.GetModifiers().ResearchSpeed, Is.EqualTo(0.3).Within(1e-9));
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
            drift.TryDrift(MakeColony(2), new[] { new Leader(driftSettings.FindLeader("merchant"), Rarity.Common, driftSettings.Council) });
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1);
            Assert.That(ColonyEconomy.GetResearchModifiers(lab, drift).Credits, Is.EqualTo(0).Within(1e-9));
            for (int i = 0; i < 3; i++)
            {
                lab.TryStart(lab.FindNextInBranch(ResearchBranch.Community), model);
                lab.TickStudy(1e6);
            }

            // Town Meetings: +15% of the Merchant's +10% credits.
            Assert.That(ColonyEconomy.GetResearchModifiers(lab, drift).Credits, Is.EqualTo(0.015).Within(1e-9));
        }

        [Test]
        public void Research_adds_minigame_frequency_and_research_speed_kinds()
        {
            ColonyModifiers modifiers = new ColonyModifiers().Add(new ColonyEffect(EffectKind.MinigameFrequency, 0.25)).Add(new ColonyEffect(EffectKind.ResearchSpeed, 0.5));
            Assert.That(modifiers.MinigameWaitMultiplier, Is.EqualTo(0.8).Within(1e-9));
            Assert.That(modifiers.ResearchSpeedMultiplier, Is.EqualTo(1.5).Within(1e-9));
            Assert.That(new ColonyEffect(EffectKind.MinigameFrequency, 0.1).Describe(), Is.EqualTo("+10% more minigames"));
        }

        // ─── drifting ────────────────────────────────────────────────────

        [Test]
        public void Finished_research_feeds_the_past_colony_bonus()
        {
            ColonyModifiers none = new PastColony(0, "A", 2, 1, 600).GetBonus(driftSettings.Legacy);
            ColonyModifiers studied = new PastColony(0, "A", 2, 1, 600, 10).GetBonus(driftSettings.Legacy);
            Assert.That(studied.Credits - none.Credits, Is.EqualTo(0.1).Within(1e-9));
            Assert.That(studied.ResearchSpeed, Is.EqualTo(0.2).Within(1e-9));

            DriftProgress drift = new DriftProgress(driftSettings, 3);
            drift.TryDrift(MakeColony(2), null, 7);
            Assert.That(drift.PastColonies.Single().ResearchDone, Is.EqualTo(7));
        }

        [Test]
        public void Research_resets_on_drift_through_a_new_lab()
        {
            // ColonyEconomy makes a new ResearchLab for every colony; a new lab knows nothing.
            ResearchLab lab = new ResearchLab(settings);
            RunWholeBranch(lab, MakeColony(1), ResearchBranch.Community);
            lab.TryChooseCommunityBuilding("festival_square");
            ResearchLab next = new ResearchLab(settings);
            Assert.That(next.DoneCount, Is.Zero);
            Assert.That(next.CommunityBuildingID, Is.Empty);
            Assert.That(next.GetCommunityOffer(), Is.Empty);
        }

        // ─── saving ──────────────────────────────────────────────────────

        [Test]
        public void Research_survives_save_and_load()
        {
            ResearchLab lab = new ResearchLab(settings);
            ColonyEconomyModel model = MakeColony(1);
            RunWholeBranch(lab, model, ResearchBranch.Community);
            lab.TryChooseCommunityBuilding("market_hall");
            lab.TryStart(FindItem("sky_watching"), model);
            lab.TickStudy(30);

            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            lab.WriteTo(data);
            ResearchLab loaded = new ResearchLab(settings);
            loaded.ReadFrom(JsonUtility.FromJson<ColonySaveData>(JsonUtility.ToJson(data)));

            Assert.That(loaded.DoneCount, Is.EqualTo(5));
            Assert.That(loaded.CommunityBuildingID, Is.EqualTo("market_hall"));
            Assert.That(loaded.Current, Is.SameAs(FindItem("sky_watching")));
            Assert.That(loaded.Progress, Is.EqualTo(30).Within(1e-9));
            Assert.That(loaded.GetModifiers().Credits, Is.EqualTo(lab.GetModifiers().Credits).Within(1e-9));
        }

        [Test]
        public void Past_colony_research_survives_save_and_load()
        {
            DriftProgress drift = new DriftProgress(driftSettings, 3);
            drift.TryDrift(MakeColony(2), null, 4);
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            drift.WriteTo(data);
            DriftProgress loaded = new DriftProgress(driftSettings, 1);
            loaded.ReadFrom(JsonUtility.FromJson<ColonySaveData>(JsonUtility.ToJson(data)));
            Assert.That(loaded.PastColonies.Single().ResearchDone, Is.EqualTo(4));
        }

        [Test]
        public void A_version_5_save_loads_with_no_research()
        {
            ColonySaveData data = JsonUtility.FromJson<ColonySaveData>(Version5Save);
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
            Assert.That(lab.CommunityBuildingID, Is.Empty, "can't have a community building without finishing Community");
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
            ColonyEconomyModel model = MakeColony(1);
            Assert.That(ResearchPanel.FormatItemLabel(lab, FindItem("compost_beds"), model), Is.EqualTo("<b>Compost Beds</b>  100 credits, 1m: +15% Harvest"));
            lab.TryStart(FindItem("compost_beds"), model);
            lab.TickStudy(45);
            StringAssert.Contains("studying 50%", ResearchPanel.FormatItemLabel(lab, FindItem("compost_beds"), model));
            StringAssert.Contains("Compost Beds 50%", ResearchPanel.FormatButtonText(lab, model));
            StringAssert.Contains("opens at Outpost", ResearchPanel.FormatButtonText(lab, MakeColony(0)));
            StringAssert.Contains("finish to build the Seed Vault", ResearchPanel.FormatBranchTitle(lab, ResearchBranch.Nature));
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
