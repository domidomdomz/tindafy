namespace Tindafy.Api.Domain.Pos;

public sealed record SaleSyncItemOutcome(
    Guid SaleId,
    string Status,
    string? ErrorCode = null,
    string? ErrorMessage = null);

public sealed record SaleSyncBatchSummary(
    int RequestedCount,
    int AcceptedCount,
    int DuplicateCount,
    int RejectedCount);

/// <summary>
/// Pure sync outcome helpers — accept/reject/duplicate classification with no I/O.
/// </summary>
public static class SaleSyncOutcomes
{
    public const string Accepted = "Accepted";
    public const string Duplicate = "Duplicate";
    public const string Rejected = "Rejected";

    public static SaleSyncItemOutcome ClassifyExisting(Guid saleId) => AlreadySynced(saleId);

    public static SaleSyncItemOutcome Accept(Guid saleId) =>
        new(saleId, Accepted);

    public static SaleSyncItemOutcome AlreadySynced(Guid saleId) =>
        new(saleId, Duplicate);

    public static SaleSyncItemOutcome Reject(Guid saleId, string errorCode, string errorMessage) =>
        new(saleId, Rejected, errorCode, errorMessage);

    public static SaleSyncBatchSummary Summarize(IReadOnlyList<SaleSyncItemOutcome> outcomes)
    {
        var accepted = 0;
        var duplicate = 0;
        var rejected = 0;
        foreach (var outcome in outcomes)
        {
            switch (outcome.Status)
            {
                case Accepted:
                    accepted++;
                    break;
                case Duplicate:
                    duplicate++;
                    break;
                default:
                    rejected++;
                    break;
            }
        }

        return new SaleSyncBatchSummary(outcomes.Count, accepted, duplicate, rejected);
    }
}
