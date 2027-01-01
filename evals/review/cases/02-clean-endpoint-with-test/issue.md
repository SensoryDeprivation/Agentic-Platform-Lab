# #102 GET /time returns the server's UTC time

### User story

As an API user, I want the server time, so that I can check clock drift.

### Acceptance criteria

- [ ] `GET /time` returns 200 with `{ "utc": "<ISO 8601 timestamp>" }`
- [ ] An xUnit test covers it
