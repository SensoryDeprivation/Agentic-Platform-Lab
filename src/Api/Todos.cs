// The /todos feature: see specs/001-todos-crud for the spec, contract and data model.
public record Todo(Guid Id, string Title, bool Done);

// Holds the todos in memory for the life of the app (FR-012), so the deployment must stay at one
// replica. The list keeps creation order, which is the order GET /todos returns (FR-014).
public class TodoStore
{
    private readonly Lock _lock = new();
    private readonly List<Todo> _todos = [];

    public Todo Add(string title, bool done)
    {
        var todo = new Todo(Guid.NewGuid(), title, done);
        lock (_lock)
        {
            _todos.Add(todo);
        }
        return todo;
    }

    public IReadOnlyList<Todo> All()
    {
        lock (_lock)
        {
            return _todos.ToList();
        }
    }
}

public static class TodoEndpoints
{
    public static IEndpointRouteBuilder MapTodos(this IEndpointRouteBuilder app)
    {
        app.MapPost("/todos", (CreateTodoRequest request, TodoStore store) =>
        {
            var todo = store.Add(request.Title.Trim(), request.Done ?? false);
            return Results.Created($"/todos/{todo.Id}", todo);
        });

        app.MapGet("/todos", (TodoStore store) => Results.Ok(new { items = store.All() }));

        return app;
    }

    private record CreateTodoRequest(string Title, bool? Done);
}
