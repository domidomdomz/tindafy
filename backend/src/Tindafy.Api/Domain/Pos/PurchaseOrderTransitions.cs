using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Pure purchase-order status transitions. No EF or ASP.NET dependencies.
/// </summary>
public static class PurchaseOrderTransitions
{
    public static Result<string> PlaceOrder(string currentStatus)
    {
        if (currentStatus != PurchaseOrderStatuses.Draft)
        {
            return Result<string>.Failure(
                DomainError.Unprocessable(
                    "po.invalid_transition",
                    "Only draft purchase orders can be placed."));
        }

        return Result<string>.Success(PurchaseOrderStatuses.Ordered);
    }

    public static Result<string> Cancel(string currentStatus, decimal totalReceivedQty)
    {
        if (currentStatus is not (PurchaseOrderStatuses.Draft or PurchaseOrderStatuses.Ordered))
        {
            return Result<string>.Failure(
                DomainError.Unprocessable(
                    "po.invalid_transition",
                    "Only draft or ordered purchase orders with nothing received can be cancelled."));
        }

        if (totalReceivedQty > 0m)
        {
            return Result<string>.Failure(
                DomainError.Unprocessable(
                    "po.cancel_received",
                    "Cannot cancel a purchase order after goods have been received."));
        }

        return Result<string>.Success(PurchaseOrderStatuses.Cancelled);
    }

    public static bool CanEditLines(string currentStatus) =>
        currentStatus == PurchaseOrderStatuses.Draft;
}
