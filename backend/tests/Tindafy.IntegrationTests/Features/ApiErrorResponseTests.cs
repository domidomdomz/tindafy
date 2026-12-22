using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class ApiErrorResponseTests(TindafyWebAppFactory factory) : IClassFixture<TindafyWebAppFactory>
{
    [Fact]
    public async Task Unknown_api_route_returns_problem_json_with_code_and_resolution()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/this-route-does-not-exist");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);
        var root = document.RootElement;

        Assert.Equal(404, root.GetProperty("status").GetInt32());
        Assert.Equal("route.not_found", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("detail").GetString()));
        Assert.Contains("openapi", root.GetProperty("resolution").GetString()!, StringComparison.OrdinalIgnoreCase);
    }
}
