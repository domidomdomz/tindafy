using FluentValidation;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Payments;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Inventory;
using Tindafy.Api.Features.Loyalty;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Sales;

public static class SaleEndpoints
{
    public static IEndpointRouteBuilder MapSaleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sales");
        group.MapPost("", Complete).RequireAuthorization(AuthPolicies.PosAccess);
        group.MapPost("/sync", Sync)
            .RequireAuthorization(AuthPolicies.PosAccess)
            .RequireRateLimiting("sale-sync");
        group.MapGet("/{saleId:guid}", GetById).RequireAuthorization(AuthPolicies.PosAccess);
        group.MapGet("/{saleId:guid}/receipt", GetReceipt).RequireAuthorization(AuthPolicies.PosAccess);
        group.MapPost("/{saleId:guid}/void", Void).RequireAuthorization(AuthPolicies.PosAccess);
        return app;
    }

    private static async Task<IResult> Complete(
        CompleteSaleRequest request,
        IValidator<CompleteSaleRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IPaymentProvider paymentProvider,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        if (RequireActiveBranch(tenant) is { } branchError)
            return branchError;

        var orgId = tenant.RequireOrganizationId();
        var userId = tenant.RequireUserId();
        var branchId = tenant.BranchId!.Value;
        var completedAt = clock.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var result = await SaleCompleter.CompleteAsync(
            db,
            clock,
            paymentProvider,
            orgId,
            branchId,
            userId,
            Guid.NewGuid(),
            completedAt,
            request.CustomerId,
            request.LoyaltyPointsToRedeem,
            request.Lines!,
            request.Payments!,
            "sale.complete",
            ct);
        if (!result.IsSuccess)
        {
            await tx.RollbackAsync(ct);
            return result.Error!.ToHttpResult();
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            return DomainError.Conflict(
                    "stock.concurrency",
                    "Stock was modified by another request. Retry the sale.")
                .ToHttpResult();
        }

        var sale = result.Value!;
        return Results.Created($"/api/sales/{sale.Id}", ToResponse(sale));
    }

    private static async Task<IResult> Sync(
        SyncSalesRequest request,
        IValidator<SyncSalesRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IPaymentProvider paymentProvider,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        if (RequireActiveBranch(tenant) is { } branchError)
            return branchError;

        var orgId = tenant.RequireOrganizationId();
        var userId = tenant.RequireUserId();
        var branchId = tenant.BranchId!.Value;
        var receivedAt = clock.UtcNow;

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
                    "Cannot sync sales for an inactive branch.")
                .ToHttpResult();
        }

        var results = new List<SyncSaleResultResponse>(request.Sales!.Count);
        var outcomes = new List<SaleSyncItemOutcome>(request.Sales.Count);

        foreach (var item in request.Sales)
        {
            var existing = await db.Sales
                .AsNoTracking()
                .Include(s => s.Lines)
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == item.SaleId, ct);
            if (existing is not null)
            {
                var duplicate = SaleSyncOutcomes.AlreadySynced(item.SaleId);
                outcomes.Add(duplicate);
                results.Add(new SyncSaleResultResponse(
                    item.SaleId,
                    duplicate.Status,
                    null,
                    null,
                    ToResponse(existing)));
                continue;
            }

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            try
            {
                var complete = await SaleCompleter.CompleteAsync(
                    db,
                    clock,
                    paymentProvider,
                    orgId,
                    branchId,
                    userId,
                    item.SaleId,
                    item.CompletedAt,
                    item.CustomerId,
                    item.LoyaltyPointsToRedeem,
                    item.Lines!,
                    item.Payments!,
                    "sale.sync",
                    ct);
                if (!complete.IsSuccess)
                {
                    await tx.RollbackAsync(ct);
                    db.ChangeTracker.Clear();
                    var reject = SaleSyncOutcomes.Reject(
                        item.SaleId,
                        complete.Error!.Code,
                        complete.Error.Message);
                    outcomes.Add(reject);
                    results.Add(new SyncSaleResultResponse(
                        item.SaleId,
                        reject.Status,
                        reject.ErrorCode,
                        reject.ErrorMessage,
                        null));
                    continue;
                }

                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                var accept = SaleSyncOutcomes.Accept(item.SaleId);
                outcomes.Add(accept);
                results.Add(new SyncSaleResultResponse(
                    item.SaleId,
                    accept.Status,
                    null,
                    null,
                    ToResponse(complete.Value!)));
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();
                var reject = SaleSyncOutcomes.Reject(
                    item.SaleId,
                    "stock.concurrency",
                    "Stock was modified by another request. Retry the sale.");
                outcomes.Add(reject);
                results.Add(new SyncSaleResultResponse(
                    item.SaleId,
                    reject.Status,
                    reject.ErrorCode,
                    reject.ErrorMessage,
                    null));
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();

                // Concurrent duplicate insert of the same SaleId.
                var raced = await db.Sales
                    .AsNoTracking()
                    .Include(s => s.Lines)
                    .Include(s => s.Payments)
                    .FirstOrDefaultAsync(s => s.Id == item.SaleId, ct);
                if (raced is not null)
                {
                    var duplicate = SaleSyncOutcomes.AlreadySynced(item.SaleId);
                    outcomes.Add(duplicate);
                    results.Add(new SyncSaleResultResponse(
                        item.SaleId,
                        duplicate.Status,
                        null,
                        null,
                        ToResponse(raced)));
                }
                else
                {
                    var reject = SaleSyncOutcomes.Reject(
                        item.SaleId,
                        "sale.sync_failed",
                        "Sale could not be synced.");
                    outcomes.Add(reject);
                    results.Add(new SyncSaleResultResponse(
                        item.SaleId,
                        reject.Status,
                        reject.ErrorCode,
                        reject.ErrorMessage,
                        null));
                }
            }
        }

        var summary = SaleSyncOutcomes.Summarize(outcomes);
        var batch = new SaleSyncBatch
        {
            OrganizationId = orgId,
            BranchId = branchId,
            ActorUserId = userId,
            ReceivedAt = receivedAt,
            RequestedCount = summary.RequestedCount,
            AcceptedCount = summary.AcceptedCount,
            DuplicateCount = summary.DuplicateCount,
            RejectedCount = summary.RejectedCount,
        };

        foreach (var outcome in outcomes)
        {
            batch.Items.Add(new SaleSyncBatchItem
            {
                OrganizationId = orgId,
                ClientSaleId = outcome.SaleId,
                Outcome = outcome.Status,
                ErrorCode = outcome.ErrorCode,
                ErrorMessage = outcome.ErrorMessage,
            });
        }

        if (summary.RejectedCount > 0)
        {
            db.AuditEntries.Add(new AuditEntry
            {
                OrganizationId = orgId,
                ActorUserId = userId,
                Action = "sale.sync_rejects",
                EntityType = nameof(SaleSyncBatch),
                EntityId = batch.Id,
                Details = $"Rejected {summary.RejectedCount} of {summary.RequestedCount} offline sales.",
                CreatedAt = receivedAt,
            });
        }

        db.SaleSyncBatches.Add(batch);
        await db.SaveChangesAsync(ct);

        return Results.Ok(new SyncSalesResponse(
            batch.Id,
            summary.RequestedCount,
            summary.AcceptedCount,
            summary.DuplicateCount,
            summary.RejectedCount,
            results));
    }

    private static async Task<IResult> GetById(
        Guid saleId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        _ = tenant.RequireOrganizationId();
        var sale = await db.Sales
            .AsNoTracking()
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);
        return sale is null
            ? DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult()
            : Results.Ok(ToResponse(sale));
    }

    private static async Task<IResult> GetReceipt(
        Guid saleId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var sale = await db.Sales
            .AsNoTracking()
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);
        if (sale is null)
            return DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult();

        var organization = await db.Organizations.AsNoTracking()
            .SingleAsync(o => o.Id == orgId, ct);
        var branch = await db.Branches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == sale.BranchId, ct);
        if (branch is null)
            return DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult();

        var cashier = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == sale.CashierUserId, ct);
        var cashierEmail = cashier?.Email ?? string.Empty;

        return Results.Ok(OperationalReceiptMapper.FromSale(sale, organization, branch, cashierEmail));
    }

    private static async Task<IResult> Void(
        Guid saleId,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var userId = tenant.RequireUserId();
        var role = tenant.Role ?? string.Empty;
        var now = clock.UtcNow;

        var sale = await db.Sales
            .Include(s => s.Lines)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);
        if (sale is null)
            return DomainError.NotFound("sale.not_found", "Sale was not found.").ToHttpResult();

        if (RequireActiveBranch(tenant) is { } branchError)
            return branchError;

        if (sale.BranchId != tenant.BranchId!.Value)
        {
            return DomainError.Unprocessable(
                    "sale.wrong_branch",
                    "Switch to the sale's branch before voiding.")
                .ToHttpResult();
        }

        var org = await db.Organizations.SingleAsync(o => o.Id == orgId, ct);
        var authError = VoidAuthorization.Authorize(
            role,
            userId,
            sale.CashierUserId,
            sale.CompletedAt,
            now,
            org.AllowCashierSameDayVoid);
        if (authError is not null)
            return authError.ToHttpResult();

        var statusResult = VoidReversal.MarkVoided(sale.Status);
        if (!statusResult.IsSuccess)
            return statusResult.Error!.ToHttpResult();

        var saleMovements = await db.StockMovements
            .Where(m => m.SaleId == sale.Id && m.Type == StockMovementType.Sale)
            .ToListAsync(ct);

        var saleEffects = saleMovements
            .Select(m => new SaleStockEffect(m.ProductId, m.ProductVariantId, m.LotId, m.QuantityDelta))
            .ToList();
        var restorationsResult = VoidReversal.BuildRestorations(saleEffects);
        if (!restorationsResult.IsSuccess)
            return restorationsResult.Error!.ToHttpResult();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var restoration in restorationsResult.Value!)
        {
            if (restoration.LotId is { } lotId)
            {
                var lot = await db.Lots.FirstOrDefaultAsync(
                    l => l.Id == lotId && l.BranchId == sale.BranchId, ct);
                if (lot is null)
                {
                    return DomainError.NotFound("lot.not_found", "Lot was not found.")
                        .ToHttpResult();
                }

                lot.Quantity += restoration.QuantityDelta;
                lot.UpdatedAt = now;
            }

            var (_, stockError) = await StockLedger.ApplyAsync(
                db,
                clock,
                orgId,
                sale.BranchId,
                userId,
                restoration.ProductId,
                restoration.ProductVariantId,
                restoration.QuantityDelta,
                StockMovementType.SaleVoid,
                reason: null,
                goodsReceiptId: null,
                saleId: sale.Id,
                lotId: restoration.LotId,
                stockTransferId: null,
                ct);
            if (stockError is not null)
                return stockError.ToHttpResult();
        }

        sale.Status = statusResult.Value!;
        sale.VoidedAt = now;
        sale.VoidedByUserId = userId;
        sale.UpdatedAt = now;

        await LoyaltyLedger.ReverseSaleEntriesAsync(db, sale.Id, userId, now, ct);

        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = orgId,
            ActorUserId = userId,
            Action = "sale.void",
            EntityType = nameof(Sale),
            EntityId = sale.Id,
            Details = $"Branch {sale.BranchId}; total={sale.GrandTotal}",
            CreatedAt = now,
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DomainError.Conflict(
                    "stock.concurrency",
                    "Stock was modified by another request. Retry the void.")
                .ToHttpResult();
        }

        return Results.Ok(ToResponse(sale));
    }

    private static SaleResponse ToResponse(Sale sale) =>
        new(
            sale.Id,
            sale.BranchId,
            sale.CashierUserId,
            sale.CustomerId,
            sale.Status,
            sale.Subtotal,
            sale.TaxTotal,
            sale.GrandTotal,
            sale.TaxLabel,
            sale.TaxPercent,
            sale.CompletedAt,
            sale.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new SaleLineResponse(
                    l.Id,
                    l.LineNumber,
                    l.ProductId,
                    l.ProductVariantId,
                    l.ProductName,
                    l.Sku,
                    l.Quantity,
                    l.UnitPrice,
                    l.IsTaxable,
                    l.LineSubtotal,
                    l.TaxAmount,
                    l.LineTotal))
                .ToList(),
            sale.Payments
                .Select(p => new SalePaymentResponse(p.Id, p.Method, p.Amount))
                .ToList());

    private static IResult? RequireActiveBranch(ITenantContext tenant) =>
        tenant.BranchId is null
            ? DomainError.Validation(
                    "An active branch is required.",
                    new Dictionary<string, string[]>
                    {
                        ["BranchId"] = ["Select a branch before completing a sale."],
                    })
                .ToHttpResult()
            : null;
}
