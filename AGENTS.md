# Driftward Colonies: agent guide

Read this before changing anything. If something here is out of date, fix it in the same PR as the change that made it so.

## The game

Driftward Colonies is an incremental mobile game about building colonies on different planets, in the spirit of Egg, Inc.

It is also our first release. The goal is to learn the whole path from idea to app store before starting a bigger game, so prefer the simple version that ships.

**Decided:**

- Unity, for iOS and Android
- Portrait only
- 3D low-poly models seen through an orthographic camera
- No backend: game logic and saves stay on the device
- Free to play with ads, including ads a player can choose to watch to speed up timers
- A premium option that removes ads

**Not decided. Ask, don't pick one:**

- Which ad SDK to use
- Whether premium is an in-app purchase or a separate app
- Whether premium players can still speed up timers, and how

## The project

| | |
|---|---|
| Unity | 6.7 LTS (`6000.7.0f1`), Universal Render Pipeline |
| Bundle ID | `com.fishboygamesstudios.driftwardcolonies` (iOS and Android) |
| Version | `0.1.0` in Player Settings |
| Android | IL2CPP, ARM64 only, as Google Play requires |
| Orientation | Portrait only |
| Main scene | `Assets/Scenes/Main.unity` |

The Unity project is the repo root, so `Assets/`, `Packages/` and `ProjectSettings/` sit at the top. Unity regenerates `Library/`, `Temp/`, `Logs/` and `UserSettings/`, which git ignores.

Put game code under `Assets/Scripts/`, and editor-only code in an `Editor/` folder inside it.

### Tickets

Tickets live in LaminarFlow. When a developer asks for one, follow `.claude/skills/create-ticket/SKILL.md` (in Claude Code: `/create-ticket <what it's for>`). It shows a draft and creates nothing until the developer approves.

### Commands

Use the [Unity CLI](https://docs.unity3d.com/hub/unity-cli) (`unity`). On Will's Mac it's at `~/.unity/bin/unity`, and the editor is on the external drive. Devin works on Windows, where the same commands run in PowerShell.

```bash
unity build --profile Android -o <outside-the-repo>/Driftward.apk   # Android test build
unity build --profile iOS -o <outside-the-repo>/ios                 # exports an Xcode project
unity test                                                          # EditMode and PlayMode tests
```

Mobile builds need the build profiles in `Assets/Settings/Build Profiles/`; `--target Android` or `--target iOS` alone fails. Never write build output inside the repo. iOS builds only work on a Mac. Close the editor before running a command-line build on the same project.

### Tool setup

If `unity`, `gh`, Git LFS or LaminarFlow is missing or failing, follow `.claude/skills/tools-setup/SKILL.md` (in Claude Code: `/tools-setup`). It checks all three tools, reports the gaps, and gives the steps to fix them. Never put LaminarFlow's address or a token in the repo.

### Ticket artifacts

When a developer asks for a ticket artifact, follow `.claude/skills/ticket-artifact/SKILL.md` (in Claude Code: `/ticket-artifact <ticket>`). The look is fixed in its template, with a light/dark toggle on the page, so never restyle it or ask which theme to use.

### Opening a PR

When a developer asks for a PR, follow `.claude/skills/open-pr/SKILL.md` (in Claude Code: `/open-pr`). It runs through naming, which files to include, project checks, the PR description, and the reviewer.

### Building a feature

For a new feature, follow `.claude/skills/feature-recipe/SKILL.md` (in Claude Code: `/feature-recipe <idea>`): a design note, a ticket, a branch, the build, tests, then a PR. Pop-up minigames follow `.claude/skills/minigame-template/SKILL.md` (`/minigame-template`).

### Checking without opening Unity

To compile, run tests or render screenshots from the command line, follow `.claude/skills/unity-check/SKILL.md` (`/unity-check`). It runs Unity in batch mode, needs the project closed in the editor, and never leaves Unity running. After changing building numbers, costs, rates or rewards, run the balance simulation with `.claude/skills/balance-sim/SKILL.md` (`/balance-sim`).

## Rules that are easy to break

- **This repo is public.** Never commit API keys, signing files, store credentials, or purchased Asset Store content.
- **The game must be playable offline.** Ads and purchases need a network connection, so handle them being unavailable.
- **Every file and folder under `Assets/` has a `.meta` file.** Commit, move and delete the two together. Never write or change a GUID by hand.
- **Use the Unity version in `ProjectSettings/ProjectVersion.txt`.** Upgrading Unity is its own ticket and PR.
- **Gameplay code is C#.** Unity's IL2CPP turns it into C++ when it builds, so don't write C++ unless a ticket asks for a native plugin.
- **Developers use both macOS and Windows.** Don't rename a file only by changing its letter case, because neither system treats that as a change. Keep paths short, and use only letters, numbers, dashes, underscores and spaces in file names. Write scripts so they run on both, or provide a PowerShell version.
- **Scenes and prefabs merge badly.** Keep edits to them small and list every one you touched in the PR.
- **Don't add a package or SDK** unless the ticket calls for it or a developer agrees.

## Branches

Never commit directly to `main`. Branch from an up-to-date `main` and merge back through a PR.

```
<dev>/<type>/<TICKET-ID>-<short-description>
```

For example: `will/feature/DRIFT-12-colony-upgrade-timer`

**`<dev>`** is the developer the work is for. An agent uses the prefix of the person who asked for the work, never its own name.

| Prefix | GitHub account |
|---|---|
| `will` | `Willpatbarr` |
| `devin` | `devinjburch` |

If you don't know who you are working for, run `gh api user --jq .login` and match the account.

**`<type>`** is one of:

| Type | Use it for |
|---|---|
| `feature` | Something new for the player |
| `bug` | Fixing something broken |
| `refactor` | Restructuring code without changing behavior |
| `art` | Models, textures, audio, animation |
| `chore` | Tooling, CI, packages, project settings |
| `docs` | Documentation only |

**`<TICKET-ID>`** is the ticket's ID exactly as LaminarFlow shows it. Tickets live in the **Driftward Colonies** project (key `DRIFT`) of the **FishBoy Games** team, so IDs look like `DRIFT-12`.

- Never invent an ID or reuse one from another ticket.
- If you weren't given one, ask.
- If the developer says there is no ticket, use `no-ticket`: `will/chore/no-ticket-update-gitignore`

**`<short-description>`** is two to five lowercase words joined by dashes.

## Commits

```
<TICKET-ID> [<type>]: <what the commit does>
```

For example: `DRIFT-12 [feature]: Add upgrade timer to colony buildings`

With no ticket, start with the type: `[chore]: Update gitignore`

Use the same types as branches.

## Pull requests

Titles use the same format as commits:

```
<TICKET-ID> [<type>]: <what changed>
```

For example: `DRIFT-12 [feature]: Add upgrade timer to colony buildings`

With no ticket: `[chore]: Update gitignore`

- The type and ticket ID must match the branch.
- One ticket per PR.
- Fill in every section of the PR template.
- Say what you tested and where (Editor, iOS, Android). If you couldn't open Unity, say so.
- Agents open PRs but don't merge them. A developer does that.

## Releases

Releases are tagged on `main` as `v<major>.<minor>.<patch>`, for example `v0.1.0`. Only create a tag when a developer asks.
