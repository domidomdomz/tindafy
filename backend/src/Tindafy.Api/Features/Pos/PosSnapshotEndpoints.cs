using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;

namespace Tindafy.Api.Features.Pos;

public static class PosSnapshotEndpoints
{
    public static IEndpointRouteBuilder MapPosSnapshotEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/pos/snapshot", GetSnapshot)
            .RequireAuthorization(AuthPolicies.PosAccess);
        return app;
    }

    private static async Task<IResult> GetSnapshot(
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        if (RequireActiveBranch(tenant) is { } branchError)
            return branchError;

        var branchId = tenant.BranchId!.Value;
        var branch = await db.Branches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == branchId, ct);
        if (branch is null)
        {
            return DomainError.NotFound("branch.not_found", "Branch was not found.")
                .ToHttpResult();
        }

        if (!branch.IsActive)
        {
            return DomainError.Unprocessable(
                    "branch.inactive",
                    "Cannot cache a POS snapshot for an inactive branch.")
                .ToHttpResult();
        }

        var snapshotAt = clock.UtcNow;
        var snapshotVersion = snapshotAt.UtcTicks.ToString();

        var products = await db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .Include(p => p.Variants.Where(v => v.IsActive).OrderBy(v => v.Name))
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Sku)
            .ToListAsync(ct);

        var productResponses = products
            .Select(p => new PosSnapshotProductResponse(
                p.Id,
                p.Name,
                p.Sku,
                p.Barcode,
                p.Price,
                p.TrackStock,
                p.TrackExpiry,
                p.IsTaxable,
                p.IsActive,
                p.Variants
                    .OrderBy(v => v.Name)
                    .Select(v => new PosSnapshotVariantResponse(
                        v.Id,
                        v.Name,
                        v.Sku,
                        v.Barcode,
                        v.Price,
                        v.IsActive))
                    .ToList()))
            .ToList();

        var stock = await db.StockItems.AsNoTracking()
            .Where(s => s.BranchId == branchId)
            .OrderBy(s => s.ProductId)
            .ThenBy(s => s.ProductVariantId)
            .Select(s => new PosSnapshotStockResponse(
                s.ProductId,
                s.ProductVariantId,
                s.QuantityOnHand))
            .ToListAsync(ct);

        var lots = await db.Lots.AsNoTracking()
            .Where(l => l.BranchId == branchId && l.Quantity > 0m)
            .OrderBy(l => l.ExpiryDate)
            .ThenBy(l => l.LotCode)
            .ThenBy(l => l.Id)
            .Select(l => new PosSnapshotLotResponse(
                l.Id,
                l.ProductId,
                l.ProductVariantId,
                l.LotCode,
                l.ExpiryDate,
                l.Quantity))
            .ToListAsync(ct);

        return Results.Ok(new PosSnapshotResponse(
            branchId,
            snapshotAt,
            snapshotVersion,
            productResponses,
            stock,
            lots));
    }

    private static IResult? RequireActiveBranch(ITenantContext tenant) =>
        tenant.BranchId is null
            ? DomainError.Validation(
                    "An active branch is required.",
                    new Dictionary<string, string[]>
                    {
                        ["BranchId"] = ["Select a branch before caching a POS snapshot."],
                    })
                .ToHttpResult()
            : null;
}
