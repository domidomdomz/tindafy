using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Features.Sales;

/// <summary>
/// Role rules for voiding a completed sale. Owner/Manager always;
/// Cashier only when <c>AllowCashierSameDayVoid</c> and the sale is their own on the same UTC day.
/// </summary>
public static class VoidAuthorization
{
    public static DomainError? Authorize(
        string actorRole,
        Guid actorUserId,
        Guid saleCashierUserId,
        DateTimeOffset saleCompletedAt,
        DateTimeOffset utcNow,
        bool allowCashierSameDayVoid)
    {
        if (actorRole is AuthPolicies.Owner or AuthPolicies.Manager)
            return null;

        if (actorRole == AuthPolicies.Cashier
            && allowCashierSameDayVoid
            && actorUserId == saleCashierUserId
            && IsSameUtcDay(saleCompletedAt, utcNow))
        {
            return null;
        }

        return DomainError.Forbidden(
            "sale.void_forbidden",
            "You are not allowed to void this sale.");
    }

    private static bool IsSameUtcDay(DateTimeOffset a, DateTimeOffset b) =>
        DateOnly.FromDateTime(a.UtcDateTime) == DateOnly.FromDateTime(b.UtcDateTime);
}
