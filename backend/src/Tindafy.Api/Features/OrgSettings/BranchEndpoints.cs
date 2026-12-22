using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tindafy.Api.Common.Audit;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.OrgSettings;

public static class BranchEndpoints
{
    public static IEndpointRouteBuilder MapBranchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/org/branches");
        group.MapGet("", List).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("", Create).RequireAuthorization(AuthPolicies.OwnerOnly);
        group.MapPut("/{branchId:guid}", Update).RequireAuthorization(AuthPolicies.OwnerOnly);
        return app;
    }

    private static async Task<IResult> List(ITenantContext tenant, AppDbContext db, CancellationToken ct)
    {
        var query = db.Branches.AsNoTracking();
        if (tenant.Role is not (AuthPolicies.Owner or AuthPolicies.Manager))
        {
            var userId = tenant.RequireUserId();
            query = query.Where(b => db.UserBranches.Any(ub => ub.UserId == userId && ub.BranchId == b.Id));
        }

        var branches = await query.OrderBy(b => b.Name)
            .Select(b => new BranchResponse(b.Id, b.Name, b.Code, b.IsActive))
            .ToListAsync(ct);
        return Results.Ok(branches);
    }

    private static async Task<IResult> Create(
        CreateBranchRequest request,
        IValidator<CreateBranchRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var orgId = tenant.RequireOrganizationId();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(b => b.Code == code, ct))
            return CodeTaken();

        var branch = new Branch
        {
            OrganizationId = orgId,
            Name = request.Name.Trim(),
            Code = code,
            IsActive = request.IsActive,
        };
        db.Branches.Add(branch);
        audit.Write(
            orgId,
            tenant.RequireUserId(),
            "org.branch.create",
            nameof(Branch),
            branch.Id,
            $"Code {branch.Code}; name {branch.Name}",
            clock.UtcNow);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return CodeTaken();
        }

        return Results.Created($"/api/org/branches/{branch.Id}", ToResponse(branch));
    }

    private static async Task<IResult> Update(
        Guid branchId,
        UpdateBranchRequest request,
        IValidator<UpdateBranchRequest> validator,
        ITenantContext tenant,
        IClock clock,
        IAuditWriter audit,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        // Tenant query filter makes cross-tenant ids indistinguishable from unknown ids.
        var branch = await db.Branches.FirstOrDefaultAsync(b => b.Id == branchId, ct);
        if (branch is null)
            return DomainError.NotFound("branch.not_found", "Branch was not found.").ToHttpResult();

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(b => b.Code == code && b.Id != branchId, ct))
            return CodeTaken();

        branch.Name = request.Name.Trim();
        branch.Code = code;
        branch.IsActive = request.IsActive;
        audit.Write(
            tenant.RequireOrganizationId(),
            tenant.RequireUserId(),
            "org.branch.update",
            nameof(Branch),
            branch.Id,
            $"Code {branch.Code}; name {branch.Name}; active={branch.IsActive}",
            clock.UtcNow);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return CodeTaken();
        }

        return Results.Ok(ToResponse(branch));
    }

    private static BranchResponse ToResponse(Branch b) => new(b.Id, b.Name, b.Code, b.IsActive);

    private static IResult CodeTaken() =>
        DomainError.Conflict("branch.code_taken", "A branch with this code already exists.").ToHttpResult();
}
