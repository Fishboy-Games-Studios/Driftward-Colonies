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

Documents live in LaminarFlow too. To make one, follow `.claude/skills/create-document/SKILL.md` (`/create-document <what it's for>`). To change an existing ticket or document, follow `.claude/skills/edit-laminarflow/SKILL.md` (`/edit-laminarflow <ticket or document> <what to change>`). Both propose the change first and act only once the developer approves.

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

### Change reports

When a developer asks for a report of finished work, follow `.claude/skills/change-report/SKILL.md` (in Claude Code: `/change-report <ticket, PR or commit>`). The report is a second page on the ticket's artifact, built by that skill's script from one data file: before and after diagrams coloured by what changed, and design metric levels. A PR links to it; the developer has to share the artifact with anyone who has the link before the reviewer can open it.

### Opening a PR

When a developer asks for a PR, follow `.claude/skills/open-pr/SKILL.md` (in Claude Code: `/open-pr`). It runs through naming, which files to include, project checks, the PR description, and the reviewer.

### Building a feature

For a new feature, follow `.claude/skills/feature-recipe/SKILL.md` (in Claude Code: `/feature-recipe <idea>`): a design note, a ticket, a branch, the build, tests, then a PR. Pop-up minigames follow `.claude/skills/minigame-template/SKILL.md` (`/minigame-template`).

### Checking without opening Unity

To compile, run tests or render screenshots from the command line, follow `.claude/skills/unity-check/SKILL.md` (`/unity-check`). It runs Unity in batch mode, needs the project closed in the editor, and never leaves Unity running. After changing building numbers, costs, rates or rewards, run the balance simulation with `.claude/skills/balance-sim/SKILL.md` (`/balance-sim`).

### Checks on pull requests

GitHub Actions runs these on every PR. Run them locally before pushing with `python3 tools/ci/check_repo.py` (`python` on Windows).

| Check | Workflow | What it catches |
|---|---|---|
| Repo checks | `repo-checks.yml` | Missing or orphaned `.meta` files, disallowed file names, paths that differ only by case, conflict markers, LFS files committed without LFS |
| Naming | `naming.yml` | A branch, PR title or commit message that doesn't follow the rules below. Dev prefixes come from the developer table, so add new developers there |
| Code checks | `code-checks.yml` | C# that breaks the code standards below, on the lines the PR adds or changes. Run it locally with `dotnet run --project tools/ci/check_code` |
| Secret scan | `secret-scan.yml` | Keys, tokens and passwords in the PR's commits (gitleaks, configured in `.gitleaks.toml`). If it finds a real one, rotate it: deleting the commit doesn't un-leak it |

The checks become required on `main` through the ruleset in `.github/rulesets/main.json`. [docs/repo-settings.md](docs/repo-settings.md) says how to apply it and lists the other GitHub settings. Only a repo admin changes those; agents never do.

## Rules that are easy to break

- **This repo is public.** Never commit API keys, signing files, store credentials, or purchased Asset Store content.
- **The game must be playable offline.** Ads and purchases need a network connection, so handle them being unavailable.
- **Every file and folder under `Assets/` has a `.meta` file.** Commit, move and delete the two together. Never write or change a GUID by hand.
- **Use the Unity version in `ProjectSettings/ProjectVersion.txt`.** Upgrading Unity is its own ticket and PR.
- **Gameplay code is C#.** Unity's IL2CPP turns it into C++ when it builds, so don't write C++ unless a ticket asks for a native plugin.
- **Developers use both macOS and Windows.** Don't rename a file only by changing its letter case, because neither system treats that as a change. Keep paths short, and use only letters, numbers, dashes, underscores and spaces in file names. Write scripts so they run on both, or provide a PowerShell version.
- **Scenes and prefabs merge badly.** Keep edits to them small and list every one you touched in the PR. Unity's Smart Merge helps once `tools/setup-smart-merge.sh` (or `.ps1`) has been run in the clone.
- **Don't add a package or SDK** unless the ticket calls for it or a developer agrees.
- **A change to the save file needs a new save version.** When a field in `ColonySaveData` is added, renamed or changes meaning, bump `CurrentVersion`, teach the `ReadFrom`/`LoadFrom` methods to read the version before it, and add a sample of the new version to `SaveFormatTests`. Never edit an old sample: players' phones still hold files like it.

## Code standards

