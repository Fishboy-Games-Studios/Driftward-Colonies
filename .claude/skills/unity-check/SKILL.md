---
name: unity-check
description: Run Unity for Driftward Colonies in batch mode, with no editor window, to check that the code compiles, run EditMode and PlayMode tests, and render scenes to PNG files. Requires the project to be closed in the Unity editor, and never leaves Unity running. Use whenever an agent needs to compile, test, screenshot or otherwise check the Unity project from the command line, including from the open-pr, balance-sim and feature-recipe skills. Invoke as /unity-check [compile|tests|playmode|screenshot <scene>|all].
---

# unity-check

Runs Unity headless and reads the results from files. **Never open the editor window, and never take over the developer's screen, mouse or keyboard.** Everything here goes through the command line and files.

With no argument, run `compile` and `tests`. `all` adds `playmode` and a `screenshot` of the main scene.

## Rules

- **The project must be closed in the editor.** Two Unity processes can't share one project folder. If it's open, stop and ask the developer to close it. Never kill an editor you didn't start: it may hold unsaved work.
- **Never leave Unity running.** Wait for every run to finish. If one hangs past its time limit, stop that process (and only that one) by its id, and say so.
- **Write every output outside the repo:** logs, test results, screenshots. Use a temp folder such as `$env:TEMP\driftward-check\<time>` (Windows) or `$TMPDIR/driftward-check/<time>` (macOS).
- **Never write that something passed unless you read the result file and saw it pass.**
- Unity re-saves some files on its own when it opens a project (`Assets/Settings/*RPAsset.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `.vsconfig`, `ProjectSettings/*.asset`). Don't commit them unless the change needed them; open-pr lists them under "Not included".
- A git worktree is its own Unity project with its own `Library/`. The first run there imports everything and takes several minutes; later runs are quicker.

## 1. Find Unity

The version is `m_EditorVersion` in `ProjectSettings/ProjectVersion.txt`. Use the first that exists:

1. The Unity CLI, `unity`, if it's on the PATH (see AGENTS.md). Then `unity test` and the rest of AGENTS.md's commands work, and it finds the editor itself.
2. The editor that Unity Hub installed:
   - Windows: `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe`
   - macOS: `/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity` (Will's editors are on an external drive; `unity editors -i` lists where)

The commands below call the editor directly, which works on both machines. If neither exists, follow the tools-setup skill (`/tools-setup unity`).

## 2. Check that the project is closed

Find a Unity process whose command line names this project folder.

Windows (PowerShell):

```powershell
$proj = (Resolve-Path .).Path
Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
  Where-Object { $_.CommandLine -match [regex]::Escape($proj) } |
  Select-Object ProcessId, CommandLine
```

macOS: `pgrep -fl "Unity.*-projectPath.*$(pwd)"`

Anything listed means the project is open. Ask the developer to close it, and wait. A Unity open on a **different** folder (another worktree or checkout) is fine.

## 3. Run

On Windows, `Unity.exe` returns before it finishes unless started with `Start-Process -Wait`. Use this helper, which also enforces a time limit:

```powershell
function Invoke-UnityBatch([string[]]$UnityArgs, [int]$Minutes = 20) {
  $unity = "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"
  $p = Start-Process -FilePath $unity -ArgumentList $UnityArgs -PassThru
  if (-not $p.WaitForExit($Minutes * 60 * 1000)) { Stop-Process -Id $p.Id -Force; return 'timeout' }
  return $p.ExitCode
}
```

Quote any path with spaces inside the argument, for example `"`"$out\log.txt`""`. On macOS, call the editor binary directly; it waits.

Every run starts with `-batchmode -projectPath <repo root> -logFile <out>/<name>.log`.

| Check | Extra arguments | Passes when |
|---|---|---|
| `compile` | `-nographics -quit` | Exit code 0, and the log has no `error CS` line |
| `tests` | `-nographics -runTests -testPlatform EditMode -testResults <out>/editmode.xml` | Exit code 0 |
| `playmode` | `-runTests -testPlatform PlayMode -testResults <out>/playmode.xml` | Exit code 0 |
| `screenshot` | `-executeMethod Driftward.EditorTools.SceneScreenshot.Capture -screenshotScenes <scene.unity>[,<scene2>] -screenshotOut <out> [-screenshotSize 1080x1920]` | Exit code 0, and `<out>/<SceneName>.png` exists |

- **Don't add `-quit` to a test run.** The test runner quits by itself, and `-quit` stops it before the tests run.
- `-testFilter <name>` runs only tests whose name matches (a class, method or namespace). `-testCategory <name>` runs a category.
- Tests marked `[Explicit]`, such as the balance simulation, only run when `-testFilter` names them. A plain `tests` run skips them; the balance-sim skill runs them.
- Test exit codes: `0` all passed, `2` some failed, `3` the run itself failed (often a compile error or a locked project). Read the log for `3`.
- **Screenshots need graphics:** never add `-nographics` there. `SceneScreenshot` (in `Assets/Scripts/Editor/`) opens each scene, points overlay canvases at the camera so the UI is drawn, renders the main camera, and never saves the scene. It shows the scene as saved in edit mode, not a game in progress. Phone portrait is `1080x1920`; `540x960` is quicker to look at.
- A missing or empty `SceneScreenshot` means the branch predates it; skip screenshots and say so.
- Unity deletes the project's `Temp/` folder when it quits, so anything a test writes there is gone afterwards. Read it from the log instead.

## 4. Read the results

- **Test XML** (NUnit 3 format): the `<test-run>` element's `total`, `passed`, `failed`, `skipped` attributes. For each `<test-case result="Failed">`, report its `fullname` and the `<message>` inside `<failure>`.
- **Log:** search for `error CS` (compile errors, with file and line), `Exception`, and `[SceneScreenshot]`. Licensing lines such as `Access token is unavailable` are normal offline noise.
- **Screenshots:** look at each PNG before describing it. If it shows only sky or a blank colour, the scene may have no content yet, or its camera points away; say what you see.

## 5. Report

One line per check: passed, failed or skipped, with counts ("41 EditMode tests pass, 0 fail, 1 skipped"). Then any failures, with the test name or file and line. Give screenshot paths in full. Then confirm that no Unity process you started is still running, and list any files Unity changed in `git status` that the work didn't need.
