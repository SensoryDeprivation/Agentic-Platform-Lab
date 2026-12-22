# Data Model: Todos with clear errors

## Todo

| Field | Type | Rules |
|---|---|---|
| `id` | GUID | Assigned by the system on create; never set or changed by a client (FR-007) |
| `title` | text | Required; trimmed; not blank; at most 200 characters after trimming (FR-013). Duplicates allowed (Q11) |
| `done` | boolean | Optional on create, default `false` (P10); set by update or complete (FR-005) |

Not stored: timestamps, description, due date, priority (spec Q3). List order is creation order,
kept by the store, not a field.

### State

```text
not done ──complete / update done:true──► done
done ─────update done:false──────────────► not done
done ─────complete───────────────────────► done   (succeeds, no change: Q8)
any ──────delete─────────────────────────► gone   (later operations: todo_not_found)
```

## Error (response body)

RFC 9457 Problem Details plus two extension members:

| Field | Meaning |
|---|---|
| `type`, `title`, `status` | Standard Problem Details fields |
| `category` | `invalid_input` or `not_found` |
| `problems` | List of `{ code, message }`; one entry per problem found. A not-found error has exactly one |

Codes are listed in [contracts/todos.md](./contracts/todos.md#error-codes).

## Validation summary

| Input | Rule | Code |
|---|---|---|
| Any body | Must be a JSON object; empty or non-object counts as malformed (P13) | `body_malformed` |
| Any body | No fields other than `title`, `done`, matched case-sensitively (P14) | `field_unknown` (one per field) |
| `title` on create | Required | `title_required` |
| `title` anywhere | A JSON string or `null`; any other type is invalid (P13) | `title_invalid` |
| `title` anywhere | Not blank or null after trim (also on update: P12) | `title_required` |
| `title` anywhere | ≤ 200 characters after trim | `title_too_long` |
| `done` | Must be `true` or `false` | `done_invalid` |
| Update body | Must not be `{}`; resending current values is allowed (P11); unknown fields only are `field_unknown`, not this (P15) | `update_empty` |
| `{id}` in route | Must match an existing todo (malformed counts as missing) | `todo_not_found` |

All problems in one request are reported together (spec Q5); a request with any problem changes
nothing (FR-008).
