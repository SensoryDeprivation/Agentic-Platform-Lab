using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public class HelloEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Hello_returns_200_with_greeting()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/hello/adam");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HelloResponse>();
        Assert.Equal("Hello, adam!", body?.Message);
    }

    private record HelloResponse(string Message);
}
