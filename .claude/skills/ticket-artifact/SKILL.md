---
name: ticket-artifact
description: Make or update a living ticket artifact, a Claude Artifact with a status bar, tabs and labelled parts, built from a fixed template in LaminarFlow's look with a light/dark toggle. Use when a developer asks for a ticket artifact or "the artifact" for a ticket, a high-level artifact diagram, or a new tab, part, diff or review-comment box on one. Invoke as /ticket-artifact <ticket or artifact link>.
---

# ticket-artifact

One living Claude Artifact per ticket: a fixed skeleton, little on screen, more when the developer asks.
**This file is all you load**, plus the one part snippet you need.

## Make one

1. Copy `template.html` from this skill's folder to a scratch file named `<TICKET-ID>.html`, outside the repo.
   **Never read `template.html` itself.** It is about 40 KB of styles and scripts that must stay out of context.
2. `grep -n "{{" <file>` and fill each placeholder: title, search line, ticket line, heading, three status fields.
3. Put parts in the Start panel, at the `PARTS GO HERE` comment. Read only the snippet you need:

| File in `parts/` | What it is |
|---|---|
| `picture-mock.html` | Small mock of the real screen, now beside wanted |
| `stack.html` | Box-and-arrow stack, 4 to 6 boxes, red where it goes wrong |
| `decision.html` | A decision waiting on the developer, options with Pick buttons |
| `uml-flow.html` | UML flowchart in SVG |
| `change-steps.html` | Proposed change: rail, step boxes, side-by-side diffs, note boxes |
| `review.html` | Review-comment boxes for AI reviewers, review bots, teammates |

4. Check by script: every `<script>` parses, tags balance, ids are unique.
   Preview it when layout or behaviour matters (a diagram, a new kind of part, anything with buttons):
   serve a copy on `127.0.0.1`, look at it in **both themes**, then stop the server.
   The page needs Claude's runtime for saved data and sends, so those parts stay disabled in a local preview.
5. Publish with the Artifact tool, following its own instructions, with exactly these capabilities:
   `{"comments": {}, "db": {"rules": [{"path": "", "read": "view", "write": "owner"}]}, "user": {}}`

Never save the artifact or its scratch copy inside the repo.

## Theme

The look is fixed and lives in the template. **Do not restyle it, and do not ask which theme to use.**

- Colours, fonts and corners are LaminarFlow's tokens: teal accent, elevation by background lightness,
  hairline borders, no shadows, `system-ui` and `ui-monospace`.
- Light and dark are both in the template. The round button at the top right of the header switches them.
- The page opens in the viewer's remembered choice, else the theme Claude's viewer sets, else the system's.
- Code diffs are a dark block in both themes.
- Write any new CSS against the theme variables (`--bg`, `--card`, `--ink`, `--accent`, `--bad`...),
  never a fixed hex, so it works in both themes.

## Update one

- **Same link always.** Republish to the same artifact. If the local copy is gone, read the artifact's
  `index.html` back, edit that copy and publish it.
- **Status:** edit only the JSON block with id `status`. `now` and `furthest` index into `stops`;
  `furthest` never goes down. Also `lap`, `state`, `why`, `waitingOn`, `asOf`.
- **New tab:** a `role="tab"` button in the tablist (`id="tab-X" aria-controls="X"`) and
  `<div class="panel" id="X" role="tabpanel" aria-labelledby="tab-X" hidden>` before the note line.
- **Report of finished work:** a second page on this same artifact, not new tabs. Follow
  `.claude/skills/change-report/SKILL.md`; its script adds the page and the Ticket / Report switch.
- **Remove what is stale.** A settled decision or a handled review comment is deleted, not marked
  done. Update `asOf` to the commit or time the page now matches.

## Rules

