using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Customers;

public static class CustomerEndpoints
{
    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers");
        group.MapGet("", List).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/{customerId:guid}", Get).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/{customerId:guid}/sales", ListSales).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("", Create).RequireAuthorization(AuthPolicies.CrmAccess);
        group.MapPut("/{customerId:guid}", Update).RequireAuthorization(AuthPolicies.CrmAccess);
        group.MapDelete("/{customerId:guid}", Delete).RequireAuthorization(AuthPolicies.CrmAccess);
        return app;
    }

    private static async Task<IResult> List(string? q, AppDbContext db, CancellationToken ct)
    {
        var query = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(c =>
                EF.Functions.ILike(c.Name, $"%{term}%")
                || (c.Phone != null && EF.Functions.ILike(c.Phone, $"%{term}%")));
        }

        var items = await query.OrderBy(c => c.Name)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Phone, c.Notes, c.IsActive))
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> Get(Guid customerId, AppDbContext db, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId, ct);
        return customer is null ? NotFound() : Results.Ok(ToResponse(customer));
    }

    private static async Task<IResult> ListSales(Guid customerId, AppDbContext db, CancellationToken ct)
    {
        var exists = await db.Customers.AsNoTracking().AnyAsync(c => c.Id == customerId, ct);
        if (!exists)
            return NotFound();

        var sales = await db.Sales.AsNoTracking()
            .Where(s => s.CustomerId == customerId)
            .OrderByDescending(s => s.CompletedAt)
            .Select(s => new CustomerSaleSummaryResponse(
                s.Id, s.BranchId, s.Status, s.GrandTotal, s.CompletedAt))
            .ToListAsync(ct);
        return Results.Ok(sales);
    }

    private static async Task<IResult> Create(
        CreateCustomerRequest request,
        IValidator<CreateCustomerRequest> validator,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var customer = new Customer
        {
            OrganizationId = tenant.RequireOrganizationId(),
            Name = request.Name.Trim(),
            Phone = NormalizeOptional(request.Phone),
            Notes = NormalizeOptional(request.Notes),
            IsActive = request.IsActive,
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/customers/{customer.Id}", ToResponse(customer));
    }

    private static async Task<IResult> Update(
        Guid customerId,
        UpdateCustomerRequest request,
        IValidator<UpdateCustomerRequest> validator,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == customerId, ct);
        if (customer is null)
            return NotFound();

        customer.Name = request.Name.Trim();
        customer.Phone = NormalizeOptional(request.Phone);
        customer.Notes = NormalizeOptional(request.Notes);
        customer.IsActive = request.IsActive;
        customer.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.Ok(ToResponse(customer));
    }

    private static async Task<IResult> Delete(Guid customerId, AppDbContext db, CancellationToken ct)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == customerId, ct);
        if (customer is null)
            return NotFound();

        var referenced = await db.Sales.AnyAsync(s => s.CustomerId == customerId, ct);
        if (referenced)
        {
            customer.IsActive = false;
            customer.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(customer));
        }

        db.Customers.Remove(customer);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CustomerResponse ToResponse(Customer c) =>
        new(c.Id, c.Name, c.Phone, c.Notes, c.IsActive);

    private static IResult NotFound() =>
        DomainError.NotFound("customer.not_found", "Customer was not found.").ToHttpResult();
}
