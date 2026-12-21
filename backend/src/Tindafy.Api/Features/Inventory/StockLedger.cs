using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Inventory;

/// <summary>
/// Shared stock mutation helper. Inventory writes Adjust / TransferOut / TransferIn;
/// Purchasing writes <see cref="StockMovementType.PoReceive"/>;
/// Sales writes <see cref="StockMovementType.Sale"/> / <see cref="StockMovementType.SaleVoid"/> via the same path.
/// </summary>
public static class StockLedger
{
    public static async Task<(StockItem Item, DomainError? Error)> ApplyAsync(
        AppDbContext db,
        IClock clock,
        Guid organizationId,
        Guid branchId,
        Guid actorUserId,
        Guid productId,
        Guid? productVariantId,
        decimal quantityDelta,
        StockMovementType type,
        string? reason,
        Guid? goodsReceiptId,
        Guid? saleId,
        Guid? lotId,
        Guid? stockTransferId,
        CancellationToken ct)
    {
        if (quantityDelta == 0m)
            return (null!, DomainError.Validation("Quantity delta cannot be zero."));

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
            return (null!, DomainError.NotFound("product.not_found", "Product was not found."));

        if (!product.TrackStock)
        {
            return (null!, DomainError.Unprocessable(
                "stock.not_tracked",
                "This product does not track stock."));
        }

        if (productVariantId is { } variantId)
        {
            var variantOk = await db.ProductVariants.AnyAsync(
                v => v.Id == variantId && v.ProductId == productId, ct);
            if (!variantOk)
                return (null!, DomainError.NotFound("variant.not_found", "Product variant was not found."));
        }

        var item = await FindStockItemAsync(db, branchId, productId, productVariantId, ct);
        if (item is null)
        {
            item = new StockItem
            {
                OrganizationId = organizationId,
                BranchId = branchId,
                ProductId = productId,
                ProductVariantId = productVariantId,
                QuantityOnHand = 0m,
            };
            db.StockItems.Add(item);
        }

        var next = item.QuantityOnHand + quantityDelta;
        if (next < 0m)
        {
            return (null!, DomainError.Unprocessable(
                "stock.insufficient",
                "Operation would make on-hand quantity negative."));
        }

        item.QuantityOnHand = next;
        item.UpdatedAt = clock.UtcNow;

        db.StockMovements.Add(new StockMovement
        {
            OrganizationId = organizationId,
            BranchId = branchId,
            StockItemId = item.Id,
            ProductId = productId,
            ProductVariantId = productVariantId,
            Type = type,
            QuantityDelta = quantityDelta,
            QuantityAfter = next,
            ActorUserId = actorUserId,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            GoodsReceiptId = goodsReceiptId,
            SaleId = saleId,
            StockTransferId = stockTransferId,
            LotId = lotId,
            CreatedAt = clock.UtcNow,
        });

        return (item, null);
    }

    public static Task<StockItem?> FindStockItemAsync(
        AppDbContext db,
        Guid branchId,
        Guid productId,
        Guid? productVariantId,
        CancellationToken ct)
    {
        if (productVariantId is null)
        {
            return db.StockItems.FirstOrDefaultAsync(
                s => s.BranchId == branchId
                     && s.ProductId == productId
                     && s.ProductVariantId == null,
                ct);
        }

        return db.StockItems.FirstOrDefaultAsync(
            s => s.BranchId == branchId
                 && s.ProductId == productId
                 && s.ProductVariantId == productVariantId,
            ct);
    }
}
