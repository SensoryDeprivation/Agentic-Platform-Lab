# Working notes

One short entry per finished issue: what was done, surprises, screenshots to take. Feeds the Sprint 4 blog post.

## #1 Repo process (Day 0, 19–20 Nov)

- Created repo, board, labels, Sprint 1–4 milestones and issues #1–#16 via the GitHub REST API.
- Added CLAUDE.md, docs/plan.md and a user-story issue form.
- Learned: the Claude GitHub app needs to be installed on the repo before it can write; GitHub Projects (v2) is GraphQL-only, so adding issues to the board is done in the UI or with `gh project item-add`.

- Configured the project board with `gh project`: Status options, a 1-week Sprint iteration field (first sprint starts 30 Nov, after vacation), a Size field, and an auto-add workflow for new issues.
- Added a PR template (`Closes #<n>` + acceptance criteria checklist) and ignored the local `.nodeterm/` folder.
- Surprise: `gh` needs the extra `project` scope (`gh auth refresh -s project`) before any `gh project` command works.
- Screenshots to take: board view grouped by Sprint, the iteration field settings, the auto-add workflow, and the `main` ruleset once it exists (step 20).

## #19–#21 Personal AWS account, Identity Center and CLI (Day 0, 30 Nov)

- Locked down the personal account: root MFA, credits checked, account on the Paid plan (the Free plan can block EKS), and a `lab-monthly` budget of $35/month with email alerts.
- Region: **eu-west-1 (Ireland)** for everything.
- Enabled IAM Identity Center with AWS Organizations (single region, eu-west-1). Created user `adam` and assigned the predefined `AdministratorAccess` permission set (8 h sessions) to the account. Root is signed out and isn't used day to day. Azure analogy: Identity Center ≈ an Entra ID tenant for AWS access, and a permission set ≈ a role assignment template.
- Installed AWS CLI v2 and created SSO profile `lab` (`aws configure sso`), with `AWS_PROFILE=lab` as a user environment variable. `~/.aws` holds no access keys. Installed Terraform (≥ 1.10 for S3 native state locking) and kubectl.
- Surprises: the region selector is padlocked on global services such as Budgets, so open a regional service (e.g. EC2) to change it. Typing "none" for the region in `aws configure sso` left the profile with no region; fixed with `aws configure set region eu-west-1 --profile lab`. SSO tokens expire, so start each session with `aws sso login`.
- Screenshots to take: the budget alert settings, the Identity Center access portal showing the account with `AdministratorAccess`, and `aws sts get-caller-identity` output with the account ID redacted.

## #2 Minimal API with /health and tests (3 Dec)

- `src/Api`: a minimal API with `GET /health` → `200 {"status":"ok"}`, the future liveness probe. `tests/Api.Tests`: one xUnit integration test that boots the real app in memory with `WebApplicationFactory<Program>`. Solution file `AgenticPlatformLab.slnx`, the new XML format.
- Switched from .NET 8 to **.NET 10 (LTS)**: .NET 8 support ended Nov 2026 and only the 10.0 SDK was installed. CLAUDE.md, the plan and the issue title were updated.
- Test first: it failed on the missing route (404), then passed once the endpoint existed.
- Surprises: `dotnet add package Microsoft.AspNetCore.Mvc.Testing` picked 11.0.0, which supports only .NET 11 (STS), and failed with NU1202; pinned to 10.0.15. In .NET 10 the old `public partial class Program {}` workaround isn't needed for the tests to see `Program`. `dotnet new gitignore` refuses to overwrite an existing `.gitignore` without `--force`, so local entries had to be added back.

## #3 Build and test every PR with GitHub Actions (3 Dec)

