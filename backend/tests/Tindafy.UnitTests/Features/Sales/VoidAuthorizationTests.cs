using Tindafy.Api.Common.Auth;
using Tindafy.Api.Features.Sales;

namespace Tindafy.UnitTests.Features.Sales;

public class VoidAuthorizationTests
{
    private static readonly Guid CashierId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OtherUserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly DateTimeOffset NoonUtc = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset SameDayMorning = new(2026, 12, 22, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PreviousDay = new(2026, 12, 21, 23, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(AuthPolicies.Owner)]
    [InlineData(AuthPolicies.Manager)]
    public void Owner_and_manager_may_void_any_sale_on_any_day(string role)
    {
        var error = VoidAuthorization.Authorize(
            actorRole: role,
            actorUserId: OtherUserId,
            saleCashierUserId: CashierId,
            saleCompletedAt: PreviousDay,
            utcNow: NoonUtc,
            allowCashierSameDayVoid: false);

        Assert.Null(error);
    }

    [Fact]
    public void Cashier_denied_when_org_setting_disabled()
    {
        var error = VoidAuthorization.Authorize(
            actorRole: AuthPolicies.Cashier,
            actorUserId: CashierId,
            saleCashierUserId: CashierId,
            saleCompletedAt: SameDayMorning,
            utcNow: NoonUtc,
            allowCashierSameDayVoid: false);

        Assert.NotNull(error);
        Assert.Equal(403, error.StatusCode);
        Assert.Equal("sale.void_forbidden", error.Code);
    }

    [Fact]
    public void Cashier_may_void_own_same_day_sale_when_setting_enabled()
    {
        var error = VoidAuthorization.Authorize(
            actorRole: AuthPolicies.Cashier,
            actorUserId: CashierId,
            saleCashierUserId: CashierId,
            saleCompletedAt: SameDayMorning,
            utcNow: NoonUtc,
            allowCashierSameDayVoid: true);

        Assert.Null(error);
    }

    [Fact]
    public void Cashier_denied_for_another_cashiers_sale()
    {
        var error = VoidAuthorization.Authorize(
            actorRole: AuthPolicies.Cashier,
            actorUserId: CashierId,
            saleCashierUserId: OtherUserId,
            saleCompletedAt: SameDayMorning,
            utcNow: NoonUtc,
            allowCashierSameDayVoid: true);

        Assert.NotNull(error);
        Assert.Equal("sale.void_forbidden", error.Code);
    }

    [Fact]
    public void Cashier_denied_for_own_sale_from_previous_utc_day()
    {
        var error = VoidAuthorization.Authorize(
            actorRole: AuthPolicies.Cashier,
            actorUserId: CashierId,
            saleCashierUserId: CashierId,
            saleCompletedAt: PreviousDay,
            utcNow: NoonUtc,
            allowCashierSameDayVoid: true);

        Assert.NotNull(error);
        Assert.Equal("sale.void_forbidden", error.Code);
    }

    [Fact]
    public void Inventory_role_cannot_void()
    {
        var error = VoidAuthorization.Authorize(
            actorRole: AuthPolicies.Inventory,
            actorUserId: OtherUserId,
            saleCashierUserId: OtherUserId,
            saleCompletedAt: SameDayMorning,
            utcNow: NoonUtc,
            allowCashierSameDayVoid: true);

        Assert.NotNull(error);
        Assert.Equal(403, error.StatusCode);
        Assert.Equal("sale.void_forbidden", error.Code);
    }
}
