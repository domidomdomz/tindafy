namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Display money rounding for POS totals. Stored columns may keep higher precision.
/// </summary>
public static class MoneyRounding
{
    public const int DisplayDecimalPlaces = 2;

    public static decimal ToDisplay(decimal value) =>
        Math.Round(value, DisplayDecimalPlaces, MidpointRounding.AwayFromZero);
}
