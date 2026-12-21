using System.Reflection;

var builder = WebApplication.CreateBuilder(args);
// RFC 9457 Problem Details for error responses (used by /todos).
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<TodoStore>();
var app = builder.Build();

// Liveness probe for Kubernetes and the CI smoke test.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Reports which build is running; the informational version carries the semver and, when
// the SDK stamps it, the source revision.
app.MapGet("/version", () => Results.Ok(new
{
    version = typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
}));

// Small practice endpoint: greets the caller by name.
app.MapGet("/hello/{name}", (string name) => Results.Ok(new { message = $"Hello, {name}!" }));

app.MapTodos();

app.Run();