| Rule | Detail |
|---|---|
| Start small | The Start tab opens with at most a picture, one "why" diagram, and what waits on the developer |
| More on request | Detail arrives as a new tab or an expanded part, only when asked |
| No unrequested blocks | No test grids, fact tables or file lists unless asked |
| Labels | Every part has one: letter per group, number per part, `.n` for boxes on a rail (`R1.2`) |
| One level of box | A part holding boxes is a rail (`class="part rail"`), not a box. Never nest |
| Space | Text gets padding. Code, diffs and tables run edge to edge in their box |
| Rows | Inside a box every row is plus, small mono caps label, value |
| Diffs | Side by side, equal columns, dark block. Never inline minus and plus |
| Flowcharts | A node is verb plus object, about two words. Detail goes in the expander below |
| Review box | Tags, `+ Problem` in bold, `+ Proposed change` with the fix on a tint, Your call, `+ Review note` |
| Submit row | Any tab that asks the developer to respond (picks, review notes) ends with one Submit button |
| Note threads | A reply to a review note goes under that note as a thread, never only in chat |
| Wording | No lead-in labels ("In plain words:"). No italic quotes. No emoji; use → × · ✓ |
| Real names | Use the real class, method, scene or prefab name, never a description of it |

## Code inside a diff

Wrap each line in `<span class="mod|add|del">` (changed, added, removed) and the differing part of
a changed line in `<span class="wd">`. **Every line is its own span** (a plain `<span>` for an unchanged
line, `<span> </span>` for a blank one) and spans sit back to back with no newline between them:
`pre.diff` is a grid, so a raw newline or bare text becomes a stray row. Colour C# tokens with:

| Class | Token |
|---|---|
| `ty` · `if` · `an` | class, struct or type · interface · `[Attribute]` |
| `fd` `fc` `xf` | method declared · called · extension method call |
| `vr` `pr` `it` | local or field · property · `this` |
| `kw k-var` `kw k-ty` `kw k-if` | `var` · `class` `struct` `enum` `record` · `interface` |
| `kw k-cf` | `if` `else` `switch` `for` `foreach` `while` `return` `in` `is` |
| `kw k-priv` `k-prot` `k-int` `k-pub` | `private` → `protected` → `internal` → `public` |
| `kd` · `cm` · `nm` · `kw` | `///` XML doc · `//` comment · number · any other keyword |

## How the developer talks to the page

| Channel | On the page | Claude gets it by |
|---|---|---|
| One tap, sent | More, Pick, Submit (`data-send`) | A message to the watching session |
| Comment box, sent | The plus, Ask | A message with an anchor. Anchor `#tabs` means "add this tab" |
| Saved, not sent | Review note draft, Your call | Listing the artifact's data under `notes` or `decisions` |

**When a message starts "Submitted <id>"** (or the developer says "read my notes"):

1. List the artifact's data under `decisions` and under `notes`. Keep each note's `version`.
2. For every note with text, write its thread: `threads/<id>` =
   `{part, messages: [...earlier ones, {who: "dev", text: <their note>, at}, {who: "claude", text: <your reply>, at}]}`.
   Plain text only; the page shows it as written. Read the existing thread first so nothing is dropped.
3. Delete `notes/<id>` with the version from step 1, so their box clears. If the delete is refused,
   they have typed more since: leave it.
4. Act only on picks of `fix`. `discuss` gets a thread reply. `skip` means delete that box at the next publish.
5. Answer the comment thread with one line saying what you did.

- Claude may refuse a send that lands within a few seconds of other typing or clicking in the page.
  **Never build "type here, then send".** Typed text goes to the store; sends are one tap. The
  template's Submit therefore queues: one press, a "Sending in N s" countdown that restarts on any key
  or click, then it sends itself after 6.5 quiet seconds. Pressing it again cancels. If the automatic
  send is refused, the button becomes "Press to send now".
- A comment sent to Claude: act on it, then reply in its thread.
- Plain comments do not notify. Read them when the developer says they left some.
- Apply only the review comments the developer picked. List the rest and wait.
- The session must be watching the artifact. Publishing arms it.
