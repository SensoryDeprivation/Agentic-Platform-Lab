# Quickstart: Todos with clear errors

How to prove the feature works. Shapes and codes are in [contracts/todos.md](./contracts/todos.md).

## 1. Automated (the real proof)

```powershell
dotnet test
```

Expected: all tests pass, including the six classes in `tests/Api.Tests/Todos/`. Each acceptance
scenario in [spec.md](./spec.md) is at least one test (spec SC-001).

## 2. By hand, locally

```powershell
dotnet run --project src/Api
```

In a second terminal (use the port `dotnet run` prints):

| Step | Request | Expect |
|---|---|---|
| Create | `POST /todos` `{"title":"Buy milk"}` | 201, `done: false`, a `Location` header |
| Create done | `POST /todos` `{"title":"Old task","done":true}` | 201, `done: true` |
| List | `GET /todos` | 200, `{"items":[…]}` with both, oldest first |
| Invalid | `POST /todos` `{"titel":""}` | 400, `category: invalid_input`, problems `title_required` and `field_unknown` |
| Update | `PATCH /todos/{id}` `{"title":"Buy oat milk"}` | 200, new title, `done` unchanged |
| Empty update | `PATCH /todos/{id}` `{}` | 400, `update_empty` |
| Complete twice | `POST /todos/{id}/complete` twice | 200 both times, `done: true` |
| Delete twice | `DELETE /todos/{id}` twice | 204, then 404 `todo_not_found` |
| Malformed id | `GET /todos/abc` | 404 `todo_not_found` |

## 3. On the cluster (optional)

After merge, CI deploys to EKS when the cluster is up (`scripts/up.sh`). The same requests work
through `kubectl -n api port-forward service/api 8080:80`. A deploy empties the list (spec FR-012).
