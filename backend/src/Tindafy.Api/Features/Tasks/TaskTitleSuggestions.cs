namespace Tindafy.Api.Features.Tasks;

/// <summary>
/// Retail follow-up titles that do not imply medical advice.
/// </summary>
public static class TaskTitleSuggestions
{
    public const string CourtesyFollowUp = "Courtesy follow-up";
    public const string RestockCheck = "Restock check";
    public const string CallbackReminder = "Callback reminder";

    public static readonly string[] All =
    [
        CourtesyFollowUp,
        RestockCheck,
        CallbackReminder,
    ];
}
