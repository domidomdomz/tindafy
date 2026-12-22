using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Tindafy.Api.Common.OpenApi;

/// <summary>
/// Enriches the generated OpenAPI document for agent/function-calling readiness:
/// operationIds, summaries, ProblemDetails error schemas, response typing, and versioning notes.
/// </summary>
internal static partial class OpenApiAgenticEnrichment
{
    public static void Configure(OpenApiOptions options)
    {
        options.AddOperationTransformer(EnrichOperationAsync);
        options.AddDocumentTransformer(EnrichDocumentAsync);
    }

    private static async Task EnrichOperationAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var httpMethod = (context.Description.HttpMethod ?? "get").ToUpperInvariant();
        var relativePath = context.Description.RelativePath ?? string.Empty;
        var path = "/" + relativePath.TrimStart('/');

        operation.OperationId ??= BuildOperationId(httpMethod, path);
        operation.Summary ??= $"{httpMethod} {path}";
        operation.Description ??=
            $"Tindafy API {httpMethod} {path}. Errors use RFC 7807/9457 application/problem+json with code and resolution.";

        var problemSchema = await context.GetOrCreateSchemaAsync(typeof(ProblemDetails), cancellationToken: cancellationToken);
        EnsureProblemExtensions(problemSchema);

        AddProblemResponse(operation, "400", "Validation or bad request", problemSchema);
        AddProblemResponse(operation, "401", "Authentication required", problemSchema);
        AddProblemResponse(operation, "403", "Forbidden for this role or branch", problemSchema);
        AddProblemResponse(operation, "404", "Resource not found (including cross-tenant)", problemSchema);
        AddProblemResponse(operation, "409", "Conflict", problemSchema);
        AddProblemResponse(operation, "422", "Domain rule violation", problemSchema);
        AddProblemResponse(operation, "429", "Rate limited — honor Retry-After and RateLimit headers", problemSchema);
        AddProblemResponse(operation, "500", "Unexpected server error", problemSchema);

