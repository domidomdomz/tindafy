namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Formats sequential purchase-order numbers (e.g. PO-2026-0001).
/// </summary>
public static class PurchaseOrderNumbering
{
    public const string DefaultPrefix = "PO-";

    public static string Format(string prefix, int year, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequence);
        return $"{prefix}{year}-{sequence:D4}";
    }
}
