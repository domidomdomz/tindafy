using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Persistence;

namespace Tindafy.Api.Features.Health;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/health");
        group.MapGet("/", () => Results.Ok(new { status = "ok" }));
        group.MapGet("/ready", async (AppDbContext db, CancellationToken ct) =>
            await db.Database.CanConnectAsync(ct)
                ? Results.Ok(new { status = "ready" })
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));
        return app;
    }
}