        EnsureSuccessJsonSchema(operation);
    }

    private static Task EnrichDocumentAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info.Title = "Tindafy API";
        document.Info.Version = "1.0.0";
        document.Info.Description =
            """
            Operational POS + inventory + retail CRM for Philippine shops (PHP).
            Not a licensed pharmacy system; not BIR-certified OR/SI invoicing.
            Auth uses HttpOnly JWT cookies (tindafy_access / tindafy_refresh).

            ## Versioning

            The current public surface is **API v1** (`info.version` 1.0.0). Routes live under `/api/...` for v1.
            Breaking changes will be introduced under `/api/v2/...` (or a new major `info.version`) rather than silently changing v1.
            Clients may send optional header `API-Version: 1` for explicit negotiation; omitted means v1.

            ## Deprecation

            Deprecated operations will advertise RFC 8594 `Deprecation` and `Sunset` response headers and remain available for at least 90 days after announcement.
            Check release notes on GitHub and the developer portal before upgrading clients.

            ## Errors

            Error responses use `application/problem+json` (RFC 7807 / 9457) with `title`, `status`, `detail`, machine-readable `code`, and `resolution`.

            ## Rate limits

            Each client may make 600 requests per 60 seconds per API instance; sign-in, sync, and demo reset have lower limits.
            Responses include IETF `RateLimit` / `RateLimit-Policy` plus compatibility `RateLimit-Limit`, `RateLimit-Remaining`, and `RateLimit-Reset`. HTTP 429 includes `Retry-After`.
            """;

        document.Servers =
        [
            new OpenApiServer { Url = "https://tindafy.vercel.app", Description = "Public trial frontend (proxies /api)" },
            new OpenApiServer { Url = "/", Description = "Same-origin (Vercel /api proxy or local Next rewrite)" },
        ];

        // List the anonymous v1 surface first so clients meet callable operations before authenticated ones.
        var orderedPaths = document.Paths
            .OrderBy(p => p.Key.StartsWith("/api/v1", StringComparison.Ordinal) ? 0 : 1)
            .ToList();
        document.Paths.Clear();
        foreach (var (path, item) in orderedPaths)
        {
            document.Paths.Add(path, item);
        }

        document.Components ??= new OpenApiComponents();
        document.Components.Parameters ??= new Dictionary<string, IOpenApiParameter>();
        document.Components.Parameters["ApiVersion"] = new OpenApiParameter
        {
            Name = "API-Version",
            In = ParameterLocation.Header,
            Required = false,
            Description = "Optional API major version. Omit or send 1 for the current v1 surface.",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String, Default = "1" },
        };

        foreach (var pathItem in document.Paths.Values)
        {
            if (pathItem.Operations is null)
            {
                continue;
            }

            foreach (var operation in pathItem.Operations.Values)
            {
                operation.Parameters ??= [];
                var already = operation.Parameters.Any(p =>
                    p is not null
                    && string.Equals(p.Name, "API-Version", StringComparison.OrdinalIgnoreCase)
                    && p.In == ParameterLocation.Header);
                if (!already)
                {
                    operation.Parameters.Add(new OpenApiParameterReference("ApiVersion"));
                }
            }
        }

        return Task.CompletedTask;
    }

    private static void EnsureSuccessJsonSchema(OpenApiOperation operation)
    {
        operation.Responses ??= [];

        string statusKey;
        OpenApiResponse mutable;

        if (operation.Responses.TryGetValue("200", out var existing200) && existing200 is OpenApiResponse r200)
        {
            mutable = r200;
            statusKey = "200";
        }
        else if (operation.Responses.TryGetValue("201", out var existing201) && existing201 is OpenApiResponse r201)
        {
            mutable = r201;
            statusKey = "201";
        }
        else if (operation.Responses.ContainsKey("204"))
        {
            return;
        }
        else
        {
            mutable = new OpenApiResponse { Description = "OK" };
            operation.Responses["200"] = mutable;
            statusKey = "200";
        }

        if (mutable.Content is null)
        {
            // Replace with a concrete response that owns Content.
            var replacement = new OpenApiResponse
            {
                Description = mutable.Description ?? "OK",
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/json"] = JsonObjectMediaType(),
                },
            };
            operation.Responses[statusKey] = replacement;
            return;
        }

        if (!mutable.Content.ContainsKey("application/json")
            && !mutable.Content.ContainsKey("application/problem+json"))
        {
            mutable.Content["application/json"] = JsonObjectMediaType();
        }
    }

    private static OpenApiMediaType JsonObjectMediaType() =>
        new()
        {
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalPropertiesAllowed = true,
                Description = "JSON success payload for this Tindafy API operation.",
            },
        };

    private static void AddProblemResponse(
        OpenApiOperation operation,
        string statusCode,
        string description,
        IOpenApiSchema problemSchema)
    {
        operation.Responses ??= [];
        if (operation.Responses.ContainsKey(statusCode))
        {
            return;
        }

        operation.Responses[statusCode] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/problem+json"] = new OpenApiMediaType
                {
                    Schema = problemSchema,
                },
            },
        };
    }

    private static void EnsureProblemExtensions(IOpenApiSchema schema)
    {
        if (schema is not OpenApiSchema concrete)
        {
            return;
        }

        concrete.Properties ??= new Dictionary<string, IOpenApiSchema>();
        if (!concrete.Properties.ContainsKey("code"))
        {
            concrete.Properties["code"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Description = "Stable machine-readable error code (for example route.not_found).",
            };
        }

        if (!concrete.Properties.ContainsKey("resolution"))
        {
            concrete.Properties["resolution"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Description = "Human- and agent-oriented hint for recovering from the failure.",
            };
        }
    }

    private static string BuildOperationId(string httpMethod, string path)
    {
        var segments = path
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(segment =>
            {
                if (segment.StartsWith('{') && segment.EndsWith('}'))
                {
                    var name = segment.Trim('{', '}').Split(':')[0];
                    return "By" + CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name);
                }

                return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(segment.Replace('-', ' '))
                    .Replace(" ", string.Empty, StringComparison.Ordinal);
            });

        var builder = new StringBuilder(httpMethod.ToLowerInvariant());
        foreach (var segment in segments)
        {
            builder.Append(segment);
        }

        var id = NonAlphaNumeric().Replace(builder.ToString(), string.Empty);
        return string.IsNullOrEmpty(id) ? httpMethod.ToLowerInvariant() + "Root" : id;
    }

    [GeneratedRegex("[^A-Za-z0-9_]")]
    private static partial Regex NonAlphaNumeric();
}
