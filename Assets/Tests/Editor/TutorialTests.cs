/*
╔═ TutorialTests.cs ════════════════════════════════════════════════════════════════════
║  tests · tutorial
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Reflection;
using Driftward.Economy;
using Driftward.Onboarding;
using Driftward.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Driftward.Tests
{
    // The short first-time tutorial built on the goal line.
    public class TutorialTests
    {
        private GameObject go;

        [TearDown]
        public void TearDown()
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
        }

        private static Tutorial Fresh()
        {
            Tutorial t = new Tutorial();
            t.ReadFrom(null);
            return t;
        }

        // ─── steps ───────────────────────────────────────────────────────

        [Test]
        public void A_new_player_starts_at_the_welcome()
        {
            Tutorial t = Fresh();

            Assert.That(t.Done, Is.False);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.Welcome));
            Assert.That(t.WaitsForTap, Is.True);
            Assert.That(t.ButtonText, Is.EqualTo("Let's go"));
        }

        [Test]
        public void The_whole_tutorial_is_a_tap_three_buys_and_a_tap()
        {
            Tutorial t = Fresh();

            Assert.That(t.Acknowledge(), Is.True);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.FirstBuilding));
            Assert.That(t.RecordBuy(), Is.True);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.FollowGoal));
            Assert.That(t.RecordBuy(), Is.False);
            Assert.That(t.BoughtThisStep, Is.EqualTo(1));
            Assert.That(t.RecordBuy(), Is.True);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.WrapUp));
            Assert.That(t.ButtonText, Is.EqualTo("Got it"));
            Assert.That(t.Acknowledge(), Is.True);

            Assert.That(t.Done, Is.True);
            Assert.That(t.WaitsForTap, Is.False);
        }

        [Test]
        public void Buying_does_nothing_on_tap_steps_and_tapping_does_nothing_on_buy_steps()
        {
            Tutorial t = Fresh();
            Assert.That(t.RecordBuy(), Is.False);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.Welcome));

            t.Acknowledge();
            Assert.That(t.Acknowledge(), Is.False);
            Assert.That(t.Step, Is.EqualTo(TutorialStep.FirstBuilding));
            Assert.That(t.ButtonText, Is.Null);
        }

        [Test]
        public void Skip_ends_it_for_good_from_any_step()
        {
            Tutorial t = Fresh();
            t.Acknowledge();
            t.Skip();

            Assert.That(t.Done, Is.True);
            Assert.That(t.RecordBuy(), Is.False);
            Assert.That(t.Acknowledge(), Is.False);
        }

        [Test]
        public void Listeners_hear_each_change()
        {
            Tutorial t = Fresh();
            int changes = 0;
            t.Changed += () => changes++;

            t.Acknowledge();
            t.RecordBuy();
            t.RecordBuy();
            t.Skip();
            t.Skip();

            Assert.That(changes, Is.EqualTo(4));
        }

        // ─── text ────────────────────────────────────────────────────────

        [Test]
        public void The_card_uses_the_goal_lines_own_words()
        {
            Tutorial t = Fresh();
            t.Acknowledge();

            Assert.That(Tutorial.GoalPart("Goal: build your first Sun Catcher."), Is.EqualTo("build your first Sun Catcher."));
            Assert.That(t.Text("Goal: build your first Sun Catcher."), Does.Contain("Right now: build your first Sun Catcher."));
            Assert.That(t.Text(""), Does.Contain("Buy a building"));
        }

        [Test]
        public void The_follow_step_counts_buys()
        {
            Tutorial t = Fresh();
            t.Acknowledge();
            t.RecordBuy();
            t.RecordBuy();

            Assert.That(t.Text("Goal: build 2 more Dew Collectors."), Does.Contain($"(1/{Tutorial.FollowGoalBuys})"));
        }

        [Test]
        public void The_real_goal_line_fits_the_card()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules);
            string goal = ColonyGoals.Next(model).Text;
            Tutorial t = Fresh();
            t.Acknowledge();

            Assert.That(goal, Does.StartWith("Goal: "));
            Assert.That(t.Text(goal), Does.Contain(Tutorial.GoalPart(goal)));
            Assert.That(t.Text(goal).Length, Is.LessThan(170), "short enough for the card");
        }

        // ─── saving ──────────────────────────────────────────────────────

        [Test]
        public void The_step_is_saved_and_loaded()
        {
            Tutorial t = Fresh();
            t.Acknowledge();
            t.RecordBuy();
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            t.WriteTo(data);

            Tutorial loaded = new Tutorial();
            loaded.ReadFrom(data);

            Assert.That(loaded.Step, Is.EqualTo(TutorialStep.FollowGoal));
            Assert.That(loaded.Done, Is.False);
        }

        [Test]
        public void Saves_from_before_the_tutorial_count_as_done()
        {
            Tutorial loaded = new Tutorial();
            loaded.ReadFrom(new ColonySaveData { version = 7 });

            Assert.That(loaded.Done, Is.True);
        }

        [Test]
        public void A_broken_step_number_is_kept_in_range()
        {
            Tutorial loaded = new Tutorial();
            loaded.ReadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, tutorialStep = 99 });
            Assert.That(loaded.Step, Is.EqualTo(TutorialStep.WrapUp));

            loaded.ReadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, tutorialStep = -3 });
            Assert.That(loaded.Step, Is.EqualTo(TutorialStep.Welcome));
        }

        [Test]
        public void The_save_version_is_at_least_8()
        {
            Assert.That(ColonySaveData.CurrentVersion, Is.GreaterThanOrEqualTo(8));
        }

        // ─── in the game ─────────────────────────────────────────────────

        private ColonyEconomy Economy()
        {
            go = new GameObject("Colony");
            ColonyEconomy economy = go.AddComponent<ColonyEconomy>();
            SerializedObject so = new SerializedObject(economy);
            so.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            so.FindProperty("driftSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/DriftSettings.asset");
            so.FindProperty("useSaveFile").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            economy.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(economy, null);
            return economy;
        }

        [Test]
        public void Buying_in_the_game_moves_the_tutorial_on()
        {
            ColonyEconomy economy = Economy();
            Assert.That(economy.Tutorial.Done, Is.False);
            economy.Tutorial.Acknowledge();
            economy.Model.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = 1e6 });

            int index = ColonyGoals.Next(economy.Model).BuildingIndex;
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            Assert.That(economy.TryBuyBuilding(index), Is.True, "buying what the goal line says");

            Assert.That(economy.Tutorial.Step, Is.EqualTo(TutorialStep.FollowGoal));
        }

        [Test]
        public void A_finished_tutorial_stays_finished_after_a_drift_but_a_reset_starts_it_again()
        {
            ColonyEconomy economy = Economy();
            economy.Tutorial.Skip();
            economy.Model.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, level = 3 });
            Assert.That(economy.TryDrift(null), Is.True);
            Assert.That(economy.Tutorial.Done, Is.True);

            economy.ResetProgress();

            Assert.That(economy.Tutorial.Done, Is.False);
            Assert.That(economy.Tutorial.Step, Is.EqualTo(TutorialStep.Welcome));
        }
    }
}
