---
name: create-document
description: Draft a LaminarFlow document for Driftward Colonies, show the draft, and create it only after the developer approves. Lists the exact LaminarFlow calls so they don't have to be rediscovered each time. Use whenever a developer asks to make, write, add or save a document, doc, page, spec or notes in LaminarFlow. Invoke as /create-document <what the document is for>.
---

# create-document

Turns a request into one LaminarFlow document. **Nothing is created until the developer approves the draft.**
There are no document standards yet: the content is plain Markdown, written from the request.

## 0. Check the tools

This needs the `laminarflow` MCP tools `list_projects`, `search`, `save_document` and `get_document`.
If they aren't available, stop and follow the tools-setup skill (`/tools-setup laminarflow`).

## 1. Look things up

Look up ids every time; never hard-code them.

| Call | Use |
|---|---|
| `list_projects` | Driftward Colonies (key `DRIFT`) is the default. Its `team_id` is the FishBoy Games team |
| `list_document_folders` (project) | Only if the developer names a folder. See the note in step 4 |
| `search` (`q`, `type: "document"`) | Documents on the same subject, for step 2 |

## 2. Check for duplicates

If `search` finds a document that looks like the same thing, show its title and id and ask whether to
go ahead, change that one instead (use the edit-laminarflow skill), or stop.

## 3. Draft

Show the draft in chat like this, and nothing else yet:

```
Title:    <title>
Project:  Driftward Colonies (DRIFT)

Content:
<Markdown>
```

- Write the content from the request and what you know from AGENTS.md. Use real class, scene and asset names.
- Don't invent requirements, numbers or designs the developer didn't give. List them as open questions.

Then ask whether to create it as shown, change something, or drop it. Redraft until they approve.

## 4. Create

```
save_document {
  title, content,               // content is the whole Markdown body
  project_id,                   // from list_projects
  idempotency_key               // e.g. "drift-doc-<slug>-<date>", so a retry can't create it twice
}
```

Leave out `id`: with no `id`, `save_document` creates. It returns the new document, with its `id` and `version`.

- **Folders:** `save_document` has no folder parameter, so a new document can't be put in a folder
  through the tools. If the developer wants one, tell them to move it in the LaminarFlow app.
- **Linking to a ticket:** the tools can't link a document to a ticket either. If it belongs to a
  ticket, offer to add a comment on that ticket (`add_comment` with `ticket_id`) naming the document.

## 5. Report back

Give the title and id, and anything left to do by hand, such as moving it into a folder.
