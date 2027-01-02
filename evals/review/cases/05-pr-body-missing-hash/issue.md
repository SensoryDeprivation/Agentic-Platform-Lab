# #105 /health reports uptime

### User story

As an operator, I want uptime in /health, so that I can spot restarts.

### Acceptance criteria

- [ ] `GET /health` returns `uptimeSeconds` next to `status`
- [ ] The health test asserts the new field
