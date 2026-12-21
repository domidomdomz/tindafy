namespace Tindafy.Api.Common.Payments;

/// <summary>
/// Seam for future live payment capture (Stripe/PayMongo/GCash API).
/// v1 records payments manually; implementations must not call external PSPs.
/// </summary>
public interface IPaymentProvider
{
    Task RecordManualAsync(
        Guid saleId,
        string method,
        decimal amount,
        CancellationToken cancellationToken = default);
}
