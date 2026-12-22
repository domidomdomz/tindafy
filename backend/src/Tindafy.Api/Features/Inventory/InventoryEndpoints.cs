using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Audit;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Inventory;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory");
        group.MapGet("/stock", ListStock).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/stock/{stockItemId:guid}", GetStock).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/stock/{stockItemId:guid}/movements", ListMovements)
            .RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/lots", ListLots).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/near-expiry", ListNearExpiry).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("/adjust", Adjust).RequireAuthorization(AuthPolicies.InventoryAccess);
        return app;
    }

    private static async Task<IResult> ListStock(
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (RequireBranch(tenant) is { } branchError)
            return branchError;

        var branchId = tenant.BranchId!.Value;
        var items = await db.StockItems.AsNoTracking()
            .Where(s => s.BranchId == branchId)
            .OrderBy(s => s.ProductId)
            .Select(s => ToResponse(s))
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> GetStock(
        Guid stockItemId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (RequireBranch(tenant) is { } branchError)
            return branchError;

        var item = await db.StockItems.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == stockItemId && s.BranchId == tenant.BranchId, ct);
        return item is null ? NotFound() : Results.Ok(ToResponse(item));
    }

    private static async Task<IResult> ListMovements(
        Guid stockItemId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (RequireBranch(tenant) is { } branchError)
            return branchError;

        var exists = await db.StockItems.AsNoTracking()
            .AnyAsync(s => s.Id == stockItemId && s.BranchId == tenant.BranchId, ct);
        if (!exists)
            return NotFound();

        var movements = await db.StockMovements.AsNoTracking()
            .Where(m => m.StockItemId == stockItemId && m.BranchId == tenant.BranchId)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Select(m => new StockMovementResponse(
                m.Id,
                m.Type.ToString(),
                m.QuantityDelta,
                m.QuantityAfter,
                m.Reason,
                m.CreatedAt))
            .ToListAsync(ct);
        return Results.Ok(movements);
    }

    private static async Task<IResult> ListLots(
        Guid? productId,
        Guid? productVariantId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (RequireBranch(tenant) is { } branchError)
            return branchError;

        var branchId = tenant.BranchId!.Value;
        var query = db.Lots.AsNoTracking().Where(l => l.BranchId == branchId);
        if (productId is { } pid)
            query = query.Where(l => l.ProductId == pid);
        if (productVariantId is { } vid)
            query = query.Where(l => l.ProductVariantId == vid);

        var items = await query
            .OrderBy(l => l.ExpiryDate)
            .ThenBy(l => l.LotCode)
            .ThenBy(l => l.Id)
            .Select(l => new LotResponse(
                l.Id,
                l.BranchId,
                l.ProductId,
                l.ProductVariantId,
                l.LotCode,
                l.ExpiryDate,
                l.Quantity))
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> ListNearExpiry(
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        if (RequireBranch(tenant) is { } branchError)
            return branchError;

        var orgId = tenant.RequireOrganizationId();
        var branchId = tenant.BranchId!.Value;
        var org = await db.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orgId, ct);
        if (org is null)
            return DomainError.NotFound("org.not_found", "Organization was not found.").ToHttpResult();

        var asOf = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var warnUntil = asOf.AddDays(org.ExpiryWarnWithinDays);

        var items = await (
            from lot in db.Lots.AsNoTracking()
            join product in db.Products.AsNoTracking() on lot.ProductId equals product.Id
            where lot.BranchId == branchId
                  && lot.Quantity > 0m
                  && lot.ExpiryDate <= warnUntil
            orderby lot.ExpiryDate, lot.LotCode, lot.Id
            select new NearExpiryLotResponse(
                lot.Id,
                lot.BranchId,
                lot.ProductId,
                lot.ProductVariantId,
                product.Name,
                product.Sku,
                lot.LotCode,
                lot.ExpiryDate,
                lot.Quantity))
            .ToListAsync(ct);

        return Results.Ok(items);
    }

    private static async Task<IResult> Adjust(
        AdjustStockRequest request,
        IValidator<AdjustStockRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        if (RequireBranch(tenant) is { } branchError)
            return branchError;

        var orgId = tenant.RequireOrganizationId();
        var branchId = tenant.BranchId!.Value;
        var userId = tenant.RequireUserId();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var (item, error) = await StockLedger.ApplyAsync(
            db,
            clock,
            orgId,
            branchId,
            userId,
            request.ProductId,
            request.ProductVariantId,
            request.QuantityDelta,
            StockMovementType.Adjust,
            request.Reason,
            goodsReceiptId: null,
            saleId: null,
            lotId: null,
            stockTransferId: null,
            ct);
        if (error is not null)
            return error.ToHttpResult();

        audit.Write(
            orgId,
            userId,
            "stock.adjust",
            nameof(StockItem),
            item!.Id,
            $"Branch {branchId}; delta={request.QuantityDelta}; reason={request.Reason}",
            clock.UtcNow);

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DomainError.Conflict(
                    "stock.concurrency",
                    "Stock was modified by another request. Retry the adjustment.")
                .ToHttpResult();
        }

        return Results.Ok(ToResponse(item));
    }

    private static IResult? RequireBranch(ITenantContext tenant) =>
        tenant.BranchId is null
            ? DomainError.Validation(
                    "An active branch is required.",
                    new Dictionary<string, string[]>
                    {
                        ["BranchId"] = ["Select a branch before inventory operations."],
                    })
                .ToHttpResult()
            : null;

    private static StockItemResponse ToResponse(StockItem s) =>
        new(s.Id, s.BranchId, s.ProductId, s.ProductVariantId, s.QuantityOnHand);

    private static IResult NotFound() =>
        DomainError.NotFound("stock.not_found", "Stock item was not found.").ToHttpResult();
}
