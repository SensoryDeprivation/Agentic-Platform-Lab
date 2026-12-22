# Feature Specification: Todos with clear errors

**Feature Branch**: `feat/11-todos-spec-kit`

**Created**: 2026-12-20

**Status**: Draft

**Input**: User description: "A user can create, list, update, complete and delete todos. Invalid input and missing todos get clear, consistent errors, so a client always knows what went wrong."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create and list todos (Priority: P1)

A client adds todos and sees the list of todos it has added.

**Why this priority**: Without creating and listing there is nothing to update, complete or delete;
this alone is a usable minimum.

**Independent Test**: Create two todos, list them, and see both with the details they were created with.

**Acceptance Scenarios**:

1. **Given** no todos, **When** a client creates a todo with a valid title, **Then** the todo exists,
   is not done, and has an identifier the client can use to refer to it.
2. **Given** no todos, **When** a client creates a todo with a valid title and marked done, **Then**
   the todo exists and is done.
3. **Given** two todos exist, **When** a client lists todos, **Then** both are returned, oldest first, in one response.
4. **Given** no todos, **When** a client lists todos, **Then** an empty list is returned, not an error.

---

### User Story 2 - Clear errors for invalid input and missing todos (Priority: P1)

A client that sends something wrong learns exactly what was wrong from the response alone.

**Why this priority**: It is the point of this feature, not polish: every other story depends on
its errors being clear and consistent.

**Independent Test**: Send an invalid create request and a request for a todo that doesn't exist;
both errors have the same shape and each names the problem.

**Acceptance Scenarios**:

1. **Given** any operation, **When** the input is invalid, **Then** the client receives an
   invalid-input error listing every problem found, each with a code and a short message.
2. **Given** a todo does not exist, **When** a client views, updates, completes or deletes it,
   **Then** the client receives a not-found error. Deleting an already-deleted todo is not found;
   completing an already-done todo succeeds and it stays done.
3. **Given** any two different errors, **When** a client compares them, **Then** they have the same
   structure.

---

### User Story 3 - Update and complete todos (Priority: P2)

A client changes a todo's details and marks it done.

**Why this priority**: Turns the list from a record into something that tracks progress.

**Independent Test**: Create a todo, change its title, complete it, and list it to see both changes.

**Acceptance Scenarios**:

1. **Given** a todo exists, **When** a client updates it with valid changes, **Then** the changes are
   kept: the title, the done state or both can change, and details left out stay as they were.
2. **Given** a todo exists, **When** a client sends an update with no details, **Then** the
   client receives an invalid-input error.
3. **Given** a todo is not done, **When** a client completes it, **Then** it is done.
4. **Given** a todo is done, **When** a client updates its done state to not done, **Then** it is
   not done again (completing is a shortcut for setting done).

---

### User Story 4 - Delete todos (Priority: P3)

A client removes a todo it no longer needs.

**Why this priority**: Useful, but the list works without it.

**Independent Test**: Create a todo, delete it, and see that it no longer appears in the list.

**Acceptance Scenarios**:

1. **Given** a todo exists, **When** a client deletes it, **Then** it no longer appears in the list
   and viewing it returns a not-found error.

### Edge Cases

- A title that is empty, only spaces, or longer than 200 characters is invalid input; surrounding
  spaces are trimmed before checking and storing.
- Two todos with the same title are allowed; todos are told apart by identifier.
- An identifier that is not in the expected format at all is treated as not found.
- Deleting the same todo twice: the second attempt is not found. Completing twice: succeeds.
- A request with details a todo doesn't have (e.g. a misspelled field) is invalid input.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Clients MUST be able to create a todo with a title, and may mark it done at creation;
  if they don't, it starts not done.
- **FR-002**: Clients MUST be able to list todos.
- **FR-003**: Clients MUST be able to view a single todo by its identifier.
- **FR-004**: Clients MUST be able to update a todo's title, done state or both; details left out are
  unchanged, and an update with no details at all is invalid input. Sending the current values
  succeeds and leaves the todo unchanged.
- **FR-005**: Clients MUST be able to mark a todo as done. Done is not final: updating the done state
  back to not done reopens it; completing is a shortcut for setting done.
- **FR-006**: Clients MUST be able to delete a todo.
- **FR-007**: The system MUST assign each todo's identifier; clients MUST NOT choose it.
- **FR-008**: Invalid input MUST be rejected with an invalid-input error that identifies each
  problem, and nothing is changed.
- **FR-009**: Operations on a todo that does not exist MUST return a not-found error.
- **FR-010**: All errors MUST share one structure: a category (invalid input or not found) and a list
  of problems, each with a stable code (e.g. a title that is too long) and a short human-readable
  message. A not-found error carries one problem. Clients rely on the codes; messages may be reworded.
- **FR-011**: There is one shared list with no sign-in: anyone who can reach the service can see and
  change every todo.
- **FR-012**: Todos are kept only while the service runs; a restart or deploy empties the list.
- **FR-013**: A title MUST be present, not blank and at most 200 characters after trimming
  surrounding spaces; it is stored trimmed. Details a todo doesn't have MUST be rejected as invalid input.
- **FR-014**: The list MUST return all todos, oldest first, in one response (no paging).
- **FR-015**: Deleting a todo that doesn't exist is not found; completing a todo that is already done
  succeeds. An identifier in the wrong format is treated as not found.

### Key Entities

- **Todo**: one work item. Holds exactly an identifier, a title and whether it is done.
- **Error**: what a client receives when a request fails: a category and a list of problems, each
  with a code and a short message.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every acceptance scenario above passes as an automated test.
- **SC-002**: 100% of failure cases in the tests return an error with the same structure, and each
  identifies its cause without the client reading logs or code.
- **SC-003**: A client can create, list, update, complete and delete a todo using only this spec
  and the error messages, with no other documentation.
- **SC-004**: No performance target: this feature is judged on correctness and clear errors only.

## Assumptions

- One shared list, no sign-in (Q1). Accepted risk: while the service is publicly reachable, it lets
  anyone read and change todos; acceptable because the environment is short-lived and the data is throwaway.
- Todos are lost on restart or deploy (Q2); the environment is destroyed after each session anyway.
- A todo holds only an identifier, a title and a done flag (Q3): no timestamps, description, due date
  or priority.
- A done todo can be reopened by updating its done state (Q4).
- Every error has a category and a list of problems, each with a code and a short message; invalid
  input reports all problems at once (Q5).
- Strict input: title required, not blank, max 200 characters, trimmed; unknown details rejected (Q6).
- Updates are partial; an update with no details is invalid input, while resending the current
  values succeeds (Q7, P11 in plan; consistent with Q8).
- A todo may be created already done; default is not done (P10 in plan).
- A blank or null title on update is invalid input, as on create (P12 in plan).
- An empty or non-object body, a title of the wrong type and a field name in the wrong case are
  all invalid input (P13, P14 in plan).
- Second delete is not found; second complete succeeds (Q8).
- A malformed identifier is not found, so the identifier format is not part of the contract (Q9).
- The list is oldest first, unpaged. Accepted risk as in Q1: it is unbounded while the service is
  public; it is emptied on every restart (Q10).
- Duplicate titles are allowed (Q11).
- No performance target (Q12).
