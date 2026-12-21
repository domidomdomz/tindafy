using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Inventory;

public static class TransferEndpoints
{
    public static IEndpointRouteBuilder MapTransferEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory/transfers");
        group.MapPost("/", Create).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapGet("/{transferId:guid}", Get).RequireAuthorization(AuthPolicies.AnyMember);
        return app;
    }

    private static async Task<IResult> Create(
        CreateStockTransferRequest request,
        IValidator<CreateStockTransferRequest> validator,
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
        var fromBranchId = tenant.BranchId!.Value;
        var userId = tenant.RequireUserId();
        var toBranchId = request.ToBranchId;

        if (toBranchId == fromBranchId)
        {
            return DomainError.Unprocessable(
                    "transfer.same_branch",
                    "Destination branch must be different from the source branch.")
                .ToHttpResult();
        }

        var toBranch = await db.Branches.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == toBranchId, ct);
        if (toBranch is null)
            return DomainError.NotFound("branch.not_found", "Destination branch was not found.").ToHttpResult();

        if (!toBranch.IsActive)
        {
            return DomainError.Unprocessable(
                    "transfer.branch_inactive",
                    "Destination branch is inactive.")
                .ToHttpResult();
        }

        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        foreach (var line in request.Lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
                return DomainError.NotFound("product.not_found", "Product was not found.").ToHttpResult();

            if (!product.TrackStock)
            {
                return DomainError.Unprocessable(
                        "stock.not_tracked",
                        "This product does not track stock.")
                    .ToHttpResult();
            }

            if (product.TrackExpiry && line.LotId is null)
            {
                return DomainError.Unprocessable(
                        "transfer.lot_required",
                        "Lot is required when the product tracks expiry.")
                    .ToHttpResult();
            }

            if (!product.TrackExpiry && line.LotId is not null)
            {
                return DomainError.Unprocessable(
                        "transfer.lot_not_applicable",
                        "Lot must not be supplied when the product does not track expiry.")
                    .ToHttpResult();
            }
        }

        var transfer = new StockTransfer
        {
            OrganizationId = orgId,
            FromBranchId = fromBranchId,
            ToBranchId = toBranchId,
            ActorUserId = userId,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedAt = clock.UtcNow,
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.StockTransfers.Add(transfer);

        foreach (var lineReq in request.Lines)
        {
            var product = products[lineReq.ProductId];
            Guid? sourceLotId = null;
            Guid? destinationLotId = null;

            if (product.TrackExpiry)
            {
                var sourceLot = await db.Lots.FirstOrDefaultAsync(
                    l => l.Id == lineReq.LotId && l.BranchId == fromBranchId, ct);
                if (sourceLot is null)
                    return DomainError.NotFound("lot.not_found", "Source lot was not found.").ToHttpResult();

                if (sourceLot.ProductId != lineReq.ProductId
                    || sourceLot.ProductVariantId != lineReq.ProductVariantId)
                {
                    return DomainError.Unprocessable(
                            "transfer.lot_mismatch",
                            "Lot does not match the transfer line product.")
                        .ToHttpResult();
                }

                if (sourceLot.Quantity < lineReq.Quantity)
                {
                    return DomainError.Unprocessable(
                            "stock.insufficient",
                            "Lot quantity is insufficient for the transfer.")
                        .ToHttpResult();
                }

                sourceLot.Quantity -= lineReq.Quantity;
                sourceLot.UpdatedAt = clock.UtcNow;
                sourceLotId = sourceLot.Id;

                var destLot = await FindLotAsync(
                    db,
                    toBranchId,
                    sourceLot.ProductId,
                    sourceLot.ProductVariantId,
                    sourceLot.LotCode,
                    ct);
                if (destLot is null)
                {
                    destLot = new Lot
                    {
                        OrganizationId = orgId,
                        BranchId = toBranchId,
                        ProductId = sourceLot.ProductId,
                        ProductVariantId = sourceLot.ProductVariantId,
                        LotCode = sourceLot.LotCode,
                        ExpiryDate = sourceLot.ExpiryDate,
                        Quantity = 0m,
                        CreatedAt = clock.UtcNow,
                        UpdatedAt = clock.UtcNow,
                    };
                    db.Lots.Add(destLot);
                }
                else if (destLot.ExpiryDate != sourceLot.ExpiryDate)
                {
                    return DomainError.Unprocessable(
                            "transfer.lot_expiry_mismatch",
                            "Destination lot code has a different expiry date.")
                        .ToHttpResult();
                }

                destLot.Quantity += lineReq.Quantity;
                destLot.UpdatedAt = clock.UtcNow;
                destinationLotId = destLot.Id;
            }

            var (_, outError) = await StockLedger.ApplyAsync(
                db,
                clock,
                orgId,
                fromBranchId,
                userId,
                lineReq.ProductId,
                lineReq.ProductVariantId,
                -lineReq.Quantity,
                StockMovementType.TransferOut,
                transfer.Notes,
                goodsReceiptId: null,
                saleId: null,
                lotId: sourceLotId,
                stockTransferId: transfer.Id,
                ct);
            if (outError is not null)
                return outError.ToHttpResult();

            var (_, inError) = await StockLedger.ApplyAsync(
                db,
                clock,
                orgId,
                toBranchId,
                userId,
                lineReq.ProductId,
                lineReq.ProductVariantId,
                lineReq.Quantity,
                StockMovementType.TransferIn,
                transfer.Notes,
                goodsReceiptId: null,
                saleId: null,
                lotId: destinationLotId,
                stockTransferId: transfer.Id,
                ct);
            if (inError is not null)
                return inError.ToHttpResult();

            transfer.Lines.Add(new StockTransferLine
            {
                OrganizationId = orgId,
                ProductId = lineReq.ProductId,
                ProductVariantId = lineReq.ProductVariantId,
                Quantity = lineReq.Quantity,
                SourceLotId = sourceLotId,
                DestinationLotId = destinationLotId,
            });
        }

        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = orgId,
            ActorUserId = userId,
            Action = "stock.transfer",
            EntityType = nameof(StockTransfer),
            EntityId = transfer.Id,
            Details = $"From {fromBranchId} to {toBranchId}; lines={transfer.Lines.Count}",
            CreatedAt = clock.UtcNow,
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
                    "Stock was modified by another request. Retry the transfer.")
                .ToHttpResult();
        }

        return Results.Created($"/api/inventory/transfers/{transfer.Id}", ToResponse(transfer));
    }

    private static async Task<IResult> Get(
        Guid transferId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        _ = tenant.RequireOrganizationId();
        var transfer = await db.StockTransfers.AsNoTracking()
            .Include(t => t.Lines)
            .FirstOrDefaultAsync(t => t.Id == transferId, ct);
        return transfer is null
            ? DomainError.NotFound("transfer.not_found", "Stock transfer was not found.").ToHttpResult()
            : Results.Ok(ToResponse(transfer));
    }

    private static Task<Lot?> FindLotAsync(
        AppDbContext db,
        Guid branchId,
        Guid productId,
        Guid? productVariantId,
        string lotCode,
        CancellationToken ct)
    {
        if (productVariantId is null)
        {
            return db.Lots.FirstOrDefaultAsync(
                l => l.BranchId == branchId
                     && l.ProductId == productId
                     && l.ProductVariantId == null
                     && l.LotCode == lotCode,
                ct);
        }

        return db.Lots.FirstOrDefaultAsync(
            l => l.BranchId == branchId
                 && l.ProductId == productId
                 && l.ProductVariantId == productVariantId
                 && l.LotCode == lotCode,
            ct);
    }

    private static StockTransferResponse ToResponse(StockTransfer transfer) =>
        new(
            transfer.Id,
            transfer.FromBranchId,
            transfer.ToBranchId,
            transfer.Notes,
            transfer.CreatedAt,
            transfer.Lines
                .Select(l => new StockTransferLineResponse(
                    l.Id,
                    l.ProductId,
                    l.ProductVariantId,
                    l.Quantity,
                    l.SourceLotId,
                    l.DestinationLotId))
                .ToList());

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
}
