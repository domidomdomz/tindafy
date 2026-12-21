using Tindafy.Api.Common.Fiscal;
using Tindafy.Api.Common.Payments;
using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Common;

public class ManualPaymentProviderTests
{
    [Theory]
    [InlineData(PaymentMethods.Cash)]
    [InlineData(PaymentMethods.GCash)]
    [InlineData(PaymentMethods.Card)]
    [InlineData(PaymentMethods.BankTransfer)]
    [InlineData(PaymentMethods.Other)]
    public async Task RecordManualAsync_accepts_all_manual_methods(string method)
    {
        var provider = new ManualPaymentProvider();
        await provider.RecordManualAsync(Guid.NewGuid(), method, 25.50m);
    }

    [Fact]
    public async Task NoOpFiscalDocument_is_unavailable()
    {
        var fiscal = new NoOpFiscalDocument();
        Assert.False(await fiscal.IsAvailableAsync());
    }
}
