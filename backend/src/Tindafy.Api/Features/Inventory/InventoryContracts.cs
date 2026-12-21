namespace Tindafy.Api.Features.Inventory;

public sealed record AdjustStockRequest(
    Guid ProductId,
    Guid? ProductVariantId,
    decimal QuantityDelta,
    string? Reason = null);

public sealed record StockItemResponse(
    Guid Id,
    Guid BranchId,
    Guid ProductId,
    Guid? ProductVariantId,
    decimal QuantityOnHand);

public sealed record StockMovementResponse(
    Guid Id,
    string Type,
    decimal QuantityDelta,
    decimal QuantityAfter,
    string? Reason,
    DateTimeOffset CreatedAt);
