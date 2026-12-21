# Implementation Plan: Todos with clear errors

**Branch**: `feat/11-todos-spec-kit` | **Date**: 2026-12-20 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-todos-crud/spec.md`

## Summary

Add todo create, list, view, update, complete and delete to the existing API, with every failure
returned in one error shape: a category and a list of problems, each with a code and a short
message. All design decisions below were confirmed by the owner (P1–P17); the reasoning and
alternatives are in [research.md](./research.md).

## Technical Context

Facts from the repo (not decisions):

**Language/Version**: C# on .NET 10 (LTS), ASP.NET Core minimal API (`src/Api/Program.cs`)

**Primary Dependencies**: none beyond the ASP.NET Core shared framework

**Storage**: one thread-safe in-process store (FR-012). Constraint: the deployment MUST stay at
`replicas: 1` for this feature, because each replica would hold its own list (P4)

**Testing**: xUnit with `WebApplicationFactory<Program>` (`tests/Api.Tests`), test-first.
One test class per route, each in its own file under `tests/Api.Tests/Todos/` (P5)

**Target Platform**: Linux container on EKS, `deploy/api.yaml` with `replicas: 1`

**Project Type**: web service

**Performance Goals**: none (spec SC-004)

**Constraints**: constitution III (no unneeded layers or dependencies); CLAUDE.md hard rules

**Scale/Scope**: a single in-memory list, emptied on restart

Confirmed design decisions:

- **P1 Error format**: RFC 9457 Problem Details (built into ASP.NET Core), extended with `category`
  and `problems: [{code, message}]`.
- **P2 Routes**: `POST /todos` 201 + `Location`; `GET /todos` 200; `GET /todos/{id}` 200/404;
  `PATCH /todos/{id}` 200; `POST /todos/{id}/complete` 200; `DELETE /todos/{id}` 204/404; invalid
  input 400.
- **P3 Identifier**: GUID. Routes take `{id}` as text; one lookup helper does `Guid.TryParse` plus the
  store lookup, so a malformed identifier is simply not found: 404 `todo_not_found` (spec Q9).
- **P4 Storage**: see Storage above.
- **P5 Tests**: see Testing above.

- **P6 Code**: one new file `src/Api/Todos.cs` (store + `MapTodos()`); `Program.cs` gains one line.
- **P7 Error codes**: `title_required`, `title_too_long`, `title_invalid`, `done_invalid`, `field_unknown`,
  `body_malformed`, `update_empty`, `todo_not_found` (see [contracts/todos.md](./contracts/todos.md)).
- **P8 Fields**: `id`, `title`, `done` (camelCase, the .NET default).
- **P9 List**: wrapped as `{ "items": [...] }` so paging can be added later without breaking clients.
- **P10 Create**: `done` is optional on create, default `false` (spec changed to match).
- **P11 Empty update**: `update_empty` only when neither `title` nor `done` is sent.
- **P12 Blank title on update**: `""`, `"   "` or `null` as a title on update is `title_required`,
  the same as on create (FR-013: a todo never has a blank title).
- **P13 Body shape and types**: an empty body or JSON that isn't an object is `body_malformed`; a
  title that isn't a JSON string (or `null`) is `title_invalid`, mirroring `done_invalid`.
- **P14 Field names are case-sensitive**: only `title` and `done` exactly; `Title` is `field_unknown`
  (spec Q6, strict input).
- **P15 Unknown fields only**: an update whose only fields are unknown (`{"colour":"red"}`) is
  `field_unknown` alone; `update_empty` is only for a body with no fields at all (`{}`).
- **P16 `traceId`**: error bodies keep the `traceId` member that `AddProblemDetails()` adds; it
  helps find the request in the logs, and clients ignore members they don't use.
- **P17 Not found before invalid input**: when a request names a todo that doesn't exist and also
  has an invalid body, the response is 404 `todo_not_found`; the body is not read.

## Constitution Check

*GATE: must pass before Phase 0 research; re-check after Phase 1 design.*

| Principle | Status |
|---|---|
| I. No unconfirmed assumptions | Pass: P1–P17 confirmed by the owner; none chosen silently |
| II. Test-first | Pass: tests per route, written from the spec's acceptance scenarios first |
| III. Simplest thing that works | Pass so far: built-in Problem Details, no new dependencies, in-process store |
| IV. CLAUDE.md rules apply | Pass: no secrets, no infra or cost change, one issue (#11) on one branch |

**Post-design re-check (after Phase 1)**: all four still pass. No new dependency; one source file,
six test files, one comment in `deploy/api.yaml`.

## Project Structure

### Documentation (this feature)

```text
specs/001-todos-crud/
├── spec.md
├── plan.md              # this file
├── research.md          # Phase 0: decisions, rationale, alternatives
├── data-model.md        # Phase 1: the Todo and Error shapes, validation rules
├── quickstart.md        # Phase 1: how to prove it works
├── contracts/
│   └── todos.md         # Phase 1: routes, requests, responses, error codes
└── checklists/
    └── requirements.md
```

### Source Code (repository root)

```text
src/Api/
├── Program.cs           # gains: problem-details setup and app.MapTodos()
└── Todos.cs             # NEW: Todo record, in-memory store, validation, MapTodos()

tests/Api.Tests/Todos/   # NEW: one class per route (P5)
├── CreateTodoTests.cs
├── ListTodosTests.cs
├── GetTodoTests.cs
├── UpdateTodoTests.cs
├── CompleteTodoTests.cs
└── DeleteTodoTests.cs

deploy/api.yaml          # comment next to replicas: 1 explaining the in-memory constraint (P4)
```

**Structure Decision**: single project, one feature file (P6). No new projects or packages.

## Complexity Tracking

None: no constitution violations to justify.
