using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Inventory;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Purchasing;

public static class GoodsReceiptEndpoints
{
    public static IEndpointRouteBuilder MapGoodsReceiptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/purchase-orders");
        group.MapPost("/{purchaseOrderId:guid}/receive", Receive)
            .RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPost("/{purchaseOrderId:guid}/close-short", CloseShort)
            .RequireAuthorization(AuthPolicies.ManagerAccess);
        return app;
    }

    private static async Task<IResult> Receive(
        Guid purchaseOrderId,
        ReceiveGoodsRequest request,
        IValidator<ReceiveGoodsRequest> validator,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var orgId = tenant.RequireOrganizationId();
        var userId = tenant.RequireUserId();

        var po = await db.PurchaseOrders
            .Include(p => p.Lines)
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, ct);
        if (po is null)
            return NotFound();

        if (RequireActiveBranch(tenant) is { } branchError)
            return branchError;

        var activeBranchId = tenant.BranchId!.Value;
        if (po.BranchId != activeBranchId)
        {
            return DomainError.Unprocessable(
                    "po.branch_mismatch",
                    "Active branch must match the purchase order destination branch.")
                .ToHttpResult();
        }

        var lineIds = request.Lines!.Select(l => l.PurchaseOrderLineId).ToList();
        if (lineIds.Count != lineIds.Distinct().Count())
        {
            return DomainError.Validation(
                    "Duplicate purchase order lines in receive request.",
                    new Dictionary<string, string[]>
                    {
                        ["Lines"] = ["Each purchase order line may appear only once per receipt."],
                    })
                .ToHttpResult();
        }

        var productIds = po.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var receiveLine in request.Lines!)
        {
            var poLine = po.Lines.FirstOrDefault(l => l.Id == receiveLine.PurchaseOrderLineId);
            if (poLine is null)
            {
                return DomainError.NotFound(
                        "po_line.not_found",
                        "One or more purchase order lines were not found.")
                    .ToHttpResult();
            }

            var qtyCheck = PurchaseOrderTransitions.ValidateReceiveQty(
                poLine.OrderedQty,
                poLine.ReceivedQty,
                receiveLine.Quantity);
            if (!qtyCheck.IsSuccess)
                return qtyCheck.Error!.ToHttpResult();

            if (!products.TryGetValue(poLine.ProductId, out var product))
            {
                return DomainError.NotFound("product.not_found", "Product was not found.")
                    .ToHttpResult();
            }

            if (product.TrackExpiry)
            {
                if (string.IsNullOrWhiteSpace(receiveLine.LotCode) || receiveLine.ExpiryDate is null)
                {
                    return DomainError.Unprocessable(
                            "po.lot_required",
                            "Lot code and expiry date are required when the product tracks expiry.")
                        .ToHttpResult();
                }

                var existingLot = await FindLotAsync(
                    db,
                    po.BranchId,
                    poLine.ProductId,
                    poLine.ProductVariantId,
                    receiveLine.LotCode.Trim(),
                    ct);
                if (existingLot is not null && existingLot.ExpiryDate != receiveLine.ExpiryDate.Value)
                {
                    return DomainError.Unprocessable(
                            "po.lot_expiry_mismatch",
                            "Existing lot code has a different expiry date.")
                        .ToHttpResult();
                }
            }
        }

        // Status gate after line validation so over-receive still returns po.over_receive.
        var statusPreview = PurchaseOrderTransitions.ApplyReceive(po.Status, allLinesFullyReceived: false);
        if (!statusPreview.IsSuccess)
            return statusPreview.Error!.ToHttpResult();

        var org = await db.Organizations.SingleAsync(o => o.Id == orgId, ct);
        var receivedAt = request.ReceivedAt ?? clock.UtcNow;
        var receipt = new GoodsReceipt
        {
            OrganizationId = orgId,
            PurchaseOrderId = po.Id,
            BranchId = po.BranchId,
            SupplierInvoiceRef = string.IsNullOrWhiteSpace(request.SupplierInvoiceRef)
                ? null
                : request.SupplierInvoiceRef.Trim(),
            ReceivedAt = receivedAt,
            ReceivedByUserId = userId,
            CreatedAt = clock.UtcNow,
        };

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.GoodsReceipts.Add(receipt);

        var lotsByKey = new Dictionary<(Guid ProductId, Guid? VariantId, string LotCode), Lot>();

        foreach (var receiveLine in request.Lines!)
        {
            var poLine = po.Lines.First(l => l.Id == receiveLine.PurchaseOrderLineId);
            var product = products[poLine.ProductId];
            Guid? lotId = null;

            if (product.TrackExpiry)
            {
                var lotCode = receiveLine.LotCode!.Trim();
                var expiry = receiveLine.ExpiryDate!.Value;
                var lotKey = (poLine.ProductId, poLine.ProductVariantId, lotCode);
                if (!lotsByKey.TryGetValue(lotKey, out var lot))
                {
                    lot = await FindLotAsync(
                        db, po.BranchId, poLine.ProductId, poLine.ProductVariantId, lotCode, ct);
                    if (lot is null)
                    {
                        lot = new Lot
                        {
                            OrganizationId = orgId,
                            BranchId = po.BranchId,
                            ProductId = poLine.ProductId,
                            ProductVariantId = poLine.ProductVariantId,
                            LotCode = lotCode,
                            ExpiryDate = expiry,
                            Quantity = 0m,
                            CreatedAt = clock.UtcNow,
                            UpdatedAt = clock.UtcNow,
                        };
                        db.Lots.Add(lot);
                    }

                    lotsByKey[lotKey] = lot;
                }

                lot.Quantity += receiveLine.Quantity;
                lot.UpdatedAt = clock.UtcNow;
                lotId = lot.Id;
            }

            if (product.TrackStock)
            {
                var (_, stockError) = await StockLedger.ApplyAsync(
                    db,
                    clock,
                    orgId,
                    po.BranchId,
                    userId,
                    poLine.ProductId,
                    poLine.ProductVariantId,
                    receiveLine.Quantity,
                    StockMovementType.PoReceive,
                    reason: null,
                    goodsReceiptId: receipt.Id,
                    saleId: null,
                    lotId: lotId,
                    stockTransferId: null,
                    ct);
                if (stockError is not null)
                    return stockError.ToHttpResult();
            }

            if (org.UpdateProductCostOnReceive)
            {
                product.Cost = poLine.UnitCost;
                product.UpdatedAt = clock.UtcNow;
            }

            poLine.ReceivedQty += receiveLine.Quantity;

            receipt.Lines.Add(new GoodsReceiptLine
            {
                OrganizationId = orgId,
                PurchaseOrderLineId = poLine.Id,
                ProductId = poLine.ProductId,
                ProductVariantId = poLine.ProductVariantId,
                Quantity = receiveLine.Quantity,
                UnitCost = poLine.UnitCost,
                LotCode = product.TrackExpiry ? receiveLine.LotCode!.Trim() : null,
                ExpiryDate = product.TrackExpiry ? receiveLine.ExpiryDate : null,
                LotId = lotId,
            });
        }

        var allFullyReceived = po.Lines.All(l => l.ReceivedQty >= l.OrderedQty);
        var transition = PurchaseOrderTransitions.ApplyReceive(po.Status, allFullyReceived);
        if (!transition.IsSuccess)
            return transition.Error!.ToHttpResult();

        po.Status = transition.Value!;
        po.UpdatedAt = clock.UtcNow;

        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = orgId,
            ActorUserId = userId,
            Action = "po.receive",
            EntityType = nameof(PurchaseOrder),
            EntityId = po.Id,
            Details = $"GoodsReceipt {receipt.Id}; lines={receipt.Lines.Count}",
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
                    "po.concurrency",
                    "Purchase order was modified by another request. Retry the operation.")
                .ToHttpResult();
        }

        return Results.Created($"/api/goods-receipts/{receipt.Id}", ToResponse(receipt));
    }

    private static async Task<IResult> CloseShort(
        Guid purchaseOrderId,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var userId = tenant.RequireUserId();

        var po = await db.PurchaseOrders
            .Include(p => p.Lines.OrderBy(l => l.LineNumber))
            .FirstOrDefaultAsync(p => p.Id == purchaseOrderId, ct);
        if (po is null)
            return NotFound();

        var transition = PurchaseOrderTransitions.CloseShort(po.Status);
        if (!transition.IsSuccess)
            return transition.Error!.ToHttpResult();

        var now = clock.UtcNow;
        po.Status = transition.Value!;
        po.ClosedShortAt = now;
        po.ClosedShortByUserId = userId;
        po.UpdatedAt = now;

        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = orgId,
            ActorUserId = userId,
            Action = "po.close_short",
            EntityType = nameof(PurchaseOrder),
            EntityId = po.Id,
            Details = "Closed short remaining unordered quantity without inventing stock.",
            CreatedAt = now,
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return DomainError.Conflict(
                    "po.concurrency",
                    "Purchase order was modified by another request. Retry the operation.")
                .ToHttpResult();
        }

        return Results.Ok(new PurchaseOrderResponse(
            po.Id,
            po.Number,
            po.Status,
            po.SupplierId,
            po.BranchId,
            po.ExpectedDate,
            po.Notes,
            po.OrderedAt,
            po.CancelledAt,
            po.ClosedShortAt,
            po.CreatedAt,
            po.UpdatedAt,
            po.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new PurchaseOrderLineResponse(
                    l.Id,
                    l.LineNumber,
                    l.ProductId,
                    l.ProductVariantId,
                    l.OrderedQty,
                    l.UnitCost,
                    l.ReceivedQty))
                .ToList()));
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

    private static GoodsReceiptResponse ToResponse(GoodsReceipt receipt) =>
        new(
            receipt.Id,
            receipt.PurchaseOrderId,
            receipt.BranchId,
            receipt.SupplierInvoiceRef,
            receipt.ReceivedAt,
            receipt.Lines
                .Select(l => new GoodsReceiptLineResponse(
                    l.Id,
                    l.PurchaseOrderLineId,
                    l.ProductId,
                    l.ProductVariantId,
                    l.Quantity,
                    l.UnitCost,
                    l.LotCode,
                    l.ExpiryDate,
                    l.LotId))
                .ToList());

    private static IResult? RequireActiveBranch(ITenantContext tenant) =>
        tenant.BranchId is null
            ? DomainError.Validation(
                    "An active branch is required.",
                    new Dictionary<string, string[]>
                    {
                        ["BranchId"] = ["Select a branch before receiving goods."],
                    })
                .ToHttpResult()
            : null;

    private static IResult NotFound() =>
        DomainError.NotFound("po.not_found", "Purchase order was not found.").ToHttpResult();
}
