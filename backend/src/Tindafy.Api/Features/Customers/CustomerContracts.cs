namespace Tindafy.Api.Features.Customers;

public sealed record CustomerResponse(
    Guid Id,
    string Name,
    string? Phone,
    string? Notes,
    bool IsActive);

public sealed record CreateCustomerRequest(
    string Name,
    string? Phone = null,
    string? Notes = null,
    bool IsActive = true);

public sealed record UpdateCustomerRequest(
    string Name,
    string? Phone = null,
    string? Notes = null,
    bool IsActive = true);

public sealed record CustomerSaleSummaryResponse(
    Guid Id,
    Guid BranchId,
    string Status,
    decimal GrandTotal,
    DateTimeOffset CompletedAt);
