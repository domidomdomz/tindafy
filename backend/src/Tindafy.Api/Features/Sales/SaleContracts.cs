namespace Tindafy.Api.Features.Sales;

public sealed record CompleteSaleLineRequest(
    Guid ProductId,
    Guid? ProductVariantId,
    decimal Quantity,
    Guid? LotId = null);

public sealed record CompleteSalePaymentRequest(
    string Method,
    decimal Amount);

public sealed record CompleteSaleRequest(
    IReadOnlyList<CompleteSaleLineRequest>? Lines = null,
    IReadOnlyList<CompleteSalePaymentRequest>? Payments = null,
    Guid? CustomerId = null,
    decimal? LoyaltyPointsToRedeem = null);

/// <summary>
/// One offline-queued sale to sync. <see cref="SaleId"/> is the client idempotency key.
/// </summary>
public sealed record SyncSaleRequest(
    Guid SaleId,
    DateTimeOffset CompletedAt,
    IReadOnlyList<CompleteSaleLineRequest>? Lines = null,
    IReadOnlyList<CompleteSalePaymentRequest>? Payments = null,
    Guid? CustomerId = null,
    decimal? LoyaltyPointsToRedeem = null);

public sealed record SyncSalesRequest(
    IReadOnlyList<SyncSaleRequest>? Sales = null);

public sealed record SyncSaleResultResponse(
    Guid SaleId,
    string Outcome,
    string? ErrorCode,
    string? ErrorMessage,
    SaleResponse? Sale);

public sealed record SyncSalesResponse(
    Guid BatchId,
    int RequestedCount,
    int AcceptedCount,
    int DuplicateCount,
    int RejectedCount,
    IReadOnlyList<SyncSaleResultResponse> Results);

public sealed record SaleLineResponse(
    Guid Id,
    int LineNumber,
    Guid ProductId,
    Guid? ProductVariantId,
    string ProductName,
    string Sku,
    decimal Quantity,
    decimal UnitPrice,
    bool IsTaxable,
    decimal LineSubtotal,
    decimal TaxAmount,
    decimal LineTotal);

public sealed record SalePaymentResponse(
    Guid Id,
    string Method,
    decimal Amount);

public sealed record SaleResponse(
    Guid Id,
    Guid BranchId,
    Guid CashierUserId,
    Guid? CustomerId,
    string Status,
    decimal Subtotal,
    decimal TaxTotal,
    decimal GrandTotal,
    string TaxLabel,
    decimal TaxPercent,
    DateTimeOffset CompletedAt,
    IReadOnlyList<SaleLineResponse> Lines,
    IReadOnlyList<SalePaymentResponse> Payments);

/// <summary>
/// Print/share payload for an operational receipt (not a BIR Official Receipt / Sales Invoice).
/// </summary>
public sealed record OperationalReceiptLineResponse(
    int LineNumber,
    string ProductName,
    string Sku,
    decimal Quantity,
    decimal UnitPrice,
    bool IsTaxable,
    decimal LineSubtotal,
    decimal TaxAmount,
    decimal LineTotal);

public sealed record OperationalReceiptPaymentResponse(
    string Method,
    decimal Amount);

public sealed record OperationalReceiptResponse(
    Guid SaleId,
    string DocumentKind,
    string Disclaimer,
    string OrganizationName,
    string? OrganizationAddress,
    string CurrencyCode,
    string? ReceiptHeader,
    string? ReceiptFooter,
    Guid BranchId,
    string BranchName,
    string BranchCode,
    string CashierEmail,
    string Status,
    DateTimeOffset CompletedAt,
    string TaxLabel,
    decimal TaxPercent,
    decimal Subtotal,
    decimal TaxTotal,
    decimal GrandTotal,
    IReadOnlyList<OperationalReceiptLineResponse> Lines,
    IReadOnlyList<OperationalReceiptPaymentResponse> Payments);
