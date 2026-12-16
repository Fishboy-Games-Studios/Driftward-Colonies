---
name: create-ticket
description: Draft LaminarFlow tickets for Driftward Colonies from a developer's request, show the draft, and create them in the DRIFT project only after the developer approves. Proposes the project, status, assignee and type label from context. Use whenever a developer asks to make, write, file, add or log a ticket, bug or task, or to turn an idea or a list of work into tickets. Invoke as /create-ticket <what the ticket is for>.
---

# create-ticket

Turns a request into one or more LaminarFlow tickets. **Nothing is created until the developer approves the draft.**

## 0. Check the tools

This needs the `laminarflow` MCP tools: `list_teams`, `list_projects`, `list_statuses`, `list_labels`, `list_epics`, `list_members`, `list_tickets` and `create_ticket`. If they aren't available, stop and follow the tools-setup skill (`/tools-setup laminarflow`).

## 1. Look things up

Look up IDs every time; never hard-code them.

| Call | Use |
|---|---|
| `list_teams` | The **FishBoy Games** team |
| `list_projects` | That team's projects. Driftward Colonies (key `DRIFT`) is the default |
| `list_statuses` (team) | Status ids and names. **Backlog** is the default |
| `list_labels` (team) | `Feature`, `Bug`, `Refactor`, `Art`, `Chore`, `Docs`: the same six types as branch names in AGENTS.md |
| `list_epics` (project) | Epics the ticket could belong to. Driftward Colonies may have none yet |
| `list_members` | Account ids, only if someone will be assigned |

If something listed here is missing (the team, the project, Backlog, a label), say so and ask. Don't create statuses or labels, and don't file tickets anywhere else to work around it.

## 2. Check for duplicates

Search the project for tickets on the same thing: `list_tickets` with `project_id` and a key word or two as `text`. If one looks like the same work, show its ID and title and ask whether to go ahead, update that one instead, or stop.

## 3. One ticket or several

If the request clearly fits one PR, draft one ticket.

If it would take more than one PR (several systems, or separate code, art and UI work), **ask** whether they want one ticket or several. If several, show only the proposed titles as a numbered list, each with its type, and let them add, drop, merge or rename before drafting the details.

## 4. Draft

Show every ticket in chat like this, and nothing else yet:

```
Title:     Add upgrade timer to colony buildings
Type:      Feature (label)
Project:   Driftward Colonies (DRIFT)
Status:    Backlog
Assignee:  Unassigned
Epic:      None
Why here:  <one line, only if anything above differs from the defaults>

Description:
<Markdown>
```

**Title.** What the ticket does, starting with a verb, under about 70 characters. It's reused for the branch, commit and PR, so leave out the type and ID.

**Type.** Exactly one of the six labels, chosen from what the work is. If two fit, pick one and mention the other.

**Project, status, assignee and epic.** Default to Driftward Colonies, **Backlog**, **unassigned** and no epic. Propose something else only when the request or conversation points to it, and give the reason on the "Why here" line:

- "I'm doing this next", or work for the current push → **To Do**, assigned to the person who said so
- "I'm already working on this", or a ticket for work in progress → **In Progress**, assigned to them
- A named person → assign them
- A ticket for a PR that already exists → **Code Review**
- Work for a different project in the team → that project
- Work that plainly belongs to an existing epic (from `list_epics`) → that epic

Never propose **Done**, and never create an epic.

**Description.** There is no fixed format yet. Write a short Markdown description from the request and what you know about the repo and the game in AGENTS.md:

- What the work is and why
- What done looks like, if the request says
- Real class, scene and asset names where they're known
- Anything still undecided, as open questions

Don't invent requirements, numbers or designs the developer didn't give. List them as open questions instead.

Then ask whether to create it as shown, change something, or drop it.

## 5. Create

Only after the developer approves. For each ticket, in the order shown:

```
create_ticket  project_id, title, description, status_id, label_ids: [type label], assignee_id and epic_id (if any),
               idempotency_key: "drift-<YYYYMMDD>-<title in lowercase with dashes>"
```

The idempotency key makes a retry safe. If a call fails, retry it with the same key, never a new one.

## 6. Report

For each ticket created, give its identifier (`DRIFT-12`) and title, plus the branch name it implies from AGENTS.md: `<dev>/<type>/DRIFT-12-<short-description>`. The dev prefix is the developer who'll do the work, or leave `<dev>` if it's unassigned.

Say if anything wasn't created, and why.
