namespace Tindafy.Api.Common.Http;

/// <summary>
/// Emits IETF-style RateLimit headers on API responses and Retry-After on HTTP 429
/// so agents can self-throttle. Complements ASP.NET rate-limiter policies.
/// </summary>
public sealed class RateLimitHeadersMiddleware(RequestDelegate next)
{
    public const string DefaultPolicy = "tindafy-default";
    public const int DefaultLimit = 100;
    public const int DefaultWindowSeconds = 60;

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            if (!context.Request.Path.StartsWithSegments("/api"))
            {
                return Task.CompletedTask;
            }

            var headers = context.Response.Headers;
            if (!headers.ContainsKey("RateLimit-Policy"))
            {
                headers["RateLimit-Policy"] =
                    $"\"{DefaultPolicy}\";q={DefaultLimit};w={DefaultWindowSeconds}";
            }

            if (!headers.ContainsKey("RateLimit"))
            {
                headers["RateLimit"] =
                    $"\"{DefaultPolicy}\";r={DefaultLimit};t={DefaultWindowSeconds}";
            }

            // Compatibility fields observed by is-agentic / Ora alongside the IETF structured fields.
            if (!headers.ContainsKey("RateLimit-Limit"))
            {
                headers["RateLimit-Limit"] = DefaultLimit.ToString();
            }

            if (!headers.ContainsKey("RateLimit-Remaining"))
            {
                headers["RateLimit-Remaining"] = DefaultLimit.ToString();
            }

            if (!headers.ContainsKey("RateLimit-Reset"))
            {
                headers["RateLimit-Reset"] = DefaultWindowSeconds.ToString();
            }

            if (context.Response.StatusCode == StatusCodes.Status429TooManyRequests
                && !headers.ContainsKey("Retry-After"))
            {
                headers["Retry-After"] = DefaultWindowSeconds.ToString();
            }

            return Task.CompletedTask;
        });

        await next(context);
    }
}
