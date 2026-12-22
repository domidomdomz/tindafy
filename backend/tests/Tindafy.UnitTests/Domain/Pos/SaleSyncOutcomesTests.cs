using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class SaleSyncOutcomesTests
{
    [Fact]
    public void Classify_existing_sale_is_duplicate()
    {
        var saleId = Guid.NewGuid();
        var outcome = SaleSyncOutcomes.ClassifyExisting(saleId);

        Assert.Equal(SaleSyncOutcomes.Duplicate, outcome.Status);
        Assert.Equal(saleId, outcome.SaleId);
        Assert.Null(outcome.ErrorCode);
    }

    [Fact]
    public void Accept_new_sale()
    {
        var saleId = Guid.NewGuid();
        var outcome = SaleSyncOutcomes.Accept(saleId);

        Assert.Equal(SaleSyncOutcomes.Accepted, outcome.Status);
        Assert.Equal(saleId, outcome.SaleId);
        Assert.Null(outcome.ErrorCode);
    }

    [Fact]
    public void Reject_carries_code_and_message()
    {
        var saleId = Guid.NewGuid();
        var outcome = SaleSyncOutcomes.Reject(saleId, "stock.insufficient", "Not enough stock.");

        Assert.Equal(SaleSyncOutcomes.Rejected, outcome.Status);
        Assert.Equal(saleId, outcome.SaleId);
        Assert.Equal("stock.insufficient", outcome.ErrorCode);
        Assert.Equal("Not enough stock.", outcome.ErrorMessage);
    }

    [Fact]
    public void Summarize_counts_accepted_rejected_and_duplicate()
    {
        var summary = SaleSyncOutcomes.Summarize(
        [
            SaleSyncOutcomes.Accept(Guid.NewGuid()),
            SaleSyncOutcomes.AlreadySynced(Guid.NewGuid()),
            SaleSyncOutcomes.Reject(Guid.NewGuid(), "x", "y"),
            SaleSyncOutcomes.Reject(Guid.NewGuid(), "a", "b"),
        ]);

        Assert.Equal(4, summary.RequestedCount);
        Assert.Equal(1, summary.AcceptedCount);
        Assert.Equal(1, summary.DuplicateCount);
        Assert.Equal(2, summary.RejectedCount);
    }
}
