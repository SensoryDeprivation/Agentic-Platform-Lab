Closes 105

# feat: uptime in /health

## What

Adds `uptimeSeconds` to `/health`.

## Acceptance criteria

- [x] `GET /health` returns `uptimeSeconds` next to `status`
- [x] The health test asserts the new field
