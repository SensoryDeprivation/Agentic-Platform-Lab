using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests.Todos;

// PATCH /todos/{id}. Spec: specs/001-todos-crud (FR-004, FR-005, FR-013, US3 scenarios 1, 2 and 4,
// plan P11, P12, P15).
public class UpdateTodoTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Update_title_only_changes_title_and_keeps_done()
    {
        var todo = await CreateAsync("Old title", done: true);

        var response = await PatchAsync(todo.Id, """{"title":"  New title  "}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(todo with { Title = "New title" }, await response.Content.ReadFromJsonAsync<TodoResponse>());
    }

    [Fact]
    public async Task Update_done_only_changes_done_and_keeps_title()
    {
        var todo = await CreateAsync("Keep my title");

        var response = await PatchAsync(todo.Id, """{"done":true}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(todo with { Done = true }, await response.Content.ReadFromJsonAsync<TodoResponse>());
    }

    [Fact]
    public async Task Update_title_and_done_changes_both()
    {
        var todo = await CreateAsync("Both");

        var response = await PatchAsync(todo.Id, """{"title":"Both changed","done":true}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(todo with { Title = "Both changed", Done = true },
            await response.Content.ReadFromJsonAsync<TodoResponse>());
    }

    [Fact]
    public async Task Update_done_false_reopens_a_done_todo()
    {
        var todo = await CreateAsync("Reopen me", done: true);

        var response = await PatchAsync(todo.Id, """{"done":false}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False((await response.Content.ReadFromJsonAsync<TodoResponse>())?.Done);
    }

    [Fact]
    public async Task Update_with_current_values_succeeds_and_changes_nothing()
    {
        var todo = await CreateAsync("Same again");

        var response = await PatchAsync(todo.Id, """{"title":"Same again","done":false}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(todo, await GetAsync(todo.Id));
    }

    [Theory]
    [InlineData("{}", "update_empty")]
    [InlineData("""{"colour":"red"}""", "field_unknown")]
    [InlineData("""{"title":""}""", "title_required")]
    [InlineData("""{"title":"   "}""", "title_required")]
    [InlineData("""{"title":null}""", "title_required")]
    [InlineData("""{"title":123}""", "title_invalid")]
    [InlineData("""{"done":"yes"}""", "done_invalid")]
    [InlineData("[]", "body_malformed")]
    [InlineData("not json", "body_malformed")]
    public async Task Update_with_invalid_input_returns_code_and_changes_nothing(string body, string code)
    {
        var todo = await CreateAsync("Unchanged");

        var response = await PatchAsync(todo.Id, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("invalid_input", error?.Category);
        Assert.Equal([code], error!.Problems.Select(p => p.Code));
        Assert.Equal(todo, await GetAsync(todo.Id));
    }

    [Fact]
    public async Task Update_with_title_over_200_characters_returns_title_too_long()
    {
        var todo = await CreateAsync("Short");

        var response = await PatchAsync(todo.Id, $$"""{"title":"{{new string('a', 201)}}"}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("invalid_input", error?.Category);
        Assert.Equal(["title_too_long"], error!.Problems.Select(p => p.Code));
        Assert.Equal(todo, await GetAsync(todo.Id));
    }

    [Theory]
    [InlineData("3f2b8c1e-5d4a-4c7b-9e1f-2a6d8b0c4e7a")]
    [InlineData("abc")]
    public async Task Update_unknown_or_malformed_id_returns_404_todo_not_found(string id)
    {
        var response = await _client.PatchAsync($"/todos/{id}", Json("""{"done":true}"""));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("not_found", error?.Category);
        Assert.Equal(["todo_not_found"], error!.Problems.Select(p => p.Code));
    }

    [Fact]
    public async Task Update_unknown_id_with_invalid_body_returns_404_not_400()
    {
        var response = await PatchAsync(Guid.NewGuid(), """{"colour":"red"}""");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("not_found", error?.Category);
        Assert.Equal(["todo_not_found"], error!.Problems.Select(p => p.Code));
    }

    private async Task<TodoResponse> CreateAsync(string title, bool done = false)
    {
        var response = await _client.PostAsJsonAsync("/todos", new { title, done });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>())!;
    }

    private Task<HttpResponseMessage> PatchAsync(Guid id, string body) =>
        _client.PatchAsync($"/todos/{id}", Json(body));

    private async Task<TodoResponse?> GetAsync(Guid id) =>
        await _client.GetFromJsonAsync<TodoResponse>($"/todos/{id}");

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private record TodoResponse(Guid Id, string Title, bool Done);

    private record ErrorResponse(string Category, List<Problem> Problems);

    private record Problem(string Code, string Message);
}
