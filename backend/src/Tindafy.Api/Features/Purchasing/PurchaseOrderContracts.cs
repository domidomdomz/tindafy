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
    DateTimeOffset? ClosedShortAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<PurchaseOrderLineResponse> Lines);

public sealed record ReceiveGoodsLineRequest(
    Guid PurchaseOrderLineId,
    decimal Quantity,
    string? LotCode = null,
    DateOnly? ExpiryDate = null);

public sealed record ReceiveGoodsRequest(
    string? SupplierInvoiceRef = null,
    DateTimeOffset? ReceivedAt = null,
    IReadOnlyList<ReceiveGoodsLineRequest>? Lines = null);

public sealed record GoodsReceiptLineResponse(
    Guid Id,
    Guid PurchaseOrderLineId,
    Guid ProductId,
    Guid? ProductVariantId,
    decimal Quantity,
    decimal UnitCost,
    string? LotCode,
    DateOnly? ExpiryDate,
    Guid? LotId);

public sealed record GoodsReceiptResponse(
    Guid Id,
    Guid PurchaseOrderId,
    Guid BranchId,
    string? SupplierInvoiceRef,
    DateTimeOffset ReceivedAt,
    IReadOnlyList<GoodsReceiptLineResponse> Lines);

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
