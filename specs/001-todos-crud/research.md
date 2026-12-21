# Research: Todos with clear errors

Every decision below was confirmed by the owner (constitution principle I). Items marked
**verify during implement** are framework behaviour taken from documentation knowledge, not yet
proven in this repo; the first failing test that touches them settles it.

## P1 Error format

- **Decision**: RFC 9457 Problem Details, extended with `category` and
  `problems: [{code, message}]`.
- **Rationale**: a published standard that ASP.NET Core supports out of the box
  (`AddProblemDetails`, `Results.Problem`), so there's no home-made format to document. The built-in
  validation variant maps field → messages and has no codes, which spec FR-010 requires, so the
  `problems` list is an extension member.
- **Alternatives**: a custom `{category, problems}` body (rejected: hand-rolled, no standard);
  the built-in `ValidationProblem` alone (rejected: no codes).
- **Verify during implement**: that framework-generated failures (malformed JSON, unknown fields)
  can be turned into this shape rather than the default 400 body.

## P2 Routes and status codes

- **Decision**: see [contracts/todos.md](./contracts/todos.md).
- **Rationale**: `PATCH` is partial update (spec Q7); a separate complete route makes the spec's
  "shortcut" visible; `201` + `Location` for create and `204` for delete are the HTTP conventions.
- **Alternatives**: completing via `PATCH {"done": true}` only (rejected: hides the shortcut);
  `PUT` for update (rejected: means full replace, contradicts Q7).

## P3 Identifier

- **Decision**: GUID, system-assigned. Routes take `{id}` as text and one lookup helper does
  `Guid.TryParse` plus the store lookup, so a malformed identifier is not found (spec Q9).
- **Rationale**: not guessable or countable. Parsing in the helper keeps every route's 404 in the
  agreed error shape with no extra code.
- **Alternatives**: the `{id:guid}` route constraint (first choice, revised after `/speckit-analyze`:
  a constraint miss returns a bare 404 with no body, so it needs a fallback handler per method that
  could also catch other routes); sequential integers (rejected: they reveal the count).

## P4 Storage

- **Decision**: one thread-safe in-process store: a `List<Todo>` in creation order behind a lock,
  registered once per app as a DI singleton. Revised during implement from "a dictionary keyed by
  GUID": a `Dictionary` doesn't guarantee enumeration order (a delete frees a slot the next insert
  can reuse), so oldest-first would need a counter and a sort. Finding by id scans the list, which
  is fine at this size (spec SC-004: no performance target).
- **Rationale**: spec FR-012 (lost on restart is accepted); no dependency or cost.
- **Constraint**: `replicas: 1`; a second replica would hold a separate list. Recorded as a comment
  in `deploy/api.yaml`.
- **Alternatives**: Redis or a database (rejected: dependency and cost the spec ruled out in Q2).

## P5 Tests

- **Decision**: one xUnit class per route under `tests/Api.Tests/Todos/`, using
  `WebApplicationFactory<Program>` like the existing tests.
- **Rationale**: matches how CLAUDE.md's "one test class per endpoint" has been applied so far.
- **Note**: tests share one app instance per class fixture, so each test creates its own todos and
  must not assume an empty list unless it uses a fresh factory.

## P6 Code structure

- **Decision**: `src/Api/Todos.cs` holds the record, store, validation and `MapTodos()`.
- **Alternatives**: all in `Program.cs` (rejected: 150+ lines); model/store/validator/endpoint files
  (rejected: layers constitution III bans at this size).

## P7 Error codes

- **Decision**: `title_required`, `title_too_long`, `title_invalid`, `done_invalid`, `field_unknown`,
  `body_malformed`, `update_empty`, `todo_not_found`. A wrong JSON type for a field is
  `<field>_invalid`; an empty or non-object body is `body_malformed` (plan P13); field names match
  exactly (plan P14).
- **Rationale**: stable, `snake_case`, one per distinct cause in the spec.
- **Verify during implement**: rejecting unknown fields (System.Text.Json unmapped-member handling)
  and telling "done isn't a boolean" apart from "body isn't JSON" both depend on what the
  deserializer reports.

## P8 Field names

- **Decision**: `id`, `title`, `done`, camelCase.

## P10 `done` on create

- **Decision**: optional on create, default `false`. Spec FR-001 and User Story 1 changed to match.
- **Alternatives**: reject it as `field_unknown` (rejected by the owner: they want to create items
  that are already done).

## P11 What `update_empty` means

- **Decision**: only an update with neither `title` nor `done`. Resending current values succeeds.
- **Rationale**: consistent with spec Q8 (repeating a request that already took effect is not an
  error), so retries behave the same for update and complete.
- **Alternatives**: also reject same-value updates (considered by the owner, then dropped for
  consistency and to keep scope down).

## P9 List shape

- **Decision**: `{ "items": [...] }`.
- **Rationale**: paging or a count can be added later without breaking clients (spec Q10 deferred
  paging).
- **Alternatives**: bare array (rejected: adding paging later would break clients).
