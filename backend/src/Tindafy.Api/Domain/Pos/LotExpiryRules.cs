namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Pure near-expiry predicates used by inventory alerts (operational FEFO, not pharmacy Rx).
/// </summary>
public static class LotExpiryRules
{
    public static bool IsNearExpiry(DateOnly expiryDate, DateOnly asOfUtcDate, int warnWithinDays) =>
        expiryDate <= asOfUtcDate.AddDays(warnWithinDays);

    public static IReadOnlyList<LotQuantity> SelectNearExpiry(
        IEnumerable<LotQuantity> lots,
        DateOnly asOfUtcDate,
        int warnWithinDays) =>
        lots
            .Where(l => l.Quantity > 0m && IsNearExpiry(l.ExpiryDate, asOfUtcDate, warnWithinDays))
            .OrderBy(l => l.ExpiryDate)
            .ThenBy(l => l.LotId)
            .ToList();
}
