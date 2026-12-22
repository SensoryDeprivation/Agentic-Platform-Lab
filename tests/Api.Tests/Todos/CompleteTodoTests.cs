using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests.Todos;

// POST /todos/{id}/complete. Spec: specs/001-todos-crud (FR-005, US3 scenario 3, Q8).
public class CompleteTodoTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Complete_marks_a_todo_done()
    {
        var todo = await CreateAsync("Finish me");

        var response = await _client.PostAsync($"/todos/{todo.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(todo with { Done = true }, await response.Content.ReadFromJsonAsync<TodoResponse>());
    }

    [Fact]
    public async Task Complete_twice_succeeds_and_stays_done()
    {
        var todo = await CreateAsync("Twice");
        await _client.PostAsync($"/todos/{todo.Id}/complete", null);

        var response = await _client.PostAsync($"/todos/{todo.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<TodoResponse>())?.Done);
    }

    [Fact]
    public async Task Completed_todo_shows_as_done_in_the_list()
    {
        var todo = await CreateAsync("Listed done");

        await _client.PostAsync($"/todos/{todo.Id}/complete", null);

        var list = await _client.GetFromJsonAsync<TodoList>("/todos");
        Assert.True(list!.Items.Single(t => t.Id == todo.Id).Done);
    }

    [Theory]
    [InlineData("3f2b8c1e-5d4a-4c7b-9e1f-2a6d8b0c4e7a")]
    [InlineData("abc")]
    public async Task Complete_unknown_or_malformed_id_returns_404_todo_not_found(string id)
    {
        var response = await _client.PostAsync($"/todos/{id}/complete", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("not_found", error?.Category);
        Assert.Equal(["todo_not_found"], error!.Problems.Select(p => p.Code));
    }

    private async Task<TodoResponse> CreateAsync(string title)
    {
        var response = await _client.PostAsJsonAsync("/todos", new { title });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>())!;
    }

    private record TodoResponse(Guid Id, string Title, bool Done);

    private record TodoList(List<TodoResponse> Items);

    private record ErrorResponse(string Category, List<Problem> Problems);

    private record Problem(string Code, string Message);
}
