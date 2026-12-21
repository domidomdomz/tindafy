namespace Tindafy.Api.Common.Fiscal;

/// <summary>
/// Seam for a future BIR Official Receipt / Sales Invoice provider.
/// v1 issues operational receipts only; implementations must not claim fiscal compliance.
/// </summary>
public interface IFiscalDocument
{
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}
