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

    public static Result<string> ApplyReceive(string currentStatus, bool allLinesFullyReceived)
    {
        if (currentStatus is not (PurchaseOrderStatuses.Ordered or PurchaseOrderStatuses.PartiallyReceived))
        {
            return Result<string>.Failure(
                DomainError.Unprocessable(
                    "po.invalid_transition",
                    "Only ordered or partially received purchase orders can receive goods."));
        }

        return Result<string>.Success(
            allLinesFullyReceived
                ? PurchaseOrderStatuses.Received
                : PurchaseOrderStatuses.PartiallyReceived);
    }

    public static Result<string> CloseShort(string currentStatus)
    {
        if (currentStatus != PurchaseOrderStatuses.PartiallyReceived)
        {
            return Result<string>.Failure(
                DomainError.Unprocessable(
                    "po.invalid_transition",
                    "Only partially received purchase orders can be closed short."));
        }

        return Result<string>.Success(PurchaseOrderStatuses.Received);
    }

    public static Result<bool> ValidateReceiveQty(
        decimal orderedQty,
        decimal alreadyReceivedQty,
        decimal receiveQty)
    {
        if (receiveQty <= 0m)
        {
            return Result<bool>.Failure(
                DomainError.Unprocessable(
                    "po.invalid_receive_qty",
                    "Received quantity must be greater than zero."));
        }

        if (alreadyReceivedQty + receiveQty > orderedQty)
        {
            return Result<bool>.Failure(
                DomainError.Unprocessable(
                    "po.over_receive",
                    "Cannot receive more than the ordered quantity."));
        }

        return Result<bool>.Success(true);
    }
}
