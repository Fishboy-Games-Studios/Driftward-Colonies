---
name: edit-laminarflow
description: Change an existing LaminarFlow ticket or document for Driftward Colonies. Proposes every addition, edit and removal to the developer first and applies them only after approval. Lists the exact LaminarFlow calls so they don't have to be rediscovered each time. Use whenever a developer asks to update, edit, change, fix, rename, reassign, relabel, move or comment on a ticket or document. Invoke as /edit-laminarflow <ticket or document> <what to change>.
---

# edit-laminarflow

Changes one or more existing tickets or documents. **Nothing changes until the developer approves the proposal.**
There are no editing standards yet. Change only what was asked for.

## 0. Check the tools

This needs the `laminarflow` MCP tools `search`, `list_tickets`, `get_ticket`, `update_ticket`,
`move_ticket`, `get_document`, `save_document`, `add_comment` and `list_comments`.
If they aren't available, stop and follow the tools-setup skill (`/tools-setup laminarflow`).

## 1. Find it

| Given | Call |
|---|---|
| A ticket id like `DRIFT-21` | `list_tickets` with `project_id` (DRIFT, from `list_projects`) and `text`, or `search` with `type: "ticket"`. Match the `identifier` field |
| A ticket title or subject | `search` with `type: "ticket"` |
| A document title or subject | `search` with `type: "document"` |
| A UUID | `get_ticket` or `get_document` directly |

If more than one thing matches, list them and ask which one. Then read the current copy with
`get_ticket` or `get_document`. Keep its `version`.

Only if the change needs them:

| Call | Use |
|---|---|
| `list_statuses` (team) | Status names, for `move_ticket` |
| `list_labels` (team) | Label ids. The type labels match the branch types in AGENTS.md |
| `list_members` | Account ids for assignees. `me` also works |
| `list_epics` (project) | Epic ids |
| `list_comments` (`ticket_id` or `document_id`) | What has already been said |

## 2. Propose

Show every change before making any, grouped by item:

```
DRIFT-21  Add edit-laminarflow skill
  Status:    In Progress → Code Review
  Assignee:  Unassigned → Will
  Labels:    + Docs   − Chore
  Description:
    + <added line>
    − <removed line>
    ~ <old line>  →  <new line>
  Comment:   <text to add>
```

- Show only the fields that change. For long text, show only the changed lines with a little context.
- Mark every removal clearly. Never drop text that wasn't part of the request without proposing it.

Then ask whether to apply it as shown, change something, or drop it.

## 3. Apply

**Tickets**

| Change | Call | Watch out |
|---|---|---|
| Title, description, assignee, epic, labels | `update_ticket { id, ...only the changed fields }` | `description` replaces the whole text, so send the full new version. `label_ids` is the complete set, not a diff. `assignee_id: "none"` and `epic_id: "none"` clear them |
| Status | `move_ticket { id, status: "<name>" }` | Status names come from the team. `update_ticket` can't change status |
| A note | `add_comment { ticket_id, body, idempotency_key }` | Markdown |

**Documents**

| Change | Call | Watch out |
|---|---|---|
| Title or text | `save_document { id, title?, content? }` | `content` replaces the whole body, so send the full new version. It uses the `version` you read as `if_version` |
| A note | `add_comment { document_id, body, idempotency_key }` | |

## 4. Conflicts

If a write comes back with `ticket_conflict` or `document_conflict`, someone else changed it since you read it.
The error carries the current copy. Show the developer what changed, redo the proposal on top of it, and
wait for approval again. **Never retry with the old text.**

## 5. Report back

List what changed on each item, in one line each, and anything you were asked for but didn't do.

## Not covered

Deleting or archiving tickets and documents. If asked, say so and leave it to the developer in the app.
