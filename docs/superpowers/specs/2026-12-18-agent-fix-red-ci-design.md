# Agent fixes a red PR (issue #7) — design

## Intent

A PR whose CI is red can't merge (`protect-main` requires `build-and-test`). When that check fails, an agent
starts from the same CI run, fixes only what broke, and pushes the fix to the same PR. Its push re-runs CI,
which goes green and unblocks the merge. Learning goal: running `claude-code-action` unattended, triggered by
a pipeline rather than an `@claude` comment.

## Acceptance criteria (issue #7, reworded 18 Dec)

- A failed CI check on a PR starts an agent that commits a fix to the same PR.
- The agent's push re-runs CI, and CI goes green.

## Goals / non-goals / anti-goals

- Goal: one autonomous fix attempt per red push, minimal change, explained in one PR comment.
- Non-goal: red runs on `main`, Dependabot PRs (issue #8), fork PRs.
- Anti-goals: the agent deletes, skips or weakens a test to go green; the agent loops on its own failures;
  untrusted (fork) code runs with the Claude token.

## Approaches considered

- A separate `workflow_run` workflow that opens a new agent PR into `main` (the official
  `ci-failure-auto-fix.yml` example). Rejected by the owner: the fix belongs on the PR that went red.
- An agent PR into the red branch. Rejected: `ci.yml` only runs on PRs into `main`.
- **Chosen:** a `fix` job inside `ci.yml` that pushes to the PR branch.

## Design

- `ci.yml` gets a `fix` job: `needs: build-and-test`, runs when
  `failure() && github.event_name == 'pull_request'`, the PR head repo is this repo (no forks), the head
  branch doesn't start with `dependabot/`, and `github.actor != 'claude[bot]'`.
- Loop guard: a push by the agent starts a run whose actor is `claude[bot]`, so the fix job skips it. Result:
  one attempt per human push. If the fix is still red, the agent's comment says so and the owner takes over.
- Job permissions: `contents: write`, `pull-requests: write`, `id-token: write`, `actions: read`.
  `timeout-minutes: 15`.
- Checkout: `ref: github.head_ref`, `persist-credentials: false`, so the only push credential is the action's
  app token. A push with `GITHUB_TOKEN` would not trigger CI.
- The agent reproduces the failure itself (`dotnet test`, `docker build src/Api`) instead of parsing logs,
  makes the smallest fix, decides whether code or test is wrong (never deletes or skips a test), commits as
  `fix: …`, pushes, and posts one PR comment: what broke, why, what changed. If it can't fix it, it comments
  and pushes nothing.
- Allowed tools: file edits, `dotnet build/test`, `docker build`, `git add/commit/push/status/diff`,
  `gh pr comment`.
- Concurrency: the cancel-on-new-push rule moves from workflow level to the `build-and-test` job (and `deploy`
  keeps a non-cancelling group), so the agent's own push can't cancel the job that made it.

## Proof

1. Merge the workflow PR (CI green, so the fix job is skipped).
2. Proof PR with a deliberately broken test → agent commit on it → CI re-runs green.
3. Notes PR with `Closes #7`.

## Left to verify in the proof run

- That the action's push re-runs CI (docs don't say; they imply it).
- That the re-run's actor is `claude[bot]` (docs give it as the default bot name).
