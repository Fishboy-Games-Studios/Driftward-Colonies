using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Driftward.EditorTools
{
    /// <summary>
    /// Renders scenes to PNG files from the command line, without opening the editor window.
    /// Used by the unity-check skill (.claude/skills/unity-check/SKILL.md).
    ///
    /// Unity -batchmode -projectPath . -logFile out/log.txt
    ///   -executeMethod Driftward.EditorTools.SceneScreenshot.Capture
    ///   -screenshotScenes Assets/Scenes/Main.unity[,Assets/Scenes/Other.unity]
    ///   -screenshotOut out/folder [-screenshotSize 1080x1920]
    ///
    /// Don't add -nographics: rendering needs a graphics device.
    /// It shows each scene as saved (edit mode), not a game in progress.
    /// Scenes are opened, never saved.
    /// </summary>
    public static class SceneScreenshot
    {
        public static void Capture()
        {
            try
            {
                string scenes = Arg("-screenshotScenes", "Assets/Scenes/Main.unity");
                string outDir = Arg("-screenshotOut", null) ?? throw new ArgumentException("-screenshotOut <folder> is required");
                string[] size = Arg("-screenshotSize", "1080x1920").Split('x');
                int width = int.Parse(size[0]);
                int height = int.Parse(size[1]);

                foreach (string scene in scenes.Split(','))
                {
                    string path = Path.Combine(outDir, Path.GetFileNameWithoutExtension(scene.Trim()) + ".png");
                    Render(scene.Trim(), path, width, height);
                }

                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SceneScreenshot] failed: {e}");
                EditorApplication.Exit(1);
            }
        }

        public static void Render(string scenePath, string outPath, int width, int height)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                throw new InvalidOperationException($"No camera in {scenePath}");
            }

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            // Overlay canvases don't draw into a camera's texture, so point them at the
            // camera for this render only. The scene is never saved.
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = cam.nearClipPlane + 0.1f;
                }
            }

            Canvas.ForceUpdateCanvases();
            cam.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log($"[SceneScreenshot] wrote {Path.GetFullPath(outPath)}");
        }

        private static string Arg(string name, string fallback)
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
