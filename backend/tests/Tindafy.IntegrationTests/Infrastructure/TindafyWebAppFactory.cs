using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;

namespace Tindafy.IntegrationTests.Infrastructure;

public sealed class MutableTenantContext : ITenantContext
{
    public Guid? OrganizationId { get; set; }
    public Guid? UserId { get; set; }
    public string? Role { get; set; }
    public bool IsDemo { get; set; }
    public Guid? BranchId { get; set; }

    public Guid RequireOrganizationId() => OrganizationId ?? throw new InvalidOperationException("No organization.");
    public Guid RequireUserId() => UserId ?? throw new InvalidOperationException("No user.");
    public Guid RequireBranchId() => BranchId ?? throw new InvalidOperationException("No branch.");
}

public sealed class TindafyWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgresFixture _postgres = new();

    public MutableTenantContext TenantContext { get; } = new();

    public async Task InitializeAsync() => await _postgres.InitializeAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.ConnectionString);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ITenantContext>();
            services.AddSingleton<ITenantContext>(TenantContext);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
        return host;
    }
}
