using System.Text.Json;

namespace Tindafy.Api.Common.Errors;

/// <summary>RFC 7807/9457 problem+json bodies for auth challenges and empty status codes.</summary>
public static class ApiProblemJson
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static async Task WriteAsync(
        HttpResponse response,
        int statusCode,
        string title,
        string detail,
        string code,
        string resolution,
        string? instance = null,
        CancellationToken cancellationToken = default)
    {
        if (response.HasStarted)
        {
            return;
        }

        response.StatusCode = statusCode;
        response.ContentType = "application/problem+json";
        var problem = new Dictionary<string, object?>
        {
            ["type"] = $"https://httpstatuses.com/{statusCode}",
            ["title"] = title,
            ["status"] = statusCode,
            ["detail"] = detail,
            ["message"] = detail,
            ["code"] = code,
            ["resolution"] = resolution,
        };
        if (!string.IsNullOrWhiteSpace(instance))
        {
            problem["instance"] = instance;
        }

        await response.WriteAsync(JsonSerializer.Serialize(problem, SerializerOptions), cancellationToken);
    }
}
