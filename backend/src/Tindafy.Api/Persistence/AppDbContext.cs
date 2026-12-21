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

    // Read by EF per query; keeps the filter bound to this context instance.
    private Guid? CurrentOrganizationId => tenantContext.OrganizationId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        builder.Entity<Branch>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        builder.Entity<AppUser>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        builder.Entity<UserBranch>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        builder.Entity<RefreshToken>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnforceTenantRules();
        return base.SaveChangesAsync(cancellationToken);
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
