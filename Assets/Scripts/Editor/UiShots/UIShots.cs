/*
╔═ UIShots.cs ══════════════════════════════════════════════════════════════════════════
║  editor tools · screenshots
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      -executeMethod …UIShots.Run -uiShotsOut folder [-uiShotsSizes 1080x1920,…]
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
using Driftward.Save;
using Driftward.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Driftward.EditorTools
{
    /*
    ┏━ UIShots ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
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
    public static class UIShots
    {
        private const string ScenePath = "Assets/Scenes/Sandbox/FullGame.unity";
        private const float SettleSeconds = 0.9f;

        private const float CloseSeconds = 0.2f;
        private const float ResearchMoreScroll = 0.6f;
        private const float PlanetListScroll = 0.35f;
        private const int MinigameShotCount = 6;
        private const int UpgradeCredits = 100000;
        private const int ShotCrystals = 42;

        private const int TickSeconds = 5;
        private const int GrownLevel = 2;
        private const int GrowSteps = 400;
        private const int ForwardSteps = 4000;
        private const int ExtraBuySteps = 300;
        private const int NightWaitSteps = 100;
        private const int ResearchWaitSeconds = 600;
        private const int BuysPerBuilding = 5;

        private static IEnumerator sequence;
        private static double waitUntil;
        private static int failures;

        static UIShots()
        {
            if (!Application.isBatchMode || GetArgument("-uiShotsOut") == null)
            {
                return;
            }

            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        /*
        ┌─ UIShots ───────────────────────────────────────
        │  plays without -quit or -nographics; quits by itself when done
        ├─ example ───────────────────────────────────────
        │      real save  →  moved aside, shots taken, put back
        */
        public static void Run()
        {
            try
            {
                RestoreRealSave(); // In case an earlier run stopped halfway.
                HideRealSave();
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception exception)
            {
                Debug.LogError($"[UIShots] failed to start: {exception}");
                RestoreRealSave();
                EditorApplication.Exit(1);
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                sequence = RunShots();
                waitUntil = EditorApplication.timeSinceStartup + 1.0;
                EditorApplication.update += OnEditorUpdate;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                RestoreRealSave();
                Debug.Log($"[UIShots] done, {failures} failure(s)");
                EditorApplication.Exit(failures == 0 ? 0 : 1);
            }
        }

        // Runs the shot list one step per editor update. A step that yields a
        // number waits that many seconds of real time before the next one.
        private static void OnEditorUpdate()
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
            catch (Exception exception)
            {
                Debug.LogError($"[UIShots] {exception}");
                failures++;
                more = false;
            }

            if (!more)
            {
                EditorApplication.update -= OnEditorUpdate;
                // Stop the economy saving the shot colony over the real save.
                ColonyEconomy economy = UnityEngine.Object.FindAnyObjectByType<ColonyEconomy>();
                if (economy != null)
                {
                    economy.enabled = false;
                }

                EditorApplication.ExitPlaymode();
                return;
            }

            waitUntil = EditorApplication.timeSinceStartup + (sequence.Current is float seconds ? seconds : 0.0);
        }

        // ─── the shots ───────────────────────────────────────────────────

        private static IEnumerator RunShots()
        {
            string outDir = GetArgument("-uiShotsOut");
            string[] sizes = (GetArgument("-uiShotsSizes") ?? "1080x1920").Split(',');
            ColonyEconomy economy = UnityEngine.Object.FindAnyObjectByType<ColonyEconomy>();
            Shooter shooter = new Shooter();

            foreach (string size in sizes)
            {
                string[] wh = size.Trim().Split('x');
                shooter.SetSize(int.Parse(wh[0]), int.Parse(wh[1]));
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
                        story.ShowNextLine();
                        story.ShowNextLine();
                        yield return SettleSeconds;
                        shooter.Save(outDir, "01b_story" + suffix);
                    }
                }

                if (first)
                {
                    PlayColonyForward(economy);
                }

                foreach (KeyValuePair<string, Action> shot in GetShotList(economy))
                {
                    CloseEverything();
                    yield return CloseSeconds;
                    shot.Value();
                    yield return SettleSeconds;
                    shooter.Save(outDir, shot.Key + suffix);
                }
            }

            CloseEverything();
            shooter.Dispose();
        }

        // The named screens to capture, in order, each with how to open it.
        private static IEnumerable<KeyValuePair<string, Action>> GetShotList(ColonyEconomy economy)
        {
            foreach (KeyValuePair<string, Action> shot in GetTabShots(economy))
            {
                yield return shot;
            }

            foreach (KeyValuePair<string, Action> shot in GetMinigameShots())
            {
                yield return shot;
            }

            foreach (KeyValuePair<string, Action> shot in GetPanelShots(economy))
            {
                yield return shot;
            }

            foreach (KeyValuePair<string, Action> shot in GetPlanetShots(economy))
            {
                yield return shot;
            }
        }

        private static IEnumerable<KeyValuePair<string, Action>> GetTabShots(ColonyEconomy economy)
        {
            yield return MakeShot("02_colony", () => ShowTab(economy, "Colony", 0f));
            yield return MakeShot("03_buildings", () => ShowTab(economy, "Colony", 1f));
            yield return MakeShot("04_research", () => ShowTab(economy, "Research", 0f));
            yield return MakeShot("04b_research_more", () => ShowTab(economy, "Research", ResearchMoreScroll));
            yield return MakeShot("05_council", () => ShowTab(economy, "Drift", 0f));
            yield return MakeShot("05b_road", () => ShowTab(economy, "Drift", 1f));
            yield return MakeShot("06_daily", () => ShowTab(economy, "Daily", 0f));
            yield return MakeShot("07_settings", () => ShowTab(economy, "Settings", 0f));
            yield return MakeShot("08_bubble", () =>
            {
                ShowTab(economy, "Colony", 0f);
                Find<MinigameRunner>().SkipToOffer();
            });
        }

        private static IEnumerable<KeyValuePair<string, Action>> GetMinigameShots()
        {
            for (int i = 0; i < MinigameShotCount; i++)
            {
                int index = i;
                yield return MakeShot($"08_minigame_{i + 1}", () => PlayMinigame(index));
            }

            yield return MakeShot("08_result", () =>
            {
                PlayMinigame(0);
                StopMinigameRound();
            });
        }

        private static IEnumerable<KeyValuePair<string, Action>> GetPanelShots(ColonyEconomy economy)
        {
            yield return MakeShot("09_drift", () => RunMethod(Find<DriftPanel>(), "OpenDraw"));
            yield return MakeShot("10_upgrade", () =>
            {
                ShowTab(economy, "Colony", 1f);
                OpenFirstReadyUpgrade(economy);
            });
            yield return MakeShot("11_planet_card", () =>
            {
                ShowTab(economy, "Colony", 0f);
                RunMethod(Find<ColonyHUD>(), "ShowPlanetInfo");
            });
            yield return MakeShot("12_playtest_tools", () => ShowTab(economy, "Settings", 1f));
        }

        private static void OpenFirstReadyUpgrade(ColonyEconomy economy)
        {
            ColonyEconomyModel model = economy.Model;
            model.AddCredits(UpgradeCredits);
            for (int i = 0; i < model.BuildingCount; i++)
            {
                if (model.IsUpgradeReady(i))
                {
                    UpgradePopup.Open(UIShell.Instance, economy, i);
                    break;
                }
            }
        }

        // Each kind of planet, grown a little. The Frost Moon is shown at night.
        private static IEnumerable<KeyValuePair<string, Action>> GetPlanetShots(ColonyEconomy economy)
        {
            int types = economy.Drift?.Settings.PlanetTypes.Count ?? 0;
            for (int typeIndex = 1; typeIndex < types; typeIndex++)
            {
                int planet = typeIndex;
                string id = economy.Drift.Settings.GetPlanetType(typeIndex).id;
                yield return MakeShot($"13_planet_{id}", () => ShowGrownPlanet(economy, planet));
                yield return MakeShot($"13_planet_{id}_list", () => ShowTab(economy, "Colony", PlanetListScroll));
                yield return MakeShot($"13_planet_{id}_card", () =>
                {
                    ShowTab(economy, "Colony", 0f);
                    RunMethod(Find<ColonyHUD>(), "ShowPlanetInfo");
                });
            }
        }

        // Skips to a planet, grows it to level 2, waits for night if it has one.
        private static void ShowGrownPlanet(ColonyEconomy economy, int planet)
        {
            economy.SkipToPlanet(planet);
            CloseEverything();
            ColonyEconomyModel model = economy.Model;
            for (int step = 0; step < GrowSteps && model.Level < GrownLevel; step++)
            {
                model.Tick(TickSeconds);
                BuyAll(economy);
                if (model.CanStartProject)
                {
                    economy.TryStartProject();
                }
            }

            for (int step = 0; step < NightWaitSteps && model.Planet.HasNight && !model.IsNight; step++)
            {
                model.Tick(TickSeconds);
            }

            ShowTab(economy, "Colony", 0f);
        }

        // Offers a chosen minigame and starts it.
        private static void PlayMinigame(int index)
        {
            MinigameRunner runner = Find<MinigameRunner>();
            runner.SkipToOffer();
            PropertyInfo offered = typeof(MinigameSchedule).GetProperty("OfferedGame");
            offered.GetSetMethod(true).Invoke(runner.Schedule, new object[] { index });
            RunMethod(runner, "Play");
        }

        // Ends the running minigame's round, skipping to its result.
        private static void StopMinigameRound()
        {
            MinigameRunner runner = Find<MinigameRunner>();
            object game = typeof(MinigameRunner).GetField("game", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(runner);
            game.GetType().GetMethod("StopRound", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy).Invoke(game, null);
        }

        private static KeyValuePair<string, Action> MakeShot(string name, Action open) => new KeyValuePair<string, Action>(name, open);

        /*
        ┌─ UIShots ───────────────────────────────────────
        │  opens a shell tab, or the old UI's matching popup
        ├─ in ────────────────────────────────────────────
        │      economy   ColonyEconomy
        │      tab       string          "Colony", "Research", "Drift"…
        │      scroll    float           0 top, 1 bottom, negative leaves it
        ├─ example ───────────────────────────────────────
        │      "Colony", 1  →  Colony tab scrolled to the bottom
        */
        private static void ShowTab(ColonyEconomy economy, string tab, float scroll)
        {
            Type shell = typeof(ColonyHUD).Assembly.GetType("Driftward.UI.UIShell");
            if (shell != null)
            {
                shell.GetMethod("ShowTabForShots", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { tab, scroll });
                return;
            }

            switch (tab)
            {
                case "Research": RunMethod(Find<ResearchPanel>(), "Open"); break;
                case "Council": RunMethod(Find<DriftPanel>(), "OpenRoad"); break;
                case "Daily": RunMethod(Find<DailyPanel>(), "Open"); break;
                case "Settings": Find<SettingsPanel>().Open(); break;
                default:
                    ScrollRect scrollRect = UnityEngine.Object.FindAnyObjectByType<ScrollRect>();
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
                GameObject popup = GameObject.Find(name);
                if (popup != null)
                {
                    UnityEngine.Object.Destroy(popup);
                }
            }

            MinigameRunner runner = Find<MinigameRunner>();
            if (runner != null && runner.Schedule.IsPlaying)
            {
                RunMethod(runner, "Close");
            }

            Type shell = typeof(ColonyHUD).Assembly.GetType("Driftward.UI.UIShell");
            shell?.GetMethod("CloseAllForShots", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
        }

        // Plays the colony forward quickly so the screens have something to show:
        // buys the newest affordable buildings, starts terraforming and research,
        // and adds some Crystals.
        private static void PlayColonyForward(ColonyEconomy economy)
        {
            economy.Tutorial?.Skip();
            economy.Intro?.Skip();
            ColonyEconomyModel model = economy.Model;
            for (int step = 0; step < ForwardSteps && model.Level < GrownLevel; step++)
            {
                model.Tick(TickSeconds);
                BuyAll(economy);
                if (model.CanStartProject)
                {
                    economy.TryStartProject();
                }
            }

            for (int step = 0; step < ExtraBuySteps; step++)
            {
                model.Tick(TickSeconds);
                BuyAll(economy);
            }

            ResearchLab lab = economy.Research;
            if (lab != null)
            {
                model.Tick(ResearchWaitSeconds);
                ResearchItem first = lab.Settings.Items.FirstOrDefault(i => lab.CanStart(i, model));
                if (first != null)
                {
                    economy.TryStartResearch(first);
                }
            }

            economy.AddCrystals(ShotCrystals, "screenshots");
            economy.ClaimDailyGift();
        }

        private static void BuyAll(ColonyEconomy economy)
        {
            ColonyEconomyModel model = economy.Model;
            for (int i = model.BuildingCount - 1; i >= 0; i--)
            {
                for (int bought = 0; bought < BuysPerBuilding && model.CanAfford(i); bought++)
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
        ┃      SetSize(int, int)     →  void
        ┃      Save(string, string)  →  void
        ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        ┃      UIShots.RunShots   one per run
        */
        private sealed class Shooter : IDisposable
        {
            private const int DepthBufferBits = 24;
            private const int CameraHeight = 50000;
            private const float NearClip = 0.01f;
            private const float FarClip = 10f;
            private const int OpaqueAlpha = 255;
            private const float ByteScale = 255f;

            private RenderTexture scene;
            private RenderTexture ui;
            private Camera cam;
            private Camera uiCam;

            public void SetSize(int width, int height)
            {
                cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
                ReleaseTextures();
                scene = new RenderTexture(width, height, DepthBufferBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                ui = new RenderTexture(width, height, DepthBufferBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                cam.targetTexture = scene;

                if (uiCam == null)
                {
                    // Far off, where it sees nothing but the canvas in front of it.
                    GameObject cameraObject = new GameObject("UiShotsCamera");
                    cameraObject.transform.position = new Vector3(0, CameraHeight, 0);
                    uiCam = cameraObject.AddComponent<Camera>();
                    uiCam.clearFlags = CameraClearFlags.SolidColor;
                    uiCam.orthographic = true;
                    uiCam.nearClipPlane = NearClip;
                    uiCam.farClipPlane = FarClip;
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

                Color32[] output = new Color32[world.Length];
                for (int i = 0; i < world.Length; i++)
                {
                    Color blackPixel = overBlack[i], whitePixel = overWhite[i], worldPixel = world[i];
                    // Linear light: the UI over black, plus the scene times what shows through.
                    float red = blackPixel.r + (whitePixel.r - blackPixel.r) * worldPixel.r, green = blackPixel.g + (whitePixel.g - blackPixel.g) * worldPixel.g, bl = blackPixel.b + (whitePixel.b - blackPixel.b) * worldPixel.b;
                    output[i] = new Color32(GetGammaByte(red), GetGammaByte(green), GetGammaByte(bl), OpaqueAlpha);
                }

                Texture2D tex = new Texture2D(scene.width, scene.height, TextureFormat.RGBA32, false);
                tex.SetPixels32(output);
                tex.Apply();
                Directory.CreateDirectory(outDir);
                string path = Path.Combine(outDir, name + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log($"[UIShots] wrote {Path.GetFullPath(path)} (framing m12={cam.projectionMatrix.m12:0.000})");
            }

            private static byte GetGammaByte(float linear) => (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.LinearToGammaSpace(Mathf.Clamp01(linear))) * ByteScale);

            private static Color[] Read(RenderTexture texture)
            {
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = texture;
                Texture2D tex = new Texture2D(texture.width, texture.height, TextureFormat.RGBAFloat, false, true);
                tex.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
                tex.Apply();
                RenderTexture.active = previous;
                Color[] pixels = tex.GetPixels();
                UnityEngine.Object.DestroyImmediate(tex);
                return pixels;
            }

            private void ReleaseTextures()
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
                ReleaseTextures();
                if (uiCam != null)
                {
                    UnityEngine.Object.Destroy(uiCam.gameObject);
                }
            }
        }

        // ─── save file ───────────────────────────────────────────────────

        private static string SavePath => Path.Combine(Application.persistentDataPath, SaveSystem.FileName);
        private static string BackupPath => SavePath + ".uishots-backup";
        private static string NoSaveMarker => SavePath + ".uishots-none";

        private static void HideRealSave()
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

        private static void RestoreRealSave()
        {
            if (File.Exists(BackupPath))
            {
                File.Copy(BackupPath, SavePath, true);
                File.Delete(BackupPath);
                Debug.Log("[UIShots] put the real save back");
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

        private static void RunMethod(object target, string method)
        {
            MethodInfo methodInfo = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (methodInfo == null)
            {
                throw new MissingMethodException(target.GetType().Name, method);
            }

            methodInfo.Invoke(target, null);
        }

        private static string GetArgument(string name)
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
