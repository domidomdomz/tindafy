using Tindafy.Api.Common.Auth;

namespace Tindafy.Api.Persistence.Seeding;

public static class DemoSeedConstants
{
    public static readonly Guid OrganizationId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    public const string OrganizationName = "Tindafy Demo Botika";

    public static readonly Guid MainBranchId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    public static readonly Guid QuiapoBranchId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
    public static readonly Guid CubaoBranchId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb3");

    public static readonly Guid OwnerUserId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1");
    public static readonly Guid ManagerUserId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc2");
    public static readonly Guid CashierUserId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc3");
    public static readonly Guid InventoryUserId = Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc4");

    public const string OwnerEmail = "owner@demo.tindafy.local";
    public const string ManagerEmail = "manager@demo.tindafy.local";
    public const string CashierEmail = "cashier@demo.tindafy.local";
    public const string InventoryEmail = "inventory@demo.tindafy.local";

    /// <summary>Password for demo accounts (one-click login does not require it).</summary>
    public const string DemoPassword = "DemoPass123!";

    public static readonly IReadOnlyDictionary<string, (Guid UserId, string Email)> RoleAccounts =
        new Dictionary<string, (Guid, string)>(StringComparer.Ordinal)
        {
            [AuthPolicies.Owner] = (OwnerUserId, OwnerEmail),
            [AuthPolicies.Manager] = (ManagerUserId, ManagerEmail),
            [AuthPolicies.Cashier] = (CashierUserId, CashierEmail),
            [AuthPolicies.Inventory] = (InventoryUserId, InventoryEmail),
        };
}
