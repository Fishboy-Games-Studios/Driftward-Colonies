---
name: create-document
description: Draft a LaminarFlow document for Driftward Colonies, show the draft, and create it only after the developer approves, optionally in a folder, with images, and with a review request. Lists the exact LaminarFlow calls so they don't have to be rediscovered each time. Use whenever a developer asks to make, write, add or save a document, doc, page, spec or notes in LaminarFlow. Invoke as /create-document <what the document is for>.
---

# create-document

Turns a request into one LaminarFlow document. **Nothing is created until the developer approves the draft.**
There are no document standards yet: the content is plain Markdown, written from the request.

## 0. Check the tools

This needs the `laminarflow` MCP tools `list_projects`, `search` and `save_document`. Folders, images and
review requests also need `list_document_folders`, `create_document_folder`, `prepare_attachment_upload`,
`list_members` and `create_review_request`.
If they aren't available, stop and follow the tools-setup skill (`/tools-setup laminarflow`).

## 1. Look things up

Look up ids every time; never hard-code them.

| Call | Use |
|---|---|
| `list_projects` | Driftward Colonies (key `DRIFT`) is the default. Its `team_id` is the FishBoy Games team |
| `list_document_folders` (project) | The project's folders, `{id, parent_id, name}`. Propose one if the subject fits it |
| `search` (`q`, `type: "document"`) | Documents on the same subject, for step 2 |
| `list_members` | Account ids, only if someone will be asked to review |

## 2. Check for duplicates

If `search` finds a document that looks like the same thing, show its title and id and ask whether to
go ahead, change that one instead (use the edit-laminarflow skill), or stop.

## 3. Draft

Show the draft in chat like this, and nothing else yet:

```
Title:    <title>
Project:  Driftward Colonies (DRIFT)
Folder:   <folder name, "new: <name>", or none>
Images:   <local files to attach, or none>
Review:   <who is asked to review which part, or none>

Content:
<Markdown>
```

- Write the content from the request and what you know from AGENTS.md. Use real class, scene and asset names.
- Don't invent requirements, numbers or designs the developer didn't give. List them as open questions.
- Propose a folder or a review only when the request or context points to one. Never create a folder
  unless the draft shows it as new and the developer approves.

Then ask whether to create it as shown, change something, or drop it. Redraft until they approve.

## 4. Create

1. **New folder, if approved:** `create_document_folder { project_id, name, parent_id? }` returns its `id`.
2. **Document:**

   ```
   save_document {
     title, content,               // content is the whole Markdown body
     project_id,                   // from list_projects
     folder_id,                    // optional, from step 1 or list_document_folders
     idempotency_key               // e.g. "drift-doc-<slug>-<date>", so a retry can't create it twice
   }
   ```

   Leave out `id`: with no `id`, `save_document` creates. It returns the document with its `id` and `version`.
   If `folder_id` is refused, create it without one and tell the developer to move it in the app.
3. **Images, if any:** for each file, `prepare_attachment_upload { document_id, filename }` returns a
   one-time `upload_url` (10 minutes). Upload with `curl -T <file> <upload_url>` (`curl.exe` on Windows).
   The answer holds the attachment's `markdown`. Put it where it belongs in the content and save again with
   `save_document { id, content }`. Never print or keep the upload address; it is the credential.
4. **Review, if approved:** `create_review_request { document_id, body, reviewer_ids, anchor_text, idempotency_key }`.
   `anchor_text` is the exact Markdown of the part to review (add `occurrence` if it appears more than
   once). To ask for a review of the whole document, anchor to its first heading and say so in `body`.

**Linking to a ticket:** the tools can't link a document to a ticket. If it belongs to one, offer to add a
comment on that ticket (`add_comment` with `ticket_id`) naming the document.

## 5. Report back

Give the title, id and folder, who was asked to review, and anything left to do by hand.
