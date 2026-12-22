using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Persistence;

namespace Tindafy.Api.Features.Audit;

public static class AuditEndpoints
{
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/audit").RequireAuthorization(AuthPolicies.OwnerOnly);
        group.MapGet("", List);
        return app;
    }

    private static async Task<IResult> List(
        int? take,
        DateTimeOffset? before,
        AppDbContext db,
        CancellationToken ct)
    {
        var limit = take is null ? 50 : Math.Clamp(take.Value, 1, 100);

        var query = db.AuditEntries.AsNoTracking().AsQueryable();
        if (before is { } beforeAt)
            query = query.Where(a => a.CreatedAt < beforeAt);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(limit)
            .Select(a => new AuditEntryResponse(
                a.Id,
                a.ActorUserId,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Details,
                a.CreatedAt))
            .ToListAsync(ct);

        return Results.Ok(new AuditListResponse(items));
    }
}
