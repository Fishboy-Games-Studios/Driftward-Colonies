/*
╔═ UIFitTests.cs ═══════════════════════════════════════════════════════════════════════
║  tests · ui fit
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      Unity Test Runner  →  PlayMode
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Driftward.Daily;
using Driftward.Economy;
using Driftward.Minigames;
using Driftward.Onboarding;
using Driftward.Research;
using Driftward.Save;
using Driftward.UI;
using Driftward.Zoom;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Driftward.Tests
{
    /*
    ┏━ UIFitTests ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃  checks every label fits its box and uses the game fonts
    ┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    ┃      Unity Test Runner   PlayMode, one per run
    */
    public sealed class UIFitTests
    {
        private const string ScenePath = "Assets/Scenes/Sandbox/FullGame.unity";
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        // Screen sizes as the canvas sees them: it always keeps at least
        // 1080 x 1920, so a 720x1600 phone is 1080x2400 on the canvas.
        private static readonly (string name, Vector2 canvas, Rect? safe)[] Screens =
        {
            ("1080x1920", new Vector2(1080, 1920), null),
            ("720x1600", new Vector2(1080, 2400), null),
            ("1080x2400 with a notch", new Vector2(1080, 2400), new Rect(0, 0.02f, 1, 0.94f)),
        };

        private static readonly float[] TypeScale = { Theme.Display, Theme.Title, Theme.Heading, Theme.Body, Theme.Small };

        private string savePath;
        private string backupPath;
        private readonly List<string> problems = new List<string>();

        [UnitySetUp]
        public IEnumerator MoveTheSaveAside()
        {
            savePath = SaveSystem.DefaultPath;
            backupPath = savePath + ".uifit-backup";
            if (File.Exists(savePath))
            {
                File.Copy(savePath, backupPath, true);
                File.Delete(savePath);
            }

            yield break;
        }

        [UnityTearDown]
        public IEnumerator PutTheSaveBack()
        {
            SafeAreaFit.Simulated = null;
            // The colony can't write the save any more, so the real file can go back first...
            ColonyEconomy economy = Object.FindAnyObjectByType<ColonyEconomy>();
            if (economy != null)
            {
                StopSaving(economy);
            }

            RestoreSave();

            // ...then leave the scene.
            Scene empty = SceneManager.CreateScene($"UiFitEmpty{System.Guid.NewGuid():N}");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
        }

        private void RestoreSave()
        {
            if (File.Exists(backupPath))
            {
                File.Copy(backupPath, savePath, true);
                File.Delete(backupPath);
            }
            else if (File.Exists(savePath))
            {
                File.Delete(savePath);
            }
        }

        [UnityTest]
        public IEnumerator Every_label_fits_its_box_and_uses_the_game_fonts()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Needs the editor to open the scene.");
            yield break;
#endif
            ColonyEconomy economy = Object.FindAnyObjectByType<ColonyEconomy>();
            Assert.That(economy, Is.Not.Null);
            // The test's made-up colony must never be written to the save file.
            StopSaving(economy);
            Canvas canvas = Object.FindAnyObjectByType<ColonyHUD>().GetComponent<Canvas>();
            Assert.That(canvas, Is.Not.Null);

            // A world-space canvas can be given any size, whatever the
            // window the tests run in.
            RectTransform canvasRect = (RectTransform)canvas.transform;
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRect.localScale = Vector3.one;
            canvasRect.sizeDelta = Screens[0].canvas;
            yield return WaitFrames(3);

            // The first-launch story, every line, on a fresh colony.
            StoryIntroPanel story = Object.FindAnyObjectByType<StoryIntroPanel>();
            Assert.That(story, Is.Not.Null);
            Assert.That(story.IsShowing, Is.True, "a new player should see the story first");
            for (int i = 0; i < StoryIntro.Lines.Length - 1; i++)
            {
                yield return FindFitProblemsAtAllSizes(canvasRect, $"story line {i + 1}", null);
                story.ShowNextLine();
                yield return new WaitForSecondsRealtime(0.6f);
            }

            yield return FindFitProblemsAtAllSizes(canvasRect, "story last line", null);
            story.ShowNextLine();
            Assert.That(economy.Intro.IsSeen, Is.True);
            yield return new WaitForSecondsRealtime(0.6f);

            // Then the tutorial's coach card.
            yield return FindFitProblemsAtAllSizes(canvasRect, "tutorial", null);
            economy.Tutorial?.Skip();

            LoadWorstCase(economy);
            yield return WaitFrames(3);
            UIShell shell = UIShell.Instance;
            Assert.That(shell, Is.Not.Null);

            foreach (UITab tab in System.Enum.GetValues(typeof(UITab)))
            {
                yield return FindFitProblemsAtAllSizes(canvasRect, $"{tab} tab", () => shell.ShowTab(tab));
            }

            yield return FindFitProblemsAtAllSizes(canvasRect, "toast", () =>
                shell.ShowToast("Needs 999.99Qa more credits. Play minigames and claim your daily gifts to get there!", Icon.Credits));
            yield return FindFitProblemsAtAllSizes(canvasRect, "celebration", () =>
                shell.ShowCelebration("Terraforming finished!", "Rainbow Bridge is done: +999% Water, +999% Harvest and +999% Happiness.", Icon.Planet));
            yield return FindFitProblemsAtAllSizes(canvasRect, "council draw", () => RunMethod(Object.FindAnyObjectByType<DriftPanel>(), "OpenDraw"));
            yield return FindFitProblemsAtAllSizes(canvasRect, "reset popup", () => Object.FindAnyObjectByType<SettingsPanel>().ShowResetConfirm());
            yield return FindFitProblemsAtAllSizes(canvasRect, "planet view", () => Object.FindAnyObjectByType<ZoomPanel>().Show(ZoomLevel.Planet));
            yield return FindFitProblemsAtAllSizes(canvasRect, "galaxy view", () => Object.FindAnyObjectByType<ZoomPanel>().Show(ZoomLevel.Galaxy));
            Object.FindAnyObjectByType<ZoomPanel>().Show(ZoomLevel.Colony);

            MinigameRunner runner = Object.FindAnyObjectByType<MinigameRunner>();
            yield return FindFitProblemsAtAllSizes(canvasRect, "minigame bubble", () => runner.SkipToOffer());
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                yield return FindFitProblemsAtAllSizes(canvasRect, $"minigame {i + 1}", () => PlayMinigame(runner, index, false));
                RunMethod(runner, "Close");
            }

            yield return FindFitProblemsAtAllSizes(canvasRect, "minigame result", () => PlayMinigame(runner, 0, true));
            RunMethod(runner, "Close");

            // Claim every mission: the cards leave and the "all done" card shows.
            ClaimEverything(economy);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return FindFitProblemsAtAllSizes(canvasRect, "daily, all done", () => shell.ShowTab(UITab.Daily));

            Assert.That(problems, Is.Empty, string.Join("\n", problems.Distinct().Take(40)));
        }

        private static void StopSaving(ColonyEconomy economy) =>
            typeof(ColonyEconomy).GetField("shouldUseSaveFile", All).SetValue(economy, false);

        [UnityTest]
        public IEnumerator The_check_catches_text_that_does_not_fit_and_wrong_fonts()
        {
            GameObject canvasObject = new GameObject("FitCheck", typeof(RectTransform), typeof(Canvas));
            RectTransform root = (RectTransform)canvasObject.transform;
            root.sizeDelta = new Vector2(1080, 1920);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            for (int i = 0; i < 6; i++)
            {
                UIKit.Label(UIKit.Box(root, "Fine", new Vector2(600, 80), new Vector2(0, i * 100)), "Short", Theme.Body, Color.white);
            }

            TextMeshProUGUI tooLong = UIKit.Label(UIKit.Box(root, "TooLong", new Vector2(120, 40), Vector2.zero),
                "A sentence much too long for its little box", Theme.Body, Color.white, fit: false, wrap: false);
            TextMeshProUGUI offScale = UIKit.Label(UIKit.Box(root, "OffScale", new Vector2(600, 120), new Vector2(0, -300)), "Big", 50f, Color.white);
            yield return null;

            FindFitProblems(root, "self-check");
            Object.Destroy(canvasObject);
            Assert.That(problems.Any(p => p.Contains("TooLong")), Is.True, "missed text that doesn't fit");
            Assert.That(problems.Any(p => p.Contains("OffScale") && p.Contains("type scale")), Is.True, "missed a size off the type scale");
            Assert.That(problems.Any(p => p.Contains("Fine")), Is.False, string.Join("\n", problems));
            Assert.That(tooLong, Is.Not.Null);
            Assert.That(offScale, Is.Not.Null);
        }

        // ─── setting up the worst case ───────────────────────────────────

        // Huge numbers everywhere, a high level, most research done with
        // the community choice waiting, and lots of Crystals.
        private static void LoadWorstCase(ColonyEconomy economy)
        {
            ColonyEconomyModel model = economy.Model;
            ColonySaveData data = new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion,
                credits = 9.9999e17,
                crystals = 999999,
                level = model.LevelCount - 1,
                projectsDone = 1,
                secondsPlayed = 9e6,
            };

            for (int i = 0; i < model.BuildingCount; i++)
            {
                data.buildings.Add(new BuildingSaveEntry { id = model.GetDefinition(i).id, count = 9999 });
            }

            ResearchLab lab = economy.Research;
            if (lab != null)
            {
                data.researchDone.AddRange(lab.Settings.GetItemsInBranch(ResearchBranch.Community).Select(r => r.id));
                data.researchDone.Add(lab.Settings.GetItemsInBranch(ResearchBranch.Nature).First().id);
                data.researchCurrent = lab.Settings.GetItemsInBranch(ResearchBranch.Nature).Skip(1).First().id;
                data.researchProgress = 1;
            }

            economy.Model.LoadFrom(data);
            lab?.ReadFrom(data);
            economy.Model.Tick(1);
            foreach (MissionKind kind in System.Enum.GetValues(typeof(MissionKind)))
            {
                economy.Daily?.AddMissionProgress(kind, 0.5);
            }
        }

        private static void ClaimEverything(ColonyEconomy economy)
        {
            DailyRewards daily = economy.Daily;
            foreach (MissionKind kind in System.Enum.GetValues(typeof(MissionKind)))
            {
                daily.AddMissionProgress(kind, 1e12);
            }

            economy.ClaimDailyGift();
            Object.FindAnyObjectByType<DailyPanel>();
            for (int i = 0; i < daily.Missions.Count; i++)
            {
                RunMethod(Object.FindAnyObjectByType<DailyPanel>(), "ClaimMission", i, UIShell.Instance.FloatLayer);
            }
        }

        private static void PlayMinigame(MinigameRunner runner, int index, bool finished)
        {
            runner.SkipToOffer();
            typeof(MinigameSchedule).GetProperty("OfferedGame").GetSetMethod(true).Invoke(runner.Schedule, new object[] { index });
            RunMethod(runner, "Play");
            if (finished)
            {
                object game = typeof(MinigameRunner).GetField("game", All).GetValue(runner);
                game.GetType().GetMethod("StopRound", All | BindingFlags.FlattenHierarchy).Invoke(game, null);
            }
        }

        // ─── checking ────────────────────────────────────────────────────

        // Opens something, then checks it at each screen size.
        private IEnumerator FindFitProblemsAtAllSizes(RectTransform canvas, string what, System.Action open)
        {
            open?.Invoke();
            foreach ((string name, Vector2 size, Rect? safe) in Screens)
            {
                canvas.sizeDelta = size;
                SafeAreaFit.Simulated = safe;
                // Let tweens settle and layouts catch up.
                yield return new WaitForSecondsRealtime(0.7f);
                int labelCount = FindFitProblems(canvas, $"{what} at {name}");
                Assert.That(labelCount, Is.GreaterThan(5), $"{what} at {name}: too few labels on screen to check");
                Debug.Log($"[UiFit] {what} at {name}: checked {labelCount} labels");
            }

            canvas.sizeDelta = Screens[0].canvas;
            SafeAreaFit.Simulated = null;
            UIShell.CloseAllForShots();
            yield return WaitFrames(2);
        }

        /*
        ┌─ UIFitTests ────────────────────────────────────
        │  adds each visible label's font, size or fit problem
        ├─ in ────────────────────────────────────────────
        │      canvas   RectTransform   labels under it
        │      where    string          prefix for each problem
        ├─ out ───────────────────────────────────────────
        │      int   labels checked for fit
        */
        private int FindFitProblems(RectTransform canvas, string where)
        {
            Canvas.ForceUpdateCanvases();
            int checkedLabels = 0;
            foreach (TMP_Text label in canvas.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text) || label.canvasRenderer.GetInheritedAlpha() < 0.05f)
                {
                    continue;
                }

                string id = $"{where}: {FormatPath(label.transform)} \"{FormatShortText(label.text)}\"";
                if (!Theme.IsThemeFont(label.font))
                {
                    problems.Add($"{id} uses the font {(label.font != null ? label.font.name : "none")}");
                }

                float size = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
                if (!TypeScale.Any(s => Mathf.Abs(s - size) < 0.01f))
                {
                    problems.Add($"{id} has size {size}, which isn't on the type scale");
                }

                Rect box = label.rectTransform.rect;
                if (box.width < 1f || box.height < 1f)
                {
                    continue;
                }

                checkedLabels++;
                label.ForceMeshUpdate(true, true);
                Vector2 used = label.textBounds.size;
                if (label.isTextOverflowing)
                {
                    problems.Add($"{id} overflows its box ({box.width:0}x{box.height:0})");
                }
                else if (label.textInfo.characterCount > 0 && (used.x > box.width + 2f || used.y > box.height + 2f))
                {
                    problems.Add($"{id} needs {used.x:0}x{used.y:0} but its box is {box.width:0}x{box.height:0}");
                }
            }

            return checkedLabels;
        }

        private static IEnumerator WaitFrames(int frameCount)
        {
            for (int i = 0; i < frameCount; i++)
            {
                yield return null;
            }
        }

        private static void RunMethod(object target, string method, params object[] args)
        {
            MethodInfo methodInfo = target.GetType().GetMethods(All).First(x => x.Name == method && x.GetParameters().Length == args.Length);
            methodInfo.Invoke(target, args);
        }

        private static string FormatPath(Transform transform)
        {
            List<string> names = new List<string>();
            for (int i = 0; i < 4 && transform != null; i++, transform = transform.parent)
            {
                names.Insert(0, transform.name);
            }

            return string.Join("/", names);
        }

        private static string FormatShortText(string text)
        {
            text = text.Replace("\n", " ");
            return text.Length > 40 ? text.Substring(0, 40) + "..." : text;
        }
    }
}
