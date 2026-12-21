using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// A stock effect recorded when a sale completed (typically negative QuantityDelta).
/// </summary>
public sealed record SaleStockEffect(
    Guid ProductId,
    Guid? ProductVariantId,
    Guid? LotId,
    decimal QuantityDelta);

/// <summary>
/// Stock restoration effect for a void (opposite of the original sale delta).
/// </summary>
public sealed record VoidStockEffect(
    Guid ProductId,
    Guid? ProductVariantId,
    Guid? LotId,
    decimal QuantityDelta);

/// <summary>
/// Pure void status transition and stock reversal helpers. Role rules live outside Domain/Pos.
/// </summary>
public static class VoidReversal
{
    public static decimal ReverseDelta(decimal saleQuantityDelta) => -saleQuantityDelta;

    public static Result<IReadOnlyList<VoidStockEffect>> BuildRestorations(
        IReadOnlyList<SaleStockEffect> saleEffects)
    {
        var restorations = new List<VoidStockEffect>(saleEffects.Count);
        foreach (var effect in saleEffects)
        {
            if (effect.QuantityDelta == 0m)
            {
                return Result<IReadOnlyList<VoidStockEffect>>.Failure(
                    DomainError.Validation("Sale stock effect quantity delta cannot be zero."));
            }

            restorations.Add(
                new VoidStockEffect(
                    effect.ProductId,
                    effect.ProductVariantId,
                    effect.LotId,
                    ReverseDelta(effect.QuantityDelta)));
        }

        return Result<IReadOnlyList<VoidStockEffect>>.Success(restorations);
    }

    public static Result<string> MarkVoided(string currentStatus)
    {
        if (currentStatus != SaleStatuses.Completed)
        {
            return Result<string>.Failure(
                DomainError.Unprocessable(
                    "sale.invalid_void",
                    "Only completed sales can be voided."));
        }

        return Result<string>.Success(SaleStatuses.Voided);
    }
}
