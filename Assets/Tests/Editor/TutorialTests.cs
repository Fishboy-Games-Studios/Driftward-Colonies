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
    /*
    ┏━ TutorialTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the short first-time tutorial built on the goal line
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
    public class TutorialTests
    {
        private GameObject colonyObject;

        [TearDown]
        public void TearDown()
        {
            if (colonyObject != null)
            {
                Object.DestroyImmediate(colonyObject);
            }
        }

        private static Tutorial MakeFreshTutorial()
        {
            Tutorial tutorial = new Tutorial();
            tutorial.ReadFrom(null);
            return tutorial;
        }

        // ─── steps ───────────────────────────────────────────────────────

        [Test]
        public void A_new_player_starts_at_the_welcome()
        {
            Tutorial tutorial = MakeFreshTutorial();

            Assert.That(tutorial.IsDone, Is.False);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.Welcome));
            Assert.That(tutorial.IsWaitingForTap, Is.True);
            Assert.That(tutorial.ButtonText, Is.EqualTo("Let's go"));
        }

        [Test]
        public void The_whole_tutorial_is_a_tap_three_buys_and_a_tap()
        {
            Tutorial tutorial = MakeFreshTutorial();

            Assert.That(tutorial.TryAdvanceOnTap(), Is.True);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.FirstBuilding));
            Assert.That(tutorial.TryAdvanceOnBuy(), Is.True);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.FollowGoal));
            Assert.That(tutorial.TryAdvanceOnBuy(), Is.False);
            Assert.That(tutorial.BoughtThisStep, Is.EqualTo(1));
            Assert.That(tutorial.TryAdvanceOnBuy(), Is.True);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.WrapUp));
            Assert.That(tutorial.ButtonText, Is.EqualTo("Got it"));
            Assert.That(tutorial.TryAdvanceOnTap(), Is.True);

            Assert.That(tutorial.IsDone, Is.True);
            Assert.That(tutorial.IsWaitingForTap, Is.False);
        }

        [Test]
        public void Buying_does_nothing_on_tap_steps_and_tapping_does_nothing_on_buy_steps()
        {
            Tutorial tutorial = MakeFreshTutorial();
            Assert.That(tutorial.TryAdvanceOnBuy(), Is.False);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.Welcome));

            tutorial.TryAdvanceOnTap();
            Assert.That(tutorial.TryAdvanceOnTap(), Is.False);
            Assert.That(tutorial.Step, Is.EqualTo(TutorialStep.FirstBuilding));
            Assert.That(tutorial.ButtonText, Is.Null);
        }

        [Test]
        public void Skip_ends_it_for_good_from_any_step()
        {
            Tutorial tutorial = MakeFreshTutorial();
            tutorial.TryAdvanceOnTap();
            tutorial.Skip();

            Assert.That(tutorial.IsDone, Is.True);
            Assert.That(tutorial.TryAdvanceOnBuy(), Is.False);
            Assert.That(tutorial.TryAdvanceOnTap(), Is.False);
        }

        [Test]
        public void Listeners_hear_each_change()
        {
            Tutorial tutorial = MakeFreshTutorial();
            int changes = 0;
            tutorial.Changed += () => changes++;

            tutorial.TryAdvanceOnTap();
            tutorial.TryAdvanceOnBuy();
            tutorial.TryAdvanceOnBuy();
            tutorial.Skip();
            tutorial.Skip();

            Assert.That(changes, Is.EqualTo(4));
        }

        // ─── text ────────────────────────────────────────────────────────

        [Test]
        public void The_card_uses_the_goal_lines_own_words()
        {
            Tutorial tutorial = MakeFreshTutorial();
            tutorial.TryAdvanceOnTap();

            Assert.That(Tutorial.GetGoalPart("Goal: build your first Sun Catcher."), Is.EqualTo("build your first Sun Catcher."));
            Assert.That(tutorial.GetText("Goal: build your first Sun Catcher."), Does.Contain("Right now: build your first Sun Catcher."));
            Assert.That(tutorial.GetText(""), Does.Contain("Buy a building"));
        }

        [Test]
        public void The_follow_step_counts_buys()
        {
            Tutorial tutorial = MakeFreshTutorial();
            tutorial.TryAdvanceOnTap();
            tutorial.TryAdvanceOnBuy();
            tutorial.TryAdvanceOnBuy();

            Assert.That(tutorial.GetText("Goal: build 2 more Dew Collectors."), Does.Contain($"(1/{Tutorial.FollowGoalBuys})"));
        }

        [Test]
        public void The_real_goal_line_fits_the_card()
        {
            BuildingCatalog catalog = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            ColonyEconomyModel model = new ColonyEconomyModel(new EconomySettings(), catalog.Buildings, catalog.Rules);
            string goal = ColonyGoals.GetNextGoal(model).Text;
            Tutorial tutorial = MakeFreshTutorial();
            tutorial.TryAdvanceOnTap();

            Assert.That(goal, Does.StartWith("Goal: "));
            Assert.That(tutorial.GetText(goal), Does.Contain(Tutorial.GetGoalPart(goal)));
            Assert.That(tutorial.GetText(goal).Length, Is.LessThan(170), "short enough for the card");
        }

        // ─── saving ──────────────────────────────────────────────────────

        [Test]
        public void The_step_is_saved_and_loaded()
        {
            Tutorial tutorial = MakeFreshTutorial();
            tutorial.TryAdvanceOnTap();
            tutorial.TryAdvanceOnBuy();
            ColonySaveData data = new ColonySaveData { version = ColonySaveData.CurrentVersion };
            tutorial.WriteTo(data);

            Tutorial loaded = new Tutorial();
            loaded.ReadFrom(data);

            Assert.That(loaded.Step, Is.EqualTo(TutorialStep.FollowGoal));
            Assert.That(loaded.IsDone, Is.False);
        }

        [Test]
        public void Saves_from_before_the_tutorial_count_as_done()
        {
            Tutorial loaded = new Tutorial();
            loaded.ReadFrom(new ColonySaveData { version = 7 });

            Assert.That(loaded.IsDone, Is.True);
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

        private ColonyEconomy MakeEconomy()
        {
            colonyObject = new GameObject("Colony");
            ColonyEconomy economy = colonyObject.AddComponent<ColonyEconomy>();
            SerializedObject so = new SerializedObject(economy);
            so.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BuildingCatalog>("Assets/Data/BuildingCatalog.asset");
            so.FindProperty("driftSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/DriftSettings.asset");
            so.FindProperty("shouldUseSaveFile").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            economy.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(economy, null);
            return economy;
        }

        [Test]
        public void Buying_in_the_game_moves_the_tutorial_on()
        {
            ColonyEconomy economy = MakeEconomy();
            Assert.That(economy.Tutorial.IsDone, Is.False);
            economy.Tutorial.TryAdvanceOnTap();
            economy.Model.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, credits = 1e6 });

            int index = ColonyGoals.GetNextGoal(economy.Model).BuildingIndex;
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            Assert.That(economy.TryBuyBuilding(index), Is.True, "buying what the goal line says");

            Assert.That(economy.Tutorial.Step, Is.EqualTo(TutorialStep.FollowGoal));
        }

        [Test]
        public void A_finished_tutorial_stays_finished_after_a_drift_but_a_reset_starts_it_again()
        {
            ColonyEconomy economy = MakeEconomy();
            economy.Tutorial.Skip();
            economy.Model.LoadFrom(new ColonySaveData { version = ColonySaveData.CurrentVersion, level = 3 });
            Assert.That(economy.TryDrift(null), Is.True);
            Assert.That(economy.Tutorial.IsDone, Is.True);

            economy.StartOver();

            Assert.That(economy.Tutorial.IsDone, Is.False);
            Assert.That(economy.Tutorial.Step, Is.EqualTo(TutorialStep.Welcome));
        }
    }
}
