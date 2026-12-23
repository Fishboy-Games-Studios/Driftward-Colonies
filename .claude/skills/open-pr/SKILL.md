---
name: open-pr
description: Commit, push and open a pull request for Driftward Colonies the way AGENTS.md says to: a correctly named branch, only the files that belong, project checks run, the PR template filled in, and the other developer asked to review. Use whenever a developer asks to open, make, create, put up or submit a PR, or to ship, push or send their work for review. Invoke as /open-pr [TICKET-ID] [type].
---

# open-pr

Turns finished work into one reviewable PR. AGENTS.md holds the naming rules; this is the order to apply them in.

Every command here is the same in bash and PowerShell, except where a step says otherwise.

## 1. Work out the three names

| Name | Where it comes from |
|---|---|
| Dev prefix | `gh api user --jq .login`, matched against the table in AGENTS.md. Never the agent's own name |
| Ticket ID | Given by the developer or in the current branch name. If neither, **ask**. Use `no-ticket` only when they say there isn't one |
| Type | `feature`, `bug`, `refactor`, `art`, `chore` or `docs`, from what the change does. If two fit, ask |

Short description: two to five lowercase words joined by dashes, about what the change does for the game.

## 2. Get on the right branch

```
git fetch origin
git status -sb
```

- **On `main`:** `git switch -c <dev>/<type>/<TICKET-ID>-<short-description>`. Uncommitted work comes along.
- **On a branch with the wrong name, never pushed:** `git branch -m <correct-name>`.
- **On a branch with the wrong name, already pushed or with a PR:** leave it and tell the developer. Renaming breaks the PR.
- **Already has an open PR** (`gh pr view`): don't open another. Push the new commits and update that PR's description to match.

## 3. Choose the files

Look at `git status` and `git diff`, and stage files by name. **Never `git add -A` or `git add .`.**

Leave out, and list under "Not included" in the PR:

- Files Unity re-saved on its own that the change didn't need: render pipeline and volume assets in `Assets/Settings/`, `ProjectSettings/*.asset` nobody meant to change, `.vsconfig`, `UIToolkitProjectSettings.asset`. If unsure, show the diff and ask.
- Anything from another task. That is a separate PR.

Check before committing:

- Every added, moved or deleted file under `Assets/` has its `.meta` staged alongside it.
- No keys, signing files, `.env` files or purchased store assets. The repo is public.
- No build output, test results or anything under `Library/`, `Temp/`, `Logs/` or `UserSettings/`.
- Art, audio, fonts and models show `filter: lfs` in `git check-attr filter -- <file>`.
- No file is renamed only by changing its letter case.

## 4. Run the checks

From the repo root:

```
unity projects verify
```

It catches missing or orphaned `.meta` files, duplicate GUIDs and merge conflict markers without opening Unity. Fix anything it reports.

If any `.cs` file changed, check it against the code standards in AGENTS.md:

```
dotnet run --project tools/ci/check_code
```

Fix every failure it lists. For each flag, split the method or add the `check:allow` comment with a reason. Put the flags and overrides it printed in the PR under "How it was tested", so the reviewer knows where to look.

Then run the tests, writing the report outside the repo:

```
unity test --mode EditMode -o <temp-folder>/test-results.xml
```

`unity test` opens Unity in the background, so it fails while the developer has the project open. Then ask them to close it, or run `unity recompile` against the open editor to at least catch compile errors, and say which you did.

Don't build Android or iOS unless the change touches build settings, plugins or platform code, or the developer asks.

**Never write that something passed unless you ran it and saw it pass.**

## 5. Commit

```
<TICKET-ID> [<type>]: <what the commit does>
```

With no ticket: `[<type>]: <what the commit does>`. Imperative, under about 70 characters, then a blank line and a body when the change needs explaining. Several commits are fine if each has a reason to exist.

## 6. Push

Check whether `main` has moved on with `git log --oneline HEAD..origin/main`. If it has, say so in the PR; don't rebase a branch someone else has pulled.

```
git push -u origin HEAD
```

## 7. Open the PR

- **Title:** the same format as the commit, describing the whole PR.
- **Body:** every section of `.github/pull_request_template.md`, in that order, with the HTML comment removed:
  - **Ticket:** the ID with a LaminarFlow link if you have one, else "No ticket".
  - **What changed and why:** bullets with real class, scene and asset names. Add a "Not included" line for anything from step 3 that was left out.
  - **Change report:** if the ticket's artifact has a Report page (`/change-report`), add its link ending in `#report`
    as the last bullet of "What changed and why". Don't make a report just for the PR unless the developer asks.
  - **How it was tested:** what ran and where (Editor, iOS, Android, plus Windows or macOS), with counts such as "22 EditMode tests pass". List what wasn't tested.
  - **Scenes and prefabs touched:** from `git diff --name-only origin/main...HEAD`, every `.unity` and `.prefab` file, marked new, changed or deleted. Otherwise "None".
- **Reviewer:** the other developer from the table in AGENTS.md.

Write the body to a temporary file outside the repo, then:

```
gh pr create --base main --title "<title>" --body-file <file> --reviewer <their GitHub login>
```

Open it as a draft (`--draft`) if the developer says the work isn't finished, or if the checks found problems that are still unfixed.

## 8. Report back

Give the PR link, the branch name, what was tested, and anything left out or still open.

If the PR links a change report, remind the developer every time: the artifact is private until they share it,
so the reviewer can't open the link yet. They set it to **anyone with the link** from the artifact's Share menu.
An agent can't change sharing. **Don't merge it.** A developer does that.
