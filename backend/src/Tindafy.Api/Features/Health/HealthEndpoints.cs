using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Persistence;

namespace Tindafy.Api.Features.Health;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        MapHealthGroup(app.MapGroup("/api/health"));
        // Versioned public aliases so agents can verify /api/v1/* without auth.
        MapHealthGroup(app.MapGroup("/api/v1/health"));
        return app;
    }

    private static void MapHealthGroup(RouteGroupBuilder group)
    {
        group.MapGet("/", () => Results.Ok(new { status = "ok", apiVersion = "1" }));
        group.MapGet("/ready", ReadyAsync);
    }

    private static async Task<IResult> ReadyAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Database.CanConnectAsync(ct))
        {
            return Results.Ok(new { status = "ready", apiVersion = "1" });
        }

        return Results.Problem(
            title: "Service Unavailable",
            detail: "The Tindafy API database is not reachable yet.",
            statusCode: StatusCodes.Status503ServiceUnavailable,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = "health.not_ready",
                ["message"] = "The Tindafy API database is not reachable yet.",
                ["resolution"] =
                    "Retry GET /api/health/ready after the free-tier API host finishes cold start. See /developers.",
            });
    }
}
