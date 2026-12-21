using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests.Todos;

// GET /todos. Spec: specs/001-todos-crud (US1 scenarios 3-4, FR-014).
public class ListTodosTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task List_returns_created_todos_oldest_first()
    {
        var client = factory.CreateClient();
        var older = await CreateAsync(client, "List first");
        var newer = await CreateAsync(client, "List second");

        var response = await client.GetAsync("/todos");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<TodoList>();
        Assert.NotNull(list);
        var ids = list.Items.Select(t => t.Id).ToList();
        Assert.Contains(older.Id, ids);
        Assert.Contains(newer.Id, ids);
        Assert.True(ids.IndexOf(older.Id) < ids.IndexOf(newer.Id));
        Assert.Equal(older, list.Items.Single(t => t.Id == older.Id));
    }

    [Fact]
    public async Task List_with_no_todos_returns_empty_items()
    {
        // A fresh app, so the shared fixture's todos from other tests aren't in the list.
        using var fresh = new WebApplicationFactory<Program>();
        var client = fresh.CreateClient();

        var response = await client.GetAsync("/todos");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<TodoList>();
        Assert.NotNull(list);
        Assert.Empty(list.Items);
    }

    private static async Task<TodoResponse> CreateAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/todos", new { title });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>())!;
    }

    private record TodoResponse(Guid Id, string Title, bool Done);

    private record TodoList(List<TodoResponse> Items);
}
