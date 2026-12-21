using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class GoodsReceipt : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid BranchId { get; set; }
    public string? SupplierInvoiceRef { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public Guid ReceivedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<GoodsReceiptLine> Lines { get; set; } = [];
}
