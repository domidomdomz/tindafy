namespace Tindafy.Api.Features.Products;

public sealed record ProductSummaryResponse(
    Guid Id,
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    bool TrackStock,
    bool TrackExpiry,
    bool IsActive);

public sealed record ProductVariantResponse(
    Guid Id,
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    decimal Cost,
    bool IsActive);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    decimal Cost,
    bool TrackStock,
    bool TrackExpiry,
    bool IsTaxable,
    bool IsActive,
    IReadOnlyList<ProductVariantResponse> Variants);

public sealed record CreateProductRequest(
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    decimal Cost,
    bool TrackStock = true,
    bool TrackExpiry = false,
    bool IsTaxable = true,
    bool IsActive = true);

public sealed record UpdateProductRequest(
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    decimal Cost,
    bool TrackStock = true,
    bool TrackExpiry = false,
    bool IsTaxable = true,
    bool IsActive = true);

public sealed record CreateProductVariantRequest(
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    decimal Cost,
    bool IsActive = true);

public sealed record UpdateProductVariantRequest(
    string Name,
    string Sku,
    string? Barcode,
    decimal Price,
    decimal Cost,
    bool IsActive = true);
