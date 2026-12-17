---
name: tools-setup
description: Check a developer's machine for everything Driftward Colonies needs from Unity, GitHub and LaminarFlow, report what is missing, and give the steps to finish it. Read-only unless the developer agrees to a fix. Use when a developer is setting up, asks what they are missing, asks to check their setup or tools, or when another skill fails because Unity, gh, Git LFS or LaminarFlow isn't set up. Invoke as /tools-setup [unity|github|laminarflow].
---

# tools-setup

Finds what is left to set up for **Unity, GitHub and LaminarFlow**, and says how to finish it. Those are the only tools this skill covers. With an argument, check only that tool.

## Rules

- **Check first, change nothing.** Run every check, then report. Only run a fix after the developer says yes, and only fixes marked *agent may run* below.
- **Secrets stay with the developer.** Never ask for a token, password or license key in chat, never type one into a command, and never print one. The developer runs those commands in their own terminal.
- **Never write LaminarFlow's address or tokens into the repo.** The repo is public, and the address is the host's private Tailscale name.
- **Find out the system first:** macOS or Windows. Windows commands run in PowerShell and use `curl.exe`, not `curl`.
- If a check can't run (a tool is missing, or there's no network), mark it unknown and say why. Don't guess.

## Checks

Run them in this order; later tools depend on earlier ones.

### GitHub

| # | Check | How | Passes when |
|---|---|---|---|
| G1 | Git installed | `git --version` | Any version |
| G2 | Git identity | `git config user.name` and `git config user.email` | Both set |
| G3 | Git LFS installed | `git lfs version` | Any version |
| G4 | LFS active in this clone | `git config --get filter.lfs.process` | Prints `git-lfs filter-process` |
| G5 | Art came down through LFS | `git lfs ls-files` (if it lists files), then open one, such as a `.ttf` or `.png` | Real files, not 3-line text stubs starting `version https://git-lfs` |
| G6 | GitHub CLI signed in | `gh auth status` | Logged in to github.com |
| G7 | Known developer | `gh api user --jq .login` | The login is in AGENTS.md's developer table |
| G8 | Can push | `gh api repos/Fishboy-Games-Studios/Driftward-Colonies --jq .permissions.push` | `true` |
| G9 | Long paths (Windows only) | `git config --global core.longpaths`, and in PowerShell `(Get-ItemProperty HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem).LongPathsEnabled` | `true` and `1` |
| G10 | Short clone path (Windows only) | The repo root's full path | About 40 characters or fewer, and not inside OneDrive |

### Unity

Find the CLI: `unity` on PATH, else `~/.unity/bin/unity` (macOS) or `$HOME\.unity\bin\unity.exe` (Windows). Set `UNITY_NO_BANNER=1` and add `--format json` so the output is easy to read. The required version is `m_EditorVersion` in `ProjectSettings/ProjectVersion.txt`.

| # | Check | How | Passes when |
|---|---|---|---|
| U1 | Unity Hub installed | macOS: `/Applications/Unity Hub.app`. Windows: `C:\Program Files\Unity Hub\Unity Hub.exe` | Exists |
| U2 | Unity CLI installed | `unity --version` | Any version |
| U3 | CLI on PATH | `unity --version` in a new terminal, with no path | Runs. Other skills call `unity` by name |
| U4 | Required editor | `unity editors -i` | Lists the required version |
| U5 | Modules | Same output, `moduleNames` | `Android`, `Android SDK & NDK Tools` and `OpenJDK`; on macOS also `iOS` |
| U6 | Editor terms | `unity terms status <version>` | `accepted: true` |
| U7 | Signed in | `unity auth status` | `loggedIn: true` |
| U8 | License | `unity license status` | `active: true`, with Unity Personal or another license |
| U9 | Project is sound | `unity projects verify` from the repo root | `ok: true` with no findings |
| U10 | Smart Merge set up | `git config --get merge.unityyamlmerge.driver` | Prints a path to `UnityYAMLMerge` inside the required editor version, and that file exists |

### LaminarFlow

| # | Check | How | Passes when |
|---|---|---|---|
| L1 | Tailscale running | `tailscale status` (macOS app: `/Applications/Tailscale.app/Contents/MacOS/Tailscale status`) | Connected, not `Stopped` or `NeedsLogin` |
| L2 | MCP server added | `claude mcp get laminarflow` | Exists, type http, URL ends in `/mcp` |
| L3 | Server reachable | `curl -fsS <URL without /mcp>/healthz` (`curl.exe` on Windows) | HTTP 200 |
| L4 | Token works | `claude mcp list` | `laminarflow` shows connected. Failed with 401 means a missing, mistyped or revoked token |
| L5 | Token scopes | In this session, the `laminarflow` tools you were given | `list_tickets`, `create_ticket`, `list_projects` and `list_teams` are all there. A missing one means the token lacks `ticket:read`, `ticket:write`, `project:read` or `team:read` |
| L6 | On the team | Call `list_teams` and `list_projects` | The FishBoy Games team is listed, with the Driftward Colonies project (key `DRIFT`) |

L5 and L6 need the server loaded in this session. If L2 or L4 were just fixed, the developer has to restart Claude Code before those two can be checked.

