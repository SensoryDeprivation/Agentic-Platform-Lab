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

