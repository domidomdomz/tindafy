namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Manual payment methods only (no live PSP). See <c>IPaymentProvider</c> seam for future capture.
/// </summary>
public static class PaymentMethods
{
    public const string Cash = "Cash";
    public const string GCash = "GCash";
    public const string Card = "Card";
    public const string BankTransfer = "BankTransfer";
    public const string Other = "Other";
    public const string Loyalty = "Loyalty";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Cash,
        GCash,
        Card,
        BankTransfer,
        Other,
        Loyalty,
    };

    public static bool IsKnown(string method) => All.Contains(method);
}
