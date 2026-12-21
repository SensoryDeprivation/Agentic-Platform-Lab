using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests.Todos;

// POST /todos. Spec: specs/001-todos-crud (US1 scenarios 1-2, edge cases).
public class CreateTodoTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_with_title_returns_201_not_done_with_location()
    {
        var response = await _client.PostAsJsonAsync("/todos", new { title = "Buy milk" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(todo);
        Assert.NotEqual(Guid.Empty, todo.Id);
        Assert.Equal("Buy milk", todo.Title);
        Assert.False(todo.Done);
        Assert.Equal($"/todos/{todo.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Create_with_done_true_returns_done_todo()
    {
        var response = await _client.PostAsJsonAsync("/todos", new { title = "Old task", done = true });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.True(todo?.Done);
    }

    [Fact]
    public async Task Create_trims_surrounding_spaces_from_title()
    {
        var response = await _client.PostAsJsonAsync("/todos", new { title = "  Walk the dog  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.Equal("Walk the dog", todo?.Title);
    }

    [Fact]
    public async Task Create_allows_duplicate_titles_with_different_ids()
    {
        var first = await _client.PostAsJsonAsync("/todos", new { title = "Same title" });
        var second = await _client.PostAsJsonAsync("/todos", new { title = "Same title" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var a = await first.Content.ReadFromJsonAsync<TodoResponse>();
        var b = await second.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotEqual(a?.Id, b?.Id);
    }

    private record TodoResponse(Guid Id, string Title, bool Done);
}
