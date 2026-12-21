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
        b.Property(x => x.AccentColorHex).IsRequired().HasMaxLength(9);
        b.Property(x => x.Address).HasMaxLength(500);
        b.Property(x => x.TaxId).HasMaxLength(50);
        b.Property(x => x.ReceiptHeader).HasMaxLength(500);
        b.Property(x => x.ReceiptFooter).HasMaxLength(500);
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
