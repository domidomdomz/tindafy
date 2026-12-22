using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Persistence.Configurations;

public class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(3).HasDefaultValue("PHP");
        b.Property(x => x.TaxLabel).IsRequired().HasMaxLength(20);
        b.Property(x => x.TaxPercent).HasPrecision(5, 2);
        b.Property(x => x.LoyaltyPointsPerCurrencyUnit).HasPrecision(19, 4);
        b.Property(x => x.LoyaltyCurrencyPerPoint).HasPrecision(19, 4);
        b.Property(x => x.AccentColorHex).IsRequired().HasMaxLength(9);
        b.Property(x => x.Address).HasMaxLength(500);
        b.Property(x => x.TaxId).HasMaxLength(50);
        b.Property(x => x.ReceiptHeader).HasMaxLength(500);
        b.Property(x => x.ReceiptFooter).HasMaxLength(500);
        b.Property(x => x.PurchaseOrderPrefix).IsRequired().HasMaxLength(16).HasDefaultValue("PO-");
    }
}

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.Code).IsRequired().HasMaxLength(20);
        b.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique();
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> b)
    {
        b.Property(x => x.Role).IsRequired().HasMaxLength(30);
        b.HasIndex(x => x.OrganizationId);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class UserBranchConfiguration : IEntityTypeConfiguration<UserBranch>
{
    public void Configure(EntityTypeBuilder<UserBranch> b)
    {
        b.HasKey(x => new { x.UserId, x.BranchId });
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.TokenHash).IsRequired().HasMaxLength(128);
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.FamilyId);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.Sku).IsRequired().HasMaxLength(64);
        b.Property(x => x.Barcode).HasMaxLength(64);
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.UnitOfMeasure).HasMaxLength(32);
        b.Property(x => x.MinimumStock).HasPrecision(14, 3);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.Price).HasPrecision(19, 4);
        b.Property(x => x.Cost).HasPrecision(19, 4);
        b.HasIndex(x => new { x.OrganizationId, x.Sku }).IsUnique();
        b.HasIndex(x => new { x.OrganizationId, x.Barcode })
            .IsUnique()
            .HasFilter("\"Barcode\" IS NOT NULL");
        b.HasIndex(x => new { x.OrganizationId, x.Name });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Variants).WithOne(x => x.Product).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.Sku).IsRequired().HasMaxLength(64);
        b.Property(x => x.Barcode).HasMaxLength(64);
        b.Property(x => x.Price).HasPrecision(19, 4);
        b.Property(x => x.Cost).HasPrecision(19, 4);
        b.HasIndex(x => new { x.OrganizationId, x.Sku }).IsUnique();
        b.HasIndex(x => new { x.OrganizationId, x.Barcode })
            .IsUnique()
            .HasFilter("\"Barcode\" IS NOT NULL");
        b.HasIndex(x => x.ProductId);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.QuantityOnHand).HasPrecision(14, 3);
        b.Property(x => x.Version).IsRowVersion();
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ProductId })
            .IsUnique()
            .HasFilter("\"ProductVariantId\" IS NULL");
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ProductId, x.ProductVariantId })
            .IsUnique()
            .HasFilter("\"ProductVariantId\" IS NOT NULL");
        b.HasIndex(x => new { x.OrganizationId, x.BranchId });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.QuantityDelta).HasPrecision(14, 3);
        b.Property(x => x.QuantityAfter).HasPrecision(14, 3);
        b.Property(x => x.Reason).HasMaxLength(500);
        b.HasIndex(x => new { x.OrganizationId, x.StockItemId, x.CreatedAt });
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.CreatedAt });
        b.HasIndex(x => new { x.OrganizationId, x.StockTransferId });
        b.HasIndex(x => new { x.OrganizationId, x.SaleId });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<StockItem>().WithMany().HasForeignKey(x => x.StockItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<StockTransfer>().WithMany().HasForeignKey(x => x.StockTransferId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Sale>().WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.HasIndex(x => new { x.OrganizationId, x.FromBranchId, x.CreatedAt });
        b.HasIndex(x => new { x.OrganizationId, x.ToBranchId, x.CreatedAt });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.FromBranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.ToBranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.StockTransferId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class StockTransferLineConfiguration : IEntityTypeConfiguration<StockTransferLine>
{
    public void Configure(EntityTypeBuilder<StockTransferLine> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Quantity).HasPrecision(14, 3);
        b.HasIndex(x => x.StockTransferId);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.SourceLotId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.DestinationLotId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LotConfiguration : IEntityTypeConfiguration<Lot>
{
    public void Configure(EntityTypeBuilder<Lot> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.LotCode).IsRequired().HasMaxLength(64);
        b.Property(x => x.Quantity).HasPrecision(14, 3);
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ProductId, x.LotCode })
            .IsUnique()
            .HasFilter("\"ProductVariantId\" IS NULL");
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ProductId, x.ProductVariantId, x.LotCode })
            .IsUnique()
            .HasFilter("\"ProductVariantId\" IS NOT NULL");
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ExpiryDate });
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ProductId, x.ExpiryDate });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.Address).HasMaxLength(500);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => new { x.OrganizationId, x.Name });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(200);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => new { x.OrganizationId, x.Name });
        b.HasIndex(x => new { x.OrganizationId, x.Phone });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LoyaltyAccountConfiguration : IEntityTypeConfiguration<LoyaltyAccount>
{
    public void Configure(EntityTypeBuilder<LoyaltyAccount> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Balance).HasPrecision(19, 4);
        b.HasIndex(x => new { x.OrganizationId, x.CustomerId }).IsUnique();
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LoyaltyLedgerEntryConfiguration : IEntityTypeConfiguration<LoyaltyLedgerEntry>
{
    public void Configure(EntityTypeBuilder<LoyaltyLedgerEntry> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.EntryType).IsRequired().HasMaxLength(32);
        b.Property(x => x.Points).HasPrecision(19, 4);
        b.Property(x => x.BalanceAfter).HasPrecision(19, 4);
        b.Property(x => x.Note).HasMaxLength(500);
        b.HasIndex(x => new { x.OrganizationId, x.CustomerId, x.CreatedAt });
        b.HasIndex(x => new { x.OrganizationId, x.SaleId });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<LoyaltyAccount>().WithMany().HasForeignKey(x => x.LoyaltyAccountId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Sale>().WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CrmTaskConfiguration : IEntityTypeConfiguration<CrmTask>
{
    public void Configure(EntityTypeBuilder<CrmTask> b)
    {
        b.ToTable("Tasks");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).IsRequired().HasMaxLength(200);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.Status).IsRequired().HasMaxLength(32);
        b.HasIndex(x => new { x.OrganizationId, x.Status, x.DueDate });
        b.HasIndex(x => new { x.OrganizationId, x.CustomerId, x.DueDate });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Number).IsRequired().HasMaxLength(32);
        b.Property(x => x.Status).IsRequired().HasMaxLength(32);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.Version).IsRowVersion();
        b.HasIndex(x => new { x.OrganizationId, x.Number }).IsUnique();
        b.HasIndex(x => new { x.OrganizationId, x.SupplierId });
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.Status });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.PurchaseOrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.OrderedQty).HasPrecision(14, 3);
        b.Property(x => x.ReceivedQty).HasPrecision(14, 3);
        b.Property(x => x.UnitCost).HasPrecision(19, 4);
        b.HasIndex(x => new { x.OrganizationId, x.PurchaseOrderId, x.LineNumber }).IsUnique();
        b.HasIndex(x => x.PurchaseOrderId);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderCounterConfiguration : IEntityTypeConfiguration<PurchaseOrderCounter>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderCounter> b)
    {
        b.HasKey(x => new { x.OrganizationId, x.Year });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class GoodsReceiptConfiguration : IEntityTypeConfiguration<GoodsReceipt>
{
    public void Configure(EntityTypeBuilder<GoodsReceipt> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.SupplierInvoiceRef).HasMaxLength(100);
        b.HasIndex(x => new { x.OrganizationId, x.PurchaseOrderId });
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ReceivedAt });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.GoodsReceiptId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class GoodsReceiptLineConfiguration : IEntityTypeConfiguration<GoodsReceiptLine>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptLine> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Quantity).HasPrecision(14, 3);
        b.Property(x => x.UnitCost).HasPrecision(19, 4);
        b.Property(x => x.LotCode).HasMaxLength(64);
        b.HasIndex(x => x.GoodsReceiptId);
        b.HasIndex(x => new { x.OrganizationId, x.PurchaseOrderLineId });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => x.PurchaseOrderLineId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Action).IsRequired().HasMaxLength(64);
        b.Property(x => x.EntityType).IsRequired().HasMaxLength(64);
        b.Property(x => x.Details).HasMaxLength(2000);
        b.HasIndex(x => new { x.OrganizationId, x.EntityType, x.EntityId });
        b.HasIndex(x => new { x.OrganizationId, x.CreatedAt });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Status).IsRequired().HasMaxLength(32);
        b.Property(x => x.Subtotal).HasPrecision(19, 4);
        b.Property(x => x.TaxTotal).HasPrecision(19, 4);
        b.Property(x => x.GrandTotal).HasPrecision(19, 4);
        b.Property(x => x.TaxLabel).IsRequired().HasMaxLength(20);
        b.Property(x => x.TaxPercent).HasPrecision(5, 2);
        b.Property(x => x.Version).IsRowVersion();
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.CompletedAt });
        b.HasIndex(x => new { x.OrganizationId, x.CashierUserId, x.CompletedAt });
        b.HasIndex(x => new { x.OrganizationId, x.CustomerId, x.CompletedAt });
        b.HasIndex(x => new { x.OrganizationId, x.Status });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.CashierUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.SaleId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Payments)
            .WithOne()
            .HasForeignKey(x => x.SaleId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SaleLineConfiguration : IEntityTypeConfiguration<SaleLine>
{
    public void Configure(EntityTypeBuilder<SaleLine> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.ProductName).IsRequired().HasMaxLength(200);
        b.Property(x => x.Sku).IsRequired().HasMaxLength(64);
        b.Property(x => x.Quantity).HasPrecision(14, 3);
        b.Property(x => x.UnitPrice).HasPrecision(19, 4);
        b.Property(x => x.LineSubtotal).HasPrecision(19, 4);
        b.Property(x => x.TaxAmount).HasPrecision(19, 4);
        b.Property(x => x.LineTotal).HasPrecision(19, 4);
        b.HasIndex(x => new { x.OrganizationId, x.SaleId, x.LineNumber }).IsUnique();
        b.HasIndex(x => x.SaleId);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SalePaymentConfiguration : IEntityTypeConfiguration<SalePayment>
{
    public void Configure(EntityTypeBuilder<SalePayment> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Method).IsRequired().HasMaxLength(32);
        b.Property(x => x.Amount).HasPrecision(19, 4);
        b.HasIndex(x => x.SaleId);
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleSyncBatchConfiguration : IEntityTypeConfiguration<SaleSyncBatch>
{
    public void Configure(EntityTypeBuilder<SaleSyncBatch> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.OrganizationId, x.ReceivedAt });
        b.HasIndex(x => new { x.OrganizationId, x.BranchId, x.ReceivedAt });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.SaleSyncBatchId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SaleSyncBatchItemConfiguration : IEntityTypeConfiguration<SaleSyncBatchItem>
{
    public void Configure(EntityTypeBuilder<SaleSyncBatchItem> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Outcome).IsRequired().HasMaxLength(32);
        b.Property(x => x.ErrorCode).HasMaxLength(64);
        b.Property(x => x.ErrorMessage).HasMaxLength(500);
        b.HasIndex(x => new { x.OrganizationId, x.SaleSyncBatchId });
        b.HasIndex(x => new { x.OrganizationId, x.ClientSaleId });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class DemoEmailMessageConfiguration : IEntityTypeConfiguration<DemoEmailMessage>
{
    public void Configure(EntityTypeBuilder<DemoEmailMessage> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.ToAddress).IsRequired().HasMaxLength(320);
        b.Property(x => x.Subject).IsRequired().HasMaxLength(300);
        b.Property(x => x.BodyHtml).IsRequired();
        b.Property(x => x.BodyText).HasMaxLength(8000);
        b.HasIndex(x => new { x.OrganizationId, x.CreatedAt });
        b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
