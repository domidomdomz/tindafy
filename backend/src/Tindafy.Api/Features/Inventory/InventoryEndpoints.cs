using FluentValidation;
using Microsoft.EntityFrameworkCore;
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

    private static async Task<IResult> Adjust(
        AdjustStockRequest request,
        IValidator<AdjustStockRequest> validator,
        ITenantContext tenant,
        IClock clock,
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
            ct);
        if (error is not null)
            return error.ToHttpResult();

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
