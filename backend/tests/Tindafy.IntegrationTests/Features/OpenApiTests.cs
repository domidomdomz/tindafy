using System.Net;
using System.Text.Json;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class OpenApiTests(TindafyWebAppFactory factory) : IClassFixture<TindafyWebAppFactory>
{
    [Fact]
    public async Task OpenApi_document_is_openapi_3_1()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);
        var openApiVersion = document.RootElement.GetProperty("openapi").GetString();
        Assert.StartsWith("3.1", openApiVersion);
        Assert.True(document.RootElement.TryGetProperty("paths", out var paths));
        Assert.True(
            paths.EnumerateObject().Any(p => p.Name.StartsWith("/api/health", StringComparison.Ordinal)),
            "Expected health paths in OpenAPI document.");

        var info = document.RootElement.GetProperty("info");
        Assert.Equal("Tindafy API", info.GetProperty("title").GetString());
        Assert.Contains("Versioning", info.GetProperty("description").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Deprecation", info.GetProperty("description").GetString(), StringComparison.OrdinalIgnoreCase);

        var ops = 0;
        var withId = 0;
        var withDesc = 0;
        var withTypedResponse = 0;
        var withProblem = 0;
        foreach (var path in paths.EnumerateObject())
        {
            foreach (var method in path.Value.EnumerateObject())
            {
                if (method.Name is not ("get" or "post" or "put" or "patch" or "delete" or "head" or "options"))
                {
                    continue;
                }

                ops++;
                var op = method.Value;
                if (op.TryGetProperty("operationId", out var id) && id.GetString() is { Length: > 0 })
                {
                    withId++;
                }

                if ((op.TryGetProperty("summary", out var summary) && summary.GetString() is { Length: > 0 })
                    || (op.TryGetProperty("description", out var description) && description.GetString() is { Length: > 0 }))
                {
                    withDesc++;
                }

                if (op.TryGetProperty("responses", out var responses))
                {
                    if (responses.TryGetProperty("404", out var notFound)
                        && notFound.TryGetProperty("content", out var notFoundContent)
                        && notFoundContent.TryGetProperty("application/problem+json", out _))
                    {
                        withProblem++;
                    }

                    foreach (var status in responses.EnumerateObject())
                    {
                        if (status.Name is "200" or "201"
                            && status.Value.TryGetProperty("content", out var content)
                            && content.TryGetProperty("application/json", out var json)
                            && json.TryGetProperty("schema", out _))
                        {
                            withTypedResponse++;
                            break;
                        }
                    }
                }
            }
        }

        Assert.True(ops > 0);
        Assert.Equal(ops, withId);
        Assert.Equal(ops, withDesc);
        Assert.Equal(ops, withProblem);
        Assert.True(withTypedResponse > 0, "Expected at least one success response with a JSON schema.");

        var exportPath = Environment.GetEnvironmentVariable("TINDAFY_OPENAPI_EXPORT");
        if (!string.IsNullOrWhiteSpace(exportPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(exportPath))!);
            await File.WriteAllTextAsync(exportPath, document.RootElement.GetRawText());
        }
    }
}
