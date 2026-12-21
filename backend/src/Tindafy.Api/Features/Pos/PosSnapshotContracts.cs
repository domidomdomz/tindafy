namespace Tindafy.Api.Features.Pos;

public sealed record PosSnapshotVariantResponse(
    Guid Id,
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    bool IsActive);

public sealed record PosSnapshotProductResponse(
    Guid Id,
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    bool TrackStock,
    bool TrackExpiry,
    bool IsTaxable,
    bool IsActive,
    IReadOnlyList<PosSnapshotVariantResponse> Variants);

public sealed record PosSnapshotStockResponse(
    Guid ProductId,
    Guid? ProductVariantId,
    decimal QuantityOnHand);

public sealed record PosSnapshotLotResponse(
    Guid Id,
    Guid ProductId,
    Guid? ProductVariantId,
    string LotCode,
    DateOnly ExpiryDate,
    decimal Quantity);

public sealed record PosSnapshotResponse(
    Guid BranchId,
    DateTimeOffset SnapshotAt,
    string SnapshotVersion,
    IReadOnlyList<PosSnapshotProductResponse> Products,
    IReadOnlyList<PosSnapshotStockResponse> Stock,
    IReadOnlyList<PosSnapshotLotResponse> Lots);
