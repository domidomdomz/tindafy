namespace Tindafy.Api.Features.Loyalty;

public sealed record LoyaltyLedgerEntryResponse(
    Guid Id,
    string EntryType,
    decimal Points,
    decimal BalanceAfter,
    Guid? SaleId,
    string? Note,
    DateTimeOffset CreatedAt);

public sealed record LoyaltyAccountResponse(
    Guid CustomerId,
    decimal Balance,
    decimal BalanceCurrencyValue,
    IReadOnlyList<LoyaltyLedgerEntryResponse> Entries);

public sealed record LoyaltyPointsRequest(decimal Points, string? Note = null);
