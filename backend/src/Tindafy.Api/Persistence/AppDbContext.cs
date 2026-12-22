using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Lot> Lots => Set<Lot>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<LoyaltyAccount> LoyaltyAccounts => Set<LoyaltyAccount>();
    public DbSet<LoyaltyLedgerEntry> LoyaltyLedgerEntries => Set<LoyaltyLedgerEntry>();
    public DbSet<CrmTask> CrmTasks => Set<CrmTask>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<PurchaseOrderCounter> PurchaseOrderCounters => Set<PurchaseOrderCounter>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferLine> StockTransferLines => Set<StockTransferLine>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleLine> SaleLines => Set<SaleLine>();
    public DbSet<SalePayment> SalePayments => Set<SalePayment>();
    public DbSet<SaleSyncBatch> SaleSyncBatches => Set<SaleSyncBatch>();
    public DbSet<SaleSyncBatchItem> SaleSyncBatchItems => Set<SaleSyncBatchItem>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<DemoEmailMessage> DemoEmailMessages => Set<DemoEmailMessage>();

    // Read by EF per query; keeps the filter bound to this context instance.
    private Guid? CurrentOrganizationId => tenantContext.OrganizationId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        var applyFilter = typeof(AppDbContext).GetMethod(
            nameof(ApplyTenantFilter), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        foreach (var entityType in builder.Model.GetEntityTypes()
                     .Where(t => typeof(ITenantOwned).IsAssignableFrom(t.ClrType) && t.BaseType is null)
                     .ToList())
        {
            applyFilter.MakeGenericMethod(entityType.ClrType).Invoke(this, [builder]);
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder builder) where TEntity : class, ITenantOwned
        => builder.Entity<TEntity>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceTenantRules();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceTenantRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }
    private void EnforceTenantRules()
    {
        var current = tenantContext.OrganizationId;

        foreach (var entry in ChangeTracker.Entries<ITenantOwned>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (current is { } org)
                    {
                        if (entry.Entity.OrganizationId == Guid.Empty)
                            entry.Entity.OrganizationId = org;
                        else if (entry.Entity.OrganizationId != org)
                            throw new InvalidOperationException("Cannot add an entity for a different organization.");
                    }
                    else if (entry.Entity.OrganizationId == Guid.Empty)
                    {
                        throw new InvalidOperationException("OrganizationId is required when no tenant context is present.");
                    }
                    break;

                case EntityState.Modified:
                case EntityState.Deleted:
                    if (current is null || entry.Entity.OrganizationId != current)
                        throw new InvalidOperationException("Cross-tenant modification is not allowed.");
                    if (entry.State == EntityState.Modified
                        && entry.Property(nameof(ITenantOwned.OrganizationId)).IsModified
                        && !Equals(entry.Property(nameof(ITenantOwned.OrganizationId)).OriginalValue, current))
                        throw new InvalidOperationException("Cross-tenant modification is not allowed.");
                    break;
            }
        }
    }
}
