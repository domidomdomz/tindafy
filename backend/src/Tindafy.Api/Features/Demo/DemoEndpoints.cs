using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Email;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Seeding;

namespace Tindafy.Api.Features.Demo;

public static class DemoEndpoints
{
    public const string ResetSecretHeader = "X-Demo-Reset-Secret";

    public static IEndpointRouteBuilder MapDemoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/demo");
        group.MapGet("/summary", Summary);
        group.MapGet("/outbox", Outbox).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("/reset", Reset).RequireRateLimiting("demo-reset");
        return app;
    }

    private static async Task<IResult> Summary(AppDbContext db, CancellationToken ct)
    {
        var org = await db.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == DemoSeedConstants.OrganizationId && o.IsDemo, ct);
        if (org is null)
            return DomainError.NotFound("demo.not_ready", "Demo organization is not seeded yet.").ToHttpResult();

        var orgId = org.Id;
        var branchCount = await db.Branches.IgnoreQueryFilters().CountAsync(b => b.OrganizationId == orgId, ct);
        var productCount = await db.Products.IgnoreQueryFilters().CountAsync(p => p.OrganizationId == orgId, ct);
        var customerCount = await db.Customers.IgnoreQueryFilters().CountAsync(c => c.OrganizationId == orgId, ct);
        var openTaskCount = await db.CrmTasks.IgnoreQueryFilters()
            .CountAsync(t => t.OrganizationId == orgId && t.Status == "Open", ct);

        return Results.Ok(new DemoSummaryResponse(
            org.Name,
            branchCount,
            productCount,
            customerCount,
            openTaskCount));
    }

    private static async Task<IResult> Outbox(ITenantContext tenant, AppDbContext db, CancellationToken ct)
    {
        if (!tenant.IsDemo)
            return DomainError.Forbidden("demo.outbox_denied", "Demo outbox is only available in the demo organization.")
                .ToHttpResult();

        var messages = await db.DemoEmailMessages.AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .Take(100)
            .Select(m => new DemoOutboxMessageResponse(
                m.Id,
                m.ToAddress,
                m.Subject,
                m.BodyHtml,
                m.BodyText,
                m.CreatedAt))
            .ToListAsync(ct);

        return Results.Ok(messages);
    }

    private static async Task<IResult> Reset(
        HttpContext http,
        ITenantContext tenant,
        IOptions<DemoOptions> demoOptions,
        DemoOrgSeeder seeder,
        CancellationToken ct)
    {
        var secret = demoOptions.Value.ResetSecret;
        var provided = http.Request.Headers[ResetSecretHeader].ToString();
        var secretOk = !string.IsNullOrWhiteSpace(secret)
            && string.Equals(secret, provided, StringComparison.Ordinal);

        var sessionOk = tenant.IsDemo
            && http.User.Identity?.IsAuthenticated == true;

        if (!secretOk && !sessionOk)
        {
            return DomainError.Forbidden(
                    "demo.reset_denied",
                    "Demo reset requires a demo session or a valid X-Demo-Reset-Secret.")
                .ToHttpResult();
        }

        await seeder.EnsureSeededAsync(forceReset: true, ct);
        return Results.NoContent();
    }
}
