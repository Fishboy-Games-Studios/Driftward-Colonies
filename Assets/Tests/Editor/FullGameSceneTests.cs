/*
╔═ FullGameSceneTests.cs ═══════════════════════════════════════════════════════════════
║  tests · full game scene
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  EditMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections.Generic;
using System.Linq;
using Driftward.CameraControl;
using Driftward.Economy;
using Driftward.Minigames;
using Driftward.UI;
using Driftward.Zoom;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Driftward.Tests
{
    // The full playable sandbox scene has every system in it, wired up.
    public class FullGameSceneTests
    {
        private const string ScenePath = "Assets/Scenes/Sandbox/FullGame.unity";

        private Scene scene;

        [OneTimeSetUp]
        public void Open()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath), Is.Not.Null, $"No scene at {ScenePath}");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (scene.IsValid())
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private IEnumerable<T> All<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));

        private T One<T>() where T : Component
        {
            List<T> found = All<T>().ToList();
            Assert.That(found.Count, Is.EqualTo(1), $"expected one {typeof(T).Name}");
            return found[0];
        }

        private static UnityEngine.Object Field(Component c, string name)
        {
            SerializedProperty p = new SerializedObject(c).FindProperty(name);
            Assert.That(p, Is.Not.Null, $"{c.GetType().Name} has no field {name}");
            return p.objectReferenceValue;
        }

        [Test]
        public void The_economy_has_every_settings_asset_and_saves()
        {
            ColonyEconomy economy = One<ColonyEconomy>();
            foreach (string field in new[] { "catalog", "driftSettings", "researchSettings", "dailySettings" })
            {
                Assert.That(Field(economy, field), Is.Not.Null, field);
            }

            Assert.That(new SerializedObject(economy).FindProperty("useSaveFile").boolValue, Is.True, "the full game keeps progress");
        }

        private static readonly Type[] Panels =
        {
            typeof(ColonyHUD), typeof(CrystalBoostBar), typeof(DriftPanel), typeof(ResearchPanel), typeof(DailyPanel),
            typeof(ZoomPanel), typeof(SettingsPanel), typeof(TutorialPanel), typeof(MinigameRunner), typeof(TerraformScenery), typeof(TerraformSky),
            typeof(ColonyModels),
        };

        [Test]
        public void Every_panel_is_there_once_and_points_at_the_economy()
        {
            ColonyEconomy economy = One<ColonyEconomy>();
            foreach (Type type in Panels)
            {
                List<Component> found = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren(type, true)).ToList();
                Assert.That(found.Count, Is.EqualTo(1), $"expected one {type.Name}");
                Assert.That(Field(found[0], "economy"), Is.SameAs(economy), $"{type.Name}.economy");
            }
        }

        [Test]
        public void Every_panel_that_draws_from_code_has_the_canvas()
        {
            Canvas canvas = All<Canvas>().Single(c => c.isRootCanvas);
            foreach (Type type in Panels.Where(t => new SerializedObject(scene.GetRootGameObjects()
                         .SelectMany(g => g.GetComponentsInChildren(t, true)).First()).FindProperty("canvas") != null))
            {
                Component panel = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren(type, true)).First();
                Assert.That(Field(panel, "canvas"), Is.SameAs(canvas.transform), $"{type.Name}.canvas");
            }
        }

        [Test]
        public void Every_minigame_is_in_the_rotation()
        {
            MinigameRunner runner = One<MinigameRunner>();
            SerializedProperty list = new SerializedObject(runner).FindProperty("minigames");
            var inScene = new List<UnityEngine.Object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                inScene.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            var assets = AssetDatabase.FindAssets("t:MinigameDefinition", new[] { "Assets/Data/Minigames" })
                .Select(g => AssetDatabase.LoadAssetAtPath<MinigameDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();

            Assert.That(inScene, Has.None.Null);
            Assert.That(inScene, Is.Unique);
            Assert.That(inScene, Is.EquivalentTo(assets));
            Assert.That(assets.Count, Is.EqualTo(6));
        }

        [Test]
        public void Taps_reach_the_UI_and_there_is_a_main_camera()
        {
            Assert.That(All<EventSystem>().Count(), Is.EqualTo(1));
            Assert.That(All<Camera>().Count(c => c.CompareTag("MainCamera")), Is.EqualTo(1));
        }

        [Test]
        public void The_top_down_camera_is_wired_to_the_zoom_views()
        {
            TopDownCamera rig = One<TopDownCamera>();
            Camera main = All<Camera>().Single(c => c.CompareTag("MainCamera"));
            CameraZoomOut link = One<CameraZoomOut>();

            Assert.That(rig.gameObject.activeInHierarchy, Is.True, "the colony is seen from above");
            Assert.That(Field(rig, "targetCamera"), Is.SameAs(main));
            Assert.That(Field(link, "topDownCamera"), Is.SameAs(rig));
            Assert.That(Field(link, "zoomPanel"), Is.SameAs(One<ZoomPanel>()));
        }

        [Test]
        public void No_object_has_a_missing_script()
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), Is.EqualTo(0), t.name);
                }
            }
        }

        [Test]
        public void Main_is_not_this_scene()
        {
            // Moving the full game into Main waits on a developer's OK, so Main stays separate.
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main.unity"), Is.Not.Null);
            Assert.That(AssetDatabase.AssetPathToGUID(ScenePath), Is.Not.EqualTo(AssetDatabase.AssetPathToGUID("Assets/Scenes/Main.unity")));
        }

        // ─── camera to zoom hand-over ────────────────────────────────────

        [Test]
        public void Zooming_out_past_the_furthest_camera_zoom_is_noticed()
        {
            Assert.That(TopDownCamera.PushesPastFurthest(18, 19, 18), Is.True);
            Assert.That(TopDownCamera.PushesPastFurthest(17, 19, 18), Is.False, "not yet at the furthest zoom");
            Assert.That(TopDownCamera.PushesPastFurthest(18, 17, 18), Is.False, "zooming back in");
        }

        [Test]
        public void Only_the_colony_view_hands_over_to_the_planet()
        {
            Assert.That(CameraZoomOut.ShouldOpenPlanet(ZoomLevel.Colony), Is.True);
            Assert.That(CameraZoomOut.ShouldOpenPlanet(ZoomLevel.Planet), Is.False);
            Assert.That(CameraZoomOut.ShouldOpenPlanet(ZoomLevel.Galaxy), Is.False);
        }
    }
}
