namespace Tindafy.Api.Common.Fiscal;

/// <summary>
/// Placeholder fiscal provider — always unavailable until a certified OR/SI integration exists.
/// </summary>
public sealed class NoOpFiscalDocument : IFiscalDocument
{
    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
