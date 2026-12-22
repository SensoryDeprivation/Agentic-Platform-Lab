using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests.Todos;

// GET /todos/{id}. Spec: specs/001-todos-crud (FR-003, FR-009, US2 scenarios 2-3, Q9).
public class GetTodoTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Get_existing_todo_returns_200_with_the_todo()
    {
        var created = await (await _client.PostAsJsonAsync("/todos", new { title = "View me" }))
            .Content.ReadFromJsonAsync<TodoResponse>();

        var response = await _client.GetAsync($"/todos/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(created, await response.Content.ReadFromJsonAsync<TodoResponse>());
    }

    [Theory]
    [InlineData("3f2b8c1e-5d4a-4c7b-9e1f-2a6d8b0c4e7a")]
    [InlineData("abc")]
    public async Task Get_unknown_or_malformed_id_returns_404_todo_not_found(string id)
    {
        var response = await _client.GetAsync($"/todos/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("not_found", error.Category);
        var problem = Assert.Single(error.Problems);
        Assert.Equal("todo_not_found", problem.Code);
        Assert.False(string.IsNullOrWhiteSpace(problem.Message));
    }

    [Fact]
    public async Task Not_found_and_invalid_input_errors_have_the_same_structure()
    {
        var notFound = await _client.GetAsync($"/todos/{Guid.NewGuid()}");
        var invalid = await _client.PostAsJsonAsync("/todos", new { title = "" });

        Assert.Equal(await MemberNamesAsync(invalid), await MemberNamesAsync(notFound));
        Assert.Superset(
            new HashSet<string> { "type", "title", "status", "category", "problems" },
            await MemberNamesAsync(notFound));
    }

    private static async Task<HashSet<string>> MemberNamesAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet();
    }

    private record TodoResponse(Guid Id, string Title, bool Done);

    private record ErrorResponse(string Category, List<Problem> Problems);

    private record Problem(string Code, string Message);
}
