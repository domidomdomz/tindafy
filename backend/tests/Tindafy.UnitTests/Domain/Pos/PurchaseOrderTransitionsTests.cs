using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class PurchaseOrderTransitionsTests
{
    [Fact]
    public void PlaceOrder_transitions_draft_to_ordered()
    {
        var result = PurchaseOrderTransitions.PlaceOrder(PurchaseOrderStatuses.Draft);

        Assert.True(result.IsSuccess);
        Assert.Equal(PurchaseOrderStatuses.Ordered, result.Value);
    }

    [Theory]
    [InlineData(PurchaseOrderStatuses.Ordered)]
    [InlineData(PurchaseOrderStatuses.PartiallyReceived)]
    [InlineData(PurchaseOrderStatuses.Received)]
    [InlineData(PurchaseOrderStatuses.Cancelled)]
    public void PlaceOrder_rejects_non_draft_status(string status)
    {
        var result = PurchaseOrderTransitions.PlaceOrder(status);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("po.invalid_transition", result.Error.Code);
    }

    [Theory]
    [InlineData(PurchaseOrderStatuses.Draft)]
    [InlineData(PurchaseOrderStatuses.Ordered)]
    public void Cancel_allows_draft_or_ordered_when_nothing_received(string status)
    {
        var result = PurchaseOrderTransitions.Cancel(status, totalReceivedQty: 0m);

        Assert.True(result.IsSuccess);
        Assert.Equal(PurchaseOrderStatuses.Cancelled, result.Value);
    }

    [Theory]
    [InlineData(PurchaseOrderStatuses.Draft)]
    [InlineData(PurchaseOrderStatuses.Ordered)]
    public void Cancel_rejects_when_any_quantity_received(string status)
    {
        var result = PurchaseOrderTransitions.Cancel(status, totalReceivedQty: 0.001m);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("po.cancel_received", result.Error.Code);
    }

    [Theory]
    [InlineData(PurchaseOrderStatuses.PartiallyReceived)]
    [InlineData(PurchaseOrderStatuses.Received)]
    [InlineData(PurchaseOrderStatuses.Cancelled)]
    public void Cancel_rejects_disallowed_status(string status)
    {
        var result = PurchaseOrderTransitions.Cancel(status, totalReceivedQty: 0m);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("po.invalid_transition", result.Error.Code);
    }

    [Fact]
    public void CanEditLines_only_while_draft()
    {
        Assert.True(PurchaseOrderTransitions.CanEditLines(PurchaseOrderStatuses.Draft));
        Assert.False(PurchaseOrderTransitions.CanEditLines(PurchaseOrderStatuses.Ordered));
        Assert.False(PurchaseOrderTransitions.CanEditLines(PurchaseOrderStatuses.Cancelled));
    }
}
