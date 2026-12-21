using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class TenancyModelTests(TindafyWebAppFactory factory) : IClassFixture<TindafyWebAppFactory>
{
    [Fact]
    public void Every_tenant_owned_entity_has_a_query_filter()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var owned = db.Model.GetEntityTypes()
            .Where(t => typeof(ITenantOwned).IsAssignableFrom(t.ClrType)).ToList();

        Assert.NotEmpty(owned);
        var missing = owned.Where(t => t.GetDeclaredQueryFilters().Count == 0).Select(t => t.ClrType.Name).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public async Task SaveChangesAsync_bool_overload_enforces_tenant_rules()
    {
        factory.TenantContext.OrganizationId = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Branches.Add(new Branch { OrganizationId = Guid.NewGuid(), Name = "X", Code = "X" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(true));
        factory.TenantContext.OrganizationId = null;
    }
}
