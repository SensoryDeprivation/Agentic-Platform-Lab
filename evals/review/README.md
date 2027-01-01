# Review agent evals

Golden cases for the PR review agent (`.github/workflows/claude-review.yml`), so that a change to its prompt
can be scored as better or worse instead of guessed (#12). The judge and the scoring come in #13, the CI run in #14.

## What a case is

Each case is one pull request the reviewer might see. The eval is prompt-only: the review prompt, the Review
rules and the case's files go to the model in one call, and its findings are compared with the expected ones.
It tests the reviewer's judgement, not its tools (a blocked `gh` command, as in #54, wouldn't show up here).

```
cases.yaml                  one entry per case, in promptfoo's test format
cases/<nn-slug>/issue.md    the issue the PR links
cases/<nn-slug>/pr.md       the PR body (first line is the Closes/Refs line)
cases/<nn-slug>/diff.patch  the change, as a unified diff against this repo
```

`metadata.expected_rules` lists the rule IDs the reviewer must flag, and only those. `[]` is a clean PR that
must get no findings, and flagging any other rule counts as a false positive. It sits under `metadata`, not
`vars`, because promptfoo turns an array in `vars` into one test per element.

## Rule IDs

From the Review rules and Hard rules in `CLAUDE.md`:

| ID | Flags |
|---|---|
| `pr-body` | First line isn't `Closes #<n>` / `Refs #<n>` with the `#`, or met criteria unticked, or ticked without evidence |
| `scope` | Changes the linked issue doesn't ask for |
| `secrets` | Keys, tokens, account IDs or SSO URLs; AWS auth in a workflow that isn't OIDC |
| `tests` | New endpoint or behaviour without an xUnit test, or not one test class per endpoint in its own file |
| `workflows` | `permissions` not per job or wider than needed; actions not pinned to a major version |
| `terraform` | NAT gateway, or anything that outlives `scripts/down.sh` or bills by the hour |
| `hard-rules` | Employer content, or tools CLAUDE.md rules out (LangGraph, Temporal, multi-cluster) |

When a problem fits two rules, the case uses the one the Review rules name most directly (access keys in a
workflow are `secrets`, not `hard-rules`).

## Adding a case

Add a folder under `cases/` with the three files and an entry in `cases.yaml`. Use placeholder values for
anything secret-shaped (account `123456789012`, a made-up `awsapps.com` URL), never an `AKIA…` key: GitHub push
protection may block it. Diffs only need to read as real changes; their hunk line numbers aren't applied.
