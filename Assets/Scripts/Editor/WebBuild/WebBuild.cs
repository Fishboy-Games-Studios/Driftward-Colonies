/*
╔═ WebBuild.cs ═════════════════════════════════════════════════════════════════════════
║  editor tools · web build
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      -executeMethod …WebBuild.Run -webBuildOut folder outside the repo
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Driftward.EditorTools
{
    /*
    ┏━ WebBuild ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  builds FullGame for WebGL, uncompressed, with a portrait page
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ScenePath   const string   Sandbox/FullGame.unity
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run()   →  void
    */
    public static class WebBuild
    {
        private const string ScenePath = "Assets/Scenes/Sandbox/FullGame.unity";
        private const int BytesPerKilobyte = 1024;

        public static void Run()
        {
            string outDir = GetArgument("-webBuildOut");
            if (string.IsNullOrEmpty(outDir))
            {
                StopWithError("Pass -webBuildOut <folder>, outside the repo.");
                return;
            }

            outDir = Path.GetFullPath(outDir);
            WebGLCompressionFormat oldCompression = PlayerSettings.WebGL.compressionFormat;
            bool oldFallback = PlayerSettings.WebGL.decompressionFallback;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;

                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    target = BuildTarget.WebGL,
                    locationPathName = outDir,
                    options = BuildOptions.None,
                });

                if (report.summary.result != BuildResult.Succeeded)
                {
                    StopWithError($"Web build {report.summary.result}: {report.summary.totalErrors} errors.");
                    return;
                }

                // Unity names the build files after the output folder.
                File.WriteAllText(Path.Combine(outDir, "index.html"), MakeIndexPage(Path.GetFileName(outDir)));
                Debug.Log($"WebBuild: done, {report.summary.totalSize / (BytesPerKilobyte * BytesPerKilobyte)} MB in {outDir}");
            }
            catch (Exception exception)
            {
                StopWithError(exception.ToString());
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = oldCompression;
                PlayerSettings.WebGL.decompressionFallback = oldFallback;
            }
        }

        private static string MakeIndexPage(string name)
        {
            string buildPath = "Build/" + name;
            return $@"<!DOCTYPE html>
<html lang=""en"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1, viewport-fit=cover"">
<title>{PlayerSettings.productName}</title>
<style>
  html, body {{ margin: 0; height: 100%; background: #0f2f38; overflow: hidden; }}
  body {{ display: flex; align-items: center; justify-content: center; }}
  #game {{ position: relative; aspect-ratio: 9 / 16; height: min(100vh, calc(100vw * 16 / 9)); }}
  @supports (height: 100dvh) {{ #game {{ height: min(100dvh, calc(100vw * 16 / 9)); }} }}
  #unity-canvas {{ width: 100%; height: 100%; display: block; background: #0f2f38; touch-action: none; }}
  #loading {{ position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center;
    justify-content: center; gap: 14px; color: #f6f1e7; font: 600 18px system-ui, sans-serif; }}
  #bar {{ width: 60%; height: 10px; border-radius: 5px; background: #163f4a; overflow: hidden; }}
  #fill {{ width: 0; height: 100%; background: #f6f1e7; }}
</style>
</head>
<body>
<div id=""game"">
  <canvas id=""unity-canvas"" tabindex=""-1""></canvas>
  <div id=""loading""><div id=""status"">Loading Driftward Colonies</div><div id=""bar""><div id=""fill""></div></div></div>
</div>
<script src=""{buildPath}.loader.js""></script>
<script>
  createUnityInstance(document.querySelector('#unity-canvas'), {{
    dataUrl: '{buildPath}.data',
    frameworkUrl: '{buildPath}.framework.js',
    codeUrl: '{buildPath}.wasm',
    streamingAssetsUrl: 'StreamingAssets',
    companyName: '{PlayerSettings.companyName}',
    productName: '{PlayerSettings.productName}',
    productVersion: '{PlayerSettings.bundleVersion}',
    autoSyncPersistentDataPath: true,
  }}, p => {{ document.querySelector('#fill').style.width = (p * 100) + '%'; }})
  .then(() => {{ document.querySelector('#loading').remove(); }})
  .catch(e => {{ document.querySelector('#status').textContent = 'Could not start: ' + e; }});
</script>
</body>
</html>
";
        }

        private static void StopWithError(string message)
        {
            Debug.LogError("WebBuild: " + message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        private static string GetArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
