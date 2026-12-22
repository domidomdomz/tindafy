using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class LoyaltyLedgerEntry : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid LoyaltyAccountId { get; set; }
    public Guid CustomerId { get; set; }
    public string EntryType { get; set; } = string.Empty;
    /// <summary>Always positive; direction comes from <see cref="EntryType"/>.</summary>
    public decimal Points { get; set; }
    public decimal BalanceAfter { get; set; }
    public Guid? SaleId { get; set; }
    public string? Note { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
