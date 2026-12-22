using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class SaleSyncBatchItem : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid SaleSyncBatchId { get; set; }
    public Guid ClientSaleId { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}
