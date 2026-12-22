namespace Tindafy.Api.Features.Reports;

public sealed record SalesReportQuery(
    string Period,
    DateOnly? From,
    DateOnly? To,
    Guid? BranchId,
    Guid? CashierUserId,
    Guid? ProductId);

public sealed record DashboardKpiResponse(
    Guid? BranchId,
    decimal SalesTotalToday,
    int TicketCountToday,
    int LowStockCount,
    int NearExpiryCount,
    int OpenTaskCount);

public sealed record SalesReportSaleRow(
    Guid Id,
    DateTimeOffset CompletedAt,
    Guid BranchId,
    Guid CashierUserId,
    decimal GrandTotal,
    string Status);

public sealed record SalesReportResponse(
    Guid? BranchId,
    string Period,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtcExclusive,
    decimal SalesTotal,
    int TicketCount,
    IReadOnlyList<SalesReportSaleRow> Sales);

public sealed record InventoryOnHandRow(
    Guid StockItemId,
    Guid BranchId,
    Guid ProductId,
    Guid? ProductVariantId,
    string ProductName,
    string Sku,
    decimal QuantityOnHand);

public sealed record InventoryLowStockRow(
    Guid BranchId,
    Guid ProductId,
    Guid? ProductVariantId,
    string ProductName,
    string Sku,
    decimal QuantityOnHand,
    int Threshold);

public sealed record InventoryNearExpiryRow(
    Guid LotId,
    Guid BranchId,
    Guid ProductId,
    Guid? ProductVariantId,
    string ProductName,
    string Sku,
    string LotCode,
    DateOnly ExpiryDate,
    decimal Quantity);

public sealed record InventoryOpenPoRow(
    Guid Id,
    Guid BranchId,
    Guid SupplierId,
    string SupplierName,
    string Number,
    string Status,
    DateOnly? ExpectedDate,
    DateTimeOffset? OrderedAt);

public sealed record InventoryReportResponse(
    Guid? BranchId,
    IReadOnlyList<InventoryOnHandRow> OnHand,
    IReadOnlyList<InventoryLowStockRow> LowStock,
    IReadOnlyList<InventoryNearExpiryRow> NearExpiry,
    IReadOnlyList<InventoryOpenPoRow> OpenPurchaseOrders);
