using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Suppliers;

public static class SupplierEndpoints
{
    public static IEndpointRouteBuilder MapSupplierEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/suppliers");
        group.MapGet("", List).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/{supplierId:guid}", Get).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("", Create).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPut("/{supplierId:guid}", Update).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapDelete("/{supplierId:guid}", Delete).RequireAuthorization(AuthPolicies.InventoryAccess);
        return app;
    }

    private static async Task<IResult> List(string? q, AppDbContext db, CancellationToken ct)
    {
        var query = db.Suppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(s =>
                EF.Functions.ILike(s.Name, $"%{term}%")
                || (s.Phone != null && EF.Functions.ILike(s.Phone, $"%{term}%"))
                || (s.Email != null && EF.Functions.ILike(s.Email, $"%{term}%")));
        }

        var items = await query.OrderBy(s => s.Name)
            .Select(s => new SupplierResponse(
                s.Id, s.Name, s.Phone, s.Email, s.Address, s.Notes, s.IsActive))
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> Get(Guid supplierId, AppDbContext db, CancellationToken ct)
    {
        var supplier = await db.Suppliers.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == supplierId, ct);
        return supplier is null ? NotFound() : Results.Ok(ToResponse(supplier));
    }

    private static async Task<IResult> Create(
        CreateSupplierRequest request,
        IValidator<CreateSupplierRequest> validator,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var supplier = new Supplier
        {
            OrganizationId = tenant.RequireOrganizationId(),
            Name = request.Name.Trim(),
            Phone = NormalizeOptional(request.Phone),
            Email = NormalizeOptional(request.Email),
            Address = NormalizeOptional(request.Address),
            Notes = NormalizeOptional(request.Notes),
            IsActive = request.IsActive,
        };
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/suppliers/{supplier.Id}", ToResponse(supplier));
    }

    private static async Task<IResult> Update(
        Guid supplierId,
        UpdateSupplierRequest request,
        IValidator<UpdateSupplierRequest> validator,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.Id == supplierId, ct);
        if (supplier is null)
            return NotFound();

        supplier.Name = request.Name.Trim();
        supplier.Phone = NormalizeOptional(request.Phone);
        supplier.Email = NormalizeOptional(request.Email);
        supplier.Address = NormalizeOptional(request.Address);
        supplier.Notes = NormalizeOptional(request.Notes);
        supplier.IsActive = request.IsActive;
        supplier.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.Ok(ToResponse(supplier));
    }

    private static async Task<IResult> Delete(Guid supplierId, AppDbContext db, CancellationToken ct)
    {
        var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.Id == supplierId, ct);
        if (supplier is null)
            return NotFound();

        var referenced = await db.PurchaseOrders.AnyAsync(po => po.SupplierId == supplierId, ct);
        if (referenced)
        {
            supplier.IsActive = false;
            supplier.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(supplier));
        }

        db.Suppliers.Remove(supplier);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static SupplierResponse ToResponse(Supplier s) =>
        new(s.Id, s.Name, s.Phone, s.Email, s.Address, s.Notes, s.IsActive);

    private static IResult NotFound() =>
        DomainError.NotFound("supplier.not_found", "Supplier was not found.").ToHttpResult();
}
