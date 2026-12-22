/*
╔═ SceneScreenshot.cs ══════════════════════════════════════════════════════════════════
║  editor tools · screenshots
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      unity-check skill  →  -executeMethod …SceneScreenshot.Capture -screenshotOut folder
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Driftward.EditorTools
{
    /*
    ┏━ SceneScreenshot ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  renders saved scenes to PNGs from the command line
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run()                                      →  void
    ┃      WriteScreenshot(string, string, int, int)  →  void
    */
    public static class SceneScreenshot
    {
        private const int DepthBufferBits = 24;
        private const float CanvasPlaneOffset = 0.1f;

        /*
        ┌─ SceneScreenshot ───────────────────────────────
        │  renders each scene as saved; never add -nographics
        ├─ example ───────────────────────────────────────
        │      Main.unity, 1080x1920  →  out/folder/Main.png
        */
        public static void Run()
        {
            try
            {
                string scenes = GetArgument("-screenshotScenes", "Assets/Scenes/Main.unity");
                string outDir = GetArgument("-screenshotOut", null) ?? throw new ArgumentException("-screenshotOut <folder> is required");
                string[] size = GetArgument("-screenshotSize", "1080x1920").Split('x');
                int width = int.Parse(size[0]);
                int height = int.Parse(size[1]);

                foreach (string scene in scenes.Split(','))
                {
                    string path = Path.Combine(outDir, Path.GetFileNameWithoutExtension(scene.Trim()) + ".png");
                    WriteScreenshot(scene.Trim(), path, width, height);
                }

                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SceneScreenshot] failed: {exception}");
                EditorApplication.Exit(1);
            }
        }

        public static void WriteScreenshot(string scenePath, string outPath, int width, int height)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                throw new InvalidOperationException($"No camera in {scenePath}");
            }

            RenderTexture targetTexture = new RenderTexture(width, height, DepthBufferBits, RenderTextureFormat.ARGB32);
            cam.targetTexture = targetTexture;

            // Overlay canvases don't draw into a camera's texture, so point them at the
            // camera for this render only. The scene is never saved.
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = cam.nearClipPlane + CanvasPlaneOffset;
                }
            }

            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = targetTexture;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            targetTexture.Release();
            Debug.Log($"[SceneScreenshot] wrote {Path.GetFullPath(outPath)}");
        }

        private static string GetArgument(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return fallback;
        }
    }
}
