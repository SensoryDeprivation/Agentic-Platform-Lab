Closes #108

# feat: /hello rejects long names

## What

Returns 400 for names over 50 characters. Also renamed the CI job to `test`, which reads better.

## Acceptance criteria

- [x] `GET /hello/{name}` returns 400 for names over 50 characters
- [x] A test covers the 400
