namespace Tindafy.Api.Common.Auth;

/// <summary>
/// Role names and authorization policy names for ASP.NET Core <c>AddAuthorization</c> (wired in Task 1.4).
/// </summary>
public static class AuthPolicies
{
    public const string Owner = "Owner";
    public const string Manager = "Manager";
    public const string Cashier = "Cashier";
    public const string Inventory = "Inventory";

    /// <summary>Owner only.</summary>
    public const string OwnerOnly = "OwnerOnly";

    /// <summary>Owner, Manager.</summary>
    public const string ManagerAccess = "ManagerAccess";

    /// <summary>Owner, Manager, Cashier.</summary>
    public const string PosAccess = "PosAccess";

    /// <summary>Owner, Manager, Inventory.</summary>
    public const string InventoryAccess = "InventoryAccess";

    /// <summary>Owner, Manager, Cashier.</summary>
    public const string CrmAccess = "CrmAccess";

    /// <summary>Owner, Manager.</summary>
    public const string ReportsAccess = "ReportsAccess";

    /// <summary>Owner, Manager, Cashier, Inventory.</summary>
    public const string AnyMember = "AnyMember";
}