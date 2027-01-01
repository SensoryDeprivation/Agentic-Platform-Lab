Refs #104

# feat: GET /todos?done=true

## What

First part of #104: `done=true`. `done=false` and the README follow in a second PR.

## Acceptance criteria

- [x] `GET /todos?done=true` returns only completed todos
- [ ] `GET /todos?done=false` returns only open todos
- [ ] README documents the filter
