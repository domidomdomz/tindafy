using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class SalePayment : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid SaleId { get; set; }
    public string Method { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
