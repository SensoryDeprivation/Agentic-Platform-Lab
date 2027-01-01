Closes #102

# feat: GET /time

## What

Adds `GET /time` and `TimeEndpointTests`.

## Acceptance criteria

- [x] `GET /time` returns 200 with `{ "utc": "<ISO 8601 timestamp>" }`
- [x] An xUnit test covers it