## Report

Start with one line per tool: ready, or the number of gaps. Then list only the failed and unknown checks as one table: check, what you found, fix. Then give the fixes below as numbered steps, in check order, saying for each one who runs it: the developer, Will, or the agent if they agree.

End by saying what to re-run, which is usually `/tools-setup` again in a new terminal or session.

## Fixes

**G1, G3: Git and Git LFS.** macOS: `brew install git git-lfs`. Windows: install Git for Windows, which includes LFS.

**G2: identity.** The developer runs `git config --global user.name "<name>"` and `git config --global user.email "<email>"`, using the email on their GitHub account (or its noreply address).

**G4, G5: LFS in this clone.** *Agent may run:* `git lfs install --local`, then `git lfs pull`.

**G6: GitHub CLI.** Install from https://cli.github.com, then the developer runs `gh auth login` and picks GitHub.com, HTTPS and the browser.

**G7, G8: access.** Will adds them to the Fishboy-Games-Studios org with write access to the repo, and adds their prefix to AGENTS.md's developer table in a PR.

**G9: long paths.** *Agent may run:* `git config --global core.longpaths true`. For the registry setting, the developer runs this in an administrator PowerShell, then restarts:

```powershell
New-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem" -Name LongPathsEnabled -Value 1 -PropertyType DWORD -Force
```

**G10: clone path.** Re-clone to something like `C:\dev\Driftward-Colonies` after pushing any work.

**U1: Unity Hub.** macOS: `brew install --cask unity-hub`. Windows: the installer from https://unity.com/download.

**U2: Unity CLI.** macOS: `curl -fsSL https://unity.com/install.sh | bash`. Windows: `irm https://unity.com/install.ps1 | iex`.

**U3: PATH.** macOS (zsh): add `[ -f "$HOME/.unity/env" ] && . "$HOME/.unity/env"` to `~/.zshrc`. Windows: add `$HOME\.unity\bin` to the user PATH in Environment Variables. *Agent may run* either, with consent. Then open a new terminal.

**U4, U5: editor and modules.** Use the required version, not the newest one.

```
unity install <version> -m android --cm
unity install-modules --editor-version <version> -m android-sdk-ndk-tools --cm
```

On macOS, add `ios` to the first command's modules. `--cm` brings in the Android SDK, NDK and OpenJDK. These are large downloads, around 10 GB in all, so check free disk space first. `unity install-path -s <folder>` puts editors on another drive. Android's SDK has Google's license, which **the developer** reads and accepts: they run the command themselves, or tell the agent they accept it so it can add `--accept-eula`.

**U6: terms.** The developer runs `unity terms accept <version>` and reads them.

**U7: sign in.** The developer runs `unity auth login`, which opens a browser.

**U8: license.** The developer runs `unity license activate --personal --accept-eula`. Unity Personal is free under the revenue limit Unity sets; if they're unsure, they check Unity's current terms.

**U9: project problems.** Fix what `unity projects verify` reports, usually a missing `.meta` file from an incomplete pull, or conflict markers.

**U10: Smart Merge.** *Agent may run:* `tools/setup-smart-merge.sh` (macOS) or `tools\setup-smart-merge.ps1` (Windows) from the repo root. It only writes this clone's git config. Re-run after upgrading Unity.

**L1: Tailscale.** LaminarFlow runs on Will's home server and is reached only through Tailscale.

1. The developer installs Tailscale from https://tailscale.com/download and signs in.
2. **Will** shares the LaminarFlow server with them: Tailscale admin console → Machines → the server → Share.
3. The developer accepts the share.

**L2, L4: account, token and MCP.**

1. **Will** gives them the LaminarFlow address (the `https://` Tailscale URL) and the team's invite code.
2. The developer opens the address, creates an account, and joins the team with the code.
3. Signed in as **themselves**, they go to Settings → Tokens (`/settings/tokens`) and make a token labelled with their agent and machine, such as `claude-devin-windows`. Use their own account, not a separate agent account: LaminarFlow marks each change, comment and review request made with a token as "You (via token <label>)", so the agent's work stays visible. Use one token per machine so it can be revoked on its own.
4. Scopes: `ticket:read`, `ticket:write`, `project:read`, `team:read`. The token is shown once.
5. **In their own terminal, not through the agent**, they run:

   ```
   claude mcp add --scope user --transport http laminarflow <address>/mcp --header "Authorization: Bearer <token>"
   ```

   `--scope user` keeps the token in their own Claude settings, outside the repo.
6. They restart Claude Code.

**L3: unreachable.** Tailscale is off, the share wasn't accepted, or the server is down. If other machines can reach it, check L1; if none can, tell Will.

**L5: missing scopes.** A token's scopes can't be changed. Make a new one with the scopes above, run `claude mcp remove laminarflow --scope user`, repeat step 5, then revoke the old token in LaminarFlow.

**L6: not on the team.** The developer joins the FishBoy Games team with the invite code from Will, signed in as the account the token belongs to. A token can't join a team for its owner. If the token belongs to a different account than the one on the team, make a new token from the right account (see L5).
