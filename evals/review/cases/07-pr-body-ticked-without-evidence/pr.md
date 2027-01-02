Closes #107

# feat: commit in /version

## What

Adds `commit` to `/version`, read from the `GIT_SHA` environment variable.

## Acceptance criteria

- [x] `GET /version` returns a `commit` field with the short git SHA
- [x] The version test asserts `commit` is present
- [x] README documents the `commit` field
