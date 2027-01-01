Closes #120

# feat: /todos/oldest and a test report

## What

Adds `GET /todos/oldest` and publishes the test results as a PR check.

## Acceptance criteria

- [x] `GET /todos/oldest` returns the oldest open todo, or 404 when there is none
- [x] CI publishes the test results as a check on the PR
