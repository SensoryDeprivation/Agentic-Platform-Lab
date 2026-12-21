using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests.Todos;

// DELETE /todos/{id}. Spec: specs/001-todos-crud (FR-006, FR-015, US4 scenario 1, Q8).
public class DeleteTodoTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Delete_returns_204_with_no_body()
    {
        var todo = await CreateAsync("Delete me");

        var response = await _client.DeleteAsync($"/todos/{todo.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Deleted_todo_is_gone_from_list_and_view()
    {
        var todo = await CreateAsync("Gone soon");

        await _client.DeleteAsync($"/todos/{todo.Id}");

        var list = await _client.GetFromJsonAsync<TodoList>("/todos");
        Assert.DoesNotContain(list!.Items, t => t.Id == todo.Id);
        await AssertTodoNotFoundAsync(await _client.GetAsync($"/todos/{todo.Id}"));
    }

    [Fact]
    public async Task Delete_twice_returns_404_the_second_time()
    {
        var todo = await CreateAsync("Twice deleted");
        await _client.DeleteAsync($"/todos/{todo.Id}");

        var response = await _client.DeleteAsync($"/todos/{todo.Id}");

        await AssertTodoNotFoundAsync(response);
    }

    [Theory]
    [InlineData("3f2b8c1e-5d4a-4c7b-9e1f-2a6d8b0c4e7a")]
    [InlineData("abc")]
    public async Task Delete_unknown_or_malformed_id_returns_404_todo_not_found(string id)
    {
        var response = await _client.DeleteAsync($"/todos/{id}");

        await AssertTodoNotFoundAsync(response);
    }

    private static async Task AssertTodoNotFoundAsync(HttpResponseMessage response)
    {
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
