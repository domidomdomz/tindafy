using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;

namespace Tindafy.Api.Features.Loyalty;

public static class LoyaltyEndpoints
{
    public static IEndpointRouteBuilder MapLoyaltyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers/{customerId:guid}/loyalty");
        group.MapGet("", Get).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("/earn", Earn).RequireAuthorization(AuthPolicies.CrmAccess);
        group.MapPost("/redeem", Redeem).RequireAuthorization(AuthPolicies.CrmAccess);
        return app;
    }

    private static async Task<IResult> Get(
        Guid customerId,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId, ct);
        if (customer is null)
            return NotFoundCustomer();

        var org = await db.Organizations.AsNoTracking()
            .SingleAsync(o => o.Id == tenant.RequireOrganizationId(), ct);

        var account = await db.LoyaltyAccounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.CustomerId == customerId, ct);
        var balance = account?.Balance ?? 0m;

        var entries = account is null
            ? []
            : await db.LoyaltyLedgerEntries.AsNoTracking()
                .Where(e => e.CustomerId == customerId)
                .OrderByDescending(e => e.CreatedAt)
                .Take(50)
                .Select(e => new LoyaltyLedgerEntryResponse(
                    e.Id, e.EntryType, e.Points, e.BalanceAfter, e.SaleId, e.Note, e.CreatedAt))
                .ToListAsync(ct);

        return Results.Ok(ToResponse(customerId, balance, org.LoyaltyCurrencyPerPoint, entries));
    }

    private static async Task<IResult> Earn(
        Guid customerId,
        LoyaltyPointsRequest request,
        IValidator<LoyaltyPointsRequest> validator,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == customerId, ct);
        if (customer is null)
            return NotFoundCustomer();

        var orgId = tenant.RequireOrganizationId();
        var org = await db.Organizations.SingleAsync(o => o.Id == orgId, ct);
        var now = clock.UtcNow;

        var result = await LoyaltyLedger.EarnAsync(
            db, org, customerId, request.Points, saleId: null,
            note: NormalizeNote(request.Note), actorUserId: tenant.UserId, now, ct);
        if (!result.IsSuccess)
            return result.Error!.ToHttpResult();

        await db.SaveChangesAsync(ct);
        return await AccountResponse(db, customerId, org.LoyaltyCurrencyPerPoint, ct);
    }

    private static async Task<IResult> Redeem(
        Guid customerId,
        LoyaltyPointsRequest request,
        IValidator<LoyaltyPointsRequest> validator,
        ITenantContext tenant,
        IClock clock,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == customerId, ct);
        if (customer is null)
            return NotFoundCustomer();

        var orgId = tenant.RequireOrganizationId();
        var org = await db.Organizations.SingleAsync(o => o.Id == orgId, ct);
        var now = clock.UtcNow;

        var result = await LoyaltyLedger.RedeemAsync(
            db, org, customerId, request.Points, saleId: null,
            note: NormalizeNote(request.Note), actorUserId: tenant.UserId, now, ct);
        if (!result.IsSuccess)
            return result.Error!.ToHttpResult();

        await db.SaveChangesAsync(ct);
        return await AccountResponse(db, customerId, org.LoyaltyCurrencyPerPoint, ct);
    }

    private static async Task<IResult> AccountResponse(
        AppDbContext db,
        Guid customerId,
        decimal currencyPerPoint,
        CancellationToken ct)
    {
        var account = await db.LoyaltyAccounts.AsNoTracking()
            .FirstAsync(a => a.CustomerId == customerId, ct);
        var entries = await db.LoyaltyLedgerEntries.AsNoTracking()
            .Where(e => e.CustomerId == customerId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(50)
            .Select(e => new LoyaltyLedgerEntryResponse(
                e.Id, e.EntryType, e.Points, e.BalanceAfter, e.SaleId, e.Note, e.CreatedAt))
            .ToListAsync(ct);

        return Results.Ok(ToResponse(customerId, account.Balance, currencyPerPoint, entries));
    }

    private static LoyaltyAccountResponse ToResponse(
        Guid customerId,
        decimal balance,
        decimal currencyPerPoint,
        IReadOnlyList<LoyaltyLedgerEntryResponse> entries) =>
        new(
            customerId,
            balance,
            LoyaltyMath.RedeemCurrencyValue(balance, currencyPerPoint),
            entries);

    private static string? NormalizeNote(string? note) =>
        string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    private static IResult NotFoundCustomer() =>
        DomainError.NotFound("customer.not_found", "Customer was not found.").ToHttpResult();
}
