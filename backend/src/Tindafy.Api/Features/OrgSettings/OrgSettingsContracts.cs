namespace Tindafy.Api.Features.OrgSettings;

public sealed record OrgSettingsResponse(
    string Name,
    string? Address,
    string? TaxId,
    string AccentColorHex,
    string CurrencyCode,
    string TaxLabel,
    decimal TaxPercent,
    string? ReceiptHeader,
    string? ReceiptFooter,
    int LowStockDefaultThreshold,
    int ExpiryWarnWithinDays,
    bool LoyaltyEnabled,
    decimal LoyaltyPointsPerCurrencyUnit,
    decimal LoyaltyCurrencyPerPoint,
    bool AllowCashierSameDayVoid,
    bool UpdateProductCostOnReceive,
    bool IsDemo);

/// <summary>Partial update: null means "leave unchanged". IsDemo is deliberately absent.</summary>
public sealed record UpdateOrgSettingsRequest(
    string? Name = null,
    string? Address = null,
    string? TaxId = null,
    string? AccentColorHex = null,
    string? CurrencyCode = null,
    string? TaxLabel = null,
    decimal? TaxPercent = null,
    string? ReceiptHeader = null,
    string? ReceiptFooter = null,
    int? LowStockDefaultThreshold = null,
    int? ExpiryWarnWithinDays = null,
    bool? LoyaltyEnabled = null,
    decimal? LoyaltyPointsPerCurrencyUnit = null,
    decimal? LoyaltyCurrencyPerPoint = null,
    bool? AllowCashierSameDayVoid = null,
    bool? UpdateProductCostOnReceive = null);

public sealed record BranchResponse(Guid Id, string Name, string Code, bool IsActive);

public sealed record CreateBranchRequest(string Name, string Code, bool IsActive = true);

public sealed record UpdateBranchRequest(string Name, string Code, bool IsActive = true);

public sealed record OrgUserResponse(Guid Id, string Email, string Role, bool IsActive, Guid[] BranchIds);

public sealed record CreateUserRequest(string Email, string Password, string Role, Guid[]? BranchIds = null);

public sealed record UpdateUserRequest(string? Role = null, bool? IsActive = null, Guid[]? BranchIds = null);
