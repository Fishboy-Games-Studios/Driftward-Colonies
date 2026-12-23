---
name: change-report
description: Add a change report to a ticket's artifact as its own Report page, showing how finished work changed the architecture at a glance: before and after diagrams of the areas and the classes, coloured by what was added, modified or removed, and design metric levels as cards. Use when a developer asks for a report of completed work, a change report, an architecture report, or "the report" for a ticket, PR, branch or commit. Invoke as /change-report <ticket, PR, branch or commit>.
---

# change-report

The report is a second page on the ticket's artifact, never a separate artifact and never extra tabs on the ticket page.
You write one small data file; `add_report.py` in this folder draws the diagrams, tags, cards and dialogs from it.

**Never read `add_report.py` or the ticket-artifact template.** Read `example.json` instead: it is a full data file.

## Make one

1. **Find the change.** A PR, branch or commit range: `git diff --stat <base>...<head>`, then read the changed code.
   Before is the base, after is the head. Rate and draw only what you read, and say what you did not read.
2. **Get the artifact's scratch copy.** If the ticket has an artifact, read its `index.html` back to a scratch file
   outside the repo. If it has none, make the ticket page first with `/ticket-artifact`.
3. **Write `report.json`** next to the scratch copy, in the shape below.
4. **Build it.** Every problem in the data is listed in one run; fix them all, then run it again.

   ```
   python3 .claude/skills/change-report/add_report.py --data <report.json> --html <artifact.html>
   ```

   Running it again replaces the old report and leaves the ticket page alone.
5. **Look at it** the way `/ticket-artifact` step 4 says, in both themes, on `#report`, `#report-classes` and `#report-metrics`.
   Check that no line runs through a box and no two boxes touch.
6. **Update the same artifact**, following `/ticket-artifact` "Update one". Set the status `why` to say the report is on the Report page.
7. **Tell the developer** the link ends in `#report`, and that the artifact is private until they share it (see `/open-pr`).

## The data file

| Key | What goes in it |
|---|---|
| `title` | One line: how this change altered the code |
| `source` | What was compared, such as `commit 95a073f · before and after` or `PR 31 · main to head` |
| `summary` | One sentence of counts: areas, classes and relations added, changed, removed |
| `areas` | The zoomed-out diagram: subsystems and what each needs from the others |
| `classes` | The zoomed-in diagram: the classes this change touches or connects to |
| `metrics` | One card per class or method that was rated |
| `notRated` | What was left unrated and why |

Leave out `areas` when the change stays inside one area, and `classes` when no class or relation changed. Never leave out both for a code change.

In any text, `` `Name` `` shows as a code name.

### Change colours

Every box and link takes an optional `"change"`:

| Value | Meaning | Drawn |
|---|---|---|
| left out | untouched | plain, in both diagrams |
| `mod` | code inside it changed; for a link, what it carries or its kind changed | blue, in both |
| `add` | new | green, after only |
| `del` | gone | red, before only |

A link that touches an added or removed box must carry the same change.

### `areas`

- `boxes`: name → `{"col", "row", "change"}`. A grid, counted from 0. Put the area most others use in the middle.
- `links`: `{"from", "to", "change"}`, where `from` needs something `to` provides. Two areas that need each other get two links.
- Lines are drawn straight between boxes. If the script says a line runs through a box, move a box, or give
  that link `"points": [[x, y], ...]` to go around; the last point touches the `to` box.
- `note`: what counts as modified here, and what was left out.

### `classes`

- `boxes`: name → `{"col", "y", "change"}`. Columns run left to right from the class that owns to the class that is owned.
  Without `y`, boxes stack down their column in the order written. An untouched box appears only where a line reaches it.
- `links`: `{"from", "to", "kind", "mult", "change"}`. `from` is the class that holds or uses `to`, and must be in a column to its left.

| `kind` | When | Drawn at `to` |
|---|---|---|
| `comp` | `from` creates `to` and owns its lifetime | filled diamond |
| `agg` | `from` keeps a field of `to` that was handed to it | open diamond |
| `assoc` | `from` takes or returns `to` in a method, no field | arrow |
| `dep` | `from` only calls static members of `to` | dashed arrow |
| `inherit` | `from` extends or implements `to`; same column, one above the other | triangle |

- `mult` goes on `comp` and `agg`: `1`, `0…1` or `*`.
- A relation whose kind changed: `"kind"` is the new one, `"kindBefore"` the old, `"change": "mod"`.
- Keep it to about 15 boxes. Leave out enums, Unity base classes and tests, and say so in `note`.

### `metrics`

One entry per unit: `{"unit", "level", "ratings": [[metric, level, reason], ...]}`.
`level` is the design level and what the unit is, such as `encapsulation · new class`.

| Unit | Design level | Rate all of |
|---|---|---|
| A class and its public members | encapsulation | Convenience · Fidelity · Abstraction · Robustness |
| A method | modularization | Cohesion · Coupling |
| A loop, calculation or query worth a look | algorithm | Efficiency · Understandability · Malleability |
| An inheritance tree | class relation | Adaptability · Alignment · Redundancy |

- Rate every new class, every new public method that does real work, and any existing unit the change made better or worse.
- Use the level names exactly; the script rejects any other and lists the real ones.
- A reason is one short clause of evidence from the code, with real names. Never a restatement of the level.
- Understandability names the reader it assumes; Malleability names the roadmap it assumes.
- Robustness comes from the tests that exist, not from how careful the code looks.
- Never rate what you did not read. List it in `notRated`.

## Rules

| Rule | Detail |
|---|---|
| Glance first | The page must show what changed in the architecture before any text is read |
| Two diagrams, not a delta | Before and after are separate diagrams that share one layout |
| Real names | The real class, method and folder names, never a description |
| Nothing unrequested | No file lists, line counts or test grids unless the developer asks |
| Same artifact | One artifact per ticket. The report is its second page |
