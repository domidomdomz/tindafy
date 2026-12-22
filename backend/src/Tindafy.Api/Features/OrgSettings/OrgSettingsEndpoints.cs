using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Audit;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.OrgSettings;

public static class OrgSettingsEndpoints
{
    public static IEndpointRouteBuilder MapOrgSettingsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/org/settings");
        group.MapGet("", Get).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPut("", Update).RequireAuthorization(AuthPolicies.OwnerOnly);
        return app;
    }

    private static async Task<IResult> Get(ITenantContext tenant, AppDbContext db, CancellationToken ct)
    {
        var orgId = tenant.RequireOrganizationId();
        var org = await db.Organizations.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orgId, ct);
        return org is null ? NotFound() : Results.Ok(ToResponse(org));
    }

    private static async Task<IResult> Update(
        UpdateOrgSettingsRequest request,
        IValidator<UpdateOrgSettingsRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var orgId = tenant.RequireOrganizationId();
        var org = await db.Organizations.FirstOrDefaultAsync(o => o.Id == orgId, ct);
        if (org is null)
            return NotFound();

        if (request.Name is not null) org.Name = request.Name.Trim();
        if (request.Address is not null) org.Address = request.Address;
        if (request.TaxId is not null) org.TaxId = request.TaxId;
        if (request.AccentColorHex is not null) org.AccentColorHex = request.AccentColorHex.ToUpperInvariant();
        if (request.CurrencyCode is not null) org.CurrencyCode = request.CurrencyCode.ToUpperInvariant();
        if (request.TaxLabel is not null) org.TaxLabel = request.TaxLabel.Trim();
        if (request.TaxPercent is { } tax) org.TaxPercent = tax;
        if (request.ReceiptHeader is not null) org.ReceiptHeader = request.ReceiptHeader;
        if (request.ReceiptFooter is not null) org.ReceiptFooter = request.ReceiptFooter;
        if (request.LowStockDefaultThreshold is { } low) org.LowStockDefaultThreshold = low;
        if (request.ExpiryWarnWithinDays is { } days) org.ExpiryWarnWithinDays = days;
        if (request.LoyaltyEnabled is { } loyalty) org.LoyaltyEnabled = loyalty;
        if (request.LoyaltyPointsPerCurrencyUnit is { } earnRate) org.LoyaltyPointsPerCurrencyUnit = earnRate;
        if (request.LoyaltyCurrencyPerPoint is { } redeemRate) org.LoyaltyCurrencyPerPoint = redeemRate;
        if (request.AllowCashierSameDayVoid is { } void_) org.AllowCashierSameDayVoid = void_;
        if (request.UpdateProductCostOnReceive is { } updateCost) org.UpdateProductCostOnReceive = updateCost;
        var now = clock.UtcNow;
        org.UpdatedAt = now;

        audit.Write(
            orgId,
            tenant.RequireUserId(),
            "org.settings.update",
            nameof(Organization),
            orgId,
            details: null,
            now);

        await db.SaveChangesAsync(ct);
        return Results.Ok(ToResponse(org));
    }

    private static IResult NotFound() =>
        DomainError.NotFound("org.not_found", "Organization was not found.").ToHttpResult();

    private static OrgSettingsResponse ToResponse(Persistence.Entities.Organization o) =>
        new(o.Name, o.Address, o.TaxId, o.AccentColorHex, o.CurrencyCode, o.TaxLabel, o.TaxPercent,
            o.ReceiptHeader, o.ReceiptFooter, o.LowStockDefaultThreshold, o.ExpiryWarnWithinDays,
            o.LoyaltyEnabled, o.LoyaltyPointsPerCurrencyUnit, o.LoyaltyCurrencyPerPoint,
            o.AllowCashierSameDayVoid, o.UpdateProductCostOnReceive, o.IsDemo);
}
