/*
╔═ UiFitTests.cs ═══════════════════════════════════════════════════════════════════════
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
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Driftward.Tests
{
    public sealed class UiFitTests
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
                NoSaving(economy);
            }

            RestoreSave();

            // ...then leave the scene.
            Scene empty = SceneManager.CreateScene($"UiFitEmpty{System.Guid.NewGuid():N}");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(s);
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
            NoSaving(economy);
            Canvas canvas = Object.FindAnyObjectByType<ColonyHUD>().GetComponent<Canvas>();
            Assert.That(canvas, Is.Not.Null);

            // A world-space canvas can be given any size, whatever the
            // window the tests run in.
            var canvasRect = (RectTransform)canvas.transform;
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRect.localScale = Vector3.one;
            canvasRect.sizeDelta = Screens[0].canvas;
            yield return Frames(3);

            // The first-launch story, every line, on a fresh colony.
            StoryIntroPanel story = Object.FindAnyObjectByType<StoryIntroPanel>();
            Assert.That(story, Is.Not.Null);
            Assert.That(story.IsShowing, Is.True, "a new player should see the story first");
            for (int i = 0; i < StoryIntro.Lines.Length - 1; i++)
            {
                yield return CheckAllSizes(canvasRect, $"story line {i + 1}", null);
                story.Next();
                yield return new WaitForSecondsRealtime(0.6f);
            }

            yield return CheckAllSizes(canvasRect, "story last line", null);
            story.Next();
            Assert.That(economy.Intro.Seen, Is.True);
            yield return new WaitForSecondsRealtime(0.6f);

            // Then the tutorial's coach card.
            yield return CheckAllSizes(canvasRect, "tutorial", null);
            economy.Tutorial?.Skip();

            WorstCase(economy);
            yield return Frames(3);
            UiShell shell = UiShell.Instance;
            Assert.That(shell, Is.Not.Null);

            foreach (UiTab tab in System.Enum.GetValues(typeof(UiTab)))
            {
                yield return CheckAllSizes(canvasRect, $"{tab} tab", () => shell.ShowTab(tab));
            }

            yield return CheckAllSizes(canvasRect, "Colony tab, sheet up", () => shell.Sheet.Set(true, true));
            yield return CheckAllSizes(canvasRect, "toast", () =>
                shell.Toast("Needs 999.99Qa more credits. Play minigames and claim your daily gifts to get there!", Icon.Credits));
            yield return CheckAllSizes(canvasRect, "celebration", () =>
                shell.Celebrate("Terraforming finished!", "Rainbow Bridge is done: +999% Water, +999% Harvest and +999% Happiness.", Icon.Planet));
            yield return CheckAllSizes(canvasRect, "council draw", () => Call(Object.FindAnyObjectByType<DriftPanel>(), "OpenDraw"));
            yield return CheckAllSizes(canvasRect, "reset popup", () => Object.FindAnyObjectByType<SettingsPanel>().ConfirmReset());
            yield return CheckAllSizes(canvasRect, "planet view", () => Object.FindAnyObjectByType<ZoomPanel>().Show(ZoomLevel.Planet));
            yield return CheckAllSizes(canvasRect, "galaxy view", () => Object.FindAnyObjectByType<ZoomPanel>().Show(ZoomLevel.Galaxy));
            Object.FindAnyObjectByType<ZoomPanel>().Show(ZoomLevel.Colony);

            MinigameRunner runner = Object.FindAnyObjectByType<MinigameRunner>();
            yield return CheckAllSizes(canvasRect, "minigame bubble", () => runner.OfferNow());
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                yield return CheckAllSizes(canvasRect, $"minigame {i + 1}", () => PlayMinigame(runner, index, false));
                Call(runner, "Close");
            }

            yield return CheckAllSizes(canvasRect, "minigame result", () => PlayMinigame(runner, 0, true));
            Call(runner, "Close");

            // Claim every mission: the cards leave and the "all done" card shows.
            ClaimEverything(economy);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return CheckAllSizes(canvasRect, "daily, all done", () => shell.ShowTab(UiTab.Daily));

            Assert.That(problems, Is.Empty, string.Join("\n", problems.Distinct().Take(40)));
        }

        [UnityTest]
        public IEnumerator The_building_list_pulls_up_and_back_down()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Needs the editor to open the scene.");
            yield break;
#endif
            NoSaving(Object.FindAnyObjectByType<ColonyEconomy>());
            yield return Frames(3);
            PullUpSheet sheet = UiShell.Instance.Sheet;
            var list = sheet.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            float scale = sheet.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
            float rest = sheet.Height;
            Assert.That(sheet.IsUp, Is.False);
            Assert.That(list.vertical, Is.False, "the resting list pulls the sheet instead of scrolling");

            yield return Drag(list.gameObject, 500f * scale);
            Assert.That(sheet.IsUp, Is.True, "dragging the list up opens the sheet");
            Assert.That(sheet.Height, Is.GreaterThan(rest * 1.8f));
            Assert.That(list.vertical, Is.True);
            float full = sheet.Height;

            yield return Drag(list.gameObject, 200f * scale);
            Assert.That(sheet.Height, Is.EqualTo(full).Within(1f), "an open list scrolls");
            list.verticalNormalizedPosition = 1f;
            list.StopMovement();
            yield return null;

            yield return Drag(list.gameObject, -500f * scale);
            Assert.That(sheet.IsUp, Is.False, "pulling down from the top closes it");
            Assert.That(sheet.Height, Is.EqualTo(rest).Within(1f));

            sheet.Toggle();
            UiShell.Instance.ShowTab(UiTab.Research);
            Assert.That(sheet.Height, Is.EqualTo(full).Within(1f), "leaving the tab finishes the slide");
        }

        private static IEnumerator Drag(GameObject target, float by)
        {
            var e = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pressPosition = new Vector2(200, 300) };
            e.position = e.pressPosition + new Vector2(0, by * 0.05f);
            ExecuteEvents.Execute(target, e, ExecuteEvents.beginDragHandler);
            for (int i = 1; i <= 10; i++)
            {
                e.position = e.pressPosition + new Vector2(0, by * i / 10f);
                ExecuteEvents.Execute(target, e, ExecuteEvents.dragHandler);
                yield return null;
            }

            ExecuteEvents.Execute(target, e, ExecuteEvents.endDragHandler);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        private static void NoSaving(ColonyEconomy economy) =>
            typeof(ColonyEconomy).GetField("useSaveFile", All).SetValue(economy, false);

        [UnityTest]
        public IEnumerator The_check_catches_text_that_does_not_fit_and_wrong_fonts()
        {
            var go = new GameObject("FitCheck", typeof(RectTransform), typeof(Canvas));
            var root = (RectTransform)go.transform;
            root.sizeDelta = new Vector2(1080, 1920);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            for (int i = 0; i < 6; i++)
            {
                UiKit.Label(UiKit.Box(root, "Fine", new Vector2(600, 80), new Vector2(0, i * 100)), "Short", Theme.Body, Color.white);
            }

            TextMeshProUGUI tooLong = UiKit.Label(UiKit.Box(root, "TooLong", new Vector2(120, 40), Vector2.zero),
                "A sentence much too long for its little box", Theme.Body, Color.white, fit: false, wrap: false);
            TextMeshProUGUI offScale = UiKit.Label(UiKit.Box(root, "OffScale", new Vector2(600, 120), new Vector2(0, -300)), "Big", 50f, Color.white);
            yield return null;

            Check(root, "self-check");
            Object.Destroy(go);
            Assert.That(problems.Any(p => p.Contains("TooLong")), Is.True, "missed text that doesn't fit");
            Assert.That(problems.Any(p => p.Contains("OffScale") && p.Contains("type scale")), Is.True, "missed a size off the type scale");
            Assert.That(problems.Any(p => p.Contains("Fine")), Is.False, string.Join("\n", problems));
            Assert.That(tooLong, Is.Not.Null);
            Assert.That(offScale, Is.Not.Null);
        }

        // ─── setting up the worst case ───────────────────────────────────

        // Huge numbers everywhere, a high level, most research done with
        // the community choice waiting, and lots of Crystals.
        private static void WorstCase(ColonyEconomy economy)
        {
            ColonyEconomyModel m = economy.Model;
            var data = new ColonySaveData
            {
                version = ColonySaveData.CurrentVersion,
                credits = 9.9999e17,
                crystals = 999999,
                level = m.LevelCount - 1,
                projectsDone = 1,
                secondsPlayed = 9e6,
            };

            for (int i = 0; i < m.BuildingCount; i++)
            {
                data.buildings.Add(new BuildingSaveEntry { id = m.GetDefinition(i).id, count = 9999 });
            }

            ResearchLab lab = economy.Research;
            if (lab != null)
            {
                data.researchDone.AddRange(lab.Settings.InBranch(ResearchBranch.Community).Select(r => r.id));
                data.researchDone.Add(lab.Settings.InBranch(ResearchBranch.Nature).First().id);
                data.researchCurrent = lab.Settings.InBranch(ResearchBranch.Nature).Skip(1).First().id;
                data.researchProgress = 1;
            }

            economy.Model.LoadFrom(data);
            lab?.ReadFrom(data);
            economy.Model.Tick(1);
            foreach (MissionKind kind in System.Enum.GetValues(typeof(MissionKind)))
            {
                economy.Daily?.Record(kind, 0.5);
            }
        }

        private static void ClaimEverything(ColonyEconomy economy)
        {
            DailyRewards d = economy.Daily;
            foreach (MissionKind kind in System.Enum.GetValues(typeof(MissionKind)))
            {
                d.Record(kind, 1e12);
            }

            economy.ClaimDailyGift();
            Object.FindAnyObjectByType<DailyPanel>();
            for (int i = 0; i < d.Missions.Count; i++)
            {
                Call(Object.FindAnyObjectByType<DailyPanel>(), "ClaimMission", i, UiShell.Instance.FloatLayer);
            }
        }

        private static void PlayMinigame(MinigameRunner runner, int index, bool finished)
        {
            runner.OfferNow();
            typeof(MinigameSchedule).GetProperty("OfferedGame").GetSetMethod(true).Invoke(runner.Schedule, new object[] { index });
            Call(runner, "Play");
            if (finished)
            {
                object game = typeof(MinigameRunner).GetField("game", All).GetValue(runner);
                game.GetType().GetMethod("Finish", All | BindingFlags.FlattenHierarchy).Invoke(game, null);
            }
        }

        // ─── checking ────────────────────────────────────────────────────

        // Opens something, then checks it at each screen size.
        private IEnumerator CheckAllSizes(RectTransform canvas, string what, System.Action open)
        {
            open?.Invoke();
            foreach ((string name, Vector2 size, Rect? safe) in Screens)
            {
                canvas.sizeDelta = size;
                SafeAreaFit.Simulated = safe;
                // Let tweens settle and layouts catch up.
                yield return new WaitForSecondsRealtime(0.7f);
                int n = Check(canvas, $"{what} at {name}");
                Assert.That(n, Is.GreaterThan(5), $"{what} at {name}: too few labels on screen to check");
                Debug.Log($"[UiFit] {what} at {name}: checked {n} labels");
            }

            canvas.sizeDelta = Screens[0].canvas;
            SafeAreaFit.Simulated = null;
            UiShell.CloseAllForShots();
            yield return Frames(2);
        }

        private int Check(RectTransform canvas, string where)
        {
            Canvas.ForceUpdateCanvases();
            int checkedLabels = 0;
            foreach (TMP_Text t in canvas.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.canvasRenderer.GetInheritedAlpha() < 0.05f)
                {
                    continue;
                }

                string id = $"{where}: {Path(t.transform)} \"{Short(t.text)}\"";
                if (!Theme.IsThemeFont(t.font))
                {
                    problems.Add($"{id} uses the font {(t.font != null ? t.font.name : "none")}");
                }

                float size = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
                if (!TypeScale.Any(s => Mathf.Abs(s - size) < 0.01f))
                {
                    problems.Add($"{id} has size {size}, which isn't on the type scale");
                }

                Rect r = t.rectTransform.rect;
                if (r.width < 1f || r.height < 1f)
                {
                    continue;
                }

                checkedLabels++;
                t.ForceMeshUpdate(true, true);
                Vector2 used = t.textBounds.size;
                if (t.isTextOverflowing)
                {
                    problems.Add($"{id} overflows its box ({r.width:0}x{r.height:0})");
                }
                else if (t.textInfo.characterCount > 0 && (used.x > r.width + 2f || used.y > r.height + 2f))
                {
                    problems.Add($"{id} needs {used.x:0}x{used.y:0} but its box is {r.width:0}x{r.height:0}");
                }
            }

            return checkedLabels;
        }

        private static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                yield return null;
            }
        }

        private static void Call(object target, string method, params object[] args)
        {
            MethodInfo m = target.GetType().GetMethods(All).First(x => x.Name == method && x.GetParameters().Length == args.Length);
            m.Invoke(target, args);
        }

        private static string Path(Transform t)
        {
            var names = new List<string>();
            for (int i = 0; i < 4 && t != null; i++, t = t.parent)
            {
                names.Insert(0, t.name);
            }

            return string.Join("/", names);
        }

        private static string Short(string s)
        {
            s = s.Replace("\n", " ");
            return s.Length > 40 ? s.Substring(0, 40) + "..." : s;
        }
    }
}
