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
    /*
    ┏━ FullGameSceneTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks the FullGame sandbox scene has every system, wired up
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   EditMode, one per run
    */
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

        private IEnumerable<T> FindAll<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));

        private T FindSingle<T>() where T : Component
        {
            List<T> found = FindAll<T>().ToList();
            Assert.That(found.Count, Is.EqualTo(1), $"expected one {typeof(T).Name}");
            return found[0];
        }

        private static UnityEngine.Object GetReferencedObject(Component component, string name)
        {
            SerializedProperty property = new SerializedObject(component).FindProperty(name);
            Assert.That(property, Is.Not.Null, $"{component.GetType().Name} has no field {name}");
            return property.objectReferenceValue;
        }

        [Test]
        public void The_economy_has_every_settings_asset_and_saves()
        {
            ColonyEconomy economy = FindSingle<ColonyEconomy>();
            foreach (string field in new[] { "catalog", "driftSettings", "researchSettings", "dailySettings" })
            {
                Assert.That(GetReferencedObject(economy, field), Is.Not.Null, field);
            }

            Assert.That(new SerializedObject(economy).FindProperty("shouldUseSaveFile").boolValue, Is.True, "the full game keeps progress");
        }

        private static readonly Type[] Panels =
        {
            typeof(ColonyHUD), typeof(CrystalBoostBar), typeof(DriftPanel), typeof(ResearchPanel), typeof(DailyPanel),
            typeof(ZoomPanel), typeof(SettingsPanel), typeof(TutorialPanel), typeof(MinigameRunner), typeof(TerraformScenery), typeof(TerraformSky),
        };

        [Test]
        public void Every_panel_is_there_once_and_points_at_the_economy()
        {
            ColonyEconomy economy = FindSingle<ColonyEconomy>();
            foreach (Type type in Panels)
            {
                List<Component> found = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren(type, true)).ToList();
                Assert.That(found.Count, Is.EqualTo(1), $"expected one {type.Name}");
                Assert.That(GetReferencedObject(found[0], "economy"), Is.SameAs(economy), $"{type.Name}.economy");
            }
        }

        [Test]
        public void Every_panel_that_draws_from_code_has_the_canvas()
        {
            Canvas canvas = FindAll<Canvas>().Single(c => c.isRootCanvas);
            foreach (Type type in Panels.Where(t => new SerializedObject(scene.GetRootGameObjects()
                         .SelectMany(g => g.GetComponentsInChildren(t, true)).First()).FindProperty("canvas") != null))
            {
                Component panel = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren(type, true)).First();
                Assert.That(GetReferencedObject(panel, "canvas"), Is.SameAs(canvas.transform), $"{type.Name}.canvas");
            }
        }

        [Test]
        public void Every_minigame_is_in_the_rotation()
        {
            MinigameRunner runner = FindSingle<MinigameRunner>();
            SerializedProperty list = new SerializedObject(runner).FindProperty("minigames");
            List<UnityEngine.Object> inScene = new List<UnityEngine.Object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                inScene.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            List<MinigameDefinition> assets = AssetDatabase.FindAssets("t:MinigameDefinition", new[] { "Assets/Data/Minigames" })
                .Select(g => AssetDatabase.LoadAssetAtPath<MinigameDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();

            Assert.That(inScene, Has.None.Null);
            Assert.That(inScene, Is.Unique);
            Assert.That(inScene, Is.EquivalentTo(assets));
            Assert.That(assets.Count, Is.EqualTo(6));
        }

        [Test]
        public void Taps_reach_the_UI_and_there_is_a_main_camera()
        {
            Assert.That(FindAll<EventSystem>().Count(), Is.EqualTo(1));
            Assert.That(FindAll<Camera>().Count(c => c.CompareTag("MainCamera")), Is.EqualTo(1));
        }

        [Test]
        public void The_top_down_camera_is_wired_to_the_zoom_views()
        {
            TopDownCamera rig = FindSingle<TopDownCamera>();
            Camera main = FindAll<Camera>().Single(c => c.CompareTag("MainCamera"));
            CameraZoomOut link = FindSingle<CameraZoomOut>();

            Assert.That(GetReferencedObject(rig, "targetCamera"), Is.SameAs(main));
            Assert.That(GetReferencedObject(link, "topDownCamera"), Is.SameAs(rig));
            Assert.That(GetReferencedObject(link, "zoomPanel"), Is.SameAs(FindSingle<ZoomPanel>()));
        }

        [Test]
        public void No_object_has_a_missing_script()
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), Is.EqualTo(0), child.name);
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
            Assert.That(TopDownCamera.IsPushingPastFurthest(18, 19, 18), Is.True);
            Assert.That(TopDownCamera.IsPushingPastFurthest(17, 19, 18), Is.False, "not yet at the furthest zoom");
            Assert.That(TopDownCamera.IsPushingPastFurthest(18, 17, 18), Is.False, "zooming back in");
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
