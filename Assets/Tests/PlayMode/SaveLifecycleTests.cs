/*
╔═ SaveLifecycleTests.cs ═══════════════════════════════════════════════════════════════
║  tests · save file
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  PlayMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Driftward.Daily;
using Driftward.Drift;
using Driftward.Economy;
using Driftward.Research;
using Driftward.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Driftward.Tests
{
    /*
    ┏━ SaveLifecycleTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks when a running colony saves and what the next start gets
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   PlayMode, one per run; real save files moved aside per test
    */
    public sealed class SaveLifecycleTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private const double SavedCredits = 1000;
        private const string DamagedSave = "{\"version\":10,\"credits\":12";

        private readonly List<GameObject> colonies = new List<GameObject>();
        private string backupFolder;
        private string clockKey;
        private string clockBefore;

        [SetUp]
        public void MoveTheSaveAside()
        {
#if !UNITY_EDITOR
            Assert.Ignore("Needs the editor to load the settings assets.");
#endif
            string backup = Path.Combine(Application.persistentDataPath, "save-lifecycle-backup");
            // Left by a run that was killed: it may hold the real save, so don't touch anything.
            Assert.That(Directory.Exists(backup), Is.False, $"Move the save files in {backup} back, then delete that folder.");
            Directory.CreateDirectory(backup);
            backupFolder = backup;
            foreach (string file in SaveFiles())
            {
                File.Move(file, Path.Combine(backupFolder, Path.GetFileName(file)));
            }

            // A leftover playtest time skip would shift every time below.
            clockKey = (string)typeof(ColonyEconomy).GetField("PlaytestClockKey", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
            clockBefore = PlayerPrefs.HasKey(clockKey) ? PlayerPrefs.GetString(clockKey) : null;
            PlayerPrefs.DeleteKey(clockKey);
        }

        [TearDown]
        public void PutTheSaveBack()
        {
            if (backupFolder == null)
            {
                return;
            }

            CloseGame();
            foreach (string file in SaveFiles())
            {
                File.Delete(file);
            }

            foreach (string file in Directory.GetFiles(backupFolder))
            {
                File.Move(file, Path.Combine(Application.persistentDataPath, Path.GetFileName(file)));
            }

            Directory.Delete(backupFolder);
            backupFolder = null;
            if (clockBefore != null)
            {
                PlayerPrefs.SetString(clockKey, clockBefore);
            }

            PlayerPrefs.Save();
        }

        // ─── when it saves ───────────────────────────────────────────────

        [UnityTest]
        public IEnumerator It_saves_by_itself_again_and_again_while_playing()
        {
            ColonyEconomy economy = OpenGame(autoSaveInterval: 1);
            for (int round = 1; round <= 2; round++)
            {
                economy.Model.AddCredits(500);
                double atLeast = economy.Credits;
                Assert.That(File.Exists(SaveSystem.DefaultPath), Is.False, "nothing has saved yet");

                yield return WaitForSave(5);

                Assert.That(File.Exists(SaveSystem.DefaultPath), Is.True, $"no autosave in round {round}");
                Assert.That(LoadSave().credits, Is.GreaterThanOrEqualTo(atLeast));
                File.Delete(SaveSystem.DefaultPath);
            }
        }

        [UnityTest]
        public IEnumerator It_does_not_autosave_before_the_interval_is_up()
        {
            OpenGame(autoSaveInterval: 60);

            yield return WaitForSave(1.5f);

            Assert.That(File.Exists(SaveSystem.DefaultPath), Is.False);
        }

        [Test]
        public void Switching_away_from_the_game_saves()
        {
            ColonyEconomy economy = OpenGame();
            economy.Model.AddCredits(500);

            economy.SendMessage("OnApplicationPause", true);

            Assert.That(LoadSave().credits, Is.EqualTo(economy.Credits).Within(1e-6));
        }

        [Test]
        public void Quitting_saves()
        {
            ColonyEconomy economy = OpenGame();
            economy.Model.AddCredits(500);

            economy.SendMessage("OnApplicationQuit");

            Assert.That(LoadSave().credits, Is.EqualTo(economy.Credits).Within(1e-6));
        }

        [Test]
        public void Buying_a_building_saves_it_at_once()
        {
            ColonyEconomy economy = OpenGame();
            economy.Model.AddCredits(1e6);

            Assert.That(economy.TryBuyBuilding(1), Is.True);

            string id = economy.Model.GetDefinition(1).id;
            Assert.That(LoadSave().buildings.Single(b => b.id == id).count, Is.EqualTo(1));
        }

        // ─── starting again ──────────────────────────────────────────────

        [Test]
        public void A_first_start_has_no_offline_earnings()
        {
            ColonyEconomy economy = OpenGame();

            Assert.That(economy.LastOfflineEarnings, Is.EqualTo(0));
            Assert.That(economy.LastOfflineDuration, Is.EqualTo(TimeSpan.Zero));
        }

        [Test]
        public void Starting_again_pays_for_the_time_away()
        {
            WriteSave(TimeSpan.FromHours(2));

            ColonyEconomy economy = OpenGame();

            Assert.That(economy.CreditsPerSecond, Is.GreaterThan(0));
            Assert.That(economy.LastOfflineEarnings, Is.EqualTo(economy.CreditsPerSecond * 7200).Within(1).Percent);
            Assert.That(economy.Credits, Is.EqualTo(SavedCredits + economy.LastOfflineEarnings).Within(1e-6));
            Assert.That(economy.LastOfflineDuration.TotalHours, Is.EqualTo(2).Within(0.01));
        }

        [Test]
        public void Days_away_pay_only_up_to_the_offline_limit()
        {
            WriteSave(TimeSpan.FromDays(3));

            ColonyEconomy economy = OpenGame();

            double limitSeconds = economy.Model.MaxOfflineHours * 3600;
            Assert.That(limitSeconds, Is.LessThan(TimeSpan.FromDays(3).TotalSeconds));
            Assert.That(economy.LastOfflineEarnings, Is.EqualTo(economy.CreditsPerSecond * limitSeconds).Within(1).Percent);
        }

        [Test]
        public void A_clock_moved_back_pays_nothing_and_takes_nothing()
        {
            WriteSave(TimeSpan.FromHours(-5));

            ColonyEconomy economy = OpenGame();

            Assert.That(economy.LastOfflineEarnings, Is.EqualTo(0));
            Assert.That(economy.LastOfflineDuration, Is.EqualTo(TimeSpan.Zero));
            Assert.That(economy.Credits, Is.EqualTo(SavedCredits).Within(1e-6));
        }

        [Test]
        public void The_same_time_away_is_never_paid_twice()
        {
            WriteSave(TimeSpan.FromHours(2));
            ColonyEconomy first = OpenGame();
            double paid = first.LastOfflineEarnings;
            double credits = first.Credits;
            first.SendMessage("OnApplicationQuit");
            CloseGame();

            ColonyEconomy second = OpenGame();

            // Only the moment between the two starts counts as time away.
            Assert.That(second.LastOfflineEarnings, Is.LessThan(paid * 0.01));
            Assert.That(second.Credits, Is.EqualTo(credits + second.LastOfflineEarnings).Within(1e-6));
        }

        [Test]
        public void Research_finishes_while_away()
        {
            WriteSave(TimeSpan.FromHours(2), data => data.researchCurrent = "compost_beds");

            ColonyEconomy economy = OpenGame();

            Assert.That(economy.Research.IsDone("compost_beds"), Is.True);
            Assert.That(economy.Research.Current, Is.Null);
        }

        // ─── back from the background ────────────────────────────────────

        [Test]
        public void Time_in_the_background_is_paid_on_return()
        {
            ColonyEconomy economy = OpenGame();
            bool resumed = false;
            economy.Resumed += () => resumed = true;
            double before = economy.Credits;

            SkipTimeInBackground(economy, TimeSpan.FromHours(2));

            Assert.That(economy.CreditsPerSecond, Is.GreaterThan(0));
            Assert.That(economy.LastOfflineEarnings, Is.EqualTo(economy.CreditsPerSecond * 7200).Within(1).Percent);
            Assert.That(economy.Credits, Is.EqualTo(before + economy.LastOfflineEarnings).Within(1e-6));
            Assert.That(economy.LastOfflineDuration.TotalHours, Is.EqualTo(2).Within(0.01));
            Assert.That(LoadSave().credits, Is.EqualTo(economy.Credits).Within(1e-6), "the pay is saved at once");
            Assert.That(resumed, Is.True, "the HUD is told, so it can say welcome back");
        }

        [Test]
        public void Days_in_the_background_pay_only_up_to_the_offline_limit()
        {
            ColonyEconomy economy = OpenGame();

            SkipTimeInBackground(economy, TimeSpan.FromDays(3));

            double limitSeconds = economy.Model.MaxOfflineHours * 3600;
            Assert.That(economy.LastOfflineEarnings, Is.EqualTo(economy.CreditsPerSecond * limitSeconds).Within(1).Percent);
        }

        [Test]
        public void Time_in_the_background_is_never_paid_twice()
        {
            ColonyEconomy economy = OpenGame();
            SkipTimeInBackground(economy, TimeSpan.FromHours(2));
            double credits = economy.Credits;

            economy.SendMessage("OnApplicationPause", false);

            Assert.That(economy.Credits, Is.EqualTo(credits).Within(1e-6));
        }

        [Test]
        public void Coming_back_after_closing_still_pays_once()
        {
            // Paused, then closed by the phone: the next start pays from the save.
            ColonyEconomy first = OpenGame();
            first.SendMessage("OnApplicationPause", true);
            CloseGame();
            WriteSave(TimeSpan.FromHours(2));

            ColonyEconomy second = OpenGame();
            double credits = second.Credits;
            second.SendMessage("OnApplicationPause", false);

            Assert.That(second.LastOfflineEarnings, Is.GreaterThan(0));
            Assert.That(second.Credits, Is.EqualTo(credits).Within(1e-6), "no pause in this run, so nothing more to pay");
        }

        [Test]
        public void A_clock_moved_back_in_the_background_pays_nothing()
        {
            ColonyEconomy economy = OpenGame();
            double credits = economy.Credits;

            SkipTimeInBackground(economy, TimeSpan.FromHours(-5));

            Assert.That(economy.LastOfflineEarnings, Is.EqualTo(0));
            Assert.That(economy.LastOfflineDuration, Is.EqualTo(TimeSpan.Zero));
            Assert.That(economy.Credits, Is.EqualTo(credits).Within(1e-6));
        }

        // ─── damaged files ───────────────────────────────────────────────

        [Test]
        public void A_damaged_save_starts_fresh_and_later_saves_leave_its_copy_alone()
        {
            File.WriteAllText(SaveSystem.DefaultPath, DamagedSave);

            ColonyEconomy economy = OpenGame();
            economy.SendMessage("OnApplicationQuit");
            CloseGame();
            OpenGame();

            Assert.That(LoadSave(), Is.Not.Null, "the fresh colony saves normally");
            Assert.That(File.ReadAllText(SaveSystem.DefaultPath + SaveSystem.UnreadableSuffix), Is.EqualTo(DamagedSave));
        }

        [Test]
        public void A_save_cut_off_halfway_keeps_the_one_before_it()
        {
            WriteSave(TimeSpan.Zero);
            // What a crash while writing leaves behind.
            File.WriteAllText(SaveSystem.DefaultPath + ".tmp", "{\"version\":10,\"cre");

            ColonyEconomy economy = OpenGame();
            Assert.That(economy.Credits, Is.GreaterThanOrEqualTo(SavedCredits));

            economy.Model.AddCredits(500);
            economy.SaveNow();
            Assert.That(LoadSave().credits, Is.EqualTo(economy.Credits).Within(1e-6), "the leftover file doesn't block the next save");
        }

        // ─── helpers ─────────────────────────────────────────────────────

        private ColonyEconomy OpenGame(float autoSaveInterval = 600)
        {
            // Inactive until its fields are set, because Awake loads the save.
            GameObject colony = new GameObject("Colony");
            colony.SetActive(false);
            colonies.Add(colony);
            ColonyEconomy economy = colony.AddComponent<ColonyEconomy>();
            Set(economy, "catalog", LoadAsset<BuildingCatalog>("BuildingCatalog"));
            Set(economy, "driftSettings", LoadAsset<DriftSettings>("DriftSettings"));
            Set(economy, "researchSettings", LoadAsset<ResearchSettings>("ResearchSettings"));
            Set(economy, "dailySettings", LoadAsset<DailySettings>("DailySettings"));
            Set(economy, "autoSaveInterval", autoSaveInterval);
            colony.SetActive(true);
            return economy;
        }

        private void CloseGame()
        {
            foreach (GameObject colony in colonies)
            {
                Object.DestroyImmediate(colony);
            }

            colonies.Clear();
        }

        private static void WriteSave(TimeSpan ago, Action<ColonySaveData> change = null)
        {
            ColonySaveData data = new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion,
                credits = SavedCredits,
                savedAtUtcTicks = (DateTime.UtcNow - ago).Ticks,
            };
            change?.Invoke(data);
            SaveSystem.Save(data, SaveSystem.DefaultPath);
        }

        // Pauses the app, then winds its pause time back as if it had sat in the background.
        private static void SkipTimeInBackground(ColonyEconomy economy, TimeSpan time)
        {
            economy.SendMessage("OnApplicationPause", true);
            Set(economy, "pausedAtUtc", (DateTime?)(economy.Now - time));
            economy.SendMessage("OnApplicationPause", false);
        }

        private static ColonySaveData LoadSave() => SaveSystem.Load(SaveSystem.DefaultPath);

        private static IEnumerator WaitForSave(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!File.Exists(SaveSystem.DefaultPath) && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        // The save and the copies SaveSystem makes next to it.
        private static string[] SaveFiles() =>
            new[] { "", ".tmp", SaveSystem.UnreadableSuffix }.Select(suffix => SaveSystem.DefaultPath + suffix).Where(File.Exists).ToArray();

        private static void Set(ColonyEconomy economy, string field, object value) =>
            typeof(ColonyEconomy).GetField(field, Private).SetValue(economy, value);

        private static T LoadAsset<T>(string name) where T : ScriptableObject
        {
#if UNITY_EDITOR
            T asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>($"Assets/Data/{name}.asset");
            Assert.That(asset, Is.Not.Null, $"no {name} asset");
            return asset;
#else
            return null;
#endif
        }
    }
}
