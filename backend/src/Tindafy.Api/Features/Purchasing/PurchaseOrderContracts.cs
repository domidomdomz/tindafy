namespace Tindafy.Api.Features.Purchasing;

public sealed record PurchaseOrderLineResponse(
    Guid Id,
    int LineNumber,
    Guid ProductId,
    Guid? ProductVariantId,
    decimal OrderedQty,
    decimal UnitCost,
    decimal ReceivedQty);

public sealed record PurchaseOrderResponse(
    Guid Id,
    string Number,
    string Status,
    Guid SupplierId,
    Guid BranchId,
    DateOnly? ExpectedDate,
    string? Notes,
    DateTimeOffset? OrderedAt,
    DateTimeOffset? CancelledAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<PurchaseOrderLineResponse> Lines);

public sealed record PurchaseOrderSummaryResponse(
    Guid Id,
    string Number,
    string Status,
    Guid SupplierId,
    Guid BranchId,
    DateOnly? ExpectedDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int LineCount);

public sealed record PurchaseOrderLineRequest(
    Guid ProductId,
    Guid? ProductVariantId,
    decimal OrderedQty,
    decimal UnitCost);

public sealed record CreatePurchaseOrderRequest(
    Guid SupplierId,
    Guid BranchId,
    DateOnly? ExpectedDate = null,
    string? Notes = null,
    IReadOnlyList<PurchaseOrderLineRequest>? Lines = null);

public sealed record UpdatePurchaseOrderRequest(
    Guid SupplierId,
    Guid BranchId,
    DateOnly? ExpectedDate = null,
    string? Notes = null,
    IReadOnlyList<PurchaseOrderLineRequest>? Lines = null);