A script checks the C# standards, so nobody has to read code line by line to know it follows them. Run it before opening a PR, from anywhere in the repo. It needs the .NET SDK (8 or newer) and no Unity:

```bash
dotnet run --project tools/ci/check_code
```

It checks the lines changed since `origin/main` and prints every problem in one run as `file:line  rule  what to fix`. Fix them and run it again until it prints `0 failures`. Older code is only held to the rules when its lines change. `-- --all` lists every line in the project, and `-- --help` lists the other options.

**Write code this way, and the check passes:**

- **Types:** write the type of every local, never `var`.
- **Names:** full words (`model`, not `m`). Only `i` `j` `k`, `x` `y` `z` and lambda parameters may be one letter.
- **Methods** start with a verb from `methodVerbs` in `tools/ci/code_rules.jsonc`. Don't pick a near miss to get past the list: if no verb fits, add one there with a comment saying what it means.
- **Bools** start with Is, Has, Can or Should. A method that also hands back a result may start with Try.
- **Acronyms** are capitals: `buildingID`, `ColonyHUD`. At the start of a camelCase name they are lowercase: `id`.
- **Numbers** get a name: a `const` at the top of the class, above the methods and properties. Only `0`, `1` and `-1` are written inline. Tests may use numbers as inputs and expected values.
- **Nesting:** no more than 3 blocks inside each other in a method.
- **Files:** one class per file, named after it, in namespace `Driftward.<folder>`. Its enums and plain data types may share the file while only that file's types use them; a type used by two or more other files gets its own.
- **Kinds of type:** interfaces start with `I`; a `ScriptableObject` ends in `Settings`, `Definition` or `Catalog`; a `MinigameBase` ends in `Minigame`; a test class ends in `Tests` and its tests are sentences joined with underscores.
- **Events** are named for what happened (`TabChanged`), and the methods that handle them start with `On`.
- **Layout:** block namespaces, an access modifier on every member, braces around any body on its own line, no `#region`.
- **Comment boxes** follow the next section. The check covers corners, widths, sections, titles, the one-line summary, and that `methods` and `declares` name things that exist.

**A method does one thing.** The script can't judge that, so it prints a flag when a method shows a sign of doing more: "and" in its name or box summary, a `bool` parameter that switches what it does, divider comments inside it, more than 6 separate blocks, or more than 10 branches. A flag doesn't fail the check. Split the method, or keep it and say why with the comment below.

**Overrides.** When a rule is wrong for one place, say so where a reviewer will see it:

```csharp
// check:allow named-numbers pixel offsets of the icon font
private static void Draw(Icon icon, Painter painter)

return value / 2;  // check:allow named-numbers half, as in the formula

// check:allow-file full-words single letters are the maths notation here
```

- Above a statement or a method, the comment covers all of it. At the end of a line, it covers that line. `check:allow-file` covers the file.
- The reason is required, and the script lists every override in the change under `OVERRIDES`.
- To change a rule for everyone (turn it off, make it a flag, add a verb or an acronym), edit `tools/ci/code_rules.jsonc` in a PR.

After changing the checker itself, run `dotnet run --project tools/ci/check_code -- --self-test`. The files in `tools/ci/check_code/samples/` mark each line that must be reported with `// expect: <rule>`.

## Code comments

Comments in C# follow the OMLR comment format: boxes drawn with box-drawing characters, where the box's style and width show what it describes. The aim is that a box can be read by position, not by reading sentences.

**Rules**

- **One shape per kind of declaration.** Same box, same sections, same order, every time.
- **Box style and width show what's described.** Count the width from the corner character to the end of the line.

  | Describes | Corners | Width | Sections, in this order |
  |---|---|---|---|
  | File | `╔═ ╠═ ╚═` | 88 | summary · `declares` · `reached from` |
  | Type | `┏━ ┣━ ┗━` | 68 | summary · `type` · `attributes` (`cases` for an enum) · `methods` · `created by` |
  | Method | `┌─ ├─ └─` | 50 | summary · `in` · `out` · `example` |
  | Divider | `// ───` | 68 | a label only |

