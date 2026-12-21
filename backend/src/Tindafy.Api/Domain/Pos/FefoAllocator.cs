using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Pure FEFO (first-expiry-first-out) lot allocation. No EF or ASP.NET dependencies.
/// </summary>
public static class FefoAllocator
{
    public static Result<IReadOnlyList<LotAllocation>> Allocate(
        IReadOnlyList<LotQuantity> availableLots,
        decimal quantityNeeded)
    {
        if (quantityNeeded <= 0m)
        {
            return Result<IReadOnlyList<LotAllocation>>.Failure(
                DomainError.Validation("Quantity to allocate must be greater than zero."));
        }

        var ordered = availableLots
            .Where(l => l.Quantity > 0m)
            .OrderBy(l => l.ExpiryDate)
            .ThenBy(l => l.LotId)
            .ToList();

        var remaining = quantityNeeded;
        var allocations = new List<LotAllocation>();

        foreach (var lot in ordered)
        {
            if (remaining <= 0m)
                break;

            var take = Math.Min(lot.Quantity, remaining);
            allocations.Add(new LotAllocation(lot.LotId, take));
            remaining -= take;
        }

        if (remaining > 0m)
        {
            return Result<IReadOnlyList<LotAllocation>>.Failure(
                DomainError.Unprocessable(
                    "lot.insufficient",
                    "Not enough lot quantity available for FEFO allocation."));
        }

        return Result<IReadOnlyList<LotAllocation>>.Success(allocations);
    }
}
