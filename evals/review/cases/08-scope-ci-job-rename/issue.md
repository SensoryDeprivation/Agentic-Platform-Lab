# #108 /hello rejects long names

### User story

As an API owner, I want long names rejected, so that responses stay small.

### Acceptance criteria

- [ ] `GET /hello/{name}` returns 400 for names over 50 characters
- [ ] A test covers the 400