- `.github/workflows/ci.yml`: one `build-and-test` job (`ubuntu-latest`, `actions/checkout@v7`, `actions/setup-dotnet@v6` with `10.0.x`, `dotnet test`) on `pull_request` and `push` to `main`, `permissions: contents: read`, and concurrency that cancels superseded runs. First run green in 40 s.
- Added `build-and-test` as a required status check in the `protect-main` ruleset. Proof: PR #28 broke `/health` (`"ok"` → `"fine"`). CI failed with `Expected: "ok" Actual: "fine"` and the PR went to `BLOCKED`. Closed unmerged.
- Azure DevOps mapping: workflow ≈ pipeline YAML, `pull_request` trigger + required check ≈ PR trigger + build validation branch policy, `ubuntu-latest` ≈ Microsoft-hosted agent, `uses:` action ≈ task.
- Learned: `pull_request` tests a temporary merge of the branch into `main` (`refs/pull/N/merge`), not the branch alone. The job ID is the check name, so renaming it breaks the required check. A check can only be picked in the ruleset after it has run at least once.
- Surprise: #26 (the workflow) was merged before #27, so #27 had never run CI and sat `BLOCKED` waiting for a required check that would never arrive. Fix: `gh pr update-branch 27` pulled the workflow in and triggered the run. Lesson: land the workflow first, then make it required, then update any open PRs.
- Screenshots to take: the ruleset with the required check, PR #28's blocked merge box, the Actions run list.

## Manual PR walkthrough (4 Dec)

- Opened a green PR and a deliberately red PR by hand to learn the flow: branch, push, `gh pr create`, `gh pr checks --watch`, merge.
- The red PR showed the `protect-main` ruleset blocking the merge until `build-and-test` passes.

## #4 EKS and ECR in Terraform, ephemeral cluster (7 Dec)

- `infra/bootstrap` (long-lived, applied once): S3 state bucket (versioned, native `use_lockfile` locking), ECR repo with a keep-10 lifecycle policy, GitHub OIDC provider and a deploy role that only `main` can assume. `infra/cluster` (ephemeral): VPC with two public subnets and no NAT gateway, EKS 1.37 with access-entry auth, one `t3.small` managed node, and an admin access entry for the Identity Center role. `scripts/up.sh` / `scripts/down.sh` apply and destroy it.
- First run: `up.sh` created 17 resources and the node went `Ready` on v1.37.1. After `down.sh`, the only things left were the ECR repo and the state bucket, both tagged `Project=agentic-platform-lab`.
- Cost: **$0.06** month to date in Cost Explorer for December, which covers one up/down session plus the bootstrap resources. Cost Explorer showed ~$0.00 on the day itself, because figures lag by up to a day.
- Azure mapping: VPC ≈ VNet, internet gateway + route table ≈ the default internet route, IAM role ≈ managed identity, EKS access entry ≈ AKS RBAC role assignment, OIDC provider + role trust policy ≈ Entra federated credential.
- Surprises:
  - Bootstrap chicken-and-egg: the state bucket can't hold its own state before it exists. The first apply ran on local state via a temporary, gitignored `backend_override.tf`. That file was then removed, and `terraform init -migrate-state` moved the state into the bucket.
  - `bash` in PowerShell starts WSL, not Git Bash, so the scripts have to be run from Git Bash.
  - Docker Desktop's kubectl 1.34 shadowed the winget kubectl 1.37 on `PATH`. Fixed by prepending the winget path in `$PROFILE`.
  - The console region must be eu-west-1 to see the cluster. The access portal lists accounts, not resources. Resource Explorer indexes were all LOCAL, so a cross-region search needs an aggregator index.
  - The Billing console stayed blocked under `AdministratorAccess` until root turned on "IAM user and role access to Billing information".
  - EKS has no free control-plane tier: $0.10/h on standard support and $0.50/h on extended support. Hence the ephemeral cluster.
- Screenshots to take: `kubectl get nodes` after `up.sh`, the empty EKS cluster list after `down.sh`, and Cost Explorer grouped by service (account ID redacted).

## #5 Deploy to EKS via GitHub OIDC (9–10 Dec)

