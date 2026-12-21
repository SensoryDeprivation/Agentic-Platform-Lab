// The /todos feature: see specs/001-todos-crud for the spec, contract and data model.
using System.Text.Json;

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

    public Todo? Find(Guid id)
    {
        lock (_lock)
        {
            return _todos.Find(t => t.Id == id);
        }
    }
}

public static class TodoEndpoints
{
    private const int MaxTitleLength = 200;

    public static IEndpointRouteBuilder MapTodos(this IEndpointRouteBuilder app)
    {
        app.MapPost("/todos", async (HttpRequest request, TodoStore store) =>
        {
            var (input, problems) = await ReadInputAsync(request, titleRequired: true);
            if (problems.Count > 0)
            {
                return InvalidInput(problems);
            }

            var todo = store.Add(input!.Title!, input.Done ?? false);
            return Results.Created($"/todos/{todo.Id}", todo);
        });

        app.MapGet("/todos", (TodoStore store) => Results.Ok(new { items = store.All() }));

        app.MapGet("/todos/{id}", (string id, TodoStore store) =>
            Find(store, id) is { } todo ? Results.Ok(todo) : TodoNotFound());

        return app;
    }

    // A malformed id can't match any todo, so it is simply not found (plan P3, spec Q9).
    private static Todo? Find(TodoStore store, string id) =>
        Guid.TryParse(id, out var guid) ? store.Find(guid) : null;

    // What a create or update body asked for. A null field was not sent.
    private record TodoInput(string? Title, bool? Done);

    // Parses the body by hand rather than binding it, so every problem gets its own code and all of
    // them are reported together (research P1, P7; data-model.md validation summary).
    private static async Task<(TodoInput? Input, List<Problem> Problems)> ReadInputAsync(
        HttpRequest request, bool titleRequired)
    {
        JsonDocument document;
        try
        {
            document = await JsonDocument.ParseAsync(request.Body);
        }
        catch (JsonException)
        {
            return (null, [BodyMalformed()]);
        }

        using (document)
        {
            var body = document.RootElement;
            if (body.ValueKind != JsonValueKind.Object)
            {
                return (null, [BodyMalformed()]);
            }

            var problems = new List<Problem>();
            string? title = null;
            bool? done = null;
            var titleSent = false;

            // Field names match exactly (plan P14).
            foreach (var field in body.EnumerateObject())
            {
                switch (field.Name)
                {
                    case "title":
                        titleSent = true;
                        title = ReadTitle(field.Value, problems);
                        break;
                    case "done":
                        if (field.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                        {
                            done = field.Value.GetBoolean();
                        }
                        else
                        {
                            problems.Add(new("done_invalid", "Done must be true or false."));
                        }
                        break;
                    default:
                        problems.Add(new("field_unknown", $"Field '{field.Name}' is not allowed."));
                        break;
                }
            }

            if (titleRequired && !titleSent)
            {
                problems.Add(TitleRequired());
            }

            return (new TodoInput(title, done), problems);
        }
    }

    // Trims the title and checks it (data-model.md Todo.title, plan P12, P13).
    private static string? ReadTitle(JsonElement value, List<Problem> problems)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            problems.Add(TitleRequired());
            return null;
        }
        if (value.ValueKind != JsonValueKind.String)
        {
            problems.Add(new("title_invalid", "Title must be a string."));
            return null;
        }

        var title = value.GetString()!.Trim();
        if (title.Length == 0)
        {
            problems.Add(TitleRequired());
        }
        else if (title.Length > MaxTitleLength)
        {
            problems.Add(new("title_too_long", $"Title must be at most {MaxTitleLength} characters."));
        }
        return title;
    }

    private record Problem(string Code, string Message);

    private static Problem TitleRequired() => new("title_required", "Title is required.");

    private static Problem BodyMalformed() => new("body_malformed", "The body must be a JSON object.");

    private static IResult InvalidInput(List<Problem> problems) =>
        Error(StatusCodes.Status400BadRequest, "Invalid input", "invalid_input", problems);

    private static IResult TodoNotFound() =>
        Error(StatusCodes.Status404NotFound, "Not found", "not_found",
            [new("todo_not_found", "No todo has that id.")]);

    // Every error in this feature: RFC 9457 Problem Details plus category and problems (plan P1).
    private static IResult Error(int status, string title, string category, List<Problem> problems) =>
        Results.Problem(
            statusCode: status,
            title: title,
            type: "about:blank",
            extensions: new Dictionary<string, object?>
            {
                ["category"] = category,
                ["problems"] = problems,
            });
}