- **The sections are a closed set.** There's no section for side effects, exceptions, threading, callers or history. If one of those matters, put it in the summary; if it doesn't fit there, leave it out.
- **One line of prose per box: the summary.** A fragment starting with a verb, 12 words or fewer, never "This method…". Every other line is a name, a type or a literal value.
- **Leave out an empty section** instead of writing it with nothing under it.
- **Use a plain `/* … */` block comment**, at the declaration's own indentation. Never `///` XML doc comments, never `/**`, and never a leading `*` on each line.
- **Only file headers get a bottom border.** Every other box stays open at the bottom so it reads as part of the declaration below it.
- **Never repeat the signature.** A method box is titled with the type that declares it, not the method name.
- **A method gets a box only if its parameters, its body or what it returns isn't obvious.** Otherwise it gets no comment; rename it if the name doesn't explain it. Test methods get no boxes, and neither do Unity messages such as `Awake` or `Update` unless their body earns one.
- **File header:** the summary is placement (`layer · feature`), not purpose. `declares` lists every type in the file with its kind; drop it when the file holds one type. `reached from` says which scene, screen or flow uses the file.
- **Type box:** `type` is the base class and interfaces. `attributes` lists serialized and stored fields as name, type and a note that gives a default or a limit, never a description. `methods` lists only what other classes or Unity call, as `Name(ParamTypes)  →  ReturnType`, six at most; more means the class should be split. Keep it up to date, because nothing checks it. `created by` says what makes it and how long it lives.
- **Method box:** `in` lists every parameter or none. `example` is one line of real values, `input  →  output`, never placeholders. When the summary and example say it all, drop `in` and `out`.
- **Line up the columns** inside each section.
- **When changing an existing comment into a box,** replace the `///` comment for the same declaration and move any real fact into a section. Keep licence headers, `TODO`, `FIXME`, `#pragma` lines and comments inside method bodies as they are.

**Examples**

A file header, at the top of a file that holds more than one type:

```csharp
/*
╔═ ColonyEconomy.cs ════════════════════════════════════════════════════════════════════
║  game logic · economy
╠═ declares ════════════════════════════════════════════════════════════════════════════
║      ColonyEconomy         MonoBehaviour
║      IncomeSource          enum
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      GameBootstrap  →  one per colony scene
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
```

A type box:

```csharp
/*
┏━ ColonyEconomy ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
┃  earns money per second and pays out offline time
┣━ type ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
┃      MonoBehaviour
┣━ attributes ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
┃      money          double
┃      perSecond      double         sum of building output
┃      maxOffline     TimeSpan       8 h cap
┣━ methods ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
┃      Tick(float)               →  void
┃      PayOffline(DateTime)      →  double
┣━ created by ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
┃      GameBootstrap             lives for the scene
*/
public class ColonyEconomy : MonoBehaviour
```

An enum:

```csharp
/*
┏━ IncomeSource ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
┃  where a payout came from
┣━ cases ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
┃      Building      per-second output
┃      Offline       time away
┃      AdBoost       rewarded ad, 2×
*/
public enum IncomeSource
```

A method box, and the short form:

```csharp
/*
┌─ ColonyEconomy ─────────────────────────────────
│  pays earnings for time away, capped at 8 h
├─ in ────────────────────────────────────────────
│      lastSeen   DateTime   UTC
├─ out ───────────────────────────────────────────
│      double              money added
├─ example ───────────────────────────────────────
│      10/s, away 2 h  →  72000
*/
public double PayOffline(DateTime lastSeen)

/*
┌─ ColonyEconomy ─────────────────────────────────
│  cost of the next upgrade level
├─ example ───────────────────────────────────────
│      base 50, ×1.5 a level, level 3  →  168.75
*/
double NextUpgradeCost(int level)
```

A divider inside a long class:

```csharp
// ─── upgrades ────────────────────────────────────────────────────
```

Before finishing, run `dotnet run --project tools/ci/check_code` (see Code standards): it checks the corners, widths, sections, titles and summaries. What it can't check is whether a method earns a box, and whether each line says something true.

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

A new developer goes in this table and in `.github/CODEOWNERS`, which requests their review on every PR.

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

Releases are tagged on `main` as `v<major>.<minor>.<patch>`, for example `v0.1.0`. Only create a tag when a developer asks. Follow [docs/releasing.md](docs/releasing.md) for the version bump, smoke test and tag.

Pushing a tag publishes a GitHub Release (`release.yml`) whose notes list the merged PRs grouped by type. The type labels come from PR titles (`pr-labels.yml`), so a correct title is what puts a PR in the right section.
