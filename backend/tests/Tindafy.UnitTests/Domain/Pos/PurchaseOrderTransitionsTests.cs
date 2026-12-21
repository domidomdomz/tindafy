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

    [Theory]
    [InlineData(PurchaseOrderStatuses.Ordered)]
    [InlineData(PurchaseOrderStatuses.PartiallyReceived)]
    public void ApplyReceive_from_allowed_status_to_partially_received_when_not_complete(string status)
    {
        var result = PurchaseOrderTransitions.ApplyReceive(status, allLinesFullyReceived: false);

        Assert.True(result.IsSuccess);
        Assert.Equal(PurchaseOrderStatuses.PartiallyReceived, result.Value);
    }

    [Theory]
    [InlineData(PurchaseOrderStatuses.Ordered)]
    [InlineData(PurchaseOrderStatuses.PartiallyReceived)]
    public void ApplyReceive_from_allowed_status_to_received_when_complete(string status)
    {
        var result = PurchaseOrderTransitions.ApplyReceive(status, allLinesFullyReceived: true);

        Assert.True(result.IsSuccess);
        Assert.Equal(PurchaseOrderStatuses.Received, result.Value);
    }

    [Theory]
    [InlineData(PurchaseOrderStatuses.Draft)]
    [InlineData(PurchaseOrderStatuses.Received)]
    [InlineData(PurchaseOrderStatuses.Cancelled)]
    public void ApplyReceive_rejects_disallowed_status(string status)
    {
        var result = PurchaseOrderTransitions.ApplyReceive(status, allLinesFullyReceived: false);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("po.invalid_transition", result.Error.Code);
    }

    [Fact]
    public void CloseShort_transitions_partially_received_to_received()
    {
        var result = PurchaseOrderTransitions.CloseShort(PurchaseOrderStatuses.PartiallyReceived);

        Assert.True(result.IsSuccess);
        Assert.Equal(PurchaseOrderStatuses.Received, result.Value);
    }

    [Theory]
    [InlineData(PurchaseOrderStatuses.Draft)]
    [InlineData(PurchaseOrderStatuses.Ordered)]
    [InlineData(PurchaseOrderStatuses.Received)]
    [InlineData(PurchaseOrderStatuses.Cancelled)]
    public void CloseShort_rejects_non_partial_status(string status)
    {
        var result = PurchaseOrderTransitions.CloseShort(status);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("po.invalid_transition", result.Error.Code);
    }

    [Fact]
    public void ValidateReceiveQty_allows_partial_and_exact_fill()
    {
        Assert.True(PurchaseOrderTransitions.ValidateReceiveQty(10m, 0m, 4m).IsSuccess);
        Assert.True(PurchaseOrderTransitions.ValidateReceiveQty(10m, 6m, 4m).IsSuccess);
    }

    [Fact]
    public void ValidateReceiveQty_rejects_over_receive()
    {
        var result = PurchaseOrderTransitions.ValidateReceiveQty(10m, 8m, 3m);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("po.over_receive", result.Error.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ValidateReceiveQty_rejects_non_positive_qty(decimal qty)
    {
        var result = PurchaseOrderTransitions.ValidateReceiveQty(10m, 0m, qty);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("po.invalid_receive_qty", result.Error.Code);
    }
}
