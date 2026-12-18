# Agent fixes a red PR (#7) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** When `build-and-test` fails on a PR, a `fix` job in the same CI run starts Claude, which commits a minimal fix to the PR branch; its push re-runs CI.

**Architecture:** One new job in `.github/workflows/ci.yml` using `anthropics/claude-code-action@v1` with an explicit `prompt`. Loop guard via `github.actor != 'claude[bot]'`. Concurrency moves from workflow level to job level.

**Tech Stack:** GitHub Actions, claude-code-action v1, .NET 10, Docker.

**Spec:** `docs/superpowers/specs/2026-12-18-agent-fix-red-ci-design.md`

## Global Constraints

- `permissions` set per job, no wider than needed; actions pinned to a major version (`@v7`, `@v6`, `@v1` as already used).
- Auth: `claude_code_oauth_token: ${{ secrets.CLAUDE_CODE_OAUTH_TOKEN }}` (same as `claude.yml`). No new secrets.
- Comment density and style match existing workflows: a short comment explaining each non-obvious line.
- One issue per PR: the workflow PR is `Refs #7`; the notes PR is `Closes #7`.

## Review Focus

- Fork PR goes red → `fix` must be skipped (condition on `github.event.pull_request.head.repo.full_name == github.repository`).
- Agent's own fix is still red → `fix` must be skipped on that run (actor `claude[bot]`); checked in Task 2.
- Red push on `main` → `fix` must not run (`github.event_name == 'pull_request'`).
- Dependabot PR goes red → skipped (`!startsWith(github.head_ref, 'dependabot/')`).
- Agent "fixes" by deleting/skipping a test → forbidden in the prompt; checked by reading the agent's diff in Task 2.

---

### Task 1: `fix` job and job-level concurrency in `ci.yml`

**Files:**
- Modify: `.github/workflows/ci.yml` (top-level `concurrency` block; add job `fix`)
- Add: `docs/superpowers/specs/2026-12-18-agent-fix-red-ci-design.md`, this plan

**Interfaces:**
- Produces: job id `fix`; `build-and-test` job name unchanged (it is the required check in `protect-main`).

- [ ] **Step 1: Move concurrency.** Delete the workflow-level `concurrency` block. Add to `build-and-test`:
  `concurrency: { group: ci-test-${{ github.ref }}, cancel-in-progress: ${{ github.event_name == 'pull_request' }} }`.
  Add to `deploy`: `concurrency: { group: ci-deploy-${{ github.ref }}, cancel-in-progress: false }`. Move the existing comment with it.
- [ ] **Step 2: Add job `fix`** with:
  - `needs: build-and-test`
  - `if: failure() && github.event_name == 'pull_request' && github.event.pull_request.head.repo.full_name == github.repository && !startsWith(github.head_ref, 'dependabot/') && github.actor != 'claude[bot]'`
  - `timeout-minutes: 15`; `permissions: contents: write, pull-requests: write, id-token: write, actions: read`
  - steps: `actions/checkout@v7` with `ref: ${{ github.head_ref }}`, `persist-credentials: false`; `actions/setup-dotnet@v6` (10.0.x); `anthropics/claude-code-action@v1`
  - `prompt` covers: REPO and PR number; CI failed on this PR; reproduce with `dotnet test` and `docker build src/Api`; smallest change that fixes it, nothing unrelated; decide whether code or test is wrong, never delete/skip/weaken a test; commit `fix: <what>` and push to the current branch; post one `gh pr comment` (what broke, why, what changed); if it can't fix it, comment and don't push.
  - `claude_args: --allowedTools "Edit,Write,Read,Glob,Grep,Bash(dotnet build:*),Bash(dotnet test:*),Bash(docker build:*),Bash(git add:*),Bash(git commit:*),Bash(git push:*),Bash(git status:*),Bash(git diff:*),Bash(gh pr comment:*),Bash(gh pr view:*)"`
- [ ] **Step 3: Validate.** Run `actionlint .github/workflows/ci.yml` if installed, else `python -c "import yaml,sys; yaml.safe_load(open(sys.argv[1]))" .github/workflows/ci.yml`. Expected: no errors.
- [ ] **Step 4: Commit and open PR.** `ci: agent fixes a red PR (#7)`; PR body starts `Refs #7`. Expected: CI green, `fix` shown as skipped. Owner merges.

### Task 2: Proof on a red PR (after Task 1 is on `main`)

- [ ] **Step 1:** Branch `test/7-red-ci-proof` from `main`; change one assertion in `tests/Api.Tests/HelloEndpointTests.cs` (or the hello endpoint's message) so `dotnet test` fails; push; open PR `Refs #7`.
- [ ] **Step 2:** Watch: `gh run watch` on the CI run. Expected: `build-and-test` red, `fix` runs, a `fix:` commit by the agent appears on the PR plus one comment.
- [ ] **Step 3:** Check the re-run: `gh api repos/:owner/:repo/actions/runs?branch=test/7-red-ci-proof --jq '.workflow_runs[] | {event, actor: .actor.login, conclusion}'`. Expected: a new CI run with actor `claude[bot]`, `build-and-test` green, `fix` skipped. If the actor differs, fix the guard in a follow-up PR.
- [ ] **Step 4:** Read the agent's diff: it fixes the break and doesn't delete or skip tests. Close the proof PR (or merge if the diff is a no-op versus `main`).

### Task 3: Notes (`Closes #7`)

- [ ] **Step 1:** Append the #7 entry to `docs/notes.md` (what was done, surprises, screenshots to take: red check, agent comment, green re-run). Tick both ACs on the issue.
- [ ] **Step 2:** PR `docs/7-notes`, body first line `Closes #7`. Owner merges.
