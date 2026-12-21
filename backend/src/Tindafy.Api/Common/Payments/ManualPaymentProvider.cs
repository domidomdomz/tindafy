namespace Tindafy.Api.Common.Payments;

/// <summary>
/// No-op recording provider for manually entered POS payments (Cash/GCash/Card/etc.).
/// </summary>
public sealed class ManualPaymentProvider : IPaymentProvider
{
    public Task RecordManualAsync(
        Guid saleId,
        string method,
        decimal amount,
        CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
