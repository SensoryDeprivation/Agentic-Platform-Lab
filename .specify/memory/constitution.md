# Agentic Platform Lab Constitution

## Core Principles

### I. No Unconfirmed Assumptions

Every gap in a feature description MUST be asked as a question, with options and a recommendation.
Weak answers MUST be challenged once, with the reason. Nothing enters a spec, plan or task list
without the owner's confirmation; an Assumptions section lists confirmed items only.

Rationale: a wrong decision in the spec is copied into the plan, tasks, code and tests, so it is
cheapest to catch here.

### II. Test-First

xUnit tests MUST be written from the spec and seen failing before the implementation that makes
them pass. Each endpoint has one test class, in its own file.

Rationale: a failing test written from the spec proves the spec is testable and that the code
meets it, not the other way round.

### III. Simplest Thing That Works

A feature MUST NOT add layers, abstractions or dependencies it does not need. Any non-obvious
choice MUST be explained in the PR description.

Rationale: this is a learning project; every extra part is something the owner has to understand
and maintain.

### IV. CLAUDE.md Rules Apply

The "Hard rules" and "How work flows" sections of `CLAUDE.md` apply in full: no secrets, OIDC only,
the cost rules, one issue per branch and PR, CI green before merge. They are referenced, not
copied, so `CLAUDE.md` stays the single source of truth.

## Feature Conventions

API conventions (status codes, error format, naming) are decided per feature in its spec, not in
this constitution. A convention moves here only once a second feature needs the same answer.

## Governance

This constitution overrides Spec Kit's defaults where they conflict. Only the owner amends it, via
a PR. Versions follow semantic versioning: MAJOR for removing or redefining a principle, MINOR for
adding one or materially expanding guidance, PATCH for wording. `/speckit-plan` and
`/speckit-analyze` check each feature against these principles.

**Version**: 1.0.0 | **Ratified**: 2026-12-20 | **Last Amended**: 2026-12-20