- `ci.yml` gained a `deploy` job on push to `main`: `id-token: write`, `aws-actions/configure-aws-credentials@v6` assumes `github-deploy`, pushes `<ECR>:<sha>`, applies `deploy/api.yaml` (Deployment + ClusterIP Service in namespace `api`), waits for the rollout and curls `/health` through `kubectl port-forward`. If the cluster is down it pushes the image and skips the deploy with a notice. No secrets in the repo, only three repo variables.
- `infra/cluster` grew to 19 resources: an EKS access entry for the deploy role with `AmazonEKSEditPolicy` scoped to namespace `api`. Azure analogy: a namespace-scoped AKS RBAC role assignment for the pipeline's managed identity.
- Result: run 48382135823 on `fd6c415` went green on its third attempt, with `deployment "api" successfully rolled out` and `{"status":"ok"}`. `/health` answered from my machine too, and ECR holds the SHA-tagged image. `down.sh` destroyed all 19 resources.
- Surprises:
  - The first deploy failed with `Not authorized to perform sts:AssumeRoleWithWebIdentity`. The repo has **immutable OIDC subject claims** (`use_immutable_subject: true`), so GitHub sends `repo:SensoryDeprivation@44586327/Agentic-Platform-Lab@1464505549:ref:refs/heads/main`, not the plain `owner/repo` form the trust policy expected. The ID form is also safer: a re-created repo with the same name can't assume the role. Fix: copy `sub_claim_prefix` from `gh api repos/{owner}/{repo}/actions/oidc/customization/sub` into `github_repo`.
  - The second attempt failed too, on a retyped repo ID missing its last digit. CloudTrail logs failed `AssumeRoleWithWebIdentity` calls with the exact `sub` in `userIdentity.userName`, which is the fastest way to compare against the trust policy. Lesson: copy IDs, don't retype them.
  - `gh run rerun <id> --failed` re-runs only the failed job on the same commit, so a trust-policy fix needs no new push. Bootstrap is applied by hand, so the fix was live before its PR.
  - ECR shows two untagged entries next to each tagged push: buildx's image index points at the platform image and a provenance attestation. Don't expire them with an "untagged" lifecycle rule.
  - Account IDs aren't secret (repo variables show them in plain text), but `docs/images/` is public, so screenshots stay redacted.
- Screenshots: the CI run with both jobs green, the deploy log (OIDC assume and smoke test), `kubectl -n api get deploy,pods,svc` with curl, and the Actions Variables and Secrets tabs (account ID redacted).

## #6 @claude on an issue opens a PR (14 Dec)

