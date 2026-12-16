---
name: balance-sim
description: Run the Driftward Colonies balance simulation, where bot players (Greedy, Guided, Cheapest) play the real building catalog for simulated hours, then read its report and flag slow or boring stretches, long waits, shortages, content nobody buys and levels nobody reaches. Use after any change to building numbers, costs, production, levels, projects, timers or rewards (BuildingCatalog.asset, BuildingRules, ColonyEconomyModel, EconomySettings), and when a developer asks whether the game is balanced, too slow, too fast or boring. Invoke as /balance-sim [compare].
---

# balance-sim

The simulation is a test that doesn't check anything: it plays the economy and prints a report. This skill runs it headless and turns the report into a short list of problems a player would feel.

## 0. Check it exists

The code is `Assets/Tests/Editor/Balance/BalanceSimulator.cs` (the bots and the report) and `BalanceSimTests.cs` (loads `Assets/Data/BuildingCatalog.asset` and runs every strategy). If they aren't on this branch, the economy branch that adds them hasn't merged yet: say so and stop. Don't write a new simulator without asking.

Read `BalanceSimTests.cs` once to see how many simulated hours it runs, and `BalanceSimulator.Strategy` for what each bot does:

| Bot | Plays like |
|---|---|
| Greedy | A min-maxer: saves for whatever adds the most credits per second per credit |
| Guided | A new player: does what the goal line says |
| Cheapest | An impatient player: buys the cheapest thing whenever it can |

## 1. Run it

Follow the unity-check skill: the project must be closed in the editor, outputs go outside the repo, and Unity must not be left running. The run is a test run with a filter, because the test is `[Explicit]` and a plain test run skips it:

```
-batchmode -nographics -projectPath <repo root> -logFile <out>/balance.log
-runTests -testPlatform EditMode -testFilter BalanceSimTests -testResults <out>/balance.xml
```

It takes a few seconds once Unity is open; the first run in a new worktree spends minutes importing.

**Read the report from the log, not from `Temp/balance_report.txt`.** Unity deletes `Temp/` when it quits, so that file is only there when the test runs inside an open editor. The report is the block of lines from the first `Strategy:` line to the last `Longest wait between purchases` line:

```powershell
$log = Get-Content "<out>\balance.log"
$start = ($log | Select-String '^Strategy: ' | Select-Object -First 1).LineNumber
$end = ($log | Select-String 'Longest wait between purchases' | Select-Object -Last 1).LineNumber
$log[($start - 1)..($end - 1)] | Set-Content "<out>\balance_report.txt"
```

macOS: `sed -n '/^Strategy: /,$p' <out>/balance.log | sed '/Longest wait between purchases/q'` gives the first bot; repeat per bot, or use the same line-number approach with `grep -n`.

If `balance.xml` doesn't show 1 passed test, or the log has no `Strategy:` line, the run failed: read the log for the reason (compile error, missing catalog) and report that instead.

## 2. Compare (optional)

With `compare`, or when the change is a rebalance, also run the simulation on the code before the change and show the two side by side:

```
git worktree add --detach ../Driftward-balance-base <base commit, usually origin/main or the branch point>
```

Run step 1 there, then `git worktree remove ../Driftward-balance-base`. Keep both reports outside the repo, named by commit.

## 3. Flag problems

Read each bot's block. The report has: when each building unlocked and was first bought, credits per second at set minutes, when each colony level was reached, project start and finish times, population and happiness, resource shortages, milestones, and the longest wait between purchases.

Flag anything past these lines. They are **starting points, not decided design**; if the developers agree on different ones, change this table in a PR.

| Flag | Rule | Why it matters |
|---|---|---|
| Long wait | Longest wait between purchases over **2 min in the first hour**, or over **5 min** later | Idle players still want a tap every minute or two early on |
| Boring stretch | Gap over **10 min in the first hour** (over **20 min** later) between new things: a building unlocking, a level, a project finishing | Nothing new to look at, so they close the app |
| Too dear at unlock | A building's "first bought" over **15 min** after its "unlocked", for the Guided bot | It shows up as locked-in-all-but-name |
| Dead content | A building every bot leaves at "never" bought or 0 owned | Wasted work, or a broken unlock |
| Never reached | A colony level, project or milestone at "never" for every bot | Check whether that's intended for this length of play |
| Flat growth | Credits/sec less than **1.5x** between two report points 15+ minutes apart | The number stops going up, which is the whole game |
| Runaway | Credits/sec more than **20x** between two neighbouring report points | Everything after becomes trivial |
| Shortage | A resource below 80% for over **2 min**, or one shortage spell over **5 min** | Production stalls and the player can't see why |
| Bad guidance | Guided reaches a level over **1.5x** later than Greedy, or Cheapest beats Guided | The goal line is steering new players wrong |

## 4. Report

Lead with one line: how many flags, and the worst one in a player's words ("Between minute 23 and 66 nothing new unlocks").

Then a short table of flags: what, which bot, the numbers from the report, and a suggested fix in terms of a real field (a cost, a rate, an unlock condition in `BuildingCatalog.asset` or `BuildingRules`). Suggest, don't change numbers, unless the developer asked for a rebalance.

If you ran `compare`, add what got better and what got worse.

End with the report file path, and put the flag count and the worst flags in the PR's "How it was tested".
