Closes #106

# fix: trim the name in /hello

## What

Trims the route value before greeting.

## Acceptance criteria

- [ ] `GET /hello/{name}` trims whitespace around the name
- [ ] A test covers a name with spaces around it