- `.github/workflows/claude.yml` (PR #36): an `issue_comment` mentioning `@claude` runs `anthropics/claude-code-action@v1` after `setup-dotnet` (10.0.x), with `contents`/`pull-requests`/`issues: write`, `id-token: write` (Claude GitHub App token exchange) and `actions: read`. Tools limited to `dotnet build`/`dotnet test`, 30 min timeout.
- Auth: long-lived Claude subscription token from `claude setup-token`, stored as `CLAUDE_CODE_OAUTH_TOKEN`, the repo's only secret.
- Proof: issue #37 (`GET /version`) → `@claude` comment → run 49349333775 took **1m 4s**: endpoint, test, `dotnet test` green, notes entry, pushed branch `claude/issue-37-…` → PR #38 → CI green → merged as-is (one commit, no changes needed).
- Surprises:
  - First plan was Bedrock via GitHub OIDC, to keep the no-secrets rule. Dropped over Claude model access problems on Bedrock in eu-west-1; the IAM role was never applied and the commit was reverted. The subscription token is the one deliberate exception to "OIDC only".
  - `issue_comment` workflows run from the default branch, so nothing triggers until the workflow is on `main`. It can't be tested from the PR branch.
  - The action pushes a branch and posts a "Create PR" link; a human opens the PR. #38 was opened with the empty PR template instead, and `Closes #` became `Closes 37`. Without the `#` it's plain text, not a closing keyword, so #37 had to be closed by hand. Lesson: open the PR from the agent's link, or check `Closes #<n>` in the preview before creating it.
  - Any comment containing `@claude` triggers a run: my closing note on #37 started a second, 37 s run that changed nothing. Claude's own replies show up as 1 s `skipped` runs.
  - The agent followed CLAUDE.md and wrote its own `docs/notes.md` entry for #37.

![Issue #37 with its acceptance criteria](images/6-issue-37.png)
![Claude workflow runs](images/6-claude-runs.png)
![The Claude job's steps](images/6-claude-job.png)

## #37 GET /version (14 Dec)

- Added `GET /version` returning `{ "version": <assembly informational version> }`, plus `VersionEndpointTests` next to the health test.
- Screenshot to take: `curl` of `/version` against the deployed API.

## #40 GET /hello/{name} (15 Dec)

- Added `GET /hello/{name}` returning `{ "message": "Hello, <name>!" }`, plus `HelloEndpointTests` next to the health test.
- Screenshot to take: `curl` of `/hello/adam` against the deployed API.

## #9 Agent reviewer on every PR (17 Dec)

- `.github/workflows/claude-review.yml` (PR #42): on every PR (opened, new commits, ready for review, reopened), `anthropics/claude-code-action@v1` reviews the change against the **Review rules** in CLAUDE.md and posts inline comments plus one summary comment. It has read-only tools (`gh pr view`/`diff`/`comment` and inline comments) and isn't a required check. Drafts and Dependabot PRs are skipped, and a new push cancels the previous review.
- Surprises:
  - On #42 the `review` check went green in 13 s without reviewing anything. The action refuses to get its app token while the workflow file differs from the default branch ("Workflow validation failed … identical content to the version on the repository's default branch"), logs a warning and exits successfully. A green check isn't proof: look for the comment. Any PR that edits `claude-review.yml` won't be reviewed either.
  - The action restores CLAUDE.md from the PR's base branch before Claude starts, so rule changes only apply from the next PR on.
- Screenshots to take: the review comment on the notes PR, and the `Claude review` check in its checks list.

## #7 Red CI on a PR starts an agent fix (18 Dec)

- Design change before building: the issue asked for "an agent PR". I chose a `fix` job inside `ci.yml` that commits the fix to the *same* PR instead, and reworded the ACs to match. Reason: `protect-main` already requires `build-and-test`, so a red PR can't merge, and the fix belongs on the PR that broke. Rejected: the `workflow_run` + new-PR pattern from the action's `ci-failure-auto-fix.yml` example.
- `.github/workflows/ci.yml` (PR #44, follow-up PR #46): the `fix` job needs `build-and-test` and runs on `failure()`, only for same-repo, non-Dependabot PRs, and not when `github.actor` is `claude[bot]`. Claude reproduces the failure, makes the smallest fix (never deletes or weakens a test), commits `fix: …`, pushes, and explains it in one PR comment. Permissions for this job only: `contents`/`pull-requests: write`, `id-token: write`, `actions: read`; 15 min timeout.
- How it avoids looping: the agent's push starts a new CI run whose actor is `claude[bot]`, so the `fix` condition is false. That gives one attempt per human push with no stored state. "Re-run jobs" keeps the original actor, so re-running the agent's run doesn't start a second attempt either.
- Proof 1, PR #45: greeting changed "Hello" → "Hi" in the code, not the test. Run 50351830337: `build-and-test` red → `fix` (91 s) committed `a63c284 fix: restore Hello greeting`, test untouched. Its comment noted the test and these notes both say "Hello", so the code was wrong. Run 50352316139, actor `claude[bot]`: green, `fix` skipped.
- Proof 2, PR #47, after #46: same break. The agent's commit had no attribution, the reviewer ran on the agent's push, and the loop behaved as before.
- Surprises:
  - **Concurrency.** With the old workflow-level `cancel-in-progress`, the agent's own push would have cancelled the run its job was in. Cancelling moved to the `build-and-test` job, and `deploy` got its own queue.
  - **Checkout.** A `pull_request` run checks out a merge commit that can't be pushed to. The job checks out `github.head_ref`.
  - **Push credentials.** `persist-credentials: false` keeps `GITHUB_TOKEN` out of git's config, so the push goes out with the Claude app's token. `GITHUB_TOKEN` pushes never start workflows; the app token's push did.
  - **Push rule.** The PR #44 review flagged `Bash(git push:*)`: the agent could push to, overwrite or delete any unprotected branch. Now it's an exact rule, `Bash(git push origin HEAD)`, and the agent's push still worked.
  - **Reviewer vs. bots.** Proof 1 broke the reviewer: "Workflow initiated by non-human actor: claude (type: Bot)". `allowed_bots: claude` fixed it; the action strips `[bot]` and ignores case before comparing.
  - **Attribution.** The agent's first commit carried `Co-Authored-By: Claude …` and its comment a "Generated with Claude Code" footer. With an explicit `prompt`, those come from Claude Code's own defaults, so passing `settings: '{"attribution": {"commit": "", "pr": ""}}'` removed both. Proof 2 confirmed it.
  - Agent commits are authored by `github-actions[bot]` (the action sets that git identity), but the run actor is `claude[bot]`. The loop guard reads the actor.
  - On proof 2 the reviewer saw an empty net diff after the fix and guessed the agent's push "may not have landed yet". It reviews the whole PR, not the commit, so self-cancelling proof PRs confuse it. That's harmless here.
  - The Claude GitHub App can't write `.github/workflows/`, so a red run caused by a workflow file gets a comment, not a fix.
- Screenshots to take: PR #45 timeline (✗ then ✓), run 50351830337 graph (`build-and-test` red, `fix` green), run 50352316139 header "triggered by claude[bot]" with `fix` skipped, the agent's comment on #47.

## #8 Security advisory starts an agent fix (19 Dec)

- Design: Dependabot opens the security PR. The `fix` job from #7 now also runs on Dependabot PRs and repairs the PR only if the bump breaks CI, and the reviewer reviews them too. Rejected: a scheduled job polling the alerts API so Claude makes the bump; Actions has no Dependabot-alert event, and Dependabot already does the bump well.
- PR #49: `ci.yml` `fix` lost its `dependabot/` exclusion and gained `allowed_bots: dependabot`; `claude-review.yml` lost its `dependabot[bot]` skip and has `allowed_bots: claude,dependabot`. Trigger: `Newtonsoft.Json 12.0.1` (GHSA-5crp-9r3c-p9vr) pinned, unused, in `src/Api/Api.csproj`; the notes PR removes it again.
- Repo settings, by hand: Dependabot alerts and security updates on; a new token from `claude setup-token` stored as `CLAUDE_CODE_OAUTH_TOKEN` in both the Actions and the Dependabot secret stores.
- Proof: alert GHSA-5crp-9r3c-p9vr → Dependabot update run 50525212185 → PR #50 `Bump Newtonsoft.Json from 12.0.1 to 13.0.1`. CI run 50525362374: `build-and-test` green, `fix` skipped. Review run 50525362372 ran for real and flagged the now-stale "Deliberately vulnerable" comment. Merged; the alert closed as fixed. The repair path on a Dependabot PR is wired but not exercised, because the bump broke nothing; #7 proved the repair itself.
- Surprises:
  - Dependabot runs are treated like fork PRs: read-only `GITHUB_TOKEN` (the job's `permissions` can raise it) and only Dependabot secrets. Same secret name in both stores; GitHub picks the store by who started the run. Azure DevOps equivalent: fork builds that can't see protected variable groups.
  - The docs don't say whether `id-token: write` works on Dependabot runs. It does: the review on #50 got the Claude app token.
  - Pinning 12.0.1 in the test project failed restore with NU1605 (downgrade): the test SDK already pulls Newtonsoft 13.0.3. NuGet audit flags the advisory at restore (NU1903) before GitHub does.
  - The alert comes from the dependency-graph scan, the PR from a separate "Dependabot Updates" run minutes later (`gh run list --event dynamic`). It bumped to 13.0.1, the lowest fixed version, not the latest.
  - GitHub secrets are write-only, so the old token couldn't be copied, only replaced.
  - Dependabot PR bodies carry upstream release notes, which the reviewer reads: a prompt-injection surface, limited by the tool allowlists (comment-only reviewer, exact push rule for `fix`).
- Screenshots to take: Dependabot alert (closed as fixed), PR #50 checks (review ran, fix skipped), the review's inline comment on #50, the Dependabot secrets page (names only).
## #11 /todos built with GitHub Spec Kit (20–21 Dec)

- Flow: `/speckit-constitution` → `/speckit-specify` (Q1–Q12) → `/speckit-plan` (P1–P11) → `/speckit-tasks` (T001–T031) → `/speckit-analyze` → `/speckit-implement`. Everything is in `specs/001-todos-crud/`; the constitution is `.specify/memory/constitution.md`. Before starting, the specify skill was edited to ask about every gap instead of guessing, and the constitution's principle I makes that a rule.
- Built: six routes in one file, `src/Api/Todos.cs`. Errors are RFC 9457 Problem Details plus `category` and `problems: [{code, message}]`. The store is a `List<Todo>` behind a lock, registered as a DI singleton. 57 test methods, 60 cases with the theory rows, one class per route. Each story was committed as `test:` (seen failing) and then `feat:`.
- Decisions the owner made after the plan: P12 (blank title on update), P13 (empty or non-object body, wrong title type → `title_invalid`), P14 (field names match exactly), P15 (unknown fields alone aren't `update_empty`), P16 (keep `traceId`), P17 (404 before 400). P3 and P4 were revised.
- Surprises:
  - `/speckit-analyze` was worth running. It found two HIGH gaps the implementer would have had to guess: no code for a non-string title or a non-object body, and no rule for field-name case. It also pointed to a simpler design for malformed ids. It missed one: a US3 scenario ("an update that changes nothing is invalid") contradicted FR-004, and that was caught by reading.
  - Malformed ids: the `{id:guid}` route constraint returns a bare 404 with no body, which would need a fallback for every method. `{id}` plus `Guid.TryParse` in one helper gives the same 404 body with no extra code.
  - Store: a `Dictionary` doesn't promise any order. After a delete, the next insert can reuse the freed slot, which would break oldest-first. A `List` keeps creation order for free.
  - Default model binding can't give each problem its own code or report them all at once, and a `null` title crashed it with a 500. Parsing the body with `JsonDocument` gives full control.
  - The tests read JSON case-insensitively, so they would pass with `Code` instead of `code`. The camelCase output was checked by hand.
  - `ci.yml` runs only on pull requests and `main`, so branch pushes had no CI until the PR was opened.
  - Attribution: the session loaded the stale 1.1.0 commit-safe skill, which adds `Co-Authored-By`. Fixed by updating the plugin to 1.1.1 (loads after a restart), adding a local `commit-msg` hook that rejects Claude attribution, and rewriting the two affected branch commits.

![PR #53's commits: Spec Kit artifacts first, then test: and feat: for each user story](images/11-pr-commits.png)
![PR #53's description with the non-obvious choices](images/11-pr-description.png)
![PR #53's checks: review and build-and-test green, deploy and fix skipped](images/11-pr-checks.png)
![The feature's Spec Kit folder](images/11-spec-tree.png)
![60 tests passing](images/11-tests-passed.png)
![A 400 response listing both problems](images/11-error-400.png)

## #54 Reviewer reads the linked issue (31 Dec–1 Jan)

- PR #56: the `claude-review.yml` allowlist gains `Bash(gh issue view:*)`, and the prompt tells the reviewer to read the issue on the PR's `Closes`/`Refs` line and compare its acceptance criteria with the ones ticked in the PR. Found on #53, where the review said it couldn't read issue #11 and skipped that check.
- Surprises:
  - No `issues: read` was needed in the job's `permissions`. The action sets `GH_TOKEN` to the Claude GitHub App's token (from the OIDC exchange), so `gh` never uses the job's `GITHUB_TOKEN`. Azure equivalent: scoping one managed identity while the call actually runs as another.
  - As with #9, the PR that changed the workflow (#56) wasn't reviewed: the action skips while the workflow differs from `main`. This notes PR is the proof.
- Screenshots to take: the review comment on this PR that refers to #54's acceptance criteria (`evidence/54-review-comment.png`).

## #12 Golden eval cases for the review agent (1 Jan)

- Target changed from "CI-fix agent or AI.Skills" to the PR review agent: each case is one model call with a checkable answer, and the rubric already exists as the Review rules. The CI-fix agent would need a sandboxed run per case.
- Tool: promptfoo (local, YAML in the repo, no account), chosen ahead of #13 because it sets the case format.
- `evals/review/`: 20 cases, one folder each (`issue.md`, `pr.md`, `diff.patch`), listed in `cases.yaml`. `metadata.expected_rules` names the Review-rule IDs the reviewer must flag, and only those; 4 cases are clean (`[]`). Every rule is covered, and one case has two problems.
- Prompt-only by choice: the eval checks the reviewer's judgement, not its tools, so a #54-style blocked `gh` command wouldn't show up.
- Surprises:
  - promptfoo turns an array in `vars` into one test per element, so the expected rules live under `metadata`.
  - Secret-shaped test data uses placeholders (account `123456789012`, a made-up `awsapps.com` URL) and no `AKIA…` key, which GitHub push protection may block.
- Screenshots to take: the `evals/review/cases` folder tree and one case's `cases.yaml` entry (`evidence/12-cases-tree.png`, `evidence/12-case-entry.png`).
