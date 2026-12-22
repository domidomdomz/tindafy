using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class RateLimitHeadersTests(TindafyWebAppFactory factory) : IClassFixture<TindafyWebAppFactory>
{
    [Theory]
    [InlineData("/api/health")]
    [InlineData("/api/v1/health")]
    public async Task Remaining_quota_decreases_with_each_request(string path)
    {
        var client = ClientFrom(factory.CreateClient(), $"count{path.Length}");

        var first = await client.GetAsync(path);
        var second = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("\"tindafy-default\";q=600;w=60", Header(first, "RateLimit-Policy"));
        Assert.StartsWith("\"tindafy-default\";r=599;t=", Header(first, "RateLimit"));
        Assert.Equal("600", Header(first, "RateLimit-Limit"));
        Assert.Equal("599", Header(first, "RateLimit-Remaining"));
        Assert.Equal("598", Header(second, "RateLimit-Remaining"));
    }

    [Fact]
    public async Task Exhausted_client_gets_429_problem_without_affecting_others()
    {
        await using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimit:PermitLimit", "2"));
        var client = ClientFrom(limited.CreateClient(), "203.0.113.1");
        await client.GetAsync("/api/health");
        await client.GetAsync("/api/health");

        var rejected = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("0", Header(rejected, "RateLimit-Remaining"));
        Assert.InRange(int.Parse(Header(rejected, "Retry-After")), 1, 60);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync());
        Assert.Equal("http.rate_limited", body.RootElement.GetProperty("code").GetString());

        var other = ClientFrom(limited.CreateClient(), "203.0.113.2");
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/health")).StatusCode);
    }

    private static HttpClient ClientFrom(HttpClient client, string address)
    {
        client.DefaultRequestHeaders.Add("X-Forwarded-For", address);
        return client;
    }

    private static string Header(HttpResponseMessage response, string name) =>
        Assert.Single(response.Headers.GetValues(name));
}
