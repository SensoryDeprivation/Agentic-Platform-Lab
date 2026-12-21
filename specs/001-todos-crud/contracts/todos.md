# Contract: /todos

All bodies are JSON. Field names are camelCase. A todo looks like:

```json
{ "id": "3f2b8c1e-5d4a-4c7b-9e1f-2a6d8b0c4e7a", "title": "Buy milk", "done": false }
```

## Routes

| Operation | Request | Success | Failures |
|---|---|---|---|
| Create | `POST /todos` with `{ "title": "…" }` and optionally `"done": true` (default `false`) | **201**, the todo, `Location: /todos/{id}` | 400 |
| List | `GET /todos` | **200**, `{ "items": [todo, …] }` oldest first; `{ "items": [] }` when empty | — |
| View | `GET /todos/{id}` | **200**, the todo | 404 |
| Update | `PATCH /todos/{id}` with `title`, `done` or both | **200**, the updated todo | 400, 404 |
| Complete | `POST /todos/{id}/complete`, no body | **200**, the todo with `done: true` (also when already done) | 404 |
| Delete | `DELETE /todos/{id}` | **204**, no body | 404 (also on a second delete) |

A malformed `{id}` (not a GUID) returns 404 `todo_not_found`, the same as an unknown one.
An unknown `{id}` returns 404 even when the body is also invalid (plan P17).

## Error body

```json
{
  "type": "about:blank",
  "title": "Invalid input",
  "status": 400,
  "category": "invalid_input",
  "problems": [
    { "code": "title_required", "message": "Title is required." },
    { "code": "field_unknown", "message": "Field 'titel' is not allowed." }
  ],
  "traceId": "00-…-…-00"
}
```

Clients branch on `category` and `code`; `message` text may change. `traceId` identifies the request
in the logs (plan P16).

## Error codes

| Code | Status | When |
|---|---|---|
| `title_required` | 400 | title missing on create, or empty, only spaces or `null` on create or update |
| `title_too_long` | 400 | title over 200 characters after trimming |
| `title_invalid` | 400 | `title` is not a JSON string (a number, boolean, array or object) |
| `done_invalid` | 400 | `done` is not `true` or `false` |
| `field_unknown` | 400 | a field other than `title` or `done`, matched case-sensitively (one problem per field) |
| `body_malformed` | 400 | the body is empty, not valid JSON, or not a JSON object |
| `update_empty` | 400 | an update body with no fields at all, `{}` (unknown fields only are `field_unknown`, P15; resending current values is not an error) |
| `todo_not_found` | 404 | no todo with that identifier (including malformed identifiers) |
