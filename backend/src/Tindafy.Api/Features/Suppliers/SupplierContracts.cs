namespace Tindafy.Api.Features.Suppliers;

public sealed record SupplierResponse(
    Guid Id,
    string Name,
    string? Phone,
    string? Email,
    string? Address,
    string? Notes,
    bool IsActive);

public sealed record CreateSupplierRequest(
    string Name,
    string? Phone = null,
    string? Email = null,
    string? Address = null,
    string? Notes = null,
    bool IsActive = true);

public sealed record UpdateSupplierRequest(
    string Name,
    string? Phone = null,
    string? Email = null,
    string? Address = null,
    string? Notes = null,
    bool IsActive = true);
