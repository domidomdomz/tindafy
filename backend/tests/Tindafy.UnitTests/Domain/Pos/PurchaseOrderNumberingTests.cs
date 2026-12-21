using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class PurchaseOrderNumberingTests
{
    [Fact]
    public void Format_uses_prefix_year_and_zero_padded_sequence()
    {
        Assert.Equal("PO-2026-0001", PurchaseOrderNumbering.Format("PO-", 2026, 1));
        Assert.Equal("PO-2026-0042", PurchaseOrderNumbering.Format("PO-", 2026, 42));
        Assert.Equal("PO-2026-1234", PurchaseOrderNumbering.Format("PO-", 2026, 1234));
    }

    [Fact]
    public void Format_respects_custom_prefix()
    {
        Assert.Equal("TFY-2025-0007", PurchaseOrderNumbering.Format("TFY-", 2025, 7));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Format_rejects_non_positive_sequence(int sequence)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            PurchaseOrderNumbering.Format("PO-", 2026, sequence));
        Assert.Equal("sequence", ex.ParamName);
    }
}
