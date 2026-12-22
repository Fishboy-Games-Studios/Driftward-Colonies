/*
╔═ SaveFormatTests.cs ══════════════════════════════════════════════════════════════════
║  tests · save file
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      SaveFormatTests   class
║      Loaded            class
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Driftward.Daily;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Onboarding;
using Driftward.Research;
using Driftward.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests
{
    // Real save files from every version of the game, read the way the game
    // reads them on start. A player who skipped updates must keep their colony.
    //
    // When the save format changes: bump ColonySaveData.CurrentVersion, teach
    // the ReadFrom/LoadFrom methods to read the old one, and add a sample for
    // the new version to Samples below, copied from a real save file.
    public class SaveFormatTests
    {
        private const long SavedAt = 639328464000000000; // 2026-12-14 12:00 UTC
        private const int Day = 739963;                   // that day, as DailyRewards counts days

        // ─── samples ─────────────────────────────────────────────────────

        // What each version wrote, field for field. Never edit an old one:
        // players' phones still hold files exactly like these.
        private static readonly Dictionary<int, string> Samples = new Dictionary<int, string>
        {
            [1] = "{\"version\":1,\"credits\":120.5,\"upgradeLevel\":3,\"savedAtUtcTicks\":639328464000000000}",
            [2] = "{\"version\":2,\"credits\":300.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"solar_panel\",\"count\":4},{\"id\":\"hab_dome\",\"count\":2}]," +
                  "\"savedAtUtcTicks\":639328464000000000}",
            [3] = "{\"version\":3,\"credits\":450.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                  "\"savedAtUtcTicks\":639328464000000000}",
            [4] = "{\"version\":4,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                  "\"level\":1,\"projectsDone\":1,\"projectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                  "\"savedAtUtcTicks\":639328464000000000}",
            [5] = "{\"version\":5,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                  "\"level\":1,\"projectsDone\":1,\"projectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                  "\"secondsPlayed\":5400.0,\"planetIndex\":4," +
                  "\"pastColonies\":[{\"planetIndex\":3,\"planetName\":\"Tidewell\",\"levelReached\":2,\"projectsDone\":2,\"secondsPlayed\":3600.0}]," +
                  "\"council\":[{\"id\":\"gardener\",\"rarity\":2},{\"id\":\"engineer\",\"rarity\":4}],\"driftSeed\":1234," +
                  "\"savedAtUtcTicks\":639328464000000000}",
            [6] = "{\"version\":6,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                  "\"level\":1,\"projectsDone\":1,\"projectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                  "\"secondsPlayed\":5400.0,\"planetIndex\":4," +
                  "\"pastColonies\":[{\"planetIndex\":3,\"planetName\":\"Tidewell\",\"levelReached\":2,\"projectsDone\":2,\"secondsPlayed\":3600.0,\"researchDone\":2}]," +
                  "\"council\":[{\"id\":\"gardener\",\"rarity\":2},{\"id\":\"engineer\",\"rarity\":4}],\"driftSeed\":1234," +
                  "\"researchDone\":[\"compost_beds\"],\"researchCurrent\":\"rain_gardens\",\"researchProgress\":30.0,\"communityBuilding\":\"\"," +
                  "\"savedAtUtcTicks\":639328464000000000}",
            [7] = "{\"version\":7,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                  "\"level\":1,\"projectsDone\":1,\"projectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                  "\"secondsPlayed\":5400.0,\"planetIndex\":4," +
                  "\"pastColonies\":[{\"planetIndex\":3,\"planetName\":\"Tidewell\",\"levelReached\":2,\"projectsDone\":2,\"secondsPlayed\":3600.0,\"researchDone\":2}]," +
                  "\"council\":[{\"id\":\"gardener\",\"rarity\":2},{\"id\":\"engineer\",\"rarity\":4}],\"driftSeed\":1234," +
                  "\"researchDone\":[\"compost_beds\"],\"researchCurrent\":\"rain_gardens\",\"researchProgress\":30.0,\"communityBuilding\":\"\"," +
                  "\"dailyLatestSeenUtcTicks\":639328464000000000,\"dailyToday\":739963,\"giftClaimedDay\":739963,\"giftStreak\":3,\"missionDay\":739963," +
                  "\"missions\":[{\"id\":\"buy_10\",\"progress\":4.0,\"claimed\":false},{\"id\":\"play_2\",\"progress\":2.0,\"claimed\":true}]," +
                  "\"savedAtUtcTicks\":639328464000000000}",
            [8] = "{\"version\":8,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                  "\"level\":1,\"projectsDone\":1,\"projectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                  "\"secondsPlayed\":5400.0,\"planetIndex\":4," +
                  "\"pastColonies\":[{\"planetIndex\":3,\"planetName\":\"Tidewell\",\"levelReached\":2,\"projectsDone\":2,\"secondsPlayed\":3600.0,\"researchDone\":2}]," +
                  "\"council\":[{\"id\":\"gardener\",\"rarity\":2},{\"id\":\"engineer\",\"rarity\":4}],\"driftSeed\":1234," +
                  "\"researchDone\":[\"compost_beds\"],\"researchCurrent\":\"rain_gardens\",\"researchProgress\":30.0,\"communityBuilding\":\"\"," +
                  "\"dailyLatestSeenUtcTicks\":639328464000000000,\"dailyToday\":739963,\"giftClaimedDay\":739963,\"giftStreak\":3,\"missionDay\":739963," +
                  "\"missions\":[{\"id\":\"buy_10\",\"progress\":4.0,\"claimed\":false},{\"id\":\"play_2\",\"progress\":2.0,\"claimed\":true}]," +
                  "\"tutorialStep\":2,\"tutorialDone\":false,\"savedAtUtcTicks\":639328464000000000}",
            [9] = "{\"version\":9,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                  "\"upgrades\":[{\"buildingId\":\"sun_catcher\",\"upgradeId\":\"mirror_array\"}]," +
                  "\"level\":1,\"projectsDone\":1,\"projectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                  "\"secondsPlayed\":5400.0,\"planetIndex\":4," +
                  "\"pastColonies\":[{\"planetIndex\":3,\"planetName\":\"Tidewell\",\"levelReached\":2,\"projectsDone\":2,\"secondsPlayed\":3600.0,\"researchDone\":2}]," +
                  "\"council\":[{\"id\":\"gardener\",\"rarity\":2},{\"id\":\"engineer\",\"rarity\":4}],\"driftSeed\":1234," +
                  "\"researchDone\":[\"compost_beds\"],\"researchCurrent\":\"rain_gardens\",\"researchProgress\":30.0,\"communityBuilding\":\"\"," +
                  "\"dailyLatestSeenUtcTicks\":639328464000000000,\"dailyToday\":739963,\"giftClaimedDay\":739963,\"giftStreak\":3,\"missionDay\":739963," +
                  "\"missions\":[{\"id\":\"buy_10\",\"progress\":4.0,\"claimed\":false},{\"id\":\"play_2\",\"progress\":2.0,\"claimed\":true}]," +
                  "\"tutorialStep\":2,\"tutorialDone\":false,\"savedAtUtcTicks\":639328464000000000}",
            [10] = "{\"version\":10,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                   "\"upgrades\":[{\"buildingId\":\"sun_catcher\",\"upgradeId\":\"mirror_array\"}]," +
                   "\"level\":1,\"projectsDone\":1,\"projectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                   "\"secondsPlayed\":5400.0,\"planetIndex\":4," +
                   "\"pastColonies\":[{\"planetIndex\":3,\"planetName\":\"Tidewell\",\"levelReached\":2,\"projectsDone\":2,\"secondsPlayed\":3600.0,\"researchDone\":2}]," +
                   "\"council\":[{\"id\":\"gardener\",\"rarity\":2},{\"id\":\"engineer\",\"rarity\":4}],\"driftSeed\":1234," +
                   "\"researchDone\":[\"compost_beds\"],\"researchCurrent\":\"rain_gardens\",\"researchProgress\":30.0,\"communityBuilding\":\"\"," +
                   "\"dailyLatestSeenUtcTicks\":639328464000000000,\"dailyToday\":739963,\"giftClaimedDay\":739963,\"giftStreak\":3,\"missionDay\":739963," +
                   "\"missions\":[{\"id\":\"buy_10\",\"progress\":4.0,\"claimed\":false},{\"id\":\"play_2\",\"progress\":2.0,\"claimed\":true}]," +
                   "\"tutorialStep\":2,\"tutorialDone\":false,\"introSeen\":true,\"savedAtUtcTicks\":639328464000000000}",
            [11] = "{\"version\":11,\"credits\":800.0,\"upgradeLevel\":0,\"buildings\":[{\"id\":\"sun_catcher\",\"count\":5},{\"id\":\"dew_collector\",\"count\":3}]," +
                   "\"upgrades\":[{\"buildingID\":\"sun_catcher\",\"upgradeID\":\"mirror_array\"}]," +
                   "\"level\":1,\"projectsDone\":1,\"isProjectRunning\":true,\"projectProgress\":12.5,\"crystals\":40,\"sunnySecondsLeft\":300.0," +
                   "\"secondsPlayed\":5400.0,\"planetIndex\":4," +
                   "\"pastColonies\":[{\"planetIndex\":3,\"planetName\":\"Tidewell\",\"levelReached\":2,\"projectsDone\":2,\"secondsPlayed\":3600.0,\"researchDone\":2}]," +
                   "\"council\":[{\"id\":\"gardener\",\"rarity\":2},{\"id\":\"engineer\",\"rarity\":4}],\"driftSeed\":1234," +
                   "\"researchDone\":[\"compost_beds\"],\"researchCurrent\":\"rain_gardens\",\"researchProgress\":30.0,\"communityBuilding\":\"\"," +
                   "\"dailyLatestSeenUtcTicks\":639328464000000000,\"dailyToday\":739963,\"giftClaimedDay\":739963,\"giftStreak\":3,\"missionDay\":739963," +
                   "\"missions\":[{\"id\":\"buy_10\",\"progress\":4.0,\"isClaimed\":false},{\"id\":\"play_2\",\"progress\":2.0,\"isClaimed\":true}]," +
                   "\"tutorialStep\":2,\"isTutorialDone\":false,\"isIntroSeen\":true,\"savedAtUtcTicks\":639328464000000000}",
        };

        private string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "driftward-save-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Every_save_version_has_a_sample()
        {
            for (int version = 1; version <= ColonySaveData.CurrentVersion; version++)
            {
                Assert.That(Samples.ContainsKey(version), $"No sample save for version {version}. Add one to SaveFormatTests.Samples, copied from a real save file.");
            }
        }

        [Test]
        public void Every_sample_says_its_own_version()
        {
            foreach (KeyValuePair<int, string> sample in Samples)
            {
                Assert.That(JsonUtility.FromJson<ColonySaveData>(sample.Value).version, Is.EqualTo(sample.Key));
            }
        }

        // ─── what each version keeps ─────────────────────────────────────

        [Test]
        public void Version_1_refunds_its_upgrades_and_starts_the_new_buildings()
        {
            Loaded game = LoadSample(1);

            Assert.That(game.Model.Credits, Is.EqualTo(120.5 + ColonyEconomyModel.GetVersion1UpgradeRefund(3)).Within(1e-6));
            Assert.That(GetOwned(game.Model, "sun_catcher"), Is.EqualTo(0));
        }

        [Test]
        public void Version_2_buildings_move_to_their_new_names()
        {
            Loaded game = LoadSample(2);

            Assert.That(game.Model.Credits, Is.EqualTo(300).Within(1e-6));
            Assert.That(GetOwned(game.Model, "sun_catcher"), Is.EqualTo(4));
            Assert.That(GetOwned(game.Model, "cozy_home"), Is.EqualTo(2));
        }

        [TestCase(3), TestCase(4), TestCase(5), TestCase(6), TestCase(7), TestCase(8), TestCase(9), TestCase(10), TestCase(11)]
        public void Buildings_are_kept(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(GetOwned(game.Model, "sun_catcher"), Is.EqualTo(5));
            Assert.That(GetOwned(game.Model, "dew_collector"), Is.EqualTo(3));
        }

        [TestCase(4), TestCase(5), TestCase(6), TestCase(7), TestCase(8), TestCase(9), TestCase(10), TestCase(11)]
        public void Terraforming_and_Crystals_are_kept_from_version_4(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Model.Level, Is.GreaterThanOrEqualTo(1));
            Assert.That(game.Model.ProjectsDone, Is.EqualTo(1));
            Assert.That(game.Model.IsProjectRunning, Is.True);
            Assert.That(game.Model.ProjectProgress, Is.EqualTo(12.5).Within(1e-6));
            Assert.That(game.Model.Crystals, Is.EqualTo(40));
            Assert.That(game.Model.SunnySecondsLeft, Is.EqualTo(300).Within(1e-6));
        }

        [TestCase(1), TestCase(2), TestCase(3)]
        public void Saves_before_version_4_have_no_Crystals(int version)
        {
            Assert.That(LoadSample(version).Model.Crystals, Is.EqualTo(0));
        }

        [TestCase(5), TestCase(6), TestCase(7), TestCase(8), TestCase(9), TestCase(10), TestCase(11)]
        public void Drifting_and_the_council_are_kept_from_version_5(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Drift.PlanetIndex, Is.EqualTo(4));
            Assert.That(game.Drift.Seed, Is.EqualTo(1234));
            Assert.That(game.Model.SecondsPlayed, Is.EqualTo(5400).Within(1e-6));
            Assert.That(game.Drift.PastColonies.Count, Is.EqualTo(1));
            Assert.That(game.Drift.PastColonies[0].PlanetName, Is.EqualTo("Tidewell"));
            Assert.That(game.Drift.PastColonies[0].LevelReached, Is.EqualTo(2));
            Assert.That(game.Drift.PastColonies[0].ResearchDone, Is.EqualTo(version >= 6 ? 2 : 0));
            Assert.That(game.Drift.Council.Select(l => l.ID), Is.EqualTo(new[] { "gardener", "engineer" }));
            Assert.That(game.Drift.Council.Select(l => (int)l.Rarity), Is.EqualTo(new[] { 2, 4 }));
        }

        [TestCase(1), TestCase(4)]
        public void Saves_before_version_5_start_on_the_first_planet(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Drift.PlanetIndex, Is.EqualTo(0));
            Assert.That(game.Drift.PastColonies, Is.Empty);
            Assert.That(game.Drift.Council, Is.Empty);
        }

        [TestCase(6), TestCase(7), TestCase(8), TestCase(9), TestCase(10), TestCase(11)]
        public void Research_is_kept_from_version_6(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Research.IsDone("compost_beds"), Is.True);
            Assert.That(game.Research.Current, Is.Not.Null);
            Assert.That(game.Research.Current.id, Is.EqualTo("rain_gardens"));
            Assert.That(game.Research.Progress, Is.EqualTo(Math.Min(30, game.Research.Current.StudySeconds)).Within(1e-6));
        }

        [TestCase(5)]
        public void Saves_before_version_6_have_no_research(int version)
        {
            Assert.That(LoadSample(version).Research.DoneCount, Is.EqualTo(0));
        }

        [TestCase(7), TestCase(8), TestCase(9), TestCase(10), TestCase(11)]
        public void Daily_gift_and_missions_are_kept_from_version_7(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Daily.GiftClaimedDay, Is.EqualTo(Day));
            Assert.That(game.Daily.Streak, Is.EqualTo(3));
            Assert.That(game.Daily.Missions.Select(m => m.Definition.id), Is.EqualTo(new[] { "buy_10", "play_2" }));
            Assert.That(game.Daily.Missions[0].Progress, Is.EqualTo(4).Within(1e-6));
        }

        [TestCase(6)]
        public void Saves_before_version_7_have_no_daily_history(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Daily.GiftClaimedDay, Is.EqualTo(-1));
            Assert.That(game.Daily.Missions, Is.Empty);
        }

        [TestCase(8), TestCase(9), TestCase(10), TestCase(11)]
        public void The_tutorial_step_is_kept_from_version_8(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Tutorial.IsDone, Is.False);
            Assert.That((int)game.Tutorial.Step, Is.EqualTo(2));
        }

        [TestCase(1), TestCase(7)]
        public void Players_from_before_the_tutorial_skip_it(int version)
        {
            Assert.That(LoadSample(version).Tutorial.IsDone, Is.True);
        }

        [TestCase(9), TestCase(10), TestCase(11)]
        public void Building_upgrades_are_kept_from_version_9(int version)
        {
            Loaded game = LoadSample(version);

            Assert.That(game.Model.GetChosenUpgrade(FindIndex(game.Model, "sun_catcher"))?.id, Is.EqualTo("mirror_array"));
        }

        [TestCase(1), TestCase(9), TestCase(10), TestCase(11)]
        public void Players_from_before_the_story_or_who_read_it_skip_it(int version)
        {
            Assert.That(LoadSample(version).Intro.IsSeen, Is.True);
        }

        // ─── writing ─────────────────────────────────────────────────────

        [Test]
        public void A_current_save_reads_back_exactly_as_it_was_written()
        {
            Loaded game = LoadSample(ColonySaveData.CurrentVersion);
            string first = Write(game);

            string second = Write(Load(first));

            Assert.That(second, Is.EqualTo(first));
            Assert.That(JsonUtility.FromJson<ColonySaveData>(first).version, Is.EqualTo(ColonySaveData.CurrentVersion));
        }

        [TestCase(1), TestCase(5), TestCase(9)]
        public void An_old_save_is_written_back_at_the_current_version(int version)
        {
            ColonySaveData written = JsonUtility.FromJson<ColonySaveData>(Write(LoadSample(version)));

            Assert.That(written.version, Is.EqualTo(ColonySaveData.CurrentVersion));
        }

        // ─── files it can't trust ────────────────────────────────────────

        [Test]
        public void A_missing_save_is_a_fresh_start()
        {
            Assert.That(SaveSystem.Load(Path.Combine(folder, SaveSystem.FileName)), Is.Null);
            Assert.That(Directory.GetFiles(folder), Is.Empty);
        }

        [TestCase("{oops")]
        [TestCase("")]
        [TestCase("{}")]
        public void An_unreadable_save_starts_fresh_but_keeps_a_copy(string contents)
        {
            string path = Path.Combine(folder, SaveSystem.FileName);
            File.WriteAllText(path, contents);

            ColonySaveData data = SaveSystem.Load(path);

            Assert.That(data, Is.Null);
            Assert.That(File.ReadAllText(path + SaveSystem.UnreadableSuffix), Is.EqualTo(contents));
        }

        [Test]
        public void A_save_from_a_newer_build_loads_and_keeps_the_original()
        {
            string path = Path.Combine(folder, SaveSystem.FileName);
            int newer = ColonySaveData.CurrentVersion + 2;
            string json = $"{{\"version\":{newer},\"credits\":77.0,\"someFutureField\":5}}";
            File.WriteAllText(path, json);

            ColonySaveData data = SaveSystem.Load(path);

            Assert.That(data, Is.Not.Null);
            Assert.That(data.credits, Is.EqualTo(77).Within(1e-6));
            Assert.That(File.ReadAllText(SaveSystem.GetNewerCopyPath(path, newer)), Is.EqualTo(json));
        }

        [Test]
        public void A_current_save_leaves_no_copies()
        {
            string path = Path.Combine(folder, SaveSystem.FileName);
            File.WriteAllText(path, Samples[ColonySaveData.CurrentVersion]);

            Assert.That(SaveSystem.Load(path), Is.Not.Null);
            Assert.That(Directory.GetFiles(folder), Has.Length.EqualTo(1));
        }

        // ─── helpers ─────────────────────────────────────────────────────

        /*
        ┏━ Loaded ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  everything the game rebuilds from one save
        ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Model      ColonyEconomyModel
        ┃      Drift      DriftProgress
        ┃      Research   ResearchLab
        ┃      Daily      DailyRewards
        ┃      Tutorial   Tutorial
        ┃      Intro      StoryIntro
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      SaveFormatTests.Load   one per test
        */
        private sealed class Loaded
        {
            public ColonyEconomyModel Model;
            public DriftProgress Drift;
            public ResearchLab Research;
            public DailyRewards Daily;
            public Tutorial Tutorial;
            public StoryIntro Intro;
        }

        private Loaded LoadSample(int version) => Load(Samples[version]);

        /*
        ┌─ SaveFormatTests ───────────────────────────────
        │  reads a save file in the order ColonyEconomy.Awake does
        ├─ example ───────────────────────────────────────
        │      Samples[5]  →  colony on planet 4, two leaders
        */
        private Loaded Load(string json)
        {
            string path = Path.Combine(folder, SaveSystem.FileName);
            File.WriteAllText(path, json);
            ColonySaveData save = SaveSystem.Load(path);
            Assert.That(save, Is.Not.Null, "The save didn't load.");

            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            Loaded game = new Loaded
            {
                Drift = new DriftProgress(AssetDatabase.LoadAssetAtPath<DriftSettings>("Assets/Data/DriftSettings.asset")),
                Daily = new DailyRewards(AssetDatabase.LoadAssetAtPath<DailySettings>("Assets/Data/DailySettings.asset")),
                Research = new ResearchLab(AssetDatabase.LoadAssetAtPath<ResearchSettings>("Assets/Data/ResearchSettings.asset")),
                Tutorial = new Tutorial(),
                Intro = new StoryIntro(),
            };
            game.Drift.ReadFrom(save);
            game.Daily.ReadFrom(save);
            game.Tutorial.ReadFrom(save);
            game.Intro.ReadFrom(save);
            game.Model = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules, game.Drift.GetModifiers(), game.Drift.Planet);
            game.Research.ReadFrom(save);
            game.Model.SetExtraModifiers(ColonyEconomy.GetResearchModifiers(game.Research, game.Drift));
            game.Model.LoadFrom(save);
            return game;
        }

        private static string Write(Loaded game)
        {
            ColonySaveData data = game.Model.CreateSaveData(new DateTime(SavedAt, DateTimeKind.Utc));
            game.Drift.WriteTo(data);
            game.Research.WriteTo(data);
            game.Daily.WriteTo(data);
            game.Tutorial.WriteTo(data);
            game.Intro.WriteTo(data);
            return JsonUtility.ToJson(data);
        }

        private static int FindIndex(ColonyEconomyModel model, string id)
        {
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.GetDefinition(i).id == id)
                {
                    return i;
                }
            }

            Assert.Fail($"No building {id} in the catalog.");
            return -1;
        }

        private static int GetOwned(ColonyEconomyModel model, string id) => model.GetOwned(FindIndex(model, id));
    }
}
