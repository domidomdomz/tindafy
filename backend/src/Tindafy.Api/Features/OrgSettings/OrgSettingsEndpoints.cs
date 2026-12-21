using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;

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
        if (request.AllowCashierSameDayVoid is { } void_) org.AllowCashierSameDayVoid = void_;
        org.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        return Results.Ok(ToResponse(org));
    }

    private static IResult NotFound() =>
        DomainError.NotFound("org.not_found", "Organization was not found.").ToHttpResult();

    private static OrgSettingsResponse ToResponse(Persistence.Entities.Organization o) =>
        new(o.Name, o.Address, o.TaxId, o.AccentColorHex, o.CurrencyCode, o.TaxLabel, o.TaxPercent,
            o.ReceiptHeader, o.ReceiptFooter, o.LowStockDefaultThreshold, o.ExpiryWarnWithinDays,
            o.LoyaltyEnabled, o.AllowCashierSameDayVoid, o.IsDemo);
}

internal static class EndpointHelpers
{
    public static async Task<IResult?> ValidationError<T>(IValidator<T> validator, T request, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(request, ct);
        if (result.IsValid)
            return null;

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return DomainError.Validation("One or more validation errors occurred.", errors).ToHttpResult();
    }
}
