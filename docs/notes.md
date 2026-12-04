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


## Manual PR walkthrough (4 Dec)

- Opened a green PR and a deliberately red PR by hand to learn the flow: branch, push, `gh pr create`, `gh pr checks --watch`, merge.
- The red PR showed the `protect-main` ruleset blocking the merge until `build-and-test` passes.