var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Liveness probe for Kubernetes and the CI smoke test.
app.MapGet("/health", () => Results.Ok(new { status = "fine" }));

app.Run();
