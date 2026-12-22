using System.Collections.Concurrent;
using System.Globalization;
using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Common.Http;

/// <summary>
/// Enforces the default per-client fixed window on <c>/api/*</c> and reports its real state through
/// the IETF <c>RateLimit</c> / <c>RateLimit-Policy</c> fields. Stricter named policies still apply per endpoint.
/// Counters are in-process, so the quota is per API instance.
/// </summary>
public sealed class RateLimitHeadersMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public const string DefaultPolicy = "tindafy-default";
    public const int DefaultLimit = 600;
    public const int DefaultWindowSeconds = 60;
    private const int SweepThreshold = 10_000;

    private readonly int _limit = configuration.GetValue("RateLimit:PermitLimit", DefaultLimit);
    private readonly ConcurrentDictionary<string, Window> _windows = new(StringComparer.Ordinal);

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var (allowed, remaining, resetSeconds) = Acquire(ClientKey(context));
        var limit = _limit.ToString(CultureInfo.InvariantCulture);
        var left = remaining.ToString(CultureInfo.InvariantCulture);
        var reset = resetSeconds.ToString(CultureInfo.InvariantCulture);

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["RateLimit-Policy"] = $"\"{DefaultPolicy}\";q={limit};w={DefaultWindowSeconds}";
            headers["RateLimit"] = $"\"{DefaultPolicy}\";r={left};t={reset}";
            // Compatibility fields for clients that predate the structured fields.
            headers["RateLimit-Limit"] = limit;
            headers["RateLimit-Remaining"] = left;
            headers["RateLimit-Reset"] = reset;
            return Task.CompletedTask;
        });

        if (!allowed)
        {
            context.Response.Headers.RetryAfter = reset;
            await ApiProblemJson.WriteAsync(
                context.Response,
                StatusCodes.Status429TooManyRequests,
                title: "Too Many Requests",
                detail: "Rate limit exceeded for this client.",
                code: "http.rate_limited",
                resolution: "Wait the number of seconds in Retry-After, then retry.",
                instance: context.Request.Path.Value,
                cancellationToken: context.RequestAborted);
            return;
        }

        await next(context);
    }

    private (bool Allowed, int Remaining, int ResetSeconds) Acquire(string key)
    {
        var now = Environment.TickCount64;
        if (_windows.Count > SweepThreshold)
        {
            foreach (var (staleKey, stale) in _windows)
            {
                if (now >= stale.EndsAt)
                {
                    _windows.TryRemove(staleKey, out _);
                }
            }
        }

        var window = _windows.GetOrAdd(key, static _ => new Window());
        lock (window)
        {
            if (now >= window.EndsAt)
            {
                window.EndsAt = now + (DefaultWindowSeconds * 1000L);
                window.Used = 0;
            }

            var allowed = window.Used < _limit;
            if (allowed)
            {
                window.Used++;
            }

            var reset = (int)Math.Ceiling((window.EndsAt - now) / 1000d);
            return (allowed, _limit - window.Used, reset);
        }
    }

    /// <summary>The API sits behind Vercel and Render, so the socket address is a proxy shared by all users.</summary>
    private static string ClientKey(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
        var client = forwarded.Split(',', 2)[0].Trim();
        return client.Length is > 0 and <= 64
            ? client
            : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private sealed class Window
    {
        public long EndsAt { get; set; }
        public int Used { get; set; }
    }
}
