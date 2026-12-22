using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class Product : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? Category { get; set; }
    public string? UnitOfMeasure { get; set; }
    public decimal? MinimumStock { get; set; }
    public string? Notes { get; set; }
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public bool TrackStock { get; set; } = true;
    public bool TrackExpiry { get; set; }
    public bool IsTaxable { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<ProductVariant> Variants { get; set; } = [];
}
