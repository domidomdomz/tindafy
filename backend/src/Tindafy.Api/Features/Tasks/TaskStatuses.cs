namespace Tindafy.Api.Features.Tasks;

public static class TaskStatuses
{
    public const string Open = "Open";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = [Open, Completed, Cancelled];

    public static bool IsKnown(string status) =>
        All.Contains(status, StringComparer.Ordinal);
}
