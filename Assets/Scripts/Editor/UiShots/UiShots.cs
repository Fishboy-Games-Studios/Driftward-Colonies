/*
╔═ UiShots.cs ══════════════════════════════════════════════════════════════════════════
║  editor tools · screenshots
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      UiShots   static class
║      Shooter   IDisposable
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      -executeMethod …UiShots.Run -uiShotsOut folder [-uiShotsSizes 1080x1920,…]
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Driftward.Economy;
using Driftward.Minigames;
using Driftward.Research;
using Driftward.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Driftward.EditorTools
{
    /*
    ┏━ UiShots ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  screenshots the running FullGame UI from a fresh colony
    ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      static class, [InitializeOnLoad]
    ┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      ScenePath       const string   Sandbox/FullGame.unity
    ┃      SettleSeconds   const float    0.9
    ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Run()   →  void
    */
    [InitializeOnLoad]
    public static class UiShots
    {
        private const string ScenePath = "Assets/Scenes/Sandbox/FullGame.unity";
        private const float SettleSeconds = 0.9f;

        private static IEnumerator sequence;
        private static double waitUntil;
        private static int failures;

        static UiShots()
        {
            if (!Application.isBatchMode || Arg("-uiShotsOut") == null)
            {
                return;
            }

            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        /*
        ┌─ UiShots ───────────────────────────────────────
        │  plays without -quit or -nographics; quits by itself when done
        ├─ example ───────────────────────────────────────
        │      real save  →  moved aside, shots taken, put back
        */
        public static void Run()
        {
            try
            {
                RestoreSave(); // In case an earlier run stopped halfway.
                MoveSaveAside();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception e)
            {
                Debug.LogError($"[UiShots] failed to start: {e}");
                RestoreSave();
                EditorApplication.Exit(1);
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                sequence = Shots();
                waitUntil = EditorApplication.timeSinceStartup + 1.0;
                EditorApplication.update += Step;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                RestoreSave();
                Debug.Log($"[UiShots] done, {failures} failure(s)");
                EditorApplication.Exit(failures == 0 ? 0 : 1);
            }
        }

        // Runs the shot list one step per editor update. A step that yields a
        // number waits that many seconds of real time before the next one.
        private static void Step()
        {
            if (EditorApplication.timeSinceStartup < waitUntil)
            {
                return;
            }

            bool more;
            try
            {
                more = sequence.MoveNext();
            }
            catch (Exception e)
            {
                Debug.LogError($"[UiShots] {e}");
                failures++;
                more = false;
            }

            if (!more)
            {
                EditorApplication.update -= Step;
                // Stop the economy saving the shot colony over the real save.
                ColonyEconomy economy = UnityEngine.Object.FindAnyObjectByType<ColonyEconomy>();
                if (economy != null)
                {
                    economy.enabled = false;
                }

                EditorApplication.ExitPlaymode();
                return;
            }

            waitUntil = EditorApplication.timeSinceStartup + (sequence.Current is float s ? s : 0.0);
        }

        // ─── the shots ───────────────────────────────────────────────────

        private static IEnumerator Shots()
        {
            string outDir = Arg("-uiShotsOut");
            string[] sizes = (Arg("-uiShotsSizes") ?? "1080x1920").Split(',');
            ColonyEconomy economy = UnityEngine.Object.FindAnyObjectByType<ColonyEconomy>();
            var shooter = new Shooter();

            foreach (string size in sizes)
            {
                string[] wh = size.Trim().Split('x');
                shooter.Resize(int.Parse(wh[0]), int.Parse(wh[1]));
                string suffix = sizes.Length > 1 ? $"_{size.Trim()}" : "";
                bool first = size == sizes[0];

                if (first)
                {
                    yield return SettleSeconds;
                    shooter.Save(outDir, "01_start" + suffix);

                    // A fresh colony opens on the first-launch story; show a later line too.
                    StoryIntroPanel story = Find<StoryIntroPanel>();
                    if (story != null && story.IsShowing)
                    {
                        story.Next();
                        story.Next();
                        yield return SettleSeconds;
                        shooter.Save(outDir, "01b_story" + suffix);
                    }
                }

                if (first)
                {
                    GrowColony(economy);
                }

                foreach (var shot in ShotList(economy))
                {
                    CloseEverything();
                    yield return 0.2f;
                    shot.Value();
                    yield return SettleSeconds;
                    shooter.Save(outDir, shot.Key + suffix);
                }
            }

            CloseEverything();
            shooter.Dispose();
        }

        // The named screens to capture, in order, each with how to open it.
        private static IEnumerable<KeyValuePair<string, Action>> ShotList(ColonyEconomy economy)
        {
            yield return Shot("02_colony", () => Tab(economy, "Colony", 0f));
            yield return Shot("02b_sheet_up", () => Tab(economy, "Colony", 0.001f));
            yield return Shot("03_buildings", () => Tab(economy, "Colony", 1f));
            yield return Shot("04_research", () => Tab(economy, "Research", 0f));
            yield return Shot("04b_research_more", () => Tab(economy, "Research", 0.6f));
            yield return Shot("05_council", () => Tab(economy, "Drift", 0f));
            yield return Shot("05b_road", () => Tab(economy, "Drift", 1f));
            yield return Shot("06_daily", () => Tab(economy, "Daily", 0f));
            yield return Shot("07_settings", () => Tab(economy, "Settings", 0f));
            yield return Shot("08_bubble", () =>
            {
                Tab(economy, "Colony", 0f);
                Find<MinigameRunner>().OfferNow();
            });
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                yield return Shot($"08_minigame_{i + 1}", () => PlayMinigame(index, false));
            }

            yield return Shot("08_result", () => PlayMinigame(0, true));
            yield return Shot("09_drift", () => Call(Find<DriftPanel>(), "OpenDraw"));
            yield return Shot("10_upgrade", () =>
            {
                Tab(economy, "Colony", 1f);
                ColonyEconomyModel m = economy.Model;
                m.AddCredits(100000);
                for (int i = 0; i < m.BuildingCount; i++)
                {
                    if (m.IsUpgradeReady(i))
                    {
                        UpgradePopup.Open(UiShell.Instance, economy, i);
                        break;
                    }
                }
            });
            yield return Shot("11_planet_card", () =>
            {
                Tab(economy, "Colony", 0f);
                Call(Find<ColonyHUD>(), "ShowPlanetInfo");
            });
            yield return Shot("12_playtest_tools", () => Tab(economy, "Settings", 1f));

            // Each kind of planet, grown a little. The Frost Moon is shown at night.
            int types = economy.Drift?.Settings.PlanetTypes.Count ?? 0;
            for (int t = 1; t < types; t++)
            {
                int planet = t;
                string id = economy.Drift.Settings.PlanetType(t).id;
                yield return Shot($"13_planet_{id}", () =>
                {
                    economy.PlaytestJumpToPlanet(planet);
                    CloseEverything();
                    ColonyEconomyModel m = economy.Model;
                    for (int step = 0; step < 400 && m.Level < 2; step++)
                    {
                        m.Tick(5);
                        BuyAll(economy);
                        if (m.CanStartProject)
                        {
                            economy.TryStartProject();
                        }
                    }

                    for (int step = 0; step < 100 && m.Planet.HasNight && !m.IsNight; step++)
                    {
                        m.Tick(5);
                    }

                    Tab(economy, "Colony", 0f);
                });
                yield return Shot($"13_planet_{id}_list", () => Tab(economy, "Colony", 0.35f));
                yield return Shot($"13_planet_{id}_card", () =>
                {
                    Tab(economy, "Colony", 0f);
                    Call(Find<ColonyHUD>(), "ShowPlanetInfo");
                });
            }
        }

        // Offers a chosen minigame and starts it; finished skips to the result.
        private static void PlayMinigame(int index, bool finished)
        {
            MinigameRunner runner = Find<MinigameRunner>();
            runner.OfferNow();
            PropertyInfo offered = typeof(MinigameSchedule).GetProperty("OfferedGame");
            offered.GetSetMethod(true).Invoke(runner.Schedule, new object[] { index });
            Call(runner, "Play");
            if (finished)
            {
                object game = typeof(MinigameRunner).GetField("game", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(runner);
                game.GetType().GetMethod("Finish", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy).Invoke(game, null);
            }
        }

        private static KeyValuePair<string, Action> Shot(string name, Action open) => new KeyValuePair<string, Action>(name, open);

        // Opens a tab of the new UI shell, or the matching popup of the old UI.
        // scroll: 0 = top, 1 = bottom, negative = leave as is.
        private static void Tab(ColonyEconomy economy, string tab, float scroll)
        {
            Type shell = typeof(ColonyHUD).Assembly.GetType("Driftward.UI.UiShell");
            if (shell != null)
            {
                shell.GetMethod("ShowTabForShots", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { tab, scroll });
                return;
            }

            switch (tab)
            {
                case "Research": Call(Find<ResearchPanel>(), "Open"); break;
                case "Council": Call(Find<DriftPanel>(), "OpenRoad"); break;
                case "Daily": Call(Find<DailyPanel>(), "Open"); break;
                case "Settings": Find<SettingsPanel>().Open(); break;
                default:
                    var scrollRect = UnityEngine.Object.FindAnyObjectByType<UnityEngine.UI.ScrollRect>();
                    if (scrollRect != null && scroll >= 0)
                    {
                        scrollRect.verticalNormalizedPosition = 1f - scroll;
                    }

                    break;
            }
        }

        private static void CloseEverything()
        {
            foreach (string name in new[] { "ResearchPopup", "DailyPopup", "DriftPopup", "SettingsPopup", "ResetConfirm" })
            {
                GameObject go = GameObject.Find(name);
                if (go != null)
                {
                    UnityEngine.Object.Destroy(go);
                }
            }

            MinigameRunner runner = Find<MinigameRunner>();
            if (runner != null && runner.Schedule.IsPlaying)
            {
                Call(runner, "Close");
            }

            Type shell = typeof(ColonyHUD).Assembly.GetType("Driftward.UI.UiShell");
            shell?.GetMethod("CloseAllForShots", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
        }

        // Plays the colony forward quickly so the screens have something to show:
        // buys the newest affordable buildings, starts terraforming and research,
        // and adds some Crystals.
        private static void GrowColony(ColonyEconomy economy)
        {
            economy.Tutorial?.Skip();
            economy.Intro?.Skip();
            ColonyEconomyModel model = economy.Model;
            for (int step = 0; step < 4000 && model.Level < 2; step++)
            {
                model.Tick(5);
                BuyAll(economy);
                if (model.CanStartProject)
                {
                    economy.TryStartProject();
                }
            }

            for (int step = 0; step < 300; step++)
            {
                model.Tick(5);
                BuyAll(economy);
            }

            ResearchLab lab = economy.Research;
            if (lab != null)
            {
                model.Tick(600);
                ResearchItem first = lab.Settings.Items.FirstOrDefault(i => lab.CanStart(i, model));
                if (first != null)
                {
                    economy.TryStartResearch(first);
                }
            }

            economy.AddCrystals(42, "screenshots");
            economy.ClaimDailyGift();
        }

        private static void BuyAll(ColonyEconomy economy)
        {
            ColonyEconomyModel model = economy.Model;
            for (int i = model.BuildingCount - 1; i >= 0; i--)
            {
                for (int n = 0; n < 5 && model.CanAfford(i); n++)
                {
                    economy.TryBuyBuilding(i);
                }
            }
        }

        // ─── rendering ───────────────────────────────────────────────────

        // Renders the scene and the UI separately and puts them together:
        // the main camera's picture is shifted to frame the colony in the
        // window, and the UI must not move with it. The UI is drawn twice,
        // over black and over white; the difference says exactly how much of
        // the scene shows through each pixel. The scene is never saved.
        /*
        ┏━ Shooter ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃  renders the scene and UI cameras into one PNG
        ┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      IDisposable
        ┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      Resize(int, int)       →  void
        ┃      Save(string, string)   →  void
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      UiShots.Shots   one per run
        */
        private sealed class Shooter : IDisposable
        {
            private RenderTexture scene;
            private RenderTexture ui;
            private Camera cam;
            private Camera uiCam;

            public void Resize(int width, int height)
            {
                cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
                Release();
                scene = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                ui = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                cam.targetTexture = scene;

                if (uiCam == null)
                {
                    // Far off, where it sees nothing but the canvas in front of it.
                    var go = new GameObject("UiShotsCamera");
                    go.transform.position = new Vector3(0, 50000, 0);
                    uiCam = go.AddComponent<Camera>();
                    uiCam.clearFlags = CameraClearFlags.SolidColor;
                    uiCam.orthographic = true;
                    uiCam.nearClipPlane = 0.01f;
                    uiCam.farClipPlane = 10f;
                    uiCam.allowMSAA = false;
                    uiCam.allowHDR = false;
                    uiCam.enabled = false;
                    UniversalAdditionalCameraData data = uiCam.GetUniversalAdditionalCameraData();
                    data.renderPostProcessing = false;
                    data.antialiasing = AntialiasingMode.None;
                }

                uiCam.targetTexture = ui;
                foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
                {
                    if (canvas.isRootCanvas && (canvas.renderMode == RenderMode.ScreenSpaceOverlay || canvas.worldCamera == uiCam))
                    {
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = uiCam;
                        canvas.planeDistance = 1f;
                    }
                }
            }

            public void Save(string outDir, string name)
            {
                Canvas.ForceUpdateCanvases();
                cam.Render();
                Color[] world = Read(scene);
                uiCam.backgroundColor = new Color(0, 0, 0, 0);
                uiCam.Render();
                Color[] overBlack = Read(ui);
                uiCam.backgroundColor = new Color(1, 1, 1, 0);
                uiCam.Render();
                Color[] overWhite = Read(ui);

                var output = new Color32[world.Length];
                for (int i = 0; i < world.Length; i++)
                {
                    Color b = overBlack[i], w = overWhite[i], s = world[i];
                    // Linear light: the UI over black, plus the scene times what shows through.
                    float r = b.r + (w.r - b.r) * s.r, g = b.g + (w.g - b.g) * s.g, bl = b.b + (w.b - b.b) * s.b;
                    output[i] = new Color32(Gamma(r), Gamma(g), Gamma(bl), 255);
                }

                var tex = new Texture2D(scene.width, scene.height, TextureFormat.RGBA32, false);
                tex.SetPixels32(output);
                tex.Apply();
                Directory.CreateDirectory(outDir);
                string path = Path.Combine(outDir, name + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log($"[UiShots] wrote {Path.GetFullPath(path)} (framing m12={cam.projectionMatrix.m12:0.000})");
            }

            private static byte Gamma(float linear) => (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.LinearToGammaSpace(Mathf.Clamp01(linear))) * 255f);

            private static Color[] Read(RenderTexture rt)
            {
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                Color[] pixels = tex.GetPixels();
                UnityEngine.Object.DestroyImmediate(tex);
                return pixels;
            }

            private void Release()
            {
                if (cam != null)
                {
                    cam.targetTexture = null;
                }

                if (uiCam != null)
                {
                    uiCam.targetTexture = null;
                }

                scene?.Release();
                ui?.Release();
            }

            public void Dispose()
            {
                Release();
                if (uiCam != null)
                {
                    UnityEngine.Object.Destroy(uiCam.gameObject);
                }
            }
        }

        // ─── save file ───────────────────────────────────────────────────

        private static string SavePath => Path.Combine(Application.persistentDataPath, Save.SaveSystem.FileName);
        private static string BackupPath => SavePath + ".uishots-backup";
        private static string NoSaveMarker => SavePath + ".uishots-none";

        private static void MoveSaveAside()
        {
            if (File.Exists(SavePath))
            {
                File.Copy(SavePath, BackupPath, true);
                File.Delete(SavePath);
            }
            else
            {
                File.WriteAllText(NoSaveMarker, "");
            }
        }

        private static void RestoreSave()
        {
            if (File.Exists(BackupPath))
            {
                File.Copy(BackupPath, SavePath, true);
                File.Delete(BackupPath);
                Debug.Log("[UiShots] put the real save back");
            }
            else if (File.Exists(NoSaveMarker))
            {
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }

                File.Delete(NoSaveMarker);
            }
        }

        // ─── helpers ─────────────────────────────────────────────────────

        private static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        private static void Call(object target, string method)
        {
            MethodInfo m = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m == null)
            {
                throw new MissingMethodException(target.GetType().Name, method);
            }

            m.Invoke(target, null);
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return null;
        }
    }
}
