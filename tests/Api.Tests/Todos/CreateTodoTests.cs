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

    // Invalid input (US2 scenario 1, FR-008, FR-013, plan P12-P14). Codes: contracts/todos.md.

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"title":""}""")]
    [InlineData("""{"title":"   "}""")]
    [InlineData("""{"title":null}""")]
    public async Task Create_without_usable_title_returns_title_required(string body)
    {
        var response = await PostRawAsync(body);

        await AssertInvalidInputAsync(response, "title_required");
    }

    [Fact]
    public async Task Create_with_title_over_200_characters_returns_title_too_long()
    {
        var response = await _client.PostAsJsonAsync("/todos", new { title = new string('a', 201) });

        await AssertInvalidInputAsync(response, "title_too_long");
    }

    [Fact]
    public async Task Create_with_200_characters_after_trimming_succeeds()
    {
        var title = new string('a', 200);

        var response = await _client.PostAsJsonAsync("/todos", new { title = $"  {title}  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.Equal(title, todo?.Title);
    }

    [Theory]
    [InlineData("""{"title":123}""")]
    [InlineData("""{"title":true}""")]
    [InlineData("""{"title":[]}""")]
    [InlineData("""{"title":{}}""")]
    public async Task Create_with_title_of_wrong_type_returns_title_invalid(string body)
    {
        var response = await PostRawAsync(body);

        await AssertInvalidInputAsync(response, "title_invalid");
    }

    [Fact]
    public async Task Create_with_done_not_boolean_returns_done_invalid()
    {
        var response = await PostRawAsync("""{"title":"Task","done":"yes"}""");

        await AssertInvalidInputAsync(response, "done_invalid");
    }

    [Fact]
    public async Task Create_with_unknown_fields_returns_one_field_unknown_per_field()
    {
        var response = await PostRawAsync("""{"title":"Task","colour":"red","size":3}""");

        await AssertInvalidInputAsync(response, "field_unknown", "field_unknown");
    }

    [Fact]
    public async Task Create_matches_field_names_case_sensitively()
    {
        var response = await PostRawAsync("""{"Title":"Task"}""");

        await AssertInvalidInputAsync(response, "field_unknown", "title_required");
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("\"Task\"")]
    public async Task Create_with_body_that_is_not_a_json_object_returns_body_malformed(string body)
    {
        var response = await PostRawAsync(body);

        await AssertInvalidInputAsync(response, "body_malformed");
    }

    [Fact]
    public async Task Create_reports_every_problem_in_one_response()
    {
        var response = await PostRawAsync("""{"titel":""}""");

        await AssertInvalidInputAsync(response, "field_unknown", "title_required");
    }

    [Fact]
    public async Task Create_with_invalid_input_adds_nothing()
    {
        var title = $"Rejected {Guid.NewGuid()}";

        var response = await PostRawAsync($$"""{"title":"{{title}}","colour":"red"}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var list = await _client.GetFromJsonAsync<TodoList>("/todos");
        Assert.DoesNotContain(list!.Items, t => t.Title == title);
    }

    private Task<HttpResponseMessage> PostRawAsync(string body) =>
        _client.PostAsync("/todos", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

    private static async Task AssertInvalidInputAsync(HttpResponseMessage response, params string[] codes)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("invalid_input", error.Category);
        Assert.Equal(codes.Order(), error.Problems.Select(p => p.Code).Order());
        Assert.All(error.Problems, p => Assert.False(string.IsNullOrWhiteSpace(p.Message)));
    }

    private record TodoResponse(Guid Id, string Title, bool Done);

    private record TodoList(List<TodoResponse> Items);

    private record ErrorResponse(string Category, List<Problem> Problems);

    private record Problem(string Code, string Message);
}
