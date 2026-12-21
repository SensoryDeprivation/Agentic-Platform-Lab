---

description: "Task list for Todos with clear errors"
---

# Tasks: Todos with clear errors

**Input**: Design documents from `specs/001-todos-crud/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/todos.md, quickstart.md

**Tests**: Required. Constitution II (test-first): each story's tests are written from the spec's
acceptance scenarios and run to see them **fail** before any implementation task in that story.

**Organization**: Tasks are grouped by user story so each story can be built and tested on its own.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: The user story the task belongs to (US1–US4)

All implementation lives in one file, `src/Api/Todos.cs` (plan P6), so implementation tasks are
sequential; only test files (one class per route, plan P5) can be written in parallel.

**Test fixture rule** (research P5): test classes share one app per class fixture, so each test
creates its own todos and identifies them by the returned `id`. Only a test that needs an empty list
uses its own fresh `WebApplicationFactory<Program>`.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: An empty feature file wired into the app, with existing tests still green.

- [X] T001 Create `src/Api/Todos.cs` with a static class exposing an empty `MapTodos(this IEndpointRouteBuilder app)` extension method (plan P6)
- [X] T002 In `src/Api/Program.cs` add `builder.Services.AddProblemDetails()` (plan P1) and `app.MapTodos()`; run `dotnet build` and `dotnet test` and confirm the existing Health, Version and Hello tests still pass

---

## Phase 2: Foundational (Blocking Prerequisites)

None. The store and the error shape are each needed by one story first (US1 and US2), so they are
built test-first inside that story rather than ahead of any test (constitution II, III).

---

## Phase 3: User Story 1 - Create and list todos (Priority: P1) 🎯 MVP

**Goal**: A client creates todos and lists them.

**Independent Test**: Create two todos, list them, and see both with the details they were created
with, oldest first.

### Tests for User Story 1 (write first, see them fail)

- [X] T003 [P] [US1] Write `tests/Api.Tests/Todos/CreateTodoTests.cs` covering US1 scenarios 1–2: `POST /todos` with a valid title returns 201, a body with `id`, `title`, `done: false` and a `Location: /todos/{id}` header; with `"done": true` returns `done: true`; a title with surrounding spaces is returned trimmed; two todos with the same title both succeed with different ids (spec edge case, Q11)
- [X] T004 [P] [US1] Write `tests/Api.Tests/Todos/ListTodosTests.cs` covering US1 scenarios 3–4: after creating two todos, `GET /todos` returns 200 with `{ "items": [...] }` containing both, oldest first (plan P9, FR-014); on a fresh `WebApplicationFactory<Program>`, returns 200 with `{ "items": [] }`
- [X] T005 [US1] Run `dotnet test` and confirm T003 and T004 fail because the routes don't exist yet (404), not because of a test bug

### Implementation for User Story 1

- [X] T006 [US1] In `src/Api/Todos.cs` add the `Todo` record with the fields from data-model.md `Todo.id`, `Todo.title`, `Todo.done`, and a thread-safe in-memory store registered once per app that keeps creation order (research P4, FR-012, FR-014); the store assigns `Todo.id` as a new GUID (data-model.md `Todo.id`, FR-007)
- [X] T007 [US1] In `src/Api/Todos.cs` map `POST /todos`: read `title` and optional `done`, store the title trimmed (data-model.md `Todo.title`), default `done` to `false` when not sent (data-model.md `Todo.done`), return 201 with the todo and `Location: /todos/{id}` (contracts/todos.md)
- [X] T008 [US1] In `src/Api/Todos.cs` map `GET /todos` returning 200 with `{ "items": [...] }` in creation order (plan P9)
- [X] T009 [US1] Run `dotnet test` and confirm all US1 tests and the existing tests pass

**Checkpoint**: Create and list work; this is a usable MVP.

---

## Phase 4: User Story 2 - Clear errors for invalid input and missing todos (Priority: P1)

**Goal**: Every failure comes back in one shape, naming each problem with a code.

**Independent Test**: Send an invalid create request and a request for a todo that doesn't exist;
both errors have the same structure and each names the problem.

### Tests for User Story 2 (write first, see them fail)

- [X] T010 [P] [US2] Add invalid-input tests to `tests/Api.Tests/Todos/CreateTodoTests.cs` (US2 scenario 1, FR-008, FR-013). Each asserts 400, `category: "invalid_input"` and the exact problem codes: title missing, `""`, `"   "` and `null` → `title_required`; 201 characters after trimming → `title_too_long`, while 200 characters plus surrounding spaces succeeds; `"title": 123` → `title_invalid` (plan P13); `"done": "yes"` → `done_invalid`; an unknown field → `field_unknown`, two unknown fields → two `field_unknown` problems; `{"Title":"x"}` → `field_unknown` plus `title_required` (plan P14); a body that isn't JSON, an empty body, and `[]` → `body_malformed` (plan P13); `{"titel":""}` → both `title_required` and `field_unknown` in one response (spec Q5); after any failed create, `GET /todos` shows nothing was added
- [X] T011 [P] [US2] Write `tests/Api.Tests/Todos/GetTodoTests.cs` (FR-003, FR-009, US2 scenarios 2–3): `GET /todos/{id}` for a created todo returns 200 with that todo; an unknown GUID returns 404 with `category: "not_found"` and exactly one problem `todo_not_found`; `GET /todos/abc` returns the same 404 body (spec Q9); a 404 body and a 400 body from `POST /todos` have the same members (`type`, `title`, `status`, `category`, `problems` with `code` and `message`)
- [X] T012 [US2] Run `dotnet test` and confirm T010 and T011 fail for the expected reasons (default 400 body or no codes, missing route)

### Implementation for User Story 2

- [X] T013 [US2] In `src/Api/Todos.cs` add one helper that returns an RFC 9457 Problem Details result with the extension members data-model.md `Error.category` and `Error.problems` (`{ code, message }` list); use it for every error response in this feature (plan P1, FR-010)
- [X] T014 [US2] In `src/Api/Todos.cs` add body validation used by `POST /todos`: parse the raw body yourself (for example with `JsonDocument`) so an empty, non-JSON or non-object body, unknown fields (matched case-sensitively), a non-string `title` and a non-boolean `done` become the codes in contracts/todos.md instead of the framework's default 400 (plan P13 and P14; research P1 and P7, verify during implement); collect every problem before responding (spec Q5); enforce data-model.md `Todo.title` and `Todo.done`; change nothing when any problem is found (FR-008). Write the validation so update (T020) can reuse it with "title optional, at least one field" rules
- [X] T015 [US2] In `src/Api/Todos.cs` add one lookup helper that takes the route's `{id}` text, does `Guid.TryParse` plus the store lookup, and gives either the todo or the 404 `todo_not_found` result, so a malformed id is simply not found (plan P3); map `GET /todos/{id}` with it, returning 200 or 404
- [X] T016 [US2] Run `dotnet test` and confirm all US1 and US2 tests and the existing tests pass

**Checkpoint**: Create, list and view work, and every failure so far has the agreed shape.

---

## Phase 5: User Story 3 - Update and complete todos (Priority: P2)

**Goal**: A client changes a todo's title or done state and marks it done.

**Independent Test**: Create a todo, change its title, complete it, and list it to see both changes.

### Tests for User Story 3 (write first, see them fail)

- [X] T017 [P] [US3] Write `tests/Api.Tests/Todos/UpdateTodoTests.cs` (FR-004, FR-005, FR-013, US3 scenarios 1, 2 and 4): `PATCH /todos/{id}` with only `title` changes the title and leaves `done` as it was; with only `done` changes `done` and leaves the title as it was; with both changes both; `"done": false` on a done todo reopens it; resending the current values returns 200 and leaves the todo unchanged (plan P11); `{}` → 400 `update_empty`; `{"colour":"red"}` → 400 `field_unknown` only, not `update_empty` (plan P15); `""`, `"   "` and `null` as the title → 400 `title_required` (plan P12); 201 characters → `title_too_long`; `"title": 123` → `title_invalid`; `"done": "yes"` → `done_invalid`; `[]` as the body → `body_malformed`; an unknown field → `field_unknown`; after each failed update `GET /todos/{id}` shows the todo unchanged; an unknown GUID and `abc` as the id → 404 `todo_not_found` (US2 scenario 2)
- [X] T018 [P] [US3] Write `tests/Api.Tests/Todos/CompleteTodoTests.cs` (FR-005, US3 scenario 3, Q8): `POST /todos/{id}/complete` on a not-done todo returns 200 with `done: true`; completing it again returns 200 and it stays done; the completed todo shows `done: true` in `GET /todos`; an unknown GUID and `abc` → 404 `todo_not_found`
- [X] T019 [US3] Run `dotnet test` and confirm T017 and T018 fail because the routes don't exist yet

### Implementation for User Story 3

- [X] T020 [US3] In `src/Api/Todos.cs` map `PATCH /todos/{id}` using the T015 lookup helper: reuse the T014 validation in update mode (`title` and `done` both optional, `update_empty` only when neither is sent per plan P11, blank or null title is `title_required` per plan P12 and data-model.md `Todo.title`, `done` per data-model.md `Todo.done`); apply only the fields sent; return 200 with the updated todo or 404 `todo_not_found`
- [X] T021 [US3] In `src/Api/Todos.cs` map `POST /todos/{id}/complete` (no body) using the T015 lookup helper: set `done` to `true` (data-model.md `Todo.done`), return 200 with the todo also when it was already done, or 404 `todo_not_found`
- [X] T022 [US3] Run `dotnet test` and confirm all tests pass

**Checkpoint**: The list tracks progress; todos can be changed, completed and reopened.

---

## Phase 6: User Story 4 - Delete todos (Priority: P3)

**Goal**: A client removes a todo it no longer needs.

**Independent Test**: Create a todo, delete it, and see that it no longer appears in the list.

### Tests for User Story 4 (write first, see them fail)

- [ ] T023 [US4] Write `tests/Api.Tests/Todos/DeleteTodoTests.cs` (FR-006, FR-015, US4 scenario 1, Q8): `DELETE /todos/{id}` returns 204 with no body; the todo is gone from `GET /todos` and `GET /todos/{id}` returns 404 `todo_not_found`; a second delete returns 404 `todo_not_found`; `abc` as the id → 404 `todo_not_found`
- [ ] T024 [US4] Run `dotnet test` and confirm T023 fails because the route doesn't exist yet

### Implementation for User Story 4

- [ ] T025 [US4] In `src/Api/Todos.cs` map `DELETE /todos/{id}` using the T015 lookup helper, returning 204 or 404 `todo_not_found`
- [ ] T026 [US4] Run `dotnet test` and confirm all tests pass

**Checkpoint**: All six routes in contracts/todos.md work.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [ ] T027 [P] Add a comment next to `replicas: 1` in `deploy/api.yaml` saying the todo list is in memory, so a second replica would hold a separate list (plan P4)
- [ ] T028 Run the by-hand checks in `specs/001-todos-crud/quickstart.md` section 2 against `dotnet run --project src/Api` and confirm each expected result
- [ ] T029 Check SC-002 in `tests/Api.Tests/Todos/`: every failure test asserts `category` and the problem `code`s, not only the status code
- [ ] T030 [P] Append the #11 entry to `docs/notes.md`: what was done, what the "verify during implement" items in research.md turned out to be, surprises, screenshots to take
- [ ] T031 Open the PR from `feat/11-todos-spec-kit`: body starts with `Closes #11`, ticks the acceptance criteria met, and explains the non-obvious choices (Problem Details plus extension members, parsing the raw body, `{id}` plus `Guid.TryParse` instead of a route constraint, `replicas: 1`) per constitution III; wait for CI and the claude-review agent to pass and address its findings before merge (CLAUDE.md)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies
- **Foundational (Phase 2)**: empty
- **US1 (Phase 3)**: after Setup. Adds the store and `POST`/`GET /todos`, which every later story uses
- **US2 (Phase 4)**: after US1. Adds the error helper, validation and `GET /todos/{id}`
- **US3 (Phase 5)**: after US2. Reuses the validation (T014), error helper (T013) and lookup helper (T015)
- **US4 (Phase 6)**: after US2 (needs `GET /todos/{id}` and the error helper); independent of US3
- **Polish (Phase 7)**: after all stories

