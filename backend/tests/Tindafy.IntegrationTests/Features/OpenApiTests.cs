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

        var exportPath = Environment.GetEnvironmentVariable("TINDAFY_OPENAPI_EXPORT");
        if (!string.IsNullOrWhiteSpace(exportPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(exportPath))!);
            await File.WriteAllTextAsync(exportPath, document.RootElement.GetRawText());
        }
    }
}
