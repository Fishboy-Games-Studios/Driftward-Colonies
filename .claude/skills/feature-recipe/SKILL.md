---
name: feature-recipe
description: The order of work for any new Driftward Colonies feature, from idea to reviewed PR - a short design note, a LaminarFlow ticket, a branch, the build, tests, and a PR - reusing the create-ticket, open-pr, unity-check, balance-sim and minigame-template skills. Use when a developer asks to add, build, make or implement a feature, mechanic, building, screen, minigame or system, or says "let's do X next". Not for one-line fixes or chores. Invoke as /feature-recipe <feature idea>.
---

# feature-recipe

Six steps, in order. Each one ends with something the developer can see. **Stop for the developer's OK after step 1 and step 2;** after that, keep going until the PR is open.

This skill only sets the order. The other skills hold the details, and AGENTS.md holds the rules; don't repeat or contradict them.

## 1. Design note

Write a short note in chat (or a Claude Doc if the developer wants one to keep), under about 300 words:

- **What the player sees and does**, in two or three sentences
- **Why it's fun or why it earns:** what it adds to the loop (more to buy, a reason to come back, an ad the player chooses to watch)
- **Numbers:** costs, timers, rewards. Propose them as a starting point, clearly marked; don't present them as decided
- **What it touches:** the real classes, scenes, prefabs and assets, by name. Read the code first
- **Out of scope:** what this first version won't do. Prefer the simple version that ships (AGENTS.md)
- **Open questions:** anything AGENTS.md lists as not decided (ad SDK, premium) and anything else that's the developer's call

If it's a minigame, follow the minigame-template skill's rules for length, reward and Double while writing the note.

Ask whether to go ahead, change it, or drop it. If it's more than one PR of work, split it here into parts that each make sense alone.

## 2. Ticket

Follow the create-ticket skill (`/create-ticket`) with the design note as the description. It shows a draft and creates nothing until the developer approves.

If LaminarFlow isn't set up on this machine (the create-ticket skill says how to tell), say so once and continue with `no-ticket` in names, only if the developer agrees.

## 3. Branch

AGENTS.md has the naming: `<dev>/<type>/<TICKET-ID>-<short-description>`, from an up-to-date `main`.

```
git fetch origin
git worktree add -b <branch> ../<short-folder-name> origin/main
```

Use a **separate worktree** when another task (another agent, or the developer) has the main checkout on its own branch. Never switch branches under it, and never stash or discard its changes. If the checkout is clean, idle and on `main`, `git switch -c <branch>` there is fine.

## 4. Build

- Code under `Assets/Scripts/`, editor-only code under `Assets/Scripts/Editor/`, tests under `Assets/Tests/Editor/`.
- Game logic in plain C# classes where possible (like `ColonyEconomyModel`), with a thin MonoBehaviour on top, so it can be tested without a scene.
- Numbers that designers tune go in ScriptableObject assets under `Assets/Data/`, not constants in code.
- Minigames: the minigame-template skill.
- New files and folders get their `.meta` from Unity: run unity-check `compile`, which imports them.
- Keep scene and prefab edits small, and note each one for the PR.

## 5. Test

Run, and read the results:

1. **New EditMode tests** for the rules the feature adds: at least the normal case, an edge (zero, max, empty) and anything that's saved and loaded.
2. **unity-check** `compile` and `tests` (`/unity-check`). All must pass.
3. **balance-sim** (`/balance-sim`) if the feature changes anything about earning or spending: costs, rates, timers, rewards, new buildings or currencies.
4. **unity-check** `screenshot` of the scene the feature shows up in, if it changes what the player sees. Look at the picture.

Fix what fails before going on. If something can't be run (Unity open, no license), say so; don't skip it silently.

## 6. PR

Follow the open-pr skill (`/open-pr`). In "How it was tested", give the counts from step 5, the balance-sim flags if it ran, and the screenshot paths you looked at. Reviewer is the other developer. **Don't merge it.**

Then tell the developer in a few plain sentences what was built, what was tested, and anything still open.