### Within Each Story

- Tests first, run and seen failing (T005, T012, T019, T024), then implementation, then a green run
- Implementation tasks share `src/Api/Todos.cs`, so they run in order

### Parallel Opportunities

- T003 ∥ T004 (US1 test files)
- T010 ∥ T011 (US2: `CreateTodoTests.cs` and `GetTodoTests.cs`)
- T017 ∥ T018 (US3 test files)
- After US2: US3 and US4 can proceed in parallel on test files, but their implementation tasks both edit `src/Api/Todos.cs`
- T027 ∥ T030 (different files)

---

## Parallel Example: User Story 3

```text
Task: "T017 [US3] Write tests/Api.Tests/Todos/UpdateTodoTests.cs"
Task: "T018 [US3] Write tests/Api.Tests/Todos/CompleteTodoTests.cs"
# then T019 (see both fail), then T020 → T021 → T022 in order
```

---

## Implementation Strategy

### MVP First

1. Phase 1 Setup
2. Phase 3 US1: create and list
3. **Stop and check**: `dotnet test` green, create and list work by hand

### Incremental Delivery

1. Setup + US1 → MVP
2. US2 → errors in the agreed shape (the point of the feature; P1 with US1)
3. US3 → update and complete
4. US4 → delete
5. Polish → deploy comment, hand checks, notes, PR

Commit after each green run (T009, T016, T022, T026) with a conventional prefix (`test:` for the
failing tests, `feat:` for the code that makes them pass), so the PR shows test-first.
