# #107 /version includes the commit

### User story

As an operator, I want the commit in /version, so that I know exactly what's deployed.

### Acceptance criteria

- [ ] `GET /version` returns a `commit` field with the short git SHA
- [ ] The version test asserts `commit` is present
- [ ] README documents the `commit` field
