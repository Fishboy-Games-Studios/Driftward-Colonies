/*
╔═ SettingsTests.cs ════════════════════════════════════════════════════════════════════
║  tests · settings
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Linq;
using System.Reflection;
using Driftward.Economy;
using Driftward.Save;
using Driftward.Settings;
using Driftward.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests
{
    // The Settings screen: device volumes, version info and resetting progress.
    public class SettingsTests
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private DeviceSettings savedCurrent;
        private GameObject go;

        [SetUp]
        public void SetUp()
        {
            savedCurrent = DeviceSettings.Current;
            DeviceSettings.Current = new DeviceSettings(new MemoryStore());
        }

        [TearDown]
        public void TearDown()
        {
            DeviceSettings.Current = savedCurrent;
            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
        }

        // ─── volume ──────────────────────────────────────────────────────

        [Test]
        public void Volumes_start_at_their_defaults()
        {
            var d = new DeviceSettings(new MemoryStore());

            Assert.That(d.MusicVolume, Is.EqualTo(DeviceSettings.DefaultMusic));
            Assert.That(d.SoundVolume, Is.EqualTo(DeviceSettings.DefaultSound));
        }

        [Test]
        public void Volumes_are_kept_on_the_device()
        {
            var store = new MemoryStore();
            new DeviceSettings(store).SetVolume(AudioChannel.Music, 0.3f);
            new DeviceSettings(store).SetVolume(AudioChannel.Sound, 0.6f);

            var later = new DeviceSettings(store);
            Assert.That(later.MusicVolume, Is.EqualTo(0.3f).Within(1e-5));
            Assert.That(later.SoundVolume, Is.EqualTo(0.6f).Within(1e-5));
        }

        [Test]
        public void Volumes_stay_between_0_and_1()
        {
            var d = new DeviceSettings(new MemoryStore());
            d.SetVolume(AudioChannel.Music, 4);
            d.SetVolume(AudioChannel.Sound, -2);

            Assert.That(d.MusicVolume, Is.EqualTo(1));
            Assert.That(d.SoundVolume, Is.EqualTo(0));

            var store = new MemoryStore();
            store.SetFloat(DeviceSettings.MusicKey, float.NaN);
            Assert.That(new DeviceSettings(store).MusicVolume, Is.EqualTo(0), "a broken stored value is treated as off");
        }

        [Test]
        public void Nudging_moves_by_tenths_and_stops_at_the_ends()
        {
            var d = new DeviceSettings(new MemoryStore());
            d.Nudge(AudioChannel.Music, -1);
            Assert.That(d.MusicVolume, Is.EqualTo(0.7f).Within(1e-5));

            for (int i = 0; i < 20; i++)
            {
                d.Nudge(AudioChannel.Music, -1);
            }

            Assert.That(d.MusicVolume, Is.EqualTo(0));
            d.Nudge(AudioChannel.Sound, 1);
            Assert.That(d.SoundVolume, Is.EqualTo(1));
        }

        [Test]
        public void A_change_tells_listeners_once_and_a_no_op_does_not()
        {
            var d = new DeviceSettings(new MemoryStore());
            int changes = 0;
            d.Changed += () => changes++;

            d.SetVolume(AudioChannel.Sound, 0.5f);
            d.SetVolume(AudioChannel.Sound, 0.5f);

            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void Volumes_are_not_part_of_the_colony_save()
        {
            var names = typeof(ColonySaveData).GetFields().Select(f => f.Name.ToLowerInvariant());
            Assert.That(names.Any(n => n.Contains("volume") || n.Contains("music") || n.Contains("sound")), Is.False);
        }

        [Test]
        public void An_audio_source_follows_its_channel()
        {
            go = new GameObject("Music");
            var source = go.AddComponent<AudioSource>();
            source.volume = 0.5f;
            var hook = go.AddComponent<AudioVolumeHook>();
            var so = new SerializedObject(hook);
            so.FindProperty("channel").enumValueIndex = (int)AudioChannel.Music;
            so.ApplyModifiedPropertiesWithoutUndo();
            Call(hook, "Awake");
            Call(hook, "OnEnable");

            Assert.That(source.volume, Is.EqualTo(0.5f * DeviceSettings.DefaultMusic).Within(1e-5));
            DeviceSettings.Current.SetVolume(AudioChannel.Music, 0.2f);
            Assert.That(source.volume, Is.EqualTo(0.1f).Within(1e-5));
            DeviceSettings.Current.SetVolume(AudioChannel.Sound, 0f);
            Assert.That(source.volume, Is.EqualTo(0.1f).Within(1e-5), "sound volume doesn't touch music");

            Call(hook, "OnDisable");
            DeviceSettings.Current.SetVolume(AudioChannel.Music, 1f);
            Assert.That(source.volume, Is.EqualTo(0.1f).Within(1e-5), "a disabled hook stops listening");
        }

        // ─── text ────────────────────────────────────────────────────────

        [Test]
        public void Volume_text_shows_percent_or_off()
        {
            Assert.That(SettingsPanel.VolumeText(AudioChannel.Music, 0.8f), Is.EqualTo("Music: 80%"));
            Assert.That(SettingsPanel.VolumeText(AudioChannel.Sound, 0f), Is.EqualTo("Sound: Off"));
        }

        [Test]
        public void Version_text_shows_the_game_and_save_versions()
        {
            string text = SettingsPanel.VersionText("0.1.0", ColonySaveData.CurrentVersion);

            Assert.That(text, Does.Contain("0.1.0"));
            Assert.That(text, Does.Contain($"Save format {ColonySaveData.CurrentVersion}"));
            Assert.That(SettingsPanel.VersionText("", 7), Does.Contain("?"));
        }

        [Test]
        public void The_game_version_is_set()
        {
            Assert.That(Application.version, Is.Not.Empty);
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo(Application.version));
        }

        [Test]
        public void The_reset_warning_says_it_cannot_be_undone()
        {
            Assert.That(SettingsPanel.ResetWarning, Does.Contain("can't be undone"));
            Assert.That(SettingsPanel.ResetWarning, Does.Contain("Crystals"));
        }

        // ─── reset ───────────────────────────────────────────────────────

        private ColonyEconomy Economy()
        {
            go = new GameObject("Colony");
            var economy = go.AddComponent<ColonyEconomy>();
            var so = new SerializedObject(economy);
            so.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            so.FindProperty("driftSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/DriftSettings.asset");
            so.FindProperty("researchSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/ResearchSettings.asset");
            so.FindProperty("dailySettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/DailySettings.asset");
            so.FindProperty("useSaveFile").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            Call(economy, "Awake");
            Assert.That(economy.Drift, Is.Not.Null);
            Assert.That(economy.Research, Is.Not.Null);
            Assert.That(economy.Daily, Is.Not.Null);
            return economy;
        }

        // A colony one drift in, with Crystals and a claimed gift.
        private static void PlayAWhile(ColonyEconomy economy)
        {
            economy.Model.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = 1e6, level = 3, projectsDone = 2 });
            Assert.That(economy.TryDrift(null), Is.True);
            economy.Model.AddCrystals(80);
            economy.ClaimDailyGift();
            economy.TryBuyBuilding(0);
        }

        [Test]
        public void Resetting_starts_over_from_the_first_planet()
        {
            ColonyEconomy economy = Economy();
            double startCredits = economy.Model.Credits;
            PlayAWhile(economy);
            int resets = 0;
            economy.ProgressReset += () => resets++;

            economy.ResetProgress();

            Assert.That(resets, Is.EqualTo(1));
            Assert.That(economy.Drift.PastColonies, Is.Empty);
            Assert.That(economy.Drift.PlanetIndex, Is.EqualTo(0));
            Assert.That(economy.Model.Crystals, Is.EqualTo(0));
            Assert.That(economy.Model.Level, Is.EqualTo(0));
            Assert.That(economy.Model.Credits, Is.EqualTo(startCredits));
            Assert.That(economy.Research.DoneCount, Is.EqualTo(0));
            Assert.That(economy.Daily.GiftReady, Is.True, "the daily streak starts over too");
        }

        [Test]
        public void Resetting_keeps_the_volume()
        {
            ColonyEconomy economy = Economy();
            DeviceSettings.Current.SetVolume(AudioChannel.Music, 0.3f);

            economy.ResetProgress();

            Assert.That(DeviceSettings.Current.MusicVolume, Is.EqualTo(0.3f).Within(1e-5));
        }

        [Test]
        public void Nothing_is_erased_without_confirming()
        {
            ColonyEconomy economy = Economy();
            PlayAWhile(economy);
            var panel = go.AddComponent<SettingsPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("economy").objectReferenceValue = economy;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(panel.IsConfirmingReset, Is.False);
            Call(panel, "DoReset");

            Assert.That(economy.Drift.PastColonies.Count, Is.EqualTo(1));
        }

        private static void Call(object target, string method) => target.GetType().GetMethod(method, All).Invoke(target, null);
    }
}
