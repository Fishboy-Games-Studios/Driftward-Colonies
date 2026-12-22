/*
╔═ FullGameUiSetup.cs ══════════════════════════════════════════════════════════════════
║  editor tools · scene setup
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      -executeMethod Driftward.EditorTools.FullGameUiSetup.Run
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using Driftward.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Driftward.EditorTools
{
    /*
    ┏━ FullGameUiSetup ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  swaps FullGame's hand-placed HUD for the code-built shell; rerunnable
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ScenePath   const string   Sandbox/FullGame.unity
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run()   →  void
    */
    public static class FullGameUiSetup
    {
        private const string ScenePath = "Assets/Scenes/Sandbox/FullGame.unity";

        [MenuItem("Driftward/Set up FullGame UI")]
        public static void Run()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Canvas canvas = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (canvas == null)
                {
                    canvas = root.GetComponent<Canvas>();
                }
            }

            if (canvas == null)
            {
                Debug.LogError("[SceneSetup] no Canvas in FullGame");
                return;
            }

            int removed = 0;
            for (int i = canvas.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(canvas.transform.GetChild(i).gameObject);
                removed++;
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            ColonyHUD hud = canvas.GetComponent<ColonyHUD>();
            if (hud != null)
            {
                SerializedObject so = new SerializedObject(hud);
                so.FindProperty("canvas").objectReferenceValue = canvas.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SceneSetup] removed {removed} old HUD objects and wired ColonyHUD to the canvas");
        }
    }
}
